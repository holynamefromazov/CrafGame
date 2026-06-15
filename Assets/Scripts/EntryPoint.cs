using UnityEngine;
using UnityEngine.Assertions;

public class EntryPoint : MonoBehaviour
{
    [SerializeField] private GameSettings _gameSettings;
    [SerializeField] private PlayerMovement _playerMovement;
    [SerializeField] private PlayerCamera _playerCamera;
    [SerializeField] private ItemsGenerator _itemsGenerator;

    private GameBootstrap _bootstrap;
    private void Awake()
    {
        _bootstrap = new GameBootstrap(_gameSettings, _playerCamera, _playerMovement, _itemsGenerator);
    }
    private void OnDestroy()
    {
        _bootstrap.Dispose();
    }

    private void OnValidate()
    {
        Assert.IsNotNull(_gameSettings, "GameSettings is not assigned in " + gameObject.name);
        Assert.IsNotNull(_playerMovement, "Player movement is not assigned in " + gameObject.name);
        Assert.IsNotNull(_playerCamera, "Player camera is not assigned in " + gameObject.name);
        Assert.IsNotNull(_itemsGenerator, "Spawner prefab is not assigned in " + gameObject.name);
    }
}
