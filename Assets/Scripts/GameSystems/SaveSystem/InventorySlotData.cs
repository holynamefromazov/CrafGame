[System.Serializable]
public class InventorySlotData
{
    public string baseItemid;
    public int amount;

    public InventorySlotData(string baseItemid, int amount)
    {
        this.baseItemid = baseItemid;
        this.amount = amount;
    }
}
