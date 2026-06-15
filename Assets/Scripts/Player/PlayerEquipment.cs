using UnityEngine;

public class PlayerEquipment
{
    private PlayerInventory _inventory;
    public IWeapon CurrentWeapon { get; private set; }
    public PlayerEquipment(PlayerInventory inventory)
    {
        _inventory = inventory;
    }
    public void EquipWeapon(IWeapon weapon)
    {
        if (weapon != null)
        {
            CurrentWeapon = weapon;
        }
        else
        {
            Debug.LogError("Attempted to equip a null weapon.");
        }
    }
}
