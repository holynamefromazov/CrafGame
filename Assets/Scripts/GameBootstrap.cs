public class GameBootstrap
{
    private InputReader _inputReader;
    private SaveManager _saveManager;
    private PlayerMovement _playerMovement;
    private PlayerCamera _playerCamera;
    private PlayerInventory _playerInventory;
    private PlayerEquipment _playerEquipment;
    private PlayerInteraction _playerInteraction;
    private PlayerCombat _playerCombat;
    public GameBootstrap(GameSettings gameSettings, PlayerCamera playerCamera, PlayerMovement playerMovement, ItemsGenerator itemsGenerator)
    {
        _inputReader = new InputReader();
        _saveManager = new SaveManager(gameSettings.saveFileName);
        _playerMovement = playerMovement;
        _playerMovement.initialize(gameSettings, _inputReader, _saveManager);
        _playerCamera = playerCamera;
        _playerCamera.Initialize(_inputReader);
        _playerInventory = new PlayerInventory(gameSettings, _saveManager);
        _playerEquipment = new PlayerEquipment(_playerInventory);
        _playerInteraction = new PlayerInteraction(gameSettings, _inputReader, _playerCamera, _playerInventory);
        _playerCombat = new PlayerCombat(_inputReader, _playerEquipment, _playerCamera);
        itemsGenerator.Initialize(_saveManager);
    }
    public void Dispose()
    {
        _playerInteraction?.Dispose();
        _playerCombat?.Dispose();
        _playerInventory?.Dispose();
    }
}
