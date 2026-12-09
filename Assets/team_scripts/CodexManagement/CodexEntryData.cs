using UnityEngine;

public class CodexEntryData : MonoBehaviour
{
    [Header("Codex Identity")]
    public string entryId;
    public string entryTitle;
    [Tooltip("Optional override. Leave blank to default to 'Added codex entry: [Title]'.")]
    public string popupMessage;

    [Header("Optional Slot Visual Prefab")]
    [Tooltip("Optional UI prefab spawned inside the codex slot. Leave empty if Slot Template Prefab already provides the layout.")]
    public GameObject slotVisualPrefab;

    [Header("Content (TextAsset OR Inspector Text)")]
    [Tooltip("Optional .txt file. If assigned, its text is used unless overridden.")]
    public TextAsset sourceTextFile;

    [Tooltip("Used if no TextAsset is assigned, or as fallback text.")]
    [TextArea(5, 16)]
    public string inspectorBodyText;

    [SerializeField] private bool preferTextAssetOverInspector = true;

    public string GetDisplayTitle()
    {
        if (!string.IsNullOrWhiteSpace(entryTitle))
        {
            return entryTitle;
        }

        if (sourceTextFile != null)
        {
            return sourceTextFile.name;
        }

        return gameObject.name;
    }

    public string GetPopupMessage()
    {
        if (!string.IsNullOrWhiteSpace(popupMessage))
        {
            return popupMessage;
        }

        return $"Added codex entry: {GetDisplayTitle()}";
    }

    public string GetBodyText()
    {
        string fromFile = sourceTextFile != null ? sourceTextFile.text : null;
        string fromInspector = inspectorBodyText;

        string chosen;
        if (preferTextAssetOverInspector)
        {
            chosen = !string.IsNullOrEmpty(fromFile) ? fromFile : fromInspector;
        }
        else
        {
            chosen = !string.IsNullOrEmpty(fromInspector) ? fromInspector : fromFile;
        }

        if (string.IsNullOrEmpty(chosen))
        {
            return "[Empty file]";
        }

        return chosen.Replace("\r\n", "\n").Replace('\r', '\n');
    }
}