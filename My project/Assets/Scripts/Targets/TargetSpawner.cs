using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random; // в System тоже есть Random — указываем, какой используем

// Создаёт летающие мишени-воздушные шары разных типов: близкие/дальние, низкие/высокие, медленные/быстрые.
// Расстояние считается от пушки по направлению forward этого объекта (поверни спавнер — повернутся зоны)
public class TargetSpawner : MonoBehaviour
{
    [Serializable]
    public class TargetType
    {
        public string name = "Обычная";
        [Min(0f)] public float spawnWeight = 1f; // чем больше, тем чаще появляется этот тип
        public Color gizmoColor = Color.yellow;   // цвет зоны в окне Scene

        [Header("Расстояние от пушки, м")]
        public float minDistance = 38f;
        public float maxDistance = 42f;

        [Header("Высота над землёй, м")]
        public float minHeight = 7f;
        public float maxHeight = 9f;

        [Header("Скорость, м/с")]
        public float minSpeed = 2f;
        public float maxSpeed = 5f;

        // Пустой конструктор нужен, чтобы кнопка «+» в инспекторе могла создать новый тип
        public TargetType() { }

        public TargetType(string name, float minDistance, float maxDistance, float minHeight, float maxHeight,
            float minSpeed, float maxSpeed, Color gizmoColor)
        {
            this.name = name;
            this.minDistance = minDistance;
            this.maxDistance = maxDistance;
            this.minHeight = minHeight;
            this.maxHeight = maxHeight;
            this.minSpeed = minSpeed;
            this.maxSpeed = maxSpeed;
            this.gizmoColor = gizmoColor;
        }
    }

    // Модели шаров (Assets/Prefubs/balloons). Модель — только картинка: физика мишени — это сфера-коллайдер
    // радиуса r на корневом объекте. Если список пуст, мишенью будет обычная сфера
    [SerializeField] private List<GameObject> _balloonPrefabs = new List<GameObject>();
    // От чего считаем расстояние. Если не задано — от самого спавнера
    [SerializeField] private Transform _cannon;

    [Header("Спавн")]
    [SerializeField] private float _spawnInterval = 2f;
    [SerializeField] private int _maxTargets = 4;
    [SerializeField] private float _laneWidth = 30f; // ширина полосы поперёк направления выстрела
    [SerializeField] private float _targetLifetime = 15f;

    [Header("Параметры мишени (общие для всех типов)")]
    [SerializeField] private float _minMass = 1f;     // кг
    [SerializeField] private float _maxMass = 5f;
    [SerializeField] private float _minRadius = 0.4f; // м
    [SerializeField] private float _maxRadius = 1f;

    [Header("Типы мишеней")]
    [SerializeField] private List<TargetType> _targetTypes = new List<TargetType>
    {
        new TargetType("Близкая, низкая, медленная",   25f, 35f,  3f,  6f, 1f, 2f, Color.green),
        new TargetType("Близкая, высокая, быстрая",    25f, 35f, 14f, 18f, 6f, 9f, Color.cyan),
        new TargetType("Средняя (как в задании)",      38f, 42f,  7f,  9f, 2f, 5f, Color.yellow),
        new TargetType("Дальняя, низкая, быстрая",     65f, 80f,  3f,  6f, 6f, 9f, new Color(1f, 0.5f, 0f)),
        new TargetType("Дальняя, высокая, медленная",  65f, 80f, 14f, 18f, 1f, 2f, Color.magenta),
    };

    private int _activeTargets;
    private int _hitsCount;

    public int HitsCount => _hitsCount;

    private void Start()
    {
        StartCoroutine(SpawnRoutine());
    }

    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            if (_activeTargets < _maxTargets)
                SpawnTarget();

            yield return new WaitForSeconds(Mathf.Max(0.01f, _spawnInterval));
        }
    }

    // Случайный тип с учётом веса (как выбор шара в BalloonSpawner)
    private TargetType GetRandomType()
    {
        float totalWeight = 0f;
        foreach (TargetType type in _targetTypes)
            totalWeight += Mathf.Max(0f, type.spawnWeight);

        if (totalWeight <= 0f)
            return null;

        float randomValue = Random.Range(0f, totalWeight);
        foreach (TargetType type in _targetTypes)
        {
            randomValue -= Mathf.Max(0f, type.spawnWeight);
            if (randomValue <= 0f)
                return type;
        }

        return _targetTypes[_targetTypes.Count - 1];
    }

    // Точка отсчёта на земле: позиция пушки (или спавнера), высоту берём из типа мишени
    private Vector3 GetOrigin()
    {
        Vector3 origin = _cannon != null ? _cannon.position : transform.position;
        origin.y = 0f;
        return origin;
    }

    // Направление «от пушки вперёд» и поперёк него — только по горизонтали
    private Vector3 GetForward()
    {
        Vector3 forward = transform.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
    }

    private void SpawnTarget()
    {
        TargetType type = GetRandomType();
        if (type == null) return;

        Vector3 forward = GetForward();
        Vector3 right = Vector3.Cross(Vector3.up, forward); // перпендикуляр к forward в горизонтальной плоскости

        Vector3 spawnPosition =
            GetOrigin() +
            forward * Random.Range(type.minDistance, type.maxDistance) +
            right * (Random.Range(-0.5f, 0.5f) * _laneWidth) +
            Vector3.up * Random.Range(type.minHeight, type.maxHeight);

        GameObject targetObject;
        if (_balloonPrefabs.Count > 0)
        {
            targetObject = CreateBalloonTarget(_balloonPrefabs[Random.Range(0, _balloonPrefabs.Count)], spawnPosition);
        }
        else
        {
            targetObject = GameObject.CreatePrimitive(PrimitiveType.Sphere); // уже с SphereCollider
            targetObject.transform.position = spawnPosition;
        }
        targetObject.name = $"Target ({type.name})"; // тип видно в иерархии

        Target target = targetObject.AddComponent<Target>(); // RequireComponent сам добавит Rigidbody

        float mass = Random.Range(_minMass, _maxMass);
        float radius = Random.Range(_minRadius, _maxRadius);

        // Горизонтальная скорость поперёк направления выстрела, влево или вправо
        float direction = Random.value < 0.5f ? -1f : 1f;
        Vector3 velocity = right * (direction * Random.Range(type.minSpeed, type.maxSpeed));

        // Init ставит масштаб 2r — вместе с ним растут и коллайдер, и модель шара
        target.Init(mass, radius, velocity, _targetLifetime);

        _activeTargets++;
        target.OnTargetHit += () => _hitsCount++;
        // Мишень исчезла (по времени или после попадания) — освобождаем место для новой
        target.OnTargetDestroyed += () => _activeTargets--;
    }

    // Корневой объект = физическая мишень (SphereCollider радиуса 0.5, после масштаба 2r — радиус r).
    // Внутрь кладём модель шара, подогнанную так, чтобы купол совпал с этой сферой
    private GameObject CreateBalloonTarget(GameObject balloonPrefab, Vector3 position)
    {
        GameObject root = new GameObject("Target");
        root.transform.position = position;
        root.AddComponent<SphereCollider>(); // radius 0.5 по умолчанию — как у сферы-примитива

        GameObject visual = Instantiate(balloonPrefab, root.transform);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;

        // Модель — только картинка: убираем всё, что двигает её само или участвует в физике.
        // DestroyImmediate, а не Destroy: Destroy сработает только в конце кадра,
        // а лишний коллайдер или BalloonMovement не должны прожить даже один кадр
        foreach (BalloonMovement movement in visual.GetComponentsInChildren<BalloonMovement>())
            DestroyImmediate(movement);
        foreach (Collider modelCollider in visual.GetComponentsInChildren<Collider>())
            DestroyImmediate(modelCollider);
        foreach (Rigidbody modelBody in visual.GetComponentsInChildren<Rigidbody>())
            DestroyImmediate(modelBody);

        // Купол — самый большой рендерер модели (второй — корзина)
        Renderer envelope = null;
        foreach (Renderer modelRenderer in visual.GetComponentsInChildren<Renderer>())
        {
            if (envelope == null || modelRenderer.bounds.size.sqrMagnitude > envelope.bounds.size.sqrMagnitude)
                envelope = modelRenderer;
        }

        if (envelope != null)
        {
            // Пока масштаб корня 1 и поворота нет, мировые размеры купола = его размеры внутри корня.
            // Подгоняем ширину купола под диаметр 1 (радиус 0.5) и сдвигаем модель так,
            // чтобы центр купола совпал с центром коллайдера. Корзина висит ниже — она просто украшение
            Bounds bounds = envelope.bounds;
            float scale = 0.5f / Mathf.Max(bounds.extents.x, bounds.extents.z);
            visual.transform.localScale = Vector3.one * scale;
            visual.transform.localPosition = -(bounds.center - position) * scale;
        }

        return root;
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(10, 90, 260, 25), $"Попаданий: {_hitsCount}");
    }

    // Рисует зону каждого типа своим цветом (только в окне Scene)
    private void OnDrawGizmos()
    {
        if (_targetTypes == null) return;

        Vector3 forward = GetForward();
        Gizmos.matrix = Matrix4x4.TRS(GetOrigin(), Quaternion.LookRotation(forward), Vector3.one);

        foreach (TargetType type in _targetTypes)
        {
            Gizmos.color = type.gizmoColor;
            // В локальных осях: x — поперёк, y — высота, z — расстояние от пушки
            Vector3 center = new Vector3(0f,
                (type.minHeight + type.maxHeight) * 0.5f,
                (type.minDistance + type.maxDistance) * 0.5f);
            Vector3 size = new Vector3(_laneWidth,
                type.maxHeight - type.minHeight,
                type.maxDistance - type.minDistance);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
