using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Collider2D))]
public class UnstableGroundHazard : MonoBehaviour
{
    [Header("Blur Settings")]
    [Tooltip("How long the screen stays blurry (default 60 seconds)")]
    public float blurDuration = 60f;
    [Tooltip("How strong the blur overlay gets (0 to 1)")]
    [Range(0f, 1f)]
    public float blurIntensity = 0.85f;
    [Tooltip("Seconds between triggers on this tile (0 = only once)")]
    public float cooldown = 0f;

    private float nextAllowedTime = 0f;

    private static CanvasGroup sharedBlurGroup;
    private static float blurEndTime = 0f;
    private static Coroutine activeBlurRoutine;
    private static MonoBehaviour blurRunner;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (Time.time < nextAllowedTime) return;

        nextAllowedTime = cooldown > 0f ? Time.time + cooldown : float.PositiveInfinity;
        StartBlur(blurDuration, blurIntensity);
    }

    private static void StartBlur(float duration, float targetAlpha)
    {
        EnsureBlurOverlay();
        blurEndTime = Mathf.Max(blurEndTime, Time.time + duration);

        if (activeBlurRoutine == null && blurRunner != null)
        {
            activeBlurRoutine = blurRunner.StartCoroutine(BlurRoutine(targetAlpha));
        }
    }

    private static IEnumerator BlurRoutine(float targetAlpha)
    {
        float fadeTime = 0.25f;
        float t = 0f;
        float startAlpha = sharedBlurGroup.alpha;

        while (t < fadeTime)
        {
            t += Time.deltaTime;
            sharedBlurGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t / fadeTime);
            yield return null;
        }
        sharedBlurGroup.alpha = targetAlpha;

        while (Time.time < blurEndTime)
        {
            float remaining = blurEndTime - Time.time;
            if (remaining <= 2f)
            {
                sharedBlurGroup.alpha = Mathf.Lerp(0f, targetAlpha, remaining / 2f);
            }
            yield return null;
        }

        sharedBlurGroup.alpha = 0f;
        activeBlurRoutine = null;
    }

    private static void EnsureBlurOverlay()
    {
        if (sharedBlurGroup != null) return;

        GameObject canvasObj = new GameObject("UnstableGround_BlurOverlay");
        DontDestroyOnLoad(canvasObj);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        canvasObj.AddComponent<CanvasScaler>();
        sharedBlurGroup = canvasObj.AddComponent<CanvasGroup>();
        sharedBlurGroup.alpha = 0f;
        sharedBlurGroup.blocksRaycasts = false;
        sharedBlurGroup.interactable = false;

        GameObject panelObj = new GameObject("BlurPanel");
        panelObj.transform.SetParent(canvasObj.transform, false);

        Image img = panelObj.AddComponent<Image>();
        img.color = new Color(0.75f, 0.78f, 0.82f, 0.9f);
        img.raycastTarget = false;

        RectTransform rect = panelObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        blurRunner = canvasObj.AddComponent<BlurRunner>();
    }

    private class BlurRunner : MonoBehaviour { }
}