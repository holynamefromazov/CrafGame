
using System;
using UnityEngine;

public class PlayerCombat : IDisposable
{
    private PlayerEquipment _equipment;
    private InputReader _inputReader;
    private PlayerCamera _playerCamera;
    private RaycastHit _hitInfo;
    public PlayerCombat(InputReader inputReader, PlayerEquipment equipment, PlayerCamera playerCamera)
    {
        _equipment = equipment;
        _inputReader = inputReader;
        _playerCamera = playerCamera;

        _inputReader.OnAttackEvent += OnAttack;
    }
    private void OnAttack()
    {
        if (_equipment?.CurrentWeapon == null) return;
        if (_playerCamera.GetRayCastHit(out _hitInfo, _equipment.CurrentWeapon.Range))
        {
            var damageable = _hitInfo.collider.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(_equipment.CurrentWeapon.Damage);
            }
        }
    }

    public void Dispose()
    {
        _inputReader.OnAttackEvent -= OnAttack;
    }
}
