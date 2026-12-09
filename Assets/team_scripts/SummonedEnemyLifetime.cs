using System;
using System.Collections;
using UnityEngine;

public class SummonedEntityLifetime : MonoBehaviour
{
    [SerializeField] private float lifetime = 10f;

    public event Action<GameObject> OnDespawned;

    private Coroutine despawnRoutine;
    private bool hasDespawned;

    public void Initialize(float duration, Action<GameObject> onDespawnCallback = null)
    {
        lifetime = Mathf.Max(0.1f, duration);
        if (onDespawnCallback != null)
        {
            OnDespawned += onDespawnCallback;
        }

        if (despawnRoutine != null)
        {
            StopCoroutine(despawnRoutine);
        }

        hasDespawned = false;
        despawnRoutine = StartCoroutine(DespawnAfterDelay());
    }

    private IEnumerator DespawnAfterDelay()
    {
        yield return new WaitForSeconds(lifetime);
        DespawnNow();
    }

    public void DespawnNow()
    {
        if (hasDespawned) return;
        hasDespawned = true;

        if (despawnRoutine != null)
        {
            StopCoroutine(despawnRoutine);
            despawnRoutine = null;
        }

        OnDespawned?.Invoke(gameObject);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        // Covers cases where a summoned enemy dies or gets destroyed early
        if (!hasDespawned)
        {
            hasDespawned = true;
            OnDespawned?.Invoke(gameObject);
        }
    }
}