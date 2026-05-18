using UnityEngine;

public interface ISpawner
{
    GameObject Spawn(Vector3 position, Quaternion rotation);
    void Despawn(GameObject obj);
}
