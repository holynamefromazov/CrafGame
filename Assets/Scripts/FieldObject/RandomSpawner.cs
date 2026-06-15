using System.Collections.Generic;
using UnityEngine;

public class RandomSpawner : MonoBehaviour, ISpawner, ISaveable
{
    [SerializeField] BaseSpawnSettings spawnSettings;
    [SerializeField] Transform poolNode;
    [SerializeField] Transform _spawnedRootNode;
    private SaveManager _saveManager;
    private Dictionary<BaseItem, SimpleObjectsPool> _itemsPool = new Dictionary<BaseItem, SimpleObjectsPool>();
    private Dictionary<GameObject, BaseItem> _spawnedObjects = new Dictionary<GameObject, BaseItem>();

    public void Initialize(SaveManager saveManager)
    {
        _saveManager = saveManager;
        _saveManager.Register(this);
    }

    private void Awake()
    {
        if (spawnSettings == null)
        {
            Debug.LogError("Spawn settings not found in " + gameObject.name);
            return;
        }

        for (int i = 0; i < spawnSettings.Items.Length; i++)
        {
            _itemsPool.Add(spawnSettings.Items[i],
                new SimpleObjectsPool(spawnSettings.InitialSize, spawnSettings.MaxSize));
        }
    }

    private void OnDestroy()
    {
        _saveManager?.Unregister(this);
    }

    public GameObject Spawn(Vector3 position, Quaternion rotation)
    {
        BaseItem item = spawnSettings.Items[Random.Range(0, spawnSettings.Items.Length)];
        return Spawn(item, position, rotation);
    }

    public GameObject Spawn(BaseItem item, Vector3 position, Quaternion rotation)
    {
        SimpleObjectsPool pool = _itemsPool[item];
        GameObject obj = pool.Get() ?? Instantiate(item.ItemPrefab);

        obj.transform.SetParent(_spawnedRootNode);
        obj.transform.position = position;
        obj.transform.rotation = rotation;
        if (obj.TryGetComponent(out CollectableObject collectableObject))
        {
            collectableObject.Spawner = this;
            collectableObject.CurrentItem = item;
        }
        obj.gameObject.SetActive(true);

        _spawnedObjects.Add(obj, item);

        return obj;
    }

    public void Despawn(GameObject obj)
    {
        BaseItem item = _spawnedObjects[obj];

        if (!_itemsPool[item].Release(obj)) // Pool limit reached
        {
            Debug.LogWarning("Failed to despawn object. It may have been destroyed due to pool limits.");
            Destroy(obj);
            return;
        }

        _spawnedObjects.Remove(obj);

        if (poolNode != null) // Parent to pool node
        {
            obj.transform.SetParent(poolNode);
        }
    }

    private void CleanUp()
    {
        var keys = new List<GameObject>(_spawnedObjects.Keys);
        foreach (var element in keys)
        {
            Despawn(element);
        }
    }

    public void Save(SaveData data)
    {
        foreach (var element in _spawnedObjects)
        {
            FieldObjectData fieldObjectData = new FieldObjectData();

            fieldObjectData.baseItemId = element.Value.ID;
            fieldObjectData.position = (Vector3Serializable)element.Key.transform.position;
            fieldObjectData.rotation = (QuaternionSerializable)element.Key.transform.rotation;

            data.fieldObjects.Add(fieldObjectData);
        }
    }

    public void Load(SaveData data)
    {
        CleanUp();

        foreach (var objData in data.fieldObjects)
        {
            BaseItem item = ItemsAssetsRegistry.GetItemById(objData.baseItemId);
            GameObject obj = Spawn(item, objData.position.ToVector3(), objData.rotation.ToQuaternion());
        }
    }
}
