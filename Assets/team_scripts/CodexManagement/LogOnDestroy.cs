using UnityEngine;

public class LogOnDestroy : MonoBehaviour
{
    private string hierarchyPath;

    private void Awake()
    {
        hierarchyPath = GetHierarchyPath(transform);
    }

    private void OnDestroy()
    {
        Debug.LogError(
            $"[CodexPage] was destroyed! Path at Awake: {hierarchyPath}\n" +
            $"StackTrace:\n{System.Environment.StackTrace}",
            this
        );
    }

    private static string GetHierarchyPath(Transform current)
    {
        if (current == null) return "<null>";
        string path = current.name;
        while (current.parent != null)
        {
            current = current.parent;
            path = $"{current.name}/{path}";
        }
        return path;
    }
}