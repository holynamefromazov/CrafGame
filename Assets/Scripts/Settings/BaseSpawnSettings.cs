using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SpawnSettings", menuName = "My Settings/Spawn Settings", order = 0)]
public class BaseSpawnSettings : ScriptableObject
{
    [SerializeField] private GameObject[] _prefab;
    public GameObject[] Prefab => _prefab;
    [SerializeField] private int _initialPoolSize = 10;
    public int InitialSize => _initialPoolSize;
    [SerializeField] private int _maxPoolSize = 100;
    public int MaxSize => _maxPoolSize;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (_prefab == null || _prefab.Length == 0)
        {
            Debug.LogWarning($"{GetType()} '{name}' has no prefabs assigned.", this);
        }

        for (int i = 0; i < _prefab.Length; i++)
        {
            var prefab = _prefab[i];
            if (prefab == null)
            {
                Debug.LogWarning($"{GetType()} '{name}' has a null prefab at index {i}.", this);
            }
        }

        _initialPoolSize = Math.Max(1, _initialPoolSize);
        _maxPoolSize = Math.Max(1, _maxPoolSize);
    }
#endif
}
