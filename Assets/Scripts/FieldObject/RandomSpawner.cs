using UnityEngine;

public class RandomSpawner : MonoBehaviour, ISpawner
{
    [SerializeField] BaseSpawnSettings spawnSettings;
    [SerializeField] Transform poolNode;
    [SerializeField] Transform parentNodeForSpawnedObjects;
    private GameObject[] _prefab;
    private SimpleObjectsPool _pool;

    private void Awake()
    {
        _pool = new SimpleObjectsPool(spawnSettings.InitialSize, spawnSettings.MaxSize);
        _prefab = spawnSettings.Prefab;
    }

    public GameObject Spawn(Vector3 position, Quaternion rotation)
    {
        GameObject obj = _pool.Get() ?? Instantiate(_prefab[Random.Range(0, _prefab.Length)]);

        obj.transform.SetParent(parentNodeForSpawnedObjects);
        obj.transform.position = position;
        obj.transform.rotation = rotation;
        obj.GetComponent<CollectableObject>().Spawner = this;
        obj.gameObject.SetActive(true);
        return obj;
    }

    public void Despawn(GameObject obj)
    {
        if (!_pool.Release(obj)) // Pool limit reached
        {
            Debug.LogWarning("Failed to despawn object. It may have been destroyed due to pool limits.");
            Destroy(obj);
            return;
        }

        if (poolNode != null) // Parent to pool node
        {
            obj.transform.SetParent(poolNode);
        }
    }
}
