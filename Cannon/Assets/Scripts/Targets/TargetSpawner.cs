using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random; // в System тоже есть Random — указываем, какой используем

// Создаёт летающие мишени-воздушные шары разных типов: близкие/дальние, низкие/высокие, медленные/быстрые.
// Шар появляется за одной боковой стеной тумана, пролетает поле и исчезает за другой — появление и
// исчезновение не видно. Сложность растёт с попаданиями: сначала только близкие медленные шары,
// потом открываются более трудные типы, а самые лёгкие уходят
public class TargetSpawner : MonoBehaviour
{
    [Serializable]
    public class TargetType
    {
        public string name = "Обычная";
        [Min(0f)] public float spawnWeight = 1f; // чем больше, тем чаще появляется этот тип (среди доступных)
        public Color gizmoColor = Color.yellow;   // цвет зоны в окне Scene

        [Header("Когда появляется (по числу попаданий)")]
        public int unlockAtHits = 0;  // тип доступен, начиная с этого числа попаданий
        public int retireAtHits = 0;  // и пропадает, начиная с этого (0 — не пропадает никогда)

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

        public TargetType(string name, int unlockAtHits, int retireAtHits, float minDistance, float maxDistance,
            float minHeight, float maxHeight, float minSpeed, float maxSpeed, Color gizmoColor)
        {
            this.name = name;
            this.unlockAtHits = unlockAtHits;
            this.retireAtHits = retireAtHits;
            this.minDistance = minDistance;
            this.maxDistance = maxDistance;
            this.minHeight = minHeight;
            this.maxHeight = maxHeight;
            this.minSpeed = minSpeed;
            this.maxSpeed = maxSpeed;
            this.gizmoColor = gizmoColor;
        }

        public bool IsAvailable(int hits)
        {
            return hits >= unlockAtHits && (retireAtHits <= 0 || hits < retireAtHits);
        }
    }

    // Модели шаров (Assets/Prefubs/balloons). Модель — только картинка: физика мишени — это сфера-коллайдер
    // радиуса r на корневом объекте. Если список пуст, мишенью будет обычная сфера
    [SerializeField] private List<GameObject> _balloonPrefabs = new List<GameObject>();
    [SerializeField] private GameObject _explosionPrefab; // эффект взрыва при попадании (VFX/FX_Explosion_A_1_air)
    // От чего считаем расстояние. Берём позицию пушки на СТАРТЕ — зоны мишеней остаются на месте,
    // даже когда пушка ездит. Если не задано — считаем от самого спавнера
    [SerializeField] private Transform _cannon;

    [Header("Боковые стены тумана")]
    [SerializeField] private Transform _leftFog;
    [SerializeField] private Transform _rightFog;
    // Насколько глубже стены (плюс радиус шара) появляется и исчезает шар. С запасом: у тумана мягкие края
    // (Soft Particles), и шар прямо за стеной немного просвечивал бы
    [SerializeField] private float _hiddenMargin = 4f;
    [SerializeField] private float _laneWidth = 30f; // ширина поля, если стены не заданы

    [Header("Спавн")]
    [SerializeField] private float _spawnInterval = 2f;
    [SerializeField] private int _maxTargets = 4;

    [Header("Параметры мишени (общие для всех типов)")]
    [SerializeField] private float _minMass = 1f;     // кг
    [SerializeField] private float _maxMass = 5f;
    [SerializeField] private float _minRadius = 0.4f; // м
    [SerializeField] private float _maxRadius = 1f;

    // Дистанции подобраны так, чтобы попасть можно было ЛЮБЫМ ядром. Хуже всех летит лёгкое крупное ядро
    // (m = 2 кг, r = 0.2 м — больше всего сопротивления на килограмм): на 3 м высоты оно долетает
    // примерно до 49 м, на 14 м — до 40 м. Самая дальняя зона (35 м вперёд + 22 м вбок у стены ≈ 41 м)
    // в это укладывается при углах ствола 5°–80°
    [Header("Типы мишеней (от лёгких к сложным)")]
    [SerializeField] private List<TargetType> _targetTypes = new List<TargetType>
    {
        //            название                       открыть убрать  дистанция   высота    скорость
        new TargetType("Разминка: совсем близко",        0,  4,     8f, 12f,   3f,  5f,  1f, 1.5f, Color.white),
        new TargetType("Близкая, низкая, медленная",     2, 10,    12f, 18f,   3f,  6f,  1f, 2f,   Color.green),
        new TargetType("Средняя",                        4,  0,    20f, 25f,   5f,  8f,  2f, 5f,   Color.yellow),
        new TargetType("Дальняя, высокая, медленная",    6,  0,    28f, 33f,  10f, 13f,  1f, 2f,   Color.magenta),
        new TargetType("Близкая, высокая, быстрая",      8,  0,    14f, 18f,  12f, 15f,  6f, 9f,   Color.cyan),
        new TargetType("Дальняя, низкая, быстрая",      11,  0,    30f, 35f,   3f,  5f,  6f, 9f,   new Color(1f, 0.5f, 0f)),
    };

    private int _activeTargets;
    private int _hitsCount;
    private Vector3 _origin;

    public int HitsCount => _hitsCount;

    // Сколько попаданий осталось до открытия следующего типа (-1 — все типы уже открыты)
    public int HitsToNextUnlock
    {
        get
        {
            int nextUnlock = int.MaxValue;
            foreach (TargetType type in _targetTypes)
            {
                if (type.unlockAtHits > _hitsCount)
                    nextUnlock = Mathf.Min(nextUnlock, type.unlockAtHits);
            }
            return nextUnlock == int.MaxValue ? -1 : nextUnlock - _hitsCount;
        }
    }

    private void Start()
    {
        _origin = GetCurrentOrigin();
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

    // Случайный тип с учётом веса — только среди доступных на текущем числе попаданий
    private TargetType GetRandomType()
    {
        float totalWeight = 0f;
        foreach (TargetType type in _targetTypes)
        {
            if (type.IsAvailable(_hitsCount))
                totalWeight += Mathf.Max(0f, type.spawnWeight);
        }

        if (totalWeight <= 0f)
            return null;

        float randomValue = Random.Range(0f, totalWeight);
        TargetType lastAvailable = null;
        foreach (TargetType type in _targetTypes)
        {
            if (!type.IsAvailable(_hitsCount)) continue;

            lastAvailable = type;
            randomValue -= Mathf.Max(0f, type.spawnWeight);
            if (randomValue <= 0f)
                return type;
        }

        return lastAvailable;
    }

    // Точка отсчёта на земле: позиция пушки (или спавнера), высоту берём из типа мишени
    private Vector3 GetCurrentOrigin()
    {
        Vector3 origin = _cannon != null ? _cannon.position : transform.position;
        origin.y = 0f;
        return origin;
    }

    // Направление «от пушки вперёд» — только по горизонтали
    private Vector3 GetForward()
    {
        Vector3 forward = transform.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
    }

    // Где стоят стены «поперёк»: расстояние от точки отсчёта вдоль right (слева — отрицательное)
    private void GetWalls(Vector3 origin, Vector3 right, out float left, out float rightWall)
    {
        if (_leftFog != null && _rightFog != null)
        {
            // Dot — проекция на ось right: сколько метров вбок от origin до стены
            left = Vector3.Dot(_leftFog.position - origin, right);
            rightWall = Vector3.Dot(_rightFog.position - origin, right);
        }
        else
        {
            left = -_laneWidth * 0.5f;
            rightWall = _laneWidth * 0.5f;
        }
    }

    private void SpawnTarget()
    {
        TargetType type = GetRandomType();
        if (type == null) return;

        Vector3 forward = GetForward();
        Vector3 right = Vector3.Cross(Vector3.up, forward); // перпендикуляр к forward в горизонтальной плоскости
        GetWalls(_origin, right, out float leftWall, out float rightWall);

        float mass = Random.Range(_minMass, _maxMass);
        float radius = Random.Range(_minRadius, _maxRadius);
        float speed = Random.Range(type.minSpeed, type.maxSpeed);

        // Старт за одной стеной, финиш — за другой. hidden — насколько центр шара прячется за стену
        float hidden = _hiddenMargin + radius;
        float direction = Random.value < 0.5f ? -1f : 1f; // +1 — летит слева направо
        float startSide = direction > 0f ? leftWall - hidden : rightWall + hidden;
        float endSide = direction > 0f ? rightWall + hidden : leftWall - hidden;
        float pathLength = (rightWall - leftWall) + 2f * hidden;

        Vector3 spawnPosition =
            _origin +
            forward * Random.Range(type.minDistance, type.maxDistance) +
            right * startSide +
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

        // Шар удаляет себя, как только пролетит точку за противоположной стеной (там его не видно).
        // Запасное время жизни — вдвое больше, чем нужно на весь путь
        Vector3 exitPoint = _origin + right * endSide;
        float maxLifetime = 2f * pathLength / speed;

        // Init ставит масштаб 2r — вместе с ним растут и коллайдер, и модель шара
        target.Init(mass, radius, right * (direction * speed), exitPoint, maxLifetime, _explosionPrefab);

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

    // Рисует зону каждого типа своим цветом между стенами (только в окне Scene)
    private void OnDrawGizmos()
    {
        if (_targetTypes == null) return;

        Vector3 origin = Application.isPlaying ? _origin : GetCurrentOrigin();
        Vector3 forward = GetForward();
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        GetWalls(origin, right, out float leftWall, out float rightWall);

        Gizmos.matrix = Matrix4x4.TRS(origin, Quaternion.LookRotation(forward), Vector3.one);
        foreach (TargetType type in _targetTypes)
        {
            Gizmos.color = type.gizmoColor;
            // В локальных осях: x — поперёк, y — высота, z — расстояние от пушки
            Vector3 center = new Vector3((leftWall + rightWall) * 0.5f,
                (type.minHeight + type.maxHeight) * 0.5f,
                (type.minDistance + type.maxDistance) * 0.5f);
            Vector3 size = new Vector3(rightWall - leftWall,
                type.maxHeight - type.minHeight,
                type.maxDistance - type.minDistance);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
