using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    [Tooltip("Optional child Transform in front of Mary. Uses Mary's center if left empty.")]
    public Transform attackPoint;
    public float attackRange = 2.5f;
    public int attackDamage = 10;
    public float attackCooldown = 0.35f;

    [Header("Controls")]
    public KeyCode attackKey = KeyCode.Space;
    public bool allowLeftClick = true;

    private float nextAttackTime = 0f;

    void Update()
    {
        if (Time.time < nextAttackTime) return;

        bool pressedAttack = Input.GetKeyDown(attackKey) || (allowLeftClick && Input.GetMouseButtonDown(0));
        if (pressedAttack)
        {
            Attack();
            nextAttackTime = Time.time + attackCooldown;
        }
    }

    private void Attack()
    {
        Vector2 origin = attackPoint != null ? (Vector2)attackPoint.position : (Vector2)transform.position;
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, attackRange);

        Debug.Log($"[PlayerAttack] Swing! Colliders in range ({attackRange}): {hits.Length}");

        foreach (Collider2D hit in hits)
        {
            Boss2 boss = hit.GetComponent<Boss2>();
            if (boss == null) boss = hit.GetComponentInParent<Boss2>();
            if (boss == null) boss = hit.GetComponentInChildren<Boss2>();

            if (boss != null)
            {
                Debug.Log($"[PlayerAttack] Damaged {boss.name} for {attackDamage}!");
                boss.TakeDamage(attackDamage);
                break;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector2 origin = attackPoint != null ? (Vector2)attackPoint.position : (Vector2)transform.position;
        Gizmos.DrawWireSphere(origin, attackRange);
    }
}