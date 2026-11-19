using System.Collections.Generic;
using UnityEngine;

// Зона турбулентности на трассе (коробка-триггер). Ветер зоны добавляется к общему в PlaneWindGroupOne.WindAt
// и действует на каждую поверхность по её точке — так же, как общий ветер (через скорость относительно воздуха).
//
// Три вида (картинка «What is turbulence?»):
//   Mechanical — механическая: поток обтекает горы, за хребтом образуются вихри-роторы и нисходящие потоки;
//   Thermal    — термическая: нагретая земля даёт восходящий столб тёплого воздуха, по краю — опускание;
//   StrongWind — сильный ветер / струйный поток: в ущелье между хребтами поток разгоняется (эффект Вентури).
// Сила порывов по уровню: Light ≈ 1 м/с (самолёт «прыгает» на ~1 м), Moderate ≈ 3 м/с (3–6 м),
// Severe ≈ 7 м/с (до десятков метров).
//
// Модель ветра в точке p в момент t:
//   w(p, t) = k(p) · [ w̄ + w_терм(p) + σ · n(p / L, t) ],
// где w̄ — средний ветер зоны, σ — сила порывов, n — гладкий шум Перлина (|n| ≲ 1), L — размер вихря,
// k(p) — плавное ослабление к краям коробки (без ступеньки на границе: иначе — удар).
// Термик: w_терм = w₀ · (1 − ρ²) · e^(−ρ²), ρ = r / R₀ — расстояние от оси столба. В центре подъём w₀,
// на краю (ρ > 1) слабое опускание: воздух, поднявшийся в столбе, возвращается вниз вокруг него.
// Называется не WindZone: WindZone — готовый компонент Unity для деревьев и частиц
[RequireComponent(typeof(BoxCollider))]
public class PlaneTurbulenceZoneGroupOne : MonoBehaviour
{
    public enum Kind { Mechanical, Thermal, StrongWind }
    public enum Level { Light, Moderate, Severe }

    private static readonly List<PlaneTurbulenceZoneGroupOne> s_all = new List<PlaneTurbulenceZoneGroupOne>();
    public static IReadOnlyList<PlaneTurbulenceZoneGroupOne> All => s_all;

    [SerializeField] private string _title = "Зона турбулентности";
    [SerializeField] private Kind _kind = Kind.Mechanical;
    [SerializeField] private Level _level = Level.Moderate;

    [Header("Ветер зоны")]
    [Tooltip("Средний ветер зоны в осях мира, м/с (у струйного потока — сам поток, у ротора — нисходящий поток).")]
    [SerializeField] private Vector3 _meanWind;
    [Tooltip("Термик: скорость подъёма на оси столба, м/с.")]
    [SerializeField, Min(0f)] private float _thermalCoreSpeed = 5f;
    [Tooltip("Термик: радиус ядра R₀ в долях половины ширины коробки.")]
    [SerializeField, Range(0.2f, 1f)] private float _thermalCoreFraction = 0.6f;

    [Header("Порывы")]
    [Tooltip("Размер вихря L, м: меньше — порывы резче, крылья получают разный ветер (качает по крену).")]
    [SerializeField, Min(1f)] private float _gustScale = 35f;
    [Tooltip("Как быстро «живут» вихри, 1/с.")]
    [SerializeField, Min(0f)] private float _gustRate = 0.35f;
    [Tooltip("Доля коробки у края, где ветер плавно спадает до нуля.")]
    [SerializeField, Range(0.01f, 0.5f)] private float _edgeFraction = 0.15f;

    [Header("Вид")]
    [SerializeField] private ParticleSystem _particles;

    private BoxCollider _box;
    private Vector3 _seed;

    public string Title => _title;
    public Kind ZoneKind => _kind;
    public Level ZoneLevel => _level;

    // σ — сила порывов, м/с
    public float GustSigma => _level switch
    {
        Level.Light => 1f,
        Level.Moderate => 3f,
        _ => 7f,
    };

    public string LevelName => _level switch
    {
        Level.Light => "слабая",
        Level.Moderate => "умеренная",
        _ => "сильная",
    };

    public string KindName => _kind switch
    {
        Kind.Mechanical => "механическая турбулентность",
        Kind.Thermal => "термик (восходящий поток)",
        _ => "сильный ветер",
    };

    private void Awake()
    {
        _box = GetComponent<BoxCollider>();
        _box.isTrigger = true;
        // Разное «зерно» шума у каждой зоны, но одинаковое при каждом запуске (по позиции зоны)
        Vector3 p = transform.position;
        _seed = new Vector3(Frac(p.x * 0.0137f) * 100f, Frac(p.z * 0.0191f) * 100f, Frac(p.y * 0.031f + 0.5f) * 100f);
    }

    private void OnEnable()
    {
        if (_box == null) _box = GetComponent<BoxCollider>();
        if (!s_all.Contains(this)) s_all.Add(this);
    }

    private void OnDisable() => s_all.Remove(this);

    private void Start() => SetupParticles();

    // 0 — вне зоны, 1 — в глубине; у края плавный переход (smoothstep)
    public float Weight(Vector3 worldPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint) - _box.center;
        Vector3 half = _box.size * 0.5f;
        return EdgeWeight(local.x, half.x) * EdgeWeight(local.y, half.y) * EdgeWeight(local.z, half.z);
    }

    public Vector3 WindAt(Vector3 worldPoint, float time)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint) - _box.center;
        Vector3 half = _box.size * 0.5f;
        float k = EdgeWeight(local.x, half.x) * EdgeWeight(local.y, half.y) * EdgeWeight(local.z, half.z);
        if (k <= 0f) return Vector3.zero;

        Vector3 wind = _meanWind;

        if (_kind == Kind.Thermal)
        {
            // Столб по вертикали: расстояние от оси в горизонтальной плоскости коробки
            float r0x = half.x * _thermalCoreFraction;
            float r0z = half.z * _thermalCoreFraction;
            float rho2 = local.x * local.x / (r0x * r0x) + local.z * local.z / (r0z * r0z);
            wind += Vector3.up * (_thermalCoreSpeed * (1f - rho2) * Mathf.Exp(-rho2));
        }

        wind += GustSigma * Noise(worldPoint, time);
        return k * wind;
    }

    // Гладкий трёхмерный шум, каждая компонента в пределах примерно −1…1.
    // Две двумерные «простыни» Перлина в разных плоскостях дают зависимость от всех трёх координат
    private Vector3 Noise(Vector3 p, float time)
    {
        Vector3 q = p / _gustScale;
        float t = time * _gustRate;
        return new Vector3(
            Perlin2(q.x + _seed.x + t, q.z + _seed.y, q.y + _seed.z, q.x - t),
            Perlin2(q.z + _seed.y + t, q.y + _seed.x, q.x + _seed.z, q.z - t),
            Perlin2(q.y + _seed.z + t, q.x + _seed.x, q.z + _seed.y, q.y - t));
    }

    private static float Perlin2(float a, float b, float c, float d)
    {
        // Сумма двух PerlinNoise ∈ [0, 2] → центрируем; множитель 1.8 даёт размах порывов около ±σ·1.5
        return (Mathf.PerlinNoise(a, b) + Mathf.PerlinNoise(c, d) - 1f) * 1.8f;
    }

    private float EdgeWeight(float x, float half)
    {
        float distance = half - Mathf.Abs(x); // расстояние до стенки, > 0 внутри
        if (distance <= 0f) return 0f;
        float ramp = half * 2f * _edgeFraction;
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distance / ramp));
    }

    private static float Frac(float v) => v - Mathf.Floor(v);

    // Частицы показывают ветер зоны: летят со средним ветром, шум частиц — порывы
    private void SetupParticles()
    {
        if (_particles == null) return;

        ParticleSystem.ShapeModule shape = _particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = _box.center;
        shape.scale = _box.size;

        Vector3 visible = _meanWind;
        if (_kind == Kind.Thermal) visible += Vector3.up * (_thermalCoreSpeed * 0.8f);

        ParticleSystem.VelocityOverLifetimeModule velocity = _particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = visible.x;
        velocity.y = visible.y;
        velocity.z = visible.z;

        ParticleSystem.NoiseModule noise = _particles.noise;
        noise.enabled = true;
        noise.strength = GustSigma * 0.6f;
        noise.frequency = 0.08f;
        noise.scrollSpeed = _gustRate;
    }

    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        Gizmos.color = _kind switch
        {
            Kind.Mechanical => new Color(0.75f, 0.75f, 0.75f, 0.9f),
            Kind.Thermal => new Color(1f, 0.55f, 0.2f, 0.9f),
            _ => new Color(0.3f, 0.7f, 1f, 0.9f),
        };
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
        Gizmos.matrix = Matrix4x4.identity;
        Vector3 centre = transform.TransformPoint(box.center);
        Vector3 arrow = _meanWind + (_kind == Kind.Thermal ? Vector3.up * _thermalCoreSpeed : Vector3.zero);
        Gizmos.DrawLine(centre, centre + arrow * 5f);
        Gizmos.DrawSphere(centre + arrow * 5f, 3f);
    }
}
