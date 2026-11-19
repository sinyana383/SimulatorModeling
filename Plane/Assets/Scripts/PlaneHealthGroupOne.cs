using System;
using UnityEngine;

// Прочность самолёта и взрыв при сильном ударе о твёрдое тело (земля, горы, камни, перекладины рамок).
//
// Сила удара — скорость сближения по нормали контакта: v⊥ = |v_отн · n|. Касательная часть (скольжение вдоль
// полосы) удара не даёт — поэтому обычная посадка на колёса безопасна, а удар носом в склон — нет.
//   v⊥ ≤ безопасной (стойки шасси — 4 м/с, фюзеляж — 2 м/с)      → без повреждений;
//   безопасная < v⊥ < смертельной (18 м/с)                         → урон = (v⊥ − v_безоп) · k;
//   v⊥ ≥ смертельной или прочность кончилась                       → взрыв.
// Скольжение брюхом по земле (фюзеляж касается земли на скорости) тоже постепенно ломает самолёт.
// Почему скорость, а не импульс: Unity даёт импульс за шаг, он зависит от частоты физики и от того,
// сколько коллайдеров коснулось; скорость сближения — физически понятная «сила удара» (как скорость касания у пилотов)
[RequireComponent(typeof(Rigidbody))]
public class PlaneHealthGroupOne : MonoBehaviour
{
    [SerializeField, Min(1f)] private float _maxHealth = 100f;

    [Header("Удар")]
    [Tooltip("Коллайдеры колёс: на них можно садиться жёстче, чем на фюзеляж.")]
    [SerializeField] private Collider[] _gear;
    [SerializeField, Min(0f)] private float _gearSafeSpeed = 4f;     // м/с по нормали — нормальная посадка
    [SerializeField, Min(0f)] private float _bodySafeSpeed = 2f;     // м/с — касание фюзеляжем
    [SerializeField, Min(0f)] private float _damagePerSpeed = 12f;   // ед. прочности за каждый м/с сверх безопасной
    [SerializeField, Min(0f)] private float _fatalSpeed = 18f;       // м/с — удар, после которого не выжить
    [Tooltip("Урон в секунду при скольжении фюзеляжем по земле на каждые 10 м/с.")]
    [SerializeField, Min(0f)] private float _scrapeDamagePerSecond = 10f;
    [SerializeField, Min(0f)] private float _graceTime = 1f;          // с после старта: самолёт «садится» на колёса

    [Header("Взрыв (как у мишеней пушки)")]
    [SerializeField] private GameObject _explosionPrefab;
    [SerializeField, Min(0.01f)] private float _explosionScale = 2.5f;
    [SerializeField, Range(0.05f, 2f)] private float _explosionSpeed = 0.6f;
    [Tooltip("Что выключить после взрыва: управление, двигатель, поверхности.")]
    [SerializeField] private Behaviour[] _disableOnCrash;

    private Rigidbody _body;
    private float _health;

    public float Health => _health;
    public float MaxHealth => _maxHealth;
    public float Health01 => _health / _maxHealth;
    public bool Destroyed { get; private set; }
    public float LastImpactSpeed { get; private set; }
    public float LastDamageTime { get; private set; } = -100f;

    public event Action Exploded;

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _health = _maxHealth;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (Destroyed || Time.timeSinceLevelLoad < _graceTime) return;
        if (collision.collider.isTrigger) return;

        float impact = 0f;
        bool gearOnly = true;
        int count = collision.contactCount;
        for (int i = 0; i < count; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            impact = Mathf.Max(impact, Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal)));
            if (!IsGear(contact.thisCollider)) gearOnly = false;
        }

        LastImpactSpeed = impact;
        if (impact >= _fatalSpeed)
        {
            ApplyDamage(_health);
            return;
        }

        float safe = gearOnly ? _gearSafeSpeed : _bodySafeSpeed;
        if (impact > safe) ApplyDamage((impact - safe) * _damagePerSpeed);
    }

    // Фюзеляж трётся о землю на скорости — постепенный урон
    private void OnCollisionStay(Collision collision)
    {
        if (Destroyed || collision.collider.isTrigger) return;

        int count = collision.contactCount;
        for (int i = 0; i < count; i++)
        {
            if (IsGear(collision.GetContact(i).thisCollider)) continue;

            float speed = collision.relativeVelocity.magnitude;
            if (speed > 3f) ApplyDamage(_scrapeDamagePerSecond * speed / 10f * Time.fixedDeltaTime);
            return;
        }
    }

    private bool IsGear(Collider collider)
    {
        foreach (Collider gear in _gear)
            if (gear == collider) return true;
        return false;
    }

    public void ApplyDamage(float amount)
    {
        if (Destroyed || amount <= 0f) return;

        _health = Mathf.Max(0f, _health - amount);
        LastDamageTime = Time.time;
        if (_health <= 0f) Explode();
    }

    private void Explode()
    {
        Destroyed = true;
        PlaneExplosionGroupOne.Spawn(_explosionPrefab, _body.worldCenterOfMass, _explosionScale, _explosionSpeed);

        foreach (Behaviour behaviour in _disableOnCrash)
            if (behaviour != null) behaviour.enabled = false;

        // Обломки не показываем: прячем все меши самолёта и останавливаем тело на месте взрыва
        foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = false;
        _body.linearVelocity = Vector3.zero;
        _body.angularVelocity = Vector3.zero;
        _body.isKinematic = true;

        Exploded?.Invoke();
    }
}
