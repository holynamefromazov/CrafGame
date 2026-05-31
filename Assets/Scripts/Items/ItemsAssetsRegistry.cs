using System.Collections.Generic;
using UnityEngine;
public class ItemsAssetsRegistry
{
    private static Dictionary<string, BaseItem> _items = new Dictionary<string, BaseItem>();
    [RuntimeInitializeOnLoadMethod]
    private static void RegisterItems()
    {
        BaseItem[] items = Resources.FindObjectsOfTypeAll<BaseItem>();
        foreach (BaseItem item in items)
        {
            _items.Add(item.ID.ToLower(), item);
        }
    }
    public static BaseItem GetItemById(string id)
    {
        BaseItem item = _items[id.ToLower()];
        return item;
    }
}
