using UnityEngine;


/// Автоатака игрока. На каждом тике находит ближайшего врага, наносит урон
/// и запускает оборот меча. Параметры берутся из WeaponData.

public class PlayerAttack : MonoBehaviour
{
    [Header("Данные оружия (ScriptableObject-ассет)")]
    [SerializeField] private WeaponData weapon;

    [Header("Слой врагов")]
    [SerializeField] private LayerMask enemyLayer;

    [Header("Анимация меча")]
    [SerializeField] private SwordAnimator swordAnimator;
    // true = меч крутится на каждом тике, даже если врагов в радиусе нет.
    // false = меч крутится только когда есть цель.
    [SerializeField] private bool swingWithoutEnemies = true;

    private float _timer;

    private void Awake()
    {
        // Runtime-копия ассета: перки меняют копию, а не файл на диске.
        if (weapon != null)
            weapon = Instantiate(weapon);
    }

    private void Update()
    {
        if (weapon == null) return;

        _timer += Time.deltaTime;
        float attackInterval = 1f / weapon.attacksPerSecond;

        if (_timer >= attackInterval)
        {
            _timer = 0f;
            TryAttack();
        }
    }

    private void TryAttack()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            weapon.attackRadius,
            enemyLayer
        );

        // Оборот меча на каждом тике. Радиус берём из runtime-копии оружия,
        // поэтому кольцо блика растёт вместе с перком на радиус.
        if (swordAnimator != null && (hits.Length > 0 || swingWithoutEnemies))
            swordAnimator.PlaySwing(weapon.attackRadius);

        if (hits.Length == 0) return;

        // Ближайший враг (простой цикл без LINQ, чтобы не создавать мусор).
        Collider2D nearest = hits[0];
        float nearestDist = Vector2.Distance(transform.position, nearest.transform.position);

        for (int i = 1; i < hits.Length; i++)
        {
            float dist = Vector2.Distance(transform.position, hits[i].transform.position);
            if (dist < nearestDist) { nearest = hits[i]; nearestDist = dist; }
        }

        if (nearest.TryGetComponent(out Enemy enemy))
            enemy.TakeDamage(weapon.damage);
    }


    /// Применяет бонусы перка к runtime-копии оружия.

    public void ApplyPerkBonus(int bonusDamage, float bonusAttackSpeed, float bonusRadius)
    {
        weapon.damage += bonusDamage;
        weapon.attacksPerSecond += bonusAttackSpeed;
        weapon.attackRadius += bonusRadius;
    }

    private void OnDrawGizmosSelected()
    {
        if (weapon == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, weapon.attackRadius);
    }
}
