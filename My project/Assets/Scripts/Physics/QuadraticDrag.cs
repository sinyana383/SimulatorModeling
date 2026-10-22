using System;
using UnityEngine;

// Квадратичное сопротивление воздуха для ядра: Fd = -1/2 * rho * Cd * A * |v| * v
// Формула та же, что в TrajectoryRenderer.Draw — если меняешь одну, меняй и вторую,
// иначе превью и реальный полёт разойдутся
[RequireComponent(typeof(Rigidbody))]
public class QuadraticDrag : MonoBehaviour
{
    [SerializeField] private float _lifetime = 20f;

    [Header("Физика воздуха")]
    [SerializeField] private float _mass = 1f;                   // кг
    [SerializeField] private float _radius = 0.1f;               // м
    [SerializeField] private float _dragCoefficient = 0.47f;     // сфера
    [SerializeField] private float _airDensity = 1.225f;         // кг/м^3
    [SerializeField] private Vector3 _wind = Vector3.zero;       // м/c

    private Rigidbody _rigidbody;
    private float _area;
    public float Mass => _mass;
    public float Radius => _radius;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        Destroy(gameObject, _lifetime);
    }

    private void FixedUpdate()
    {
        // Сопротивление зависит от скорости относительно воздуха, а не относительно земли
        Vector3 vRel = _rigidbody.linearVelocity - _wind;
        float speed = vRel.magnitude;

        if (speed < 1e-6f) return;
        Vector3 drag = -0.5f * _airDensity * _dragCoefficient * _area * speed * vRel;
        _rigidbody.AddForce(drag, ForceMode.Force);
    }

    public void SetPhysicalParams(float m, float r, float cd, float rho, Vector3 wind, Vector3 initialVelocity)
    {
        _mass = Mathf.Max(0.001f, m);
        _radius = Math.Max(0.001f, r);
        _dragCoefficient = Math.Max(0f, cd);
        _airDensity = Math.Max(0f, rho);
        _wind = wind;

        // Диаметр сферы-примитива равен 1, поэтому масштаб 2r даёт коллайдеру радиус r
        // (тот же радиус, которым SphereCast в превью проверяет столкновения)
        transform.localScale = Vector3.one * (2f * _radius);

        _rigidbody.mass = _mass;
        _rigidbody.linearDamping = 0f; // встроенное сопротивление Unity выключаем — у нас своё
        _rigidbody.useGravity = true;
        // Быстрое ядро иначе может «перепрыгнуть» тонкий коллайдер между двумя физическими шагами
        _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        _rigidbody.linearVelocity = initialVelocity;
        _area = Mathf.PI * _radius * _radius;
    }
}
