using UnityEngine;

/// <summary>
/// Поведение врага. При попадании краснеет на долю секунды.
/// При смерти: уведомляет GameManager, спавнит орб опыта из пула и сам
/// возвращается в пул (никаких Destroy).
/// </summary>
public class Enemy : MonoBehaviour
{
    [Header("Префаб орба опыта")]
    [SerializeField] private GameObject expOrbPrefab;

    [Header("Эффект попадания")]
    // Цвет вспышки. Если у монстра спрайт и так красный, поставь белый.
    [SerializeField] private Color hitColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] private float hitFlashDuration = 0.12f; // секунд

    private EnemyData _data;
    private Transform _target;
    private int _currentHealth;

    private SpriteRenderer _renderer;
    private Color _baseColor = Color.white; // родной цвет спрайта (из префаба)
    private float _flashTimer;              // сколько ещё секунд длится вспышка

    public System.Action<Enemy> OnDied;

    private void Awake()
    {
        // Запоминаем родной цвет спрайта, чтобы после вспышки вернуть его.
        _renderer = GetComponentInChildren<SpriteRenderer>();
        if (_renderer != null)
            _baseColor = _renderer.color;
    }

    /// <summary>
    /// Вызывается спавнером сразу после Get() из пула. Объект переиспользуется,
    /// поэтому сбрасываем не только HP, но и цвет: враг мог умереть красным.
    /// </summary>
    public void Initialize(EnemyData data, Transform target)
    {
        _data = data;
        _target = target;
        _currentHealth = data.maxHealth;

        _flashTimer = 0f;
        if (_renderer != null)
            _renderer.color = _baseColor;
    }

    private void Update()
    {
        if (_target == null || _data == null) return;

        // Движемся к игроку.
        Vector3 direction = (_target.position - transform.position).normalized;
        transform.position += direction * _data.moveSpeed * Time.deltaTime;

        // Вспышка на обычном таймере, а не на корутине: корутина создаёт мусор
        // в памяти при каждом ударе, а врагов бьют десятки раз в секунду.
        if (_flashTimer > 0f)
        {
            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f && _renderer != null)
                _renderer.color = _baseColor;
        }
    }

    public void TakeDamage(int amount)
    {
        _currentHealth -= amount;

        if (_currentHealth <= 0)
        {
            Die();
            return;
        }

        // Выжил: на мгновение краснеет.
        if (_renderer != null)
        {
            _renderer.color = hitColor;
            _flashTimer = hitFlashDuration;
        }
    }

    private void Die()
    {
        OnDied?.Invoke(this);

        if (GameManager.Instance != null)
            GameManager.Instance.OnEnemyKilled();

        // Орб опыта из пула в точке смерти.
        if (expOrbPrefab != null)
        {
            GameObject orb = PoolManager.Instance.Get(expOrbPrefab, transform.position, Quaternion.identity);
            if (orb.TryGetComponent(out ExpOrb expOrb))
                expOrb.Initialize(_data.experienceReward);
        }

        // Возврат в пул: SetActive(false), не Destroy.
        PoolManager.Instance.Release(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out PlayerController player))
            player.TakeDamage(_data.damage);
    }
}
