using System.Collections;
using UnityEngine;

/// <summary>
/// Движение и здоровье игрока.
/// Герой не может выйти за видимую область главной камеры: границы считаются
/// прямо здесь, дополнительные компоненты на сцене не нужны.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Движение")]
    [SerializeField] private float moveSpeed = 5f;
    // Отступ от края кадра: примерно половина размера персонажа,
    // чтобы спрайт не заходил за край экрана.
    [SerializeField] private float boundsPadding = 0.5f;

    [Header("Здоровье")]
    [SerializeField] private int maxHealth = 100;

    [Header("Визуальный фидбек урона")]
    [SerializeField] private float flashDuration = 0.1f;
    [SerializeField] private int flashCount = 3;

    private Rigidbody2D _rb;
    private SpriteRenderer _spriteRenderer;
    private Camera _cam;
    private Vector2 _moveInput;
    private int _currentHealth;
    private bool _isInvincible = false;

    public int CurrentHealth => _currentHealth;
    public int MaxHealth => maxHealth;

    public System.Action<int, int> OnHealthChanged; // (текущее HP, максимальное HP)
    public System.Action OnDied;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _currentHealth = maxHealth;

        // Главная камера находится по тегу MainCamera (у Main Camera он стоит по умолчанию).
        _cam = Camera.main;

        if (_cam == null)
            Debug.LogWarning("PlayerController: не найдена камера с тегом MainCamera, ограничение движения отключено.");
        else if (!_cam.orthographic)
            Debug.LogWarning("PlayerController: камера не Orthographic, границы будут посчитаны неверно.");
    }

    private void Update()
    {
        _moveInput.x = Input.GetAxisRaw("Horizontal");
        _moveInput.y = Input.GetAxisRaw("Vertical");
        _moveInput = _moveInput.normalized;
    }

    private void FixedUpdate()
    {
        Vector2 target = _rb.position + _moveInput * moveSpeed * Time.fixedDeltaTime;

        // Прижимаем новую позицию к кадру камеры: выйти за экран невозможно.
        _rb.MovePosition(ClampToCamera(target));
    }

    // Размер видимой области в мировых единицах: высота = 2 * orthographicSize,
    // ширина = высота * aspect. Считаем каждый раз, поэтому изменение размера
    // окна или Size камеры подхватывается автоматически.
    private Vector2 ClampToCamera(Vector2 position)
    {
        if (_cam == null) return position;

        float halfH = _cam.orthographicSize;
        float halfW = halfH * _cam.aspect;
        Vector2 center = _cam.transform.position;

        position.x = Mathf.Clamp(position.x, center.x - halfW + boundsPadding, center.x + halfW - boundsPadding);
        position.y = Mathf.Clamp(position.y, center.y - halfH + boundsPadding, center.y + halfH - boundsPadding);
        return position;
    }

    public void TakeDamage(int amount)
    {
        if (_currentHealth <= 0 || _isInvincible) return;

        _currentHealth = Mathf.Max(0, _currentHealth - amount);
        OnHealthChanged?.Invoke(_currentHealth, maxHealth);

        StartCoroutine(DamageFlash());

        if (_currentHealth == 0)
            OnDied?.Invoke();
    }

    // Мигание красным + краткая неуязвимость, чтобы урон не снимался каждый кадр.
    private IEnumerator DamageFlash()
    {
        _isInvincible = true;

        for (int i = 0; i < flashCount; i++)
        {
            if (_spriteRenderer != null)
                _spriteRenderer.color = Color.red;
            yield return new WaitForSeconds(flashDuration);

            if (_spriteRenderer != null)
                _spriteRenderer.color = Color.white;
            yield return new WaitForSeconds(flashDuration);
        }

        _isInvincible = false;
    }

    /// <summary>
    /// Применяет бонусы перка. Вызывается из ExperienceManager.ApplyPerk().
    /// </summary>
    public void ApplyPerkBonus(int bonusHealth, float bonusSpeed)
    {
        moveSpeed += bonusSpeed;
        maxHealth += bonusHealth;
        _currentHealth = Mathf.Min(_currentHealth + bonusHealth, maxHealth);
        OnHealthChanged?.Invoke(_currentHealth, maxHealth);
    }
}
