using UnityEngine;

// Прочность и взрыв при ударе о твёрдое тело (земля и склоны каньона; рамки — триггеры, о них не бьёмся).
// Сила удара — скорость сближения по нормали контакта: v⊥ = |v_отн · n|.
// Скольжение вдоль полосы удара не даёт, поэтому обычная посадка безопасна.
//   v⊥ ≤ 5 м/с            — без повреждений;
//   5 < v⊥ < 18 м/с       — урон 12 за каждый м/с сверх 5;
//   v⊥ ≥ 18 м/с или 0 HP  — взрыв.
[RequireComponent(typeof(Rigidbody))]
public class PlaneHealthGroupOne : MonoBehaviour
{
    [SerializeField] private float _maxHealth = 100f;
    [SerializeField] private float _safeSpeed = 5f;
    [SerializeField] private float _fatalSpeed = 18f;
    [SerializeField] private float _damagePerSpeed = 12f;
    [SerializeField] private GameObject _explosionPrefab;
    [Tooltip("Что выключить после взрыва: управление, двигатель, поверхности.")]
    [SerializeField] private Behaviour[] _disableOnCrash;

    private float _health;

    public float Health => _health;
    public float Health01 => _health / _maxHealth;
    public bool Destroyed { get; private set; }

    private void Awake() => _health = _maxHealth;

    private void OnCollisionEnter(Collision collision)
    {
        if (Destroyed) return;

        float impact = 0f;
        for (int i = 0; i < collision.contactCount; i++)
            impact = Mathf.Max(impact, Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(i).normal)));

        if (impact >= _fatalSpeed) _health = 0f;
        else if (impact > _safeSpeed) _health -= (impact - _safeSpeed) * _damagePerSpeed;

        if (_health <= 0f) Explode();
    }

    private void Explode()
    {
        _health = 0f;
        Destroyed = true;
        PlaneExplosionGroupOne.Spawn(_explosionPrefab, transform.position, 2.5f);

        foreach (Behaviour behaviour in _disableOnCrash) behaviour.enabled = false;
        foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = false;
        GetComponent<Rigidbody>().isKinematic = true;
    }
}
