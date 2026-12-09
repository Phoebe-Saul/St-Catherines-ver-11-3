using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public struct SceneDisplayMapping
{
    [Tooltip("Exact Unity scene name (e.g., Chapel_01).")]
    public string sceneName;

    [Tooltip("Friendly name shown in the Save/Load UI (e.g., St. Catherine's Chapel).")]
    public string displayName;
}

public class SaveController : MonoBehaviour
{
    public static SaveController Instance;

    [Header("Load Behavior")]
    [SerializeField] private bool loadOnStart = false;
    [SerializeField] private int defaultLoadSlot = 0;

    [Header("Save Path & Multi-Slot Settings")]
    [Tooltip("Subfolder inside the project root (in Editor) or build folder (in builds). Leave empty to save directly in that folder.")]
    [SerializeField] private string saveSubfolder = "Saves";
    [SerializeField] private string slotFilePrefix = "saveSlot_";
    [SerializeField] private string legacySingleFileName = "saveData.json";
    [SerializeField] private int maxSaveSlots = 4;

    [Header("Scene Display Names")]
    [Tooltip("Map Unity scene names to friendly UI location labels without renaming the actual scene.")]
    [SerializeField] private List<SceneDisplayMapping> sceneDisplayNames = new List<SceneDisplayMapping>();

    [Header("Item Prefab Registry for Save/Load")]
    [Tooltip("Drag all UI item prefabs that can appear in inventory slots so saves can match them by name.")]
    [SerializeField] private GameObject[] allItemPrefabs;

    private SaveData pendingLoadData;
    private bool isLoadingScene;

    public int MaxSaveSlots => Mathf.Max(1, maxSaveSlots);

    public string SaveLocation => GetSlotFilePath(0);

    public string GetSaveFolderPath()
    {
        // Application.dataPath is <ProjectRoot>/Assets in Editor and <BuildFolder>/<ExeName>_Data in builds.
        // Its parent directory is <ProjectRoot> in Editor and <BuildFolder> in builds.
        DirectoryInfo parentDir = Directory.GetParent(Application.dataPath);
        string baseFolder = parentDir != null ? parentDir.FullName : Application.persistentDataPath;

        return string.IsNullOrWhiteSpace(saveSubfolder)
            ? baseFolder
            : Path.Combine(baseFolder, saveSubfolder.Trim());
    }

    public string GetSlotFilePath(int slotIndex)
    {
        int clamped = Mathf.Clamp(slotIndex, 0, MaxSaveSlots - 1);
        string prefix = string.IsNullOrWhiteSpace(slotFilePrefix) ? "saveSlot_" : slotFilePrefix.Trim();
        return Path.Combine(GetSaveFolderPath(), $"{prefix}{clamped + 1:00}.json");
    }

    public string GetDisplayLocationName(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            return "Unknown Area";
        }

        for (int i = 0; i < sceneDisplayNames.Count; i++)
        {
            if (sceneDisplayNames[i].sceneName == sceneName &&
                !string.IsNullOrWhiteSpace(sceneDisplayNames[i].displayName))
            {
                return sceneDisplayNames[i].displayName;
            }
        }

        return sceneName;
    }

    private void EnsureSaveDirectoryExists()
    {
        string folder = GetSaveFolderPath();
        if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            if (transform.parent != null)
            {
                Debug.LogWarning($"[SaveController] '{gameObject.name}' was child of '{transform.parent.name}'. Detaching to root before DontDestroyOnLoad.");
                transform.SetParent(null, true);
            }
            DontDestroyOnLoad(gameObject);
            MigrateLegacySaveIfNeeded();
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
    }

    private void MigrateLegacySaveIfNeeded()
    {
        string legacyPath = Path.Combine(GetSaveFolderPath(), legacySingleFileName);
        string slotOnePath = GetSlotFilePath(0);

        if (File.Exists(legacyPath) && !File.Exists(slotOnePath))
        {
            EnsureSaveDirectoryExists();
            File.Copy(legacyPath, slotOnePath);
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        if (loadOnStart && HasSaveSlot(defaultLoadSlot))
        {
            LoadFromSlot(defaultLoadSlot);
        }
    }

    public bool HasSaveFile()
    {
        for (int i = 0; i < MaxSaveSlots; i++)
        {
            if (HasSaveSlot(i)) return true;
        }
        return false;
    }

    public bool HasSaveSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= MaxSaveSlots) return false;
        return File.Exists(GetSlotFilePath(slotIndex));
    }

    public SaveData ReadSlotData(int slotIndex)
    {
        if (!HasSaveSlot(slotIndex)) return null;

        try
        {
            string json = File.ReadAllText(GetSlotFilePath(slotIndex));
            return JsonUtility.FromJson<SaveData>(json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveController] Failed reading slot {slotIndex}: {ex.Message}");
            return null;
        }
    }

    public void SaveGame()
    {
        SaveToSlot(0);
    }

    public void SaveToSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= MaxSaveSlots) return;

        EnsureSaveDirectoryExists();

        SaveData data = new SaveData();
        data.sceneName = SceneManager.GetActiveScene().name;
        data.savedTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            data.playerPosition = player.transform.position;

            PlayerHealth health = player.GetComponentInParent<PlayerHealth>();
            if (health != null)
            {
                data.currentHealth = health.currentHealth;
                data.maxHealth = health.maxHealth;
            }
        }

        if (InventoryController.Instance != null)
        {
            InventoryController.Instance.WriteToSaveData(data);
        }

        string path = GetSlotFilePath(slotIndex);
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(path, json);
        Debug.Log($"Game saved to slot {slotIndex + 1} at: {path}");
    }

    public void LoadGame()
    {
        LoadFromSlot(defaultLoadSlot);
    }

    public void LoadFromSlot(int slotIndex)
    {
        if (!HasSaveSlot(slotIndex))
        {
            Debug.LogWarning($"[SaveController] No save file in slot {slotIndex + 1}.");
            return;
        }

        SaveData data = ReadSlotData(slotIndex);
        if (data == null)
        {
            Debug.LogWarning($"[SaveController] Slot {slotIndex + 1} existed but failed to parse.");
            return;
        }

        string currentSceneName = SceneManager.GetActiveScene().name;

        if (!string.IsNullOrEmpty(data.sceneName) && data.sceneName != currentSceneName)
        {
            pendingLoadData = data;
            isLoadingScene = true;
            SceneManager.LoadScene(data.sceneName);
            return;
        }

        StartCoroutine(ApplySaveDataNextFrame(data));
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (isLoadingScene && pendingLoadData != null)
        {
            SaveData dataToApply = pendingLoadData;
            pendingLoadData = null;
            isLoadingScene = false;
            StartCoroutine(ApplySaveDataNextFrame(dataToApply));
        }
    }

    private IEnumerator ApplySaveDataNextFrame(SaveData data)
    {
        // Wait a frame so scene objects (Player, HealthBar, ItemSlots, pickups) finish Awake/Start
        yield return null;

        if (InventoryController.Instance != null)
        {
            InventoryController.Instance.LoadFromSaveData(data, allItemPrefabs);
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            bool usedDoorSpawn = !string.IsNullOrEmpty(DoorSpawnContext.NextSpawnId) ||
                                 DoorSpawnContext.HasReturnPosition;

            if (!usedDoorSpawn)
            {
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.position = data.playerPosition;
                    rb.linearVelocity = Vector2.zero;
                }
                player.transform.position = data.playerPosition;
            }

            PlayerHealth health = player.GetComponentInParent<PlayerHealth>();
            if (health != null && data.maxHealth > 0)
            {
                health.maxHealth = data.maxHealth;
                health.currentHealth = Mathf.Clamp(data.currentHealth, 0, health.maxHealth);
            }
        }

        Debug.Log("Game loaded save data for scene: " + data.sceneName);
    }
}