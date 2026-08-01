#!/usr/bin/env python3
"""
Generate UML class/architecture diagram from C# sources.

Output:
  - architecture.graphml → yEd / GraphML tools

Usage:
  python tools/generate_uml_architecture.py
  python tools/generate_uml_architecture.py --group-by domain
  python tools/generate_uml_architecture.py --group-by folder
  python tools/generate_uml_architecture.py --src Assets/Scripts --out docs/architecture
"""

from __future__ import annotations

import argparse
import html
import re
import sys
from collections import defaultdict
from dataclasses import dataclass, field
from pathlib import Path
from typing import Dict, Iterable, List, Optional, Set, Tuple


# ---------------------------------------------------------------------------
# Models
# ---------------------------------------------------------------------------

EXTERNAL_TYPES = {
    "MonoBehaviour",
    "ScriptableObject",
    "IDisposable",
    "GameObject",
    "Transform",
    "Vector3",
    "Quaternion",
    "Sprite",
    "LayerMask",
    "RaycastHit",
    "Object",
    "Component",
    "Behaviour",
    "Debug",
    "Random",
    "JsonUtility",
    "File",
    "DateTime",
    "String",
    "string",
    "int",
    "float",
    "bool",
    "void",
    "object",
    "Action",
    "Func",
    "List",
    "Dictionary",
    "IEnumerable",
    "IEnumerator",
    "Task",
    "Array",
}


@dataclass
class Member:
    name: str
    kind: str  # field | property | method | constructor | enum_value
    visibility: str = "+"  # + public, - private, # protected, ~ internal
    type_name: str = ""
    parameters: str = ""
    is_static: bool = False
    is_abstract: bool = False
    is_virtual: bool = False
    is_override: bool = False


@dataclass
class TypeInfo:
    name: str
    kind: str  # class | interface | struct | enum
    file_path: str
    namespace: str = ""
    modifiers: List[str] = field(default_factory=list)
    bases: List[str] = field(default_factory=list)
    interfaces: List[str] = field(default_factory=list)
    members: List[Member] = field(default_factory=list)
    package: str = ""  # folder-based grouping
    category: str = ""  # semantic domain grouping

    @property
    def stereotype(self) -> str:
        if self.kind == "interface":
            return "interface"
        if self.kind == "enum":
            return "enumeration"
        if self.kind == "struct":
            return "struct"
        if "abstract" in self.modifiers:
            return "abstract"
        if "static" in self.modifiers:
            return "utility"
        return ""

    def group_key(self, mode: str = "domain") -> str:
        if mode == "folder":
            return self.package or "Root"
        return self.category or self.package or "Other"


@dataclass
class Relation:
    source: str
    target: str
    kind: str  # extends | implements | association | dependency
    label: str = ""


@dataclass
class Model:
    types: Dict[str, TypeInfo] = field(default_factory=dict)
    relations: List[Relation] = field(default_factory=list)
    group_mode: str = "domain"


# ---------------------------------------------------------------------------
# Domain categories (semantic grouping by feature / binding concern)
# ---------------------------------------------------------------------------

# Ordered categories: number prefix keeps PlantUML/Mermaid sort stable.
DOMAIN_CATEGORIES: Dict[str, List[str]] = {
    "01. Bootstrap": [
        "EntryPoint",
        "GameBootstrap",
    ],
    "02. Input": [
        "InputReader",
    ],
    "03. Player Core": [
        "PlayerMovement",
        "PlayerCamera",
    ],
    "04. Interaction": [
        "IInteractable",
        "InteractableObject",
        "PlayerInteraction",
    ],
    "05. Combat": [
        "IDamageable",
        "IWeapon",
        "DamageableObject",
        "WeaponItem",
        "PlayerEquipment",
        "PlayerCombat",
    ],
    "06. Inventory & Collecting": [
        "ICollectable",
        "CollectableObject",
        "InventorySlot",
        "PlayerInventory",
        "InventoryData",
        "InventorySlotData",
    ],
    "07. Items": [
        "BaseItem",
        "SpecialItem",
        "SpecialItemCategory",
        "ItemsAssetsRegistry",
    ],
    "08. World Spawning": [
        "ISpawner",
        "RandomSpawner",
        "SimpleObjectsPool",
        "ItemsGenerator",
        "BaseSpawnSettings",
    ],
    "09. Persistence": [
        "ISaveable",
        "SaveManager",
        "SaveData",
        "PlayerData",
        "FieldObjectData",
        "Vector3Serializable",
        "QuaternionSerializable",
    ],
    "10. Configuration": [
        "GameSettings",
    ],
}

# Heuristic hints when a type is not listed explicitly.
DOMAIN_INTERFACE_HINTS: Dict[str, str] = {
    "IInteractable": "04. Interaction",
    "IDamageable": "05. Combat",
    "IWeapon": "05. Combat",
    "ICollectable": "06. Inventory & Collecting",
    "ISpawner": "08. World Spawning",
    "ISaveable": "09. Persistence",
}

DOMAIN_NAME_HINTS: List[Tuple[str, str]] = [
    (r"^Player(Combat|Equipment)", "05. Combat"),
    (r"^Player(Interaction)", "04. Interaction"),
    (r"^Player(Inventory)|Inventory", "06. Inventory & Collecting"),
    (r"^Player(Movement|Camera)", "03. Player Core"),
    (r"Save|Serializable|ISaveable", "09. Persistence"),
    (r"Spawn|Pool|Generator", "08. World Spawning"),
    (r"Item|Weapon", "07. Items"),
    (r"Settings|Config", "10. Configuration"),
    (r"Input", "02. Input"),
    (r"Bootstrap|EntryPoint", "01. Bootstrap"),
    (r"Interact", "04. Interaction"),
    (r"Damage|Combat", "05. Combat"),
    (r"Collect", "06. Inventory & Collecting"),
]


def assign_domain_categories(model: Model) -> None:
    """Assign semantic categories so related types sit together on diagrams."""
    explicit: Dict[str, str] = {}
    for category, names in DOMAIN_CATEGORIES.items():
        for name in names:
            explicit[name] = category

    for t in model.types.values():
        if t.name in explicit:
            t.category = explicit[t.name]
            continue

        # Prefer interface-family of implemented contracts
        for iface in t.interfaces:
            if iface in DOMAIN_INTERFACE_HINTS:
                t.category = DOMAIN_INTERFACE_HINTS[iface]
                break
        if t.category:
            continue

        # Prefer base-class family already categorized
        for base in t.bases:
            if base in explicit:
                t.category = explicit[base]
                break
        if t.category:
            continue

        for pattern, category in DOMAIN_NAME_HINTS:
            if re.search(pattern, t.name):
                t.category = category
                break
        if t.category:
            continue

        # Folder fallback mapped into domains when possible
        folder = (t.package or "").lower()
        if "save" in folder:
            t.category = "09. Persistence"
        elif "player" in folder:
            t.category = "03. Player Core"
        elif "item" in folder:
            t.category = "07. Items"
        elif "field" in folder:
            t.category = "08. World Spawning"
        elif "setting" in folder:
            t.category = "10. Configuration"
        else:
            t.category = "99. Other"


# ---------------------------------------------------------------------------
# C# parsing
# ---------------------------------------------------------------------------

VIS_MAP = {
    "public": "+",
    "private": "-",
    "protected": "#",
    "internal": "~",
}

TYPE_DECL_RE = re.compile(
    r"""
    ^\s*
    (?:(?P<attrs>(?:\[[^\]]+\]\s*)+))?
    (?P<mods>(?:public|private|protected|internal|abstract|sealed|static|partial|readonly|unsafe)\s+)*
    (?P<kind>class|interface|struct|enum)\s+
    (?P<name>\w+)
    (?:\s*<[^>]+>)?
    (?:\s*:\s*(?P<bases>[^{\n]+))?
    \s*\{?
    """,
    re.VERBOSE | re.MULTILINE,
)

NAMESPACE_RE = re.compile(r"^\s*namespace\s+([\w.]+)", re.MULTILINE)
USING_RE = re.compile(r"^\s*using\s+(?:static\s+)?([\w.]+)\s*;", re.MULTILINE)

FIELD_RE = re.compile(
    r"""
    ^\s*
    (?:(?P<attrs>(?:\[[^\]]+\]\s*)+))?
    (?P<mods>(?:public|private|protected|internal|static|readonly|const|volatile|new)\s+)*
    (?P<type>[\w.]+(?:\s*<[^;{]+?>)?(?:\s*\[\s*\])?)\s+
    (?P<names>\w+(?:\s*,\s*\w+)*)
    (?:\s*=\s*[^;]+)?
    \s*;
    """,
    re.VERBOSE | re.MULTILINE,
)

PROP_RE = re.compile(
    r"""
    ^\s*
    (?:(?P<attrs>(?:\[[^\]]+\]\s*)+))?
    (?P<mods>(?:public|private|protected|internal|static|virtual|override|abstract|new|sealed)\s+)*
    (?P<type>[\w.<>,\[\]\s?]+?)\s+
    (?P<name>\w+)\s*
    (?:\{|(?:=>))
    """,
    re.VERBOSE | re.MULTILINE,
)

METHOD_RE = re.compile(
    r"""
    ^\s*
    (?:(?P<attrs>(?:\[[^\]]+\]\s*)+))?
    (?P<mods>(?:public|private|protected|internal|static|virtual|override|abstract|new|sealed|async|extern|partial|explicit|implicit|operator)\s+)*
    (?:(?P<rettype>[\w.<>,\[\]\s?]+?)\s+)?
    (?P<name>\w+)\s*
    \((?P<params>[^)]*)\)
    (?:\s*where\s+[^{]+)?
    \s*(?:\{|;|=>)
    """,
    re.VERBOSE | re.MULTILINE,
)

EVENT_RE = re.compile(
    r"""
    ^\s*
    (?:(?P<attrs>(?:\[[^\]]+\]\s*)+))?
    (?P<mods>(?:public|private|protected|internal|static|new)\s+)*
    event\s+(?P<type>[\w.<>,\[\]\s?]+?)\s+(?P<name>\w+)\s*;
    """,
    re.VERBOSE | re.MULTILINE,
)

PARAM_RE = re.compile(
    r"""
    ^\s*
    (?:(?:ref|out|in|this|params)\s+)*
    (?P<type>[\w.<>,\[\]\s?]+?)\s+
    (?P<name>\w+)
    (?:\s*=\s*.*)?
    \s*$
    """,
    re.VERBOSE,
)

KEYWORDS = {
    "class", "interface", "struct", "enum", "namespace", "using", "return",
    "if", "for", "foreach", "while", "switch", "new", "case", "default",
    "break", "continue", "goto", "throw", "try", "catch", "finally",
    "lock", "fixed", "checked", "unchecked", "sizeof", "typeof", "nameof",
    "await", "yield", "from", "where", "select", "let", "join", "into",
    "orderby", "group", "by", "on", "equals", "ascending", "descending",
    "var", "void", "true", "false", "null", "this", "base", "get", "set",
    "add", "remove", "value", "event", "delegate", "operator", "explicit",
    "implicit", "is", "as", "in", "out", "ref", "params", "when",
}

ENUM_VALUE_RE = re.compile(r"^\s*(\w+)\s*(?:=\s*[^,\n]+)?\s*,?\s*$", re.MULTILINE)

PREPROCESSOR_STRIP_RE = re.compile(
    r"#if\s+UNITY_EDITOR.*?#endif",
    re.DOTALL | re.IGNORECASE,
)
COMMENT_BLOCK_RE = re.compile(r"/\*.*?\*/", re.DOTALL)
COMMENT_LINE_RE = re.compile(r"//.*?$", re.MULTILINE)
STRING_RE = re.compile(r'@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"')


def strip_noise(source: str) -> str:
    source = PREPROCESSOR_STRIP_RE.sub("\n", source)
    source = COMMENT_BLOCK_RE.sub("", source)
    source = COMMENT_LINE_RE.sub("", source)
    source = STRING_RE.sub('""', source)
    return source


def visibility_of(mods: str, default: str = "-") -> str:
    for key, symbol in VIS_MAP.items():
        if re.search(rf"\b{key}\b", mods or ""):
            return symbol
    return default


def format_params(params: str) -> str:
    param_parts: List[str] = []
    for part in params.split(","):
        part = part.strip()
        if not part:
            continue
        part = re.sub(r"\s+", " ", part)
        m = PARAM_RE.match(part)
        if m:
            param_parts.append(f"{m.group('name')}: {display_type_name(m.group('type'))}")
        else:
            tokens = part.split(" ")
            # Drop default value chunk if present
            if "=" in part:
                part = part.split("=", 1)[0].strip()
                tokens = part.split(" ")
            if len(tokens) >= 2:
                param_parts.append(f"{tokens[-1]}: {display_type_name(' '.join(tokens[:-1]))}")
            else:
                param_parts.append(part)
    return ", ".join(param_parts)


def split_field_names(names_raw: str) -> List[str]:
    """Parse `x, y, z` or `a = 1, b = 2` into field names."""
    result: List[str] = []
    for chunk in names_raw.split(","):
        chunk = chunk.strip()
        if not chunk:
            continue
        name = chunk.split("=", 1)[0].strip()
        if re.fullmatch(r"\w+", name):
            result.append(name)
    return result


def clean_type_name(raw: str) -> str:
    raw = (raw or "").strip()
    raw = re.sub(r"\s+", " ", raw)
    # Dictionary<A, B> / List<T> / Nullable etc. → outer name for relations
    m = re.match(r"([\w.]+)", raw)
    return m.group(1) if m else raw


def display_type_name(raw: str) -> str:
    """Keep generics compact for UML labels."""
    raw = (raw or "").strip()
    raw = re.sub(r"\s+", "", raw)
    return raw or ""


def generic_inner_types(raw: str) -> List[str]:
    """Extract referenced type names from a C# type expression."""
    names = re.findall(r"\b([A-Z]\w*)\b", raw or "")
    skip = {
        "Public",
        "Private",
        "Protected",
        "Internal",
        "Static",
        "Readonly",
        "Const",
        "Virtual",
        "Override",
        "Abstract",
        "Sealed",
        "New",
        "Partial",
        "Async",
        "Where",
        "Get",
        "Set",
        "Out",
        "Ref",
        "In",
        "This",
        "Base",
        "Null",
        "True",
        "False",
        "Var",
        "Void",
        "String",
        "Int",
        "Float",
        "Bool",
        "Object",
    }
    return [n for n in names if n not in skip]


def split_bases(bases_raw: Optional[str]) -> Tuple[List[str], List[str]]:
    if not bases_raw:
        return [], []
    parts = [p.strip() for p in bases_raw.split(",") if p.strip()]
    bases: List[str] = []
    interfaces: List[str] = []
    for part in parts:
        name = clean_type_name(part)
        if name.startswith("I") and len(name) > 1 and name[1].isupper():
            interfaces.append(name)
        else:
            bases.append(name)
    return bases, interfaces


def find_matching_brace(text: str, open_idx: int) -> int:
    depth = 0
    i = open_idx
    n = len(text)
    while i < n:
        ch = text[i]
        if ch == "{":
            depth += 1
        elif ch == "}":
            depth -= 1
            if depth == 0:
                return i
        i += 1
    return -1


def top_level_signatures(body: str) -> str:
    """
    Keep only top-level member signatures from a type body.
    Method/property bodies are replaced with ';' so locals are not parsed.
    """
    parts: List[str] = []
    buf: List[str] = []
    depth = 0
    i = 0
    n = len(body)
    while i < n:
        ch = body[i]
        if ch == "{":
            if depth == 0:
                sig = "".join(buf).strip()
                if sig:
                    if "(" in sig:
                        parts.append(sig + ";")
                    else:
                        # property / event-like
                        parts.append(sig + " { }")
                buf = []
            depth += 1
        elif ch == "}":
            depth = max(0, depth - 1)
            if depth == 0:
                buf = []
        elif ch == ";" and depth == 0:
            buf.append(ch)
            text = "".join(buf).strip()
            if text:
                parts.append(text)
            buf = []
        elif depth == 0:
            buf.append(ch)
        i += 1
    trailing = "".join(buf).strip()
    if trailing:
        parts.append(trailing if trailing.endswith(";") else trailing + ";")
    return "\n".join(parts)


def parse_members(body: str, type_name: str, kind: str) -> List[Member]:
    members: List[Member] = []
    seen: Set[Tuple[str, str, str]] = set()
    default_vis = "+" if kind == "interface" else "-"

    if kind == "enum":
        for m in ENUM_VALUE_RE.finditer(body):
            name = m.group(1)
            if name in KEYWORDS:
                continue
            key = ("enum_value", name, "")
            if key not in seen:
                seen.add(key)
                members.append(Member(name=name, kind="enum_value", visibility="+"))
        return members

    surface = top_level_signatures(body)

    for m in EVENT_RE.finditer(surface):
        mods = m.group("mods") or ""
        t = display_type_name(m.group("type"))
        name = m.group("name")
        key = ("property", name, t)
        if key in seen:
            continue
        seen.add(key)
        members.append(
            Member(
                name=name,
                kind="property",
                visibility=visibility_of(mods, default_vis),
                type_name=f"event {t}",
                is_static="static" in mods,
            )
        )

    for m in FIELD_RE.finditer(surface):
        mods = m.group("mods") or ""
        attrs = m.group("attrs") or ""
        type_raw = (m.group("type") or "").strip()
        t = display_type_name(type_raw)
        if clean_type_name(type_raw).lower() in KEYWORDS or type_raw.lower() in KEYWORDS:
            continue
        if not mods and not attrs and kind != "interface":
            continue
        names = split_field_names(m.group("names") or "")
        for name in names:
            if name == type_name or name in KEYWORDS:
                continue
            key = ("field", name, t)
            if key in seen:
                continue
            seen.add(key)
            members.append(
                Member(
                    name=name,
                    kind="field",
                    visibility=visibility_of(mods, default_vis),
                    type_name=t,
                    is_static="static" in mods or "const" in mods,
                )
            )

    for m in PROP_RE.finditer(surface):
        mods = m.group("mods") or ""
        type_raw = (m.group("type") or "").strip()
        t = display_type_name(type_raw)
        name = m.group("name")
        if name in KEYWORDS or clean_type_name(type_raw).lower() in KEYWORDS:
            continue
        if not mods and kind != "interface":
            continue
        key = ("property", name, t)
        if key in seen:
            continue
        seen.add(key)
        members = [x for x in members if not (x.kind == "field" and x.name == name)]
        members.append(
            Member(
                name=name,
                kind="property",
                visibility=visibility_of(mods, "+"),
                type_name=t,
                is_static="static" in mods,
                is_abstract="abstract" in mods,
                is_virtual="virtual" in mods,
                is_override="override" in mods,
            )
        )

    for m in METHOD_RE.finditer(surface):
        mods = m.group("mods") or ""
        name = m.group("name")
        params = (m.group("params") or "").strip()
        rettype_raw = (m.group("rettype") or "").strip()
        if name in KEYWORDS:
            continue
        if "operator" in mods:
            continue
        is_ctor = name == type_name
        if not is_ctor and not rettype_raw:
            continue
        if not mods and not is_ctor and kind != "interface":
            rt = clean_type_name(rettype_raw)
            if rt[:1].islower() and rt not in {
                "string", "int", "float", "bool", "object", "void", "double", "decimal",
                "byte", "long", "short", "char",
            }:
                continue

        rettype = "" if is_ctor else display_type_name(rettype_raw)
        params_fmt = format_params(params)
        key = ("method" if not is_ctor else "constructor", name, params_fmt)
        if key in seen:
            continue
        seen.add(key)
        members = [x for x in members if not (x.kind == "field" and x.name == name)]
        members.append(
            Member(
                name=name,
                kind="constructor" if is_ctor else "method",
                visibility=visibility_of(mods, "+" if is_ctor or kind == "interface" else default_vis),
                type_name=rettype,
                parameters=params_fmt,
                is_static="static" in mods,
                is_abstract="abstract" in mods,
                is_virtual="virtual" in mods,
                is_override="override" in mods,
            )
        )

    return members


def package_from_path(file_path: Path, src_root: Path) -> str:
    try:
        rel = file_path.relative_to(src_root)
    except ValueError:
        return "Root"
    parts = list(rel.parts[:-1])
    return "/".join(parts) if parts else "Root"


def parse_csharp_file(path: Path, src_root: Path) -> List[TypeInfo]:
    raw = path.read_text(encoding="utf-8", errors="ignore")
    source = strip_noise(raw)
    ns_match = NAMESPACE_RE.search(source)
    namespace = ns_match.group(1) if ns_match else ""
    package = package_from_path(path, src_root)
    results: List[TypeInfo] = []

    for m in TYPE_DECL_RE.finditer(source):
        name = m.group("name")
        kind = m.group("kind")
        mods_raw = m.group("mods") or ""
        mods = re.findall(
            r"public|private|protected|internal|abstract|sealed|static|partial|readonly|unsafe",
            mods_raw,
        )
        bases, interfaces = split_bases(m.group("bases"))

        # Find body
        brace_idx = source.find("{", m.end() - 1)
        if brace_idx < 0:
            continue
        end_idx = find_matching_brace(source, brace_idx)
        if end_idx < 0:
            continue
        body = source[brace_idx + 1 : end_idx]

        # Nested types: skip by not parsing nested declarations as top-level here —
        # TYPE_DECL_RE will still find them; we keep them with same package.
        info = TypeInfo(
            name=name,
            kind=kind,
            file_path=str(path.as_posix()),
            namespace=namespace,
            modifiers=mods,
            bases=bases,
            interfaces=interfaces,
            members=parse_members(body, name, kind),
            package=package,
        )
        results.append(info)
    return results


def build_model(src_root: Path, exclude_globs: Iterable[str]) -> Model:
    model = Model()
    files = sorted(src_root.rglob("*.cs"))
    for path in files:
        rel = path.as_posix()
        if any(path.match(g) for g in exclude_globs):
            continue
        # Skip Unity tutorial / generated noise by default path filters
        if "TutorialInfo" in rel:
            continue
        for t in parse_csharp_file(path, src_root):
            model.types[t.name] = t

    assign_domain_categories(model)
    known = set(model.types.keys())

    # Inheritance / implementation
    for t in model.types.values():
        for b in t.bases:
            if b in known or b in EXTERNAL_TYPES:
                model.relations.append(Relation(t.name, b, "extends"))
        for i in t.interfaces:
            if i in known or i in EXTERNAL_TYPES:
                model.relations.append(Relation(t.name, i, "implements"))

    # Associations from fields/properties; dependencies from method signatures
    assoc_seen: Set[Tuple[str, str]] = set()
    dep_seen: Set[Tuple[str, str]] = set()

    for t in model.types.values():
        for mem in t.members:
            candidates: List[str] = []
            if mem.type_name:
                candidates.extend(generic_inner_types(mem.type_name))
                candidates.append(clean_type_name(mem.type_name))
            if mem.parameters:
                candidates.extend(generic_inner_types(mem.parameters))

            for cand in candidates:
                if cand == t.name:
                    continue
                if cand not in known:
                    continue
                if mem.kind in {"field", "property"}:
                    key = (t.name, cand)
                    if key not in assoc_seen:
                        assoc_seen.add(key)
                        model.relations.append(
                            Relation(t.name, cand, "association", mem.name)
                        )
                elif mem.kind in {"method", "constructor"}:
                    key = (t.name, cand)
                    if key in assoc_seen or key in dep_seen:
                        continue
                    # Skip if already inheritance-linked
                    if any(
                        r.source == t.name
                        and r.target == cand
                        and r.kind in {"extends", "implements"}
                        for r in model.relations
                    ):
                        continue
                    dep_seen.add(key)
                    model.relations.append(Relation(t.name, cand, "dependency"))

    return model


# ---------------------------------------------------------------------------
# Exporters
# ---------------------------------------------------------------------------

def member_uml_line(m: Member) -> str:
    static_mark = "{static} " if m.is_static else ""
    if m.kind == "enum_value":
        return m.name
    if m.kind == "field":
        return f"{m.visibility} {static_mark}{m.name}: {m.type_name}".strip()
    if m.kind == "property":
        return f"{m.visibility} {static_mark}{m.name}: {m.type_name}".strip()
    if m.kind == "constructor":
        return f"{m.visibility} {m.name}({m.parameters})"
    ret = f": {m.type_name}" if m.type_name else ""
    return f"{m.visibility} {static_mark}{m.name}({m.parameters}){ret}".strip()


def export_graphml(model: Model, out_path: Path) -> None:
    """yEd-compatible GraphML with UML-ish node labels."""
    nodes_xml: List[str] = []
    edges_xml: List[str] = []

    def esc(s: str) -> str:
        return html.escape(s, quote=True)

    type_ids = {name: f"n{i}" for i, name in enumerate(sorted(model.types.keys()))}
    # Include external targets used in inheritance
    for r in model.relations:
        if r.target not in type_ids and r.kind in {"extends", "implements"}:
            type_ids[r.target] = f"n{len(type_ids)}"

    # Layout grid
    names_sorted = sorted(
        type_ids.keys(),
        key=lambda n: (model.types[n].group_key(model.group_mode) if n in model.types else "zzz", n),
    )
    cols = max(1, int(len(names_sorted) ** 0.5) + 1)

    for idx, name in enumerate(names_sorted):
        x = (idx % cols) * 280
        y = (idx // cols) * 220
        if name in model.types:
            t = model.types[name]
            stereo = f"«{t.stereotype}»\n" if t.stereotype else ""
            fields = [member_uml_line(m) for m in t.members if m.kind in {"field", "property", "enum_value"}]
            methods = [member_uml_line(m) for m in t.members if m.kind in {"method", "constructor"}]
            body = stereo + name + "\n----------\n" + "\n".join(fields)
            if methods:
                body += "\n----------\n" + "\n".join(methods)
            fill = "#E8F4FD" if t.kind == "class" else "#FFF4E5" if t.kind == "interface" else "#F3E8FF" if t.kind == "enum" else "#E8FFE8"
        else:
            body = f"«external»\n{name}"
            fill = "#EEEEEE"

        nid = type_ids[name]
        nodes_xml.append(
            f"""    <node id="{nid}">
      <data key="d0">
        <y:ShapeNode>
          <y:Geometry height="160" width="240" x="{x}" y="{y}"/>
          <y:Fill color="{fill}" transparent="false"/>
          <y:BorderStyle color="#333333" type="line" width="1.0"/>
          <y:NodeLabel alignment="left" autoSizePolicy="content" fontFamily="Consolas" fontSize="11" fontStyle="plain" hasBackgroundColor="false" hasLineColor="false" modelName="internal" modelPosition="c" textColor="#000000" visible="true">{esc(body)}</y:NodeLabel>
          <y:Shape type="rectangle"/>
        </y:ShapeNode>
      </data>
      <data key="d1">{esc(name)}</data>
      <data key="d2">{esc(model.types[name].group_key(model.group_mode) if name in model.types else "External")}</data>
    </node>"""
        )

    style_map = {
        "extends": ("#1F4E79", "line", "white_delta"),
        "implements": ("#2E7D32", "dashed", "white_delta"),
        "association": ("#555555", "line", "standard"),
        "dependency": ("#888888", "dashed", "standard"),
    }

    for i, r in enumerate(model.relations):
        if r.source not in type_ids or r.target not in type_ids:
            continue
        color, line_type, arrow = style_map.get(r.kind, ("#000000", "line", "standard"))
        label = r.label or r.kind
        edges_xml.append(
            f"""    <edge id="e{i}" source="{type_ids[r.source]}" target="{type_ids[r.target]}">
      <data key="d3">
        <y:PolyLineEdge>
          <y:Path sx="0.0" sy="0.0" tx="0.0" ty="0.0"/>
          <y:LineStyle color="{color}" type="{line_type}" width="1.0"/>
          <y:Arrows source="none" target="{arrow}"/>
          <y:EdgeLabel alignment="center" backgroundColor="#FFFFFF" distance="2.0" fontFamily="Dialog" fontSize="10" fontStyle="plain" hasLineColor="false" modelName="centered" modelPosition="center" textColor="#000000" visible="true">{esc(label)}</y:EdgeLabel>
          <y:BendStyle smoothed="false"/>
        </y:PolyLineEdge>
      </data>
      <data key="d4">{esc(r.kind)}</data>
    </edge>"""
        )

    content = f"""<?xml version="1.0" encoding="UTF-8" standalone="no"?>
<graphml xmlns="http://graphml.graphdrawing.org/xmlns"
 xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
 xmlns:y="http://www.yworks.com/xml/graphml"
 xsi:schemaLocation="http://graphml.graphdrawing.org/xmlns http://www.yworks.com/xml/schema/graphml/1.1/ygraphml.xsd">
  <key for="node" id="d0" yfiles.type="nodegraphics"/>
  <key attr.name="name" attr.type="string" for="node" id="d1"/>
  <key attr.name="package" attr.type="string" for="node" id="d2"/>
  <key for="edge" id="d3" yfiles.type="edgegraphics"/>
  <key attr.name="kind" attr.type="string" for="edge" id="d4"/>
  <graph edgedefault="directed" id="CraftGame">
{chr(10).join(nodes_xml)}
{chr(10).join(edges_xml)}
  </graph>
</graphml>
"""
    out_path.write_text(content, encoding="utf-8")




def resolve_project_root() -> Path:
    here = Path(__file__).resolve().parent
    if (here.parent / "Assets").is_dir():
        return here.parent
    return Path.cwd()


def main(argv: Optional[List[str]] = None) -> int:
    root = resolve_project_root()
    parser = argparse.ArgumentParser(description="Generate UML architecture diagrams from C# sources.")
    parser.add_argument(
        "--src",
        type=Path,
        default=root / "Assets" / "Scripts",
        help="Source root with .cs files (default: Assets/Scripts)",
    )
    parser.add_argument(
        "--out",
        type=Path,
        default=root / "docs" / "architecture",
        help="Output directory",
    )
    parser.add_argument(
        "--exclude",
        action="append",
        default=[],
        help="Glob patterns to exclude (repeatable)",
    )
    parser.add_argument(
        "--group-by",
        choices=("domain", "folder"),
        default="domain",
        help="Group classes by semantic domain (default) or source folder",
    )
    args = parser.parse_args(argv)

    src = args.src if args.src.is_absolute() else (root / args.src)
    out = args.out if args.out.is_absolute() else (root / args.out)

    if not src.is_dir():
        print(f"ERROR: source directory not found: {src}", file=sys.stderr)
        return 1

    out.mkdir(parents=True, exist_ok=True)
    exclude = args.exclude or []

    print(f"Scanning: {src}")
    model = build_model(src, exclude)
    model.group_mode = args.group_by
    print(f"Found {len(model.types)} types, {len(model.relations)} relations")
    print(f"Grouping: {model.group_mode}")

    # Print category overview for quick feedback
    by_group: Dict[str, List[str]] = defaultdict(list)
    for t in model.types.values():
        by_group[t.group_key(model.group_mode)].append(t.name)
    for group in sorted(by_group.keys()):
        print(f"  {group}: {', '.join(sorted(by_group[group]))}")

    path = out / "architecture.graphml"
    export_graphml(model, path)
    print(f"  wrote {path}")

    print("Done.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
