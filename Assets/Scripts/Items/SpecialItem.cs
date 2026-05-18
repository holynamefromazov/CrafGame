using UnityEngine;

public enum SpecialItemCategory
{
    Joke,
    EasterEgg,
    Cheat

}
[CreateAssetMenu(fileName = "SpecialItem", menuName = "My objects/SpecialItem")]
public class SpecialItem : BaseItem
{
    [Header("Special Item Properties")]
    [SerializeField] private SpecialItemCategory _specialCategory;
}
