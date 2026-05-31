using System.Collections.Generic;
[System.Serializable]
public class SaveData
{
    public string timestamp;
    public PlayerData playerData = new PlayerData();
    public List<FieldObjectData> fieldObjects = new List<FieldObjectData>();
}
