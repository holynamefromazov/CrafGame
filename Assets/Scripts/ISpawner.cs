using UnityEngine;

public interface ISpawner
{
    public void Initialize(SaveManager saveManager);
    GameObject Spawn(Vector3 position, Quaternion rotation);
    void Despawn(GameObject obj);
}
