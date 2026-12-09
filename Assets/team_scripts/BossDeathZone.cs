using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BossDeathZone : MonoBehaviour
{
    [Tooltip("Optional visual or sound effect when Throne enters this zone.")]
    public GameObject defeatEffect;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Boss2 boss = other.GetComponent<Boss2>();
        if (boss == null)
            boss = other.GetComponentInParent<Boss2>();
        if (boss == null)
            boss = other.GetComponentInChildren<Boss2>();

        if (boss != null)
        {
            Debug.Log($"[BossDeathZone] {boss.name} entered {name} and was defeated!");

            if (defeatEffect != null)
            {
                Instantiate(defeatEffect, boss.transform.position, Quaternion.identity);
            }

            boss.Defeat();
        }
    }
}