using System.Collections.Generic;
using UnityEngine;
using System.IO;

public class SaveManager
{
    private string saveFileName;
    private List<ISaveable> saveableObjects = new List<ISaveable>();
    private string savePath => Application.persistentDataPath + "/" + saveFileName;

    public SaveManager(string saveFileName)
    {
        this.saveFileName = saveFileName;
    }

    public void Register(ISaveable saveable) => saveableObjects.Add(saveable);
    public void Unregister(ISaveable saveable) => saveableObjects.Remove(saveable);
    public void NewGame()
    {
        if (File.Exists(savePath))
        {
            File.Delete(savePath);
        }
    }
    public void SaveGame()
    {
        SaveData data = new SaveData();
        data.timestamp = System.DateTime.Now.ToString("dd-MM-yy HH:mm:ss");

        foreach (ISaveable saveable in saveableObjects)
        {
            saveable.Save(data);
        }

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);
        Debug.Log("Game saved to " + savePath);
    }
    public void LoadGame()
    {
        if (!File.Exists(savePath))
        {
            Debug.Log("No save file found at " + savePath);
            return;
        }

        string json = File.ReadAllText(savePath);
        SaveData data = JsonUtility.FromJson<SaveData>(json);

        foreach (ISaveable saveable in saveableObjects)
        {
            saveable.Load(data);
        }

        Debug.Log("Game loaded from " + savePath);
    }

}
