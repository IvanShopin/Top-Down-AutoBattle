using System.Collections;
using UnityEngine;


/// Меч стоит рядом с рукой персонажа (почти статично, чуть покачивается).
/// При каждом ударе делает полный оборот на 360° вокруг персонажа, а следом
/// тянется светлый кольцевой блик, радиус которого равен радиусу атаки.
///
/// Структура объектов:
///   Player
///     └── SwordPivot   (этот скрипт; ставь в центр игрока: позиция 0,0,0)
///           └── SwordSprite  (меч; поставь его РУКАМИ у руки персонажа)
///
/// Позицию и поворот SwordSprite скрипт запоминает при старте как "позу в руке",
/// поэтому где ты поставишь меч в редакторе, там он и будет стоять.
/// Блик рисуется кодом, дополнительных картинок не нужно.

public class SwordAnimator : MonoBehaviour
{
    [Header("Меч в руке")]
    [SerializeField] private Transform swordSprite;
    // Лёгкое покачивание меча в покое. Поставь 0, если нужен полностью статичный.
    [SerializeField] private float idleBobAmount = 0.03f;
    [SerializeField] private float idleBobSpeed = 2.5f;

    [Header("Оборот")]
    [SerializeField] private float swingTime = 0.3f;   // длительность полного оборота
    [SerializeField] private bool clockwise = false;   // направление вращения

    [Header("Блик")]
    [SerializeField] private Color slashColor = new Color(0.85f, 0.95f, 1f, 1f);
    [SerializeField] private float slashFade = 0.25f;  // как долго блик гаснет после оборота

    private Transform _owner;                 // игрок (родитель SwordPivot)
    private SpriteRenderer _swordRenderer;
    private Transform _slash;                 // объект блика
    private SpriteRenderer _slashRenderer;

    private Vector3 _restPos;                 // поза меча в руке (из редактора)
    private float _restAngleOffset;           // на каком угле от центра игрока стоит меч
    private float _currentAngle;              // текущий угол поворота SwordPivot

    private Coroutine _swingRoutine;
    private Coroutine _fadeRoutine;

    private void Awake()
    {
        _owner = transform.parent != null ? transform.parent : transform;

        if (swordSprite != null)
        {
            _swordRenderer = swordSprite.GetComponentInChildren<SpriteRenderer>();

            // Запоминаем, где ты поставил меч. Это и есть "поза в руке".
            _restPos = swordSprite.localPosition;

            // Угол, на котором меч стоит относительно центра игрока.
            // Нужен, чтобы голова блика бежала ровно за мечом.
            _restAngleOffset = _restPos.sqrMagnitude > 0.0001f
                ? Mathf.Atan2(_restPos.y, _restPos.x) * Mathf.Rad2Deg
                : 0f;
        }

        CreateSlashObject();
        SetAngle(0f);
    }

    private void Update()
    {
        // В покое меч слегка покачивается. Во время оборота не трогаем.
        if (swordSprite == null || _swingRoutine != null) return;

        float bob = Mathf.Sin(Time.time * idleBobSpeed) * idleBobAmount;
        swordSprite.localPosition = _restPos + new Vector3(0f, bob, 0f);
    }

    private void LateUpdate()
    {
        // Блик — отдельный объект: он не должен вращаться вместе с родителем
        // как есть, поэтому просто следует за позицией игрока.
        if (_slash != null)
            _slash.position = _owner.position;
    }


    /// Запускает полный оборот. Вызывается из PlayerAttack на каждом ударе.
    /// radius — радиус атаки: по нему масштабируется кольцо блика.

    public void PlaySwing(float radius)
    {
        // Новый удар прерывает предыдущий оборот и продолжает с текущего угла,
        // поэтому меч не "телепортируется".
        if (_swingRoutine != null)
            StopCoroutine(_swingRoutine);
        if (_fadeRoutine != null)
            StopCoroutine(_fadeRoutine);

        _swingRoutine = StartCoroutine(SwingRoutine(radius));
    }

    private IEnumerator SwingRoutine(float radius)
    {
        if (swordSprite != null)
            swordSprite.localPosition = _restPos; // убираем покачивание на время оборота

        // Кольцо блика: масштаб = радиус атаки. Отрицательный Y зеркалит кольцо
        // для вращения по часовой стрелке (хвост должен тянуться сзади).
        int sign = clockwise ? -1 : 1;
        _slash.localScale = new Vector3(radius, radius * sign, 1f);

        // Куда крутим: до ближайшего кратного 360° в нужную сторону.
        // Из покоя (0°) это ровно один полный оборот.
        float from = _currentAngle;
        float to = clockwise
            ? (Mathf.Ceil(from / 360f) - 1f) * 360f
            : (Mathf.Floor(from / 360f) + 1f) * 360f;

        // Если оборот прервали посередине, доворачиваем быстрее, пропорционально углу.
        float duration = Mathf.Max(0.05f, swingTime * Mathf.Abs(to - from) / 360f);

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = t / duration;
            float angle = Mathf.Lerp(from, to, EaseOut(k));

            SetAngle(angle);

            // Голова блика всегда там же, где меч. Блик быстро вспыхивает в начале.
            _slash.rotation = Quaternion.Euler(0f, 0f, angle + _restAngleOffset);
            SetSlashAlpha(Mathf.Clamp01(k / 0.15f));

            yield return null;
        }

        // 360° = 0°: возвращаем меч в исходную позу в руке.
        SetAngle(0f);
        _slash.rotation = Quaternion.Euler(0f, 0f, _restAngleOffset);

        _swingRoutine = null;
        _fadeRoutine = StartCoroutine(FadeSlash());
    }

    // Послеобраз: после оборота кольцо неподвижно висит и плавно гаснет.
    private IEnumerator FadeSlash()
    {
        for (float t = 0f; t < slashFade; t += Time.deltaTime)
        {
            float k = 1f - t / slashFade;
            SetSlashAlpha(k * k);
            yield return null;
        }

        SetSlashAlpha(0f);
        _fadeRoutine = null;
    }

    // ---------- Блик ----------

    private void CreateSlashObject()
    {
        GameObject go = new GameObject("SlashEffect");
        _slash = go.transform;
        _slashRenderer = go.AddComponent<SpriteRenderer>();
        _slashRenderer.sprite = CreateRingSprite();
        SetSlashAlpha(0f);

        // Блик рисуем поверх игрока, а меч поверх блика.
        SpriteRenderer ownerSr = _owner.GetComponent<SpriteRenderer>();
        int baseOrder = ownerSr != null ? ownerSr.sortingOrder : 0;
        if (ownerSr != null)
            _slashRenderer.sortingLayerID = ownerSr.sortingLayerID;
        _slashRenderer.sortingOrder = baseOrder + 1;

        if (_swordRenderer != null)
            _swordRenderer.sortingOrder = baseOrder + 2;
    }

    private void SetSlashAlpha(float alpha)
    {
        if (_slashRenderer == null) return;
        Color c = slashColor;
        c.a = slashColor.a * alpha;
        _slashRenderer.color = c;
    }


    /// Рисует кольцо-"комету" в текстуру. Внешний край кольца = 1 мировая
    /// единица (потом масштабируем на радиус атаки), поэтому кольцо всегда
    /// заканчивается ровно на границе области поражения.
    /// Голова (яркая, резкая) смотрит вдоль оси +X, хвост плавно гаснет по
    /// всему кругу. Внутри кольца добавлена слабая подсветка области.

    private static Sprite CreateRingSprite()
    {
        const int size = 256;
        const float thickness = 0.30f; // толщина яркого кольца (доля радиуса)
        const float fill = 0.10f;      // яркость слабой заливки внутри

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[size * size];
        float c = (size - 1) * 0.5f;
        float inner = 1f - thickness;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                float alpha = 0f;
                if (r <= 1f)
                {
                    // Угол точки 0..360°, считаем против часовой от оси +X.
                    float a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (a < 0f) a += 360f;

                    // Насколько точка "позади" головы: 0 у головы, 360 в конце хвоста.
                    float behind = (360f - a) % 360f;
                    float tail = Mathf.Pow(1f - behind / 360f, 2.2f);

                    float shape;
                    if (r >= inner)
                    {
                        // Яркое кольцо: резкий внешний край, мягкий внутренний.
                        float u = (r - inner) / thickness;
                        float edge = Mathf.Clamp01((1f - r) / 0.02f);
                        shape = Mathf.Pow(u, 1.6f) * edge;
                    }
                    else
                    {
                        // Слабая подсветка всей области поражения внутри кольца.
                        shape = fill * (r / inner);
                    }

                    alpha = shape * tail;
                }

                byte b = (byte)(Mathf.Clamp01(alpha) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, b);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        // pixelsPerUnit = size / 2, поэтому радиус кольца при масштабе 1 равен 1 единице.
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size * 0.5f);
    }

    // ---------- Утилиты ----------

    private void SetAngle(float angle)
    {
        _currentAngle = angle;
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    // Быстрый рывок в начале и плавное замедление в конце.
    private static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t);
    }
}
