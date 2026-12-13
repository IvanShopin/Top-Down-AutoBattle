using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Спавнер врагов. Через равные промежутки времени берёт объект из пула
/// (PoolManager.Get) и инициализирует его данными из случайного EnemyData.
/// Враги появляются по периметру СРАЗУ ЗА КРАЕМ ЭКРАНА, поэтому не возникают
/// посреди арены на глазах у игрока. Никаких Instantiate: только пул.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("Типы врагов (ScriptableObject-ассеты)")]
    [SerializeField] private List<EnemyData> enemyTypes;

    [Header("Ссылки")]
    [SerializeField] private Transform player; // цель, к которой идут враги

    [Header("Параметры спавна")]
    [SerializeField] private float spawnInterval = 1.5f; // секунд между спавнами
    // На сколько единиц за границей экрана появляются враги.
    [SerializeField] private float spawnMargin = 1.5f;

    private float _timer;
    private Camera _cam;

    private void Awake()
    {
        // Main Camera должна иметь тег MainCamera (по умолчанию он стоит).
        _cam = Camera.main;
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        if (_timer >= spawnInterval)
        {
            _timer = 0f;
            SpawnRandomEnemy();
        }
    }

    private void SpawnRandomEnemy()
    {
        if (enemyTypes == null || enemyTypes.Count == 0 || player == null || _cam == null) return;

        EnemyData data = enemyTypes[Random.Range(0, enemyTypes.Count)];
        Vector3 spawnPosition = GetSpawnPositionOutsideScreen();

        // Берём врага из пула, а не создаём через Instantiate.
        GameObject instance = PoolManager.Instance.Get(data.prefab, spawnPosition, Quaternion.identity);

        // Сбрасываем HP и назначаем цель при каждом "возрождении" из пула.
        if (instance.TryGetComponent(out Enemy enemy))
            enemy.Initialize(data, player);
    }

    /// <summary>
    /// Случайная точка на прямоугольнике, который чуть больше видимой области
    /// камеры. Сторона выбирается пропорционально её длине, чтобы враги
    /// появлялись равномерно по всему периметру.
    /// </summary>
    private Vector3 GetSpawnPositionOutsideScreen()
    {
        // Половина видимой области камеры + отступ за экран.
        float halfH = _cam.orthographicSize + spawnMargin;
        float halfW = _cam.orthographicSize * _cam.aspect + spawnMargin;
        Vector3 center = _cam.transform.position;

        float w = halfW * 2f; // длина горизонтальной стороны
        float h = halfH * 2f; // длина вертикальной стороны

        // Случайное число вдоль всего периметра: низ, верх, лево, право.
        float r = Random.value * (2f * w + 2f * h);
        float x, y;

        if (r < w)                { x = -halfW + r;           y = -halfH; }                    // нижняя сторона
        else if (r < 2f * w)      { x = -halfW + (r - w);     y = halfH; }                     // верхняя сторона
        else if (r < 2f * w + h)  { x = -halfW;               y = -halfH + (r - 2f * w); }     // левая сторона
        else                      { x = halfW;                y = -halfH + (r - 2f * w - h); } // правая сторона

        return new Vector3(center.x + x, center.y + y, 0f);
    }
}
