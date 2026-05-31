using UnityEngine;

[CreateAssetMenu(fileName = "BaseItem", menuName = "My objects/BaseItem")]
public class BaseItem : ScriptableObject
{
    [Header("Base Item Properties")]
    [SerializeField] private string _id;
    public string ID => _id;
    [SerializeField] private string _itemName;
    public string ItemName => _itemName;
    [SerializeField] private GameObject _itemPrefab;
    public GameObject ItemPrefab => _itemPrefab;
    [SerializeField] private Sprite _itemIcon;
    public Sprite ItemIcon => _itemIcon;
    [SerializeField] private float _weight = 0.1f;
    public float Weight => _weight;
    [SerializeField, TextArea] private string _description;
    public string Description => _description;

#if UNITY_EDITOR
    private void OnEnable()
    {
        IdAndNameSetup();
    }
    protected void OnValidate()
    {
        IdAndNameSetup();
        if (_itemPrefab == null)
        {
            Debug.LogWarning($"{GetType()} '{name}' does not have a prefab assigned.", this);
        }

        _weight = Mathf.Max(0.1f, _weight);

        if (_itemIcon == null)
        {
            Debug.LogWarning($"{GetType()} '{name}' does not have an icon assigned.", this);
        }
    }
    private void IdAndNameSetup()
    {
        _itemName = string.IsNullOrEmpty(_itemName) ? name : _itemName;
        if (string.IsNullOrEmpty(_id))
        {
            _id = _itemName.ToLower().Replace(" ", "_");
        }
        else
        {
            _id = _id.ToLower().Replace(" ", "_");
        }

        if (CheckForDuplicateId(_id))
        {
            Debug.LogError($"{GetType()} '{name}' has a duplicate ID '{_id}'. It must be unique for save systems.", this);
        }
    }

    private bool CheckForDuplicateId(string id)
    {
        BaseItem[] items = Resources.FindObjectsOfTypeAll<BaseItem>();
        foreach (BaseItem item in items)
        {
            if (item.ID == id && item != this)
            {
                return true;
            }
        }
        return false;
    }
#endif
}
