using System.Collections.Generic;
using UnityEngine;

// Зона турбулентности (коробка BoxCollider). Три вида с картинки «What is turbulence?»:
//   Mechanical — поток обтекает горы, за хребтом вихри и нисходящий поток;
//   Thermal    — нагретая земля даёт восходящий столб тёплого воздуха;
//   StrongWind — в ущелье между хребтами поток разгоняется.
// Ветер в точке p:  w = k(p) · [ w̄ + w_терм + σ · шум(p / L, t) ]
//   w̄ — средний ветер зоны, σ — сила порывов (1 слабая, 3 умеренная, 7 сильная, м/с),
//   шум Перлина с размером вихря L — поэтому левое и правое крыло получают разный порыв,
//   k(p) — плавное ослабление к стенкам коробки, чтобы на границе не было удара.
// Термик: w_терм = w₀ · (1 − ρ²) · e^(−ρ²), ρ — расстояние от оси столба: в центре подъём,
// по краю слабое опускание.
[RequireComponent(typeof(BoxCollider))]
public class PlaneTurbulenceZoneGroupOne : MonoBehaviour
{
    public enum Kind { Mechanical, Thermal, StrongWind }

    public static readonly List<PlaneTurbulenceZoneGroupOne> All = new List<PlaneTurbulenceZoneGroupOne>();

    [SerializeField] private Kind _kind;
    [SerializeField] private Vector3 _meanWind;               // м/с, оси мира
    [SerializeField] private float _gustSigma = 3f;           // м/с
    [SerializeField] private float _gustScale = 35f;          // м
    [SerializeField] private float _thermalCoreSpeed = 6f;    // м/с

    private BoxCollider _box;

    private void Awake() => _box = GetComponent<BoxCollider>();
    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    public Vector3 WindAt(Vector3 point)
    {
        // Точка в осях коробки, нормированная: −1…1 по каждой оси
        Vector3 p = transform.InverseTransformPoint(point) - _box.center;
        Vector3 n = new Vector3(p.x / (_box.size.x * 0.5f), p.y / (_box.size.y * 0.5f), p.z / (_box.size.z * 0.5f));
        if (Mathf.Abs(n.x) >= 1f || Mathf.Abs(n.y) >= 1f || Mathf.Abs(n.z) >= 1f) return Vector3.zero;

        float k = Edge(n.x) * Edge(n.y) * Edge(n.z);
        Vector3 wind = _meanWind;

        if (_kind == Kind.Thermal)
        {
            float rho2 = (n.x * n.x + n.z * n.z) / 0.36f;   // ядро — 60 % ширины коробки
            wind.y += _thermalCoreSpeed * (1f - rho2) * Mathf.Exp(-rho2);
        }

        float t = Time.time * 0.35f;
        Vector3 q = point / _gustScale;
        Vector3 gust = new Vector3(
            Mathf.PerlinNoise(q.x + t, q.z) - 0.5f,
            Mathf.PerlinNoise(q.z + t, q.y + 10f) - 0.5f,
            Mathf.PerlinNoise(q.y + t, q.x + 20f) - 0.5f) * 3f;

        return k * (wind + _gustSigma * gust);
    }

    // 1 в глубине зоны, плавно до 0 у стенки (последние 15 %)
    private static float Edge(float x) => Mathf.SmoothStep(0f, 1f, (1f - Mathf.Abs(x)) / 0.15f);
}
