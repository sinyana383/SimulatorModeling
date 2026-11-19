using UnityEngine;
using UnityEngine.InputSystem;

// Воздух над картой — та же модель, что у пушки (QuadraticDrag) и дрона (DroneAirDrag):
//   • сопротивление воздуха вкл/выкл (по умолчанию ВКЛ) — его читают поверхности (AeroSurface) и фюзеляж (PlaneBodyDrag);
//   • общий ветер — вектор в осях мира, м/с (по умолчанию ВЫКЛ): три ползунка X/Y/Z, как в панели пушки;
//   • зоны турбулентности трассы (PlaneTurbulenceZoneGroupOne) — их ветер складывается с общим (вкл/выкл отдельно).
// Ветер не толкает самолёт отдельной силой: каждая поверхность берёт скорость своей точки ОТНОСИТЕЛЬНО ВОЗДУХА
//   v_отн = v_точки − w(точка),
// и подъёмная сила / сопротивление меняются сами. Двигатель тоже тянет по воздушной скорости.
// Клавиши: G — сопротивление, V — ветер, T — зоны турбулентности (то же самое — галочками на панели «Воздух»)
public class PlaneWindGroupOne : MonoBehaviour
{
    [Header("Сопротивление воздуха")]
    [SerializeField] private bool _dragEnabled = true;

    [Header("Общий ветер (как у пушки: вектор, м/с)")]
    [SerializeField] private bool _enabled;
    [Tooltip("Скорость ветра в осях мира, м/с: X — вправо, Y — вверх, Z — вдоль полосы.")]
    [SerializeField] private Vector3 _windVelocity = new Vector3(5f, 0f, 0f);

    [Header("Зоны трассы")]
    [SerializeField] private bool _turbulenceEnabled = true;

    public bool DragEnabled
    {
        get => _dragEnabled;
        set => _dragEnabled = value;
    }

    // Общий ветер вкл/выкл (имя Enabled оставлено, чтобы не ломать старые ссылки)
    public bool Enabled
    {
        get => _enabled;
        set => _enabled = value;
    }

    public bool TurbulenceEnabled
    {
        get => _turbulenceEnabled;
        set => _turbulenceEnabled = value;
    }

    public Vector3 WindVelocity
    {
        get => _windVelocity;
        set => _windVelocity = value;
    }

    // Общий ветер с панели (без зон), м/с
    public Vector3 Velocity => _enabled ? _windVelocity : Vector3.zero;

    // Полный ветер в точке: общий + все зоны, внутри которых точка. Крылья в 5 м друг от друга получают
    // немного разный ветер — поэтому турбулентность раскачивает самолёт по крену, а не только «сносит»
    public Vector3 WindAt(Vector3 worldPoint)
    {
        Vector3 wind = Velocity;
        if (!_turbulenceEnabled) return wind;

        float time = Time.time;
        foreach (PlaneTurbulenceZoneGroupOne zone in PlaneTurbulenceZoneGroupOne.All)
            wind += zone.WindAt(worldPoint, time);
        return wind;
    }

    // Зона, в которой точка «глубже» всего (для HUD); null — вне зон
    public PlaneTurbulenceZoneGroupOne ZoneAt(Vector3 worldPoint)
    {
        if (!_turbulenceEnabled) return null;

        PlaneTurbulenceZoneGroupOne best = null;
        float bestWeight = 0f;
        foreach (PlaneTurbulenceZoneGroupOne zone in PlaneTurbulenceZoneGroupOne.All)
        {
            float weight = zone.Weight(worldPoint);
            if (weight > bestWeight)
            {
                bestWeight = weight;
                best = zone;
            }
        }
        return best;
    }

    // Нажатия — в Update: в FixedUpdate короткое нажатие можно пропустить
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.gKey.wasPressedThisFrame) _dragEnabled = !_dragEnabled;
        if (keyboard.vKey.wasPressedThisFrame) _enabled = !_enabled;
        if (keyboard.tKey.wasPressedThisFrame) _turbulenceEnabled = !_turbulenceEnabled;
    }

    // Стрелка общего ветра в окне Scene
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.7f, 1f);
        Vector3 from = transform.position;
        Vector3 to = from + _windVelocity * 2f;
        Gizmos.DrawLine(from, to);
        Gizmos.DrawSphere(to, 1f);
    }
}
