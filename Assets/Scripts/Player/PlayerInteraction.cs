using System;
using UnityEngine;

public class PlayerInteraction : IDisposable
{
    private PlayerInventory _inventory;
    private InputReader _inputReader;
    private PlayerCamera _playerCamera;
    private float _interactionCylinder;
    private LayerMask _interactionLayerMask;
    private float _interactionRange;
    private RaycastHit _hitInfo;

    public PlayerInteraction(GameSettings gameSettings, InputReader inputReader, PlayerCamera playerCamera, PlayerInventory inventory)
    {
        _inventory = inventory;
        _inputReader = inputReader;
        _playerCamera = playerCamera;
        _interactionRange = gameSettings.interactionRange;
        _interactionCylinder = gameSettings.interactionCylinder;
        _interactionLayerMask = gameSettings.interactionLayerMask;

        _inputReader.OnInteractEvent += OnInteract;
    }

    public void Dispose()
    {
        _inputReader.OnInteractEvent -= OnInteract;
    }

    private void OnInteract()
    {
        if (_playerCamera.GetSphereCastHit(out _hitInfo, _interactionCylinder, _interactionRange, _interactionLayerMask))
        {
            if (_hitInfo.collider.TryGetComponent(out IInteractable interactable))
            {
                if (interactable.Interact(this))
                    return;
            }

            if (_hitInfo.collider.TryGetComponent(out ICollectable collectable))
            {
                if (collectable.Collect(_inventory))
                    return;
            }

            Debug.Log("No interactable or collectable object in range.");
        }

    }
}
