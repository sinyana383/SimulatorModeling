using System;
using UnityEngine;

// Летающая мишень. Параметры задаёт TargetSpawner через Init
[RequireComponent(typeof(Rigidbody))]
public class Target : MonoBehaviour
{
    // Размер взрыва на каждый метр радиуса шара (у эффекта вспышка около 10 м при масштабе 1)
    [SerializeField] private float _explosionScalePerRadius = 1.6f;
    // Скорость проигрывания взрыва: 1 — как задумал автор эффекта, 0.4 — в 2.5 раза медленнее
    [SerializeField, Range(0.05f, 2f)] private float _explosionSpeed = 0.4f;

    public event Action OnTargetHit;
    public event Action OnTargetDestroyed;

    private Rigidbody _rigidbody;
    private float _mass;
    private float _radius;
    private bool _isHit; // защита от повторного засчитывания: ядро может касаться мишени несколько раз за шаг
    private Vector3 _velocity;       // скорость полёта (у кинематического тела её задаём мы сами)
    private Vector3 _exitPoint;      // точка за дальней стеной тумана
    private Vector3 _exitDirection;  // куда летит шар (горизонтально)
    private GameObject _explosionPrefab;

    public float Mass => _mass;
    public float Radius => _radius;
    public bool IsHit => _isHit;
    public Vector3 Velocity => _velocity;

    public void Init(float mass, float radius, Vector3 velocity, Vector3 exitPoint, float maxLifetime,
        GameObject explosionPrefab)
    {
        // Берём здесь, а не в Awake: Init может вызваться раньше, чем Awake успеет отработать
        _rigidbody = GetComponent<Rigidbody>();
        _mass = mass;
        _radius = radius;
        _velocity = velocity;
        _exitPoint = exitPoint;
        _exitDirection = velocity.normalized;
        _explosionPrefab = explosionPrefab;

        // Диаметр сферы-примитива равен 1, поэтому масштаб 2r даёт коллайдеру радиус r
        transform.localScale = Vector3.one * (2f * _radius);

        // Кинематическое тело: силы, гравитация и удары на него не действуют — ядро не сбивает шар с курса,
        // шары не толкают друг друга. Двигаем его сами в FixedUpdate. Масса хранится (её требует задание),
        // но на движение кинематического тела она не влияет
        _rigidbody.isKinematic = true;
        _rigidbody.useGravity = false; // мишень «летит» — гравитация на неё не действует
        _rigidbody.mass = _mass;
        // Шар движется сам, поэтому для быстрого ядра включаем «предсказывающую» проверку столкновений
        // (Continuous Dynamic у кинематических тел недоступен, Speculative — доступен)
        _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        // Запасной таймер: если что-то пойдёт не так и шар не долетит до точки выхода,
        // он всё равно когда-нибудь исчезнет
        Destroy(gameObject, maxLifetime);
    }

    private void FixedUpdate()
    {
        // MovePosition — правильный способ двигать кинематическое тело: физика знает, откуда и куда оно
        // переместилось за шаг, и корректно считает столкновения с ядром (простое изменение position — телепорт)
        _rigidbody.MovePosition(_rigidbody.position + _velocity * Time.fixedDeltaTime);

        // Проекция на направление полёта: > 0 — шар уже пролетел точку за дальней стеной, его не видно
        if (Vector3.Dot(_rigidbody.position - _exitPoint, _exitDirection) > 0f)
            Destroy(gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_isHit) return;

        // «Столкнулось именно ядро» — у ядра есть QuadraticDrag. Земля, другие мишени и т.п. не считаются
        if (collision.collider.GetComponent<QuadraticDrag>() == null) return;

        _isHit = true;
        OnTargetHit?.Invoke();

        Explode();
        // Destroy срабатывает в конце кадра — поэтому и нужен флаг _isHit выше
        Destroy(gameObject);
    }

    private void Explode()
    {
        if (_explosionPrefab == null) return;

        GameObject explosion = Instantiate(_explosionPrefab, transform.position, Quaternion.identity);
        // У частиц эффекта scalingMode = Hierarchy, поэтому масштаб объекта увеличивает весь взрыв
        explosion.transform.localScale = Vector3.one * (_radius * _explosionScalePerRadius);

        // Замедляем ВСЕ системы частиц эффекта (их там около 20). simulationSpeed — множитель времени
        // для частиц: 0.4 значит, что за 1 секунду частицы проживут только 0.4 секунды своей жизни
        float duration = 0f;
        foreach (ParticleSystem particles in explosion.GetComponentsInChildren<ParticleSystem>())
        {
            ParticleSystem.MainModule main = particles.main;
            main.simulationSpeed = _explosionSpeed;
            // Сколько живёт эффект: самая долгая система = её длительность + время жизни частицы
            duration = Mathf.Max(duration, main.duration + main.startLifetime.constantMax);
        }

        // Эффект идёт медленнее — значит и живёт дольше во столько же раз
        Destroy(explosion, duration / _explosionSpeed);
    }

    private void OnDestroy()
    {
        OnTargetDestroyed?.Invoke();
    }
}
