using System;
using UnityEngine;

// Видимые рули: руль направления на киле, руль высоты на стабилизаторе, элероны на крыльях.
// ТОЛЬКО картинка. Физику руля считает AeroSurface: отклонение δ ∈ [−1, 1] добавляет к углу атаки
// поверхности δ · authority (как будто профиль повернули). Здесь щиток у задней кромки поворачивается на
// δ · maxAngle — видно, какой руль и куда отклонён (Q/E — руль направления на киле).
// Знак: положительное отклонение = больше подъёмной силы у поверхности = задняя кромка уходит «вниз» относительно
// нормали профиля (у киля нормаль смотрит влево, поэтому кромка руля уходит вправо → хвост влево → нос вправо).
// Галочка «Рули» на панели «Воздух» показывает/прячет щитки
public class PlaneControlSurfaceVisualGroupOne : MonoBehaviour
{
    [Serializable]
    public class Flap
    {
        public AeroSurfaceGroupOne Surface;
        [Tooltip("Шарнир у задней кромки: пустой объект, щиток — его дочерний куб.")]
        public Transform Hinge;
        [Tooltip("Ось шарнира в осях родителя шарнира.")]
        public Vector3 Axis = Vector3.right;
        [Tooltip("+1 или −1: так, чтобы +δ уводило кромку в сторону, противоположную нормали профиля.")]
        public float Sign = 1f;
        [NonSerialized] public Quaternion Rest;
        [NonSerialized] public float Angle;
    }

    [SerializeField] private Flap[] _flaps;
    [SerializeField, Range(0f, 45f)] private float _maxAngle = 25f;  // ° — на сколько видно отклоняется щиток при δ = 1
    [SerializeField, Min(0f)] private float _sharpness = 12f;        // 1/с — плавность движения щитков
    [SerializeField] private bool _visible = true;

    public bool Visible
    {
        get => _visible;
        set
        {
            _visible = value;
            // Самолёт взорван — щитки не возвращаем (их спрятал PlaneHealth вместе с остальными мешами)
            PlaneHealthGroupOne health = GetComponentInParent<PlaneHealthGroupOne>();
            if (health != null && health.Destroyed) return;
            foreach (Flap flap in _flaps)
                foreach (Renderer part in flap.Hinge.GetComponentsInChildren<Renderer>())
                    part.enabled = value;
        }
    }

    private void Awake()
    {
        foreach (Flap flap in _flaps) flap.Rest = flap.Hinge.localRotation;
    }

    private void Start() => Visible = _visible;

    private void LateUpdate()
    {
        float blend = 1f - Mathf.Exp(-_sharpness * Time.deltaTime);
        foreach (Flap flap in _flaps)
        {
            if (flap.Surface == null || flap.Hinge == null) continue;

            float target = flap.Surface.enabled ? flap.Sign * _maxAngle * flap.Surface.Deflection : 0f;
            flap.Angle = Mathf.Lerp(flap.Angle, target, blend);
            flap.Hinge.localRotation = flap.Rest * Quaternion.AngleAxis(flap.Angle, flap.Axis);
        }
    }
}
