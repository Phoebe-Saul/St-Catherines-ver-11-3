using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MapUIManager : MonoBehaviour
{
    public static MapUIManager Instance { get; private set; }

    [Serializable]
    public class MapEntry
    {
        public string mapId;
        public string displayName;
        public Sprite mapSprite;
        public Button mapButton;
    }

    [Header("Maps & UI References")]
    [SerializeField] private List<MapEntry> maps = new List<MapEntry>();
    [SerializeField] private Image mapDisplayImage;
    [SerializeField] private TMP_Text mapTitleText;
    [SerializeField] private GameObject mapContentRoot;
    [SerializeField] private GameObject noMapsTextObject;

    [Header("Fallback Object Names (For Scene Rebinding)")]
    [SerializeField] private string mapDisplayImageName = "MapImage";
    [SerializeField] private string mapTitleTextName = "MapTitleText";
    [SerializeField] private string mapContentRootName = "MapContent";
    [SerializeField] private string noMapsTextObjectName = "NoMapsText";

    [Header("Button Visuals")]
    [SerializeField] private bool lockUncollectedButtons = true;
    [SerializeField] private Color unlockedButtonColor = Color.white;
    [SerializeField] private Color lockedButtonColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);

    private readonly HashSet<string> unlockedMapIds = new HashSet<string>();
    private string selectedMapId;
    private bool isTabVisible = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;

            if (transform.parent != null)
            {
                transform.SetParent(null, true);
            }

            DontDestroyOnLoad(gameObject);
            WireButtonListeners();
            RefreshMapUI();
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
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

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(RebindAfterSceneLoad());
    }

    private IEnumerator RebindAfterSceneLoad()
    {
        yield return null;
        RebindSceneUIReferences();
        WireButtonListeners();
        RefreshMapUI();
    }

    private void RebindSceneUIReferences()
    {
        if (mapDisplayImage == null && !string.IsNullOrWhiteSpace(mapDisplayImageName))
        {
            GameObject imgObj = FindSceneObjectByNameIncludingInactive(mapDisplayImageName);
            if (imgObj != null) mapDisplayImage = imgObj.GetComponent<Image>();
        }

        if (mapTitleText == null && !string.IsNullOrWhiteSpace(mapTitleTextName))
        {
            GameObject titleObj = FindSceneObjectByNameIncludingInactive(mapTitleTextName);
            if (titleObj != null) mapTitleText = titleObj.GetComponent<TMP_Text>();
        }

        if (mapContentRoot == null && !string.IsNullOrWhiteSpace(mapContentRootName))
        {
            mapContentRoot = FindSceneObjectByNameIncludingInactive(mapContentRootName);
        }

        if (noMapsTextObject == null && !string.IsNullOrWhiteSpace(noMapsTextObjectName))
        {
            noMapsTextObject = FindSceneObjectByNameIncludingInactive(noMapsTextObjectName);
        }

        for (int i = 0; i < maps.Count; i++)
        {
            MapEntry entry = maps[i];
            if (entry == null || string.IsNullOrWhiteSpace(entry.mapId)) continue;

            if (entry.mapButton == null)
            {
                GameObject btnObj = FindSceneObjectByNameIncludingInactive($"MapButton_{entry.mapId}");
                if (btnObj != null)
                {
                    entry.mapButton = btnObj.GetComponent<Button>();
                }
            }
        }
    }

    private void WireButtonListeners()
    {
        for (int i = 0; i < maps.Count; i++)
        {
            MapEntry entry = maps[i];
            if (entry == null || entry.mapButton == null || string.IsNullOrWhiteSpace(entry.mapId)) continue;

            string capturedId = entry.mapId;
            entry.mapButton.onClick.RemoveAllListeners();
            entry.mapButton.onClick.AddListener(() => SelectMap(capturedId));
        }
    }

    public bool IsMapUnlocked(string mapId)
    {
        if (string.IsNullOrWhiteSpace(mapId)) return false;
        if (unlockedMapIds.Contains(mapId.Trim())) return true;

        if (InventoryController.Instance != null && InventoryController.Instance.IsMapUnlocked(mapId.Trim()))
        {
            unlockedMapIds.Add(mapId.Trim());
            return true;
        }

        return false;
    }

    public void UnlockMap(string mapId)
    {
        if (string.IsNullOrWhiteSpace(mapId)) return;

        string cleanId = mapId.Trim();
        unlockedMapIds.Add(cleanId);
        InventoryController.Instance?.MarkMapUnlocked(cleanId);

        if (string.IsNullOrWhiteSpace(selectedMapId))
        {
            selectedMapId = cleanId;
        }

        RefreshMapUI();
    }

    public void SelectMap(string mapId)
    {
        if (string.IsNullOrWhiteSpace(mapId)) return;

        string cleanId = mapId.Trim();
        if (!IsMapUnlocked(cleanId)) return;

        selectedMapId = cleanId;
        RefreshMapUI();
    }

    public void SetTabVisible(bool visible)
    {
        isTabVisible = visible;
        if (visible)
        {
            RebindSceneUIReferences();
            WireButtonListeners();
            RefreshMapUI();
        }
    }

    public void RefreshMapUI()
    {
        if (InventoryController.Instance != null)
        {
            foreach (string id in InventoryController.Instance.GetUnlockedMapIds())
            {
                if (!string.IsNullOrWhiteSpace(id))
                {
                    unlockedMapIds.Add(id);
                }
            }
        }

        RefreshMapButtonStates();

        bool hasAnyUnlocked = unlockedMapIds.Count > 0;

        if (noMapsTextObject != null)
        {
            noMapsTextObject.SetActive(!hasAnyUnlocked);
        }

        if (mapContentRoot != null)
        {
            mapContentRoot.SetActive(hasAnyUnlocked);
        }

        if (!hasAnyUnlocked)
        {
            if (mapDisplayImage != null)
            {
                mapDisplayImage.sprite = null;
                mapDisplayImage.enabled = false;
            }
            if (mapTitleText != null)
            {
                mapTitleText.text = "";
            }
            return;
        }

        if (string.IsNullOrWhiteSpace(selectedMapId) || !IsMapUnlocked(selectedMapId))
        {
            foreach (MapEntry entry in maps)
            {
                if (entry != null && !string.IsNullOrWhiteSpace(entry.mapId) && IsMapUnlocked(entry.mapId))
                {
                    selectedMapId = entry.mapId;
                    break;
                }
            }
        }

        MapEntry activeEntry = GetEntryById(selectedMapId);
        if (activeEntry != null)
        {
            if (mapDisplayImage != null)
            {
                mapDisplayImage.sprite = activeEntry.mapSprite;
                mapDisplayImage.enabled = activeEntry.mapSprite != null;
            }

            if (mapTitleText != null)
            {
                mapTitleText.text = string.IsNullOrWhiteSpace(activeEntry.displayName)
                    ? activeEntry.mapId
                    : activeEntry.displayName;
            }
        }
    }

    public void RefreshMapButtonStates()
    {
        for (int i = 0; i < maps.Count; i++)
        {
            MapEntry entry = maps[i];
            if (entry == null || entry.mapButton == null) continue;

            bool unlocked = IsMapUnlocked(entry.mapId);
            if (lockUncollectedButtons)
            {
                entry.mapButton.interactable = unlocked;
            }

            if (entry.mapButton.targetGraphic != null)
            {
                entry.mapButton.targetGraphic.color = unlocked ? unlockedButtonColor : lockedButtonColor;
            }
        }
    }

    private MapEntry GetEntryById(string mapId)
    {
        if (string.IsNullOrWhiteSpace(mapId)) return null;
        string cleanId = mapId.Trim();

        for (int i = 0; i < maps.Count; i++)
        {
            if (maps[i] != null && maps[i].mapId != null && maps[i].mapId.Trim() == cleanId)
            {
                return maps[i];
            }
        }
        return null;
    }

    private GameObject FindSceneObjectByNameIncludingInactive(string targetName)
    {
        GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < allObjects.Length; i++)
        {
            GameObject obj = allObjects[i];
            if (obj == null) continue;
            if (!obj.scene.IsValid() || !obj.scene.isLoaded) continue;
            if (obj.name == targetName) return obj;
        }
        return null;
    }
}