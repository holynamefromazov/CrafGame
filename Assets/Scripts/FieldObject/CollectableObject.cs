using UnityEngine;

public class CollectableObject : MonoBehaviour, ICollectable
{
    private BaseItem _currentItem;
    public BaseItem CurrentItem
    {
        get => _currentItem;
        set => _currentItem ??= value; // if _currentItem is null, assign value
    }
    private ISpawner _spawner;
    public ISpawner Spawner
    {
        set => _spawner ??= value; // if _spawner is null, assign value
    }

    public bool Collect(PlayerInventory inventory)
    {
        if (_currentItem == null)
        {
            Debug.LogError("Current item not found in " + gameObject.name, this);
            return false;
        }

        inventory.AddItem(_currentItem);
        if (_spawner != null)
        {
            _spawner.Despawn(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
        return true;
    }
}
