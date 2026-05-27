using System.Collections.Generic;
using UnityEngine;

public class SimpleObjectsPool
{
    private int _maxSize;
    private Stack<GameObject> _inactiveObjects;

    public SimpleObjectsPool(int initialSize = 10, int maxSize = 100)
    {
        _maxSize = maxSize;
        _inactiveObjects = new Stack<GameObject>(initialSize);
    }
    public GameObject Get()
    {
        if (_inactiveObjects.Count > 0)
        {
            return _inactiveObjects.Pop();
        }

        return null;
    }

    public bool Release(GameObject obj)
    {
        if (_inactiveObjects.Count < _maxSize)
        {
            obj.gameObject.SetActive(false);
            obj.transform.position = Vector3.zero;
            _inactiveObjects.Push(obj);
            return true; // Successfully released back to the pool
        }
        else
        {
            Debug.LogWarning("Pool has reached its maximum size. Object destroyed instead of being returned to the pool.");
            return false; // Failed to release back to the pool
        }
    }


}
