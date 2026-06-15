using UnityEngine;

[CreateAssetMenu(fileName = "GameSettings", menuName = "My Settings/Game Settings", order = 0)]
public class GameSettings : ScriptableObject
{
    [Header("Player settings:")]
    public float moveSpeed = 5f;
    public float jumpHeight = 2f;
    public float interactionRange = 5f;
    public float interactionCylinder = 0.1f;
    public LayerMask interactionLayerMask = 1 << 6; // Default to "Interactive" layer
    [Header("Inventory settings:")]
    public float inventoryMaxWeight = 50f;
    public float inventoryCriticalWeight = 70f;
    [Header("Another settings:")]
    public string saveFileName = "save.json";
}
