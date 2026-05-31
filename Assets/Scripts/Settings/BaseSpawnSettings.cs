using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SpawnSettings", menuName = "My Settings/Spawn Settings", order = 0)]
public class BaseSpawnSettings : ScriptableObject
{
    [SerializeField] private BaseItem[] _items;
    public BaseItem[] Items => _items;
    [SerializeField] private int _initialPoolSize = 10;
    public int InitialSize => _initialPoolSize;
    [SerializeField] private int _maxPoolSize = 100;
    public int MaxSize => _maxPoolSize;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (_items == null || _items.Length == 0)
        {
            Debug.LogWarning($"{GetType()} '{name}' has no items added in list.", this);
        }

        for (int i = 0; i < _items.Length; i++)
        {
            var item = _items[i];
            if (item == null)
            {
                Debug.LogWarning($"{GetType()} '{name}' has a null item at index {i}.", this);
            }
        }

        _initialPoolSize = Math.Max(1, _initialPoolSize);
        _maxPoolSize = Math.Max(1, _maxPoolSize);
    }
#endif
}
