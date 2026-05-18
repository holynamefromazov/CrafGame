using UnityEngine;

public class ItemsOnFieldGenerator : MonoBehaviour
{
    [SerializeField] private GameObject _spawner;
    [SerializeField] private int _count = 10;
    [SerializeField] private Vector2 _spawnAreaSize = new Vector2(100, 100);
    [SerializeField] private Vector3 _spawnAreaPositionOffset = Vector3.zero;

    [ContextMenu("Generate")]

    private void Start()
    {
        GenerateItems();
    }
    [ContextMenu("Generate")]
    public void GenerateItems()
    {
        if (_spawner == null || _spawner.TryGetComponent(out ISpawner spawner) == false)
        {
            Debug.LogError("Spawner not found in " + gameObject.name, this);
            return;
        }

        for (int i = 0; i < _count; i++)
        {
            spawner.Spawn(TakeSpawnPosition(), Quaternion.identity);
        }
    }

    private Vector3 TakeSpawnPosition()
    {
        Vector3 spawnPosition = new Vector3(
            Random.Range(-_spawnAreaSize.x / 2, _spawnAreaSize.x / 2),
            0,
            Random.Range(-_spawnAreaSize.y / 2, _spawnAreaSize.y / 2)); ;
        return transform.position + _spawnAreaPositionOffset + spawnPosition;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (_spawner == null || _spawner.TryGetComponent(out ISpawner spawner) == false)
        {
            Debug.LogError("Spawner not found in " + gameObject.name, this);
        }
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position + _spawnAreaPositionOffset, new Vector3(_spawnAreaSize.x, 0, _spawnAreaSize.y));
    }
#endif
}
