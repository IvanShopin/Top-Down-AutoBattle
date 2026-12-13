using UnityEngine;

/// <summary>
/// Автоатака игрока. На каждом тике запускает оборот меча и наносит урон
/// врагам в радиусе атаки (всем сразу или только ближайшему).
/// Параметры берутся из WeaponData.
/// </summary>
public class PlayerAttack : MonoBehaviour
{
    [Header("Данные оружия (ScriptableObject-ассет)")]
    [SerializeField] private WeaponData weapon;

    [Header("Слой врагов")]
    [SerializeField] private LayerMask enemyLayer;

    [Header("Анимация меча")]
    [SerializeField] private SwordAnimator swordAnimator;
    // true = меч крутится на каждом тике, даже если врагов в радиусе нет.
    [SerializeField] private bool swingWithoutEnemies = true;

    [Header("Урон")]
    // true = оборот меча задевает ВСЕХ врагов в радиусе (они краснеют).
    // false = бьём только ближайшего.
    [SerializeField] private bool hitAllInRadius = true;

    private float _timer;

    // Заранее выделенный буфер и фильтр: поиск врагов не создаёт мусор в памяти
    // (Physics2D.OverlapCircleAll каждый раз выделял новый массив).
    private readonly Collider2D[] _hitBuffer = new Collider2D[128];
    private ContactFilter2D _filter;

    private void Awake()
    {
        // Runtime-копия ассета: перки меняют копию, а не файл на диске.
        if (weapon != null)
            weapon = Instantiate(weapon);

        // Фильтр: только слой врагов, и учитываем триггер-коллайдеры
        // (у врагов стоит Is Trigger).
        _filter = new ContactFilter2D();
        _filter.useTriggers = true;
        _filter.useLayerMask = true;
        _filter.layerMask = enemyLayer;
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
        // Сколько врагов попало в радиус (результаты лежат в _hitBuffer).
        int count = Physics2D.OverlapCircle(transform.position, weapon.attackRadius, _filter, _hitBuffer);

        // Оборот меча на каждом тике. Радиус берём из runtime-копии оружия,
        // поэтому кольцо блика растёт вместе с перком на радиус.
        if (swordAnimator != null && (count > 0 || swingWithoutEnemies))
            swordAnimator.PlaySwing(weapon.attackRadius);

        if (count == 0) return;

        if (hitAllInRadius)
        {
            // Бьём всех, кого задел оборот. Умерший враг уходит в пул,
            // но ссылка на его коллайдер в буфере остаётся валидной.
            for (int i = 0; i < count; i++)
            {
                if (_hitBuffer[i].TryGetComponent(out Enemy enemy))
                    enemy.TakeDamage(weapon.damage);
            }
        }
        else
        {
            // Только ближайший враг (простой цикл без LINQ).
            int nearest = 0;
            float nearestDist = Vector2.Distance(transform.position, _hitBuffer[0].transform.position);

            for (int i = 1; i < count; i++)
            {
                float dist = Vector2.Distance(transform.position, _hitBuffer[i].transform.position);
                if (dist < nearestDist) { nearest = i; nearestDist = dist; }
            }

            if (_hitBuffer[nearest].TryGetComponent(out Enemy enemy))
                enemy.TakeDamage(weapon.damage);
        }
    }

    /// <summary>
    /// Применяет бонусы перка к runtime-копии оружия.
    /// </summary>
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
