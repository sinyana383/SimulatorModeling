using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Прочность картинга и взрыв (по образцу PlaneHealthGroupOne из проекта Plane).
    /// Сила удара — скорость сближения по нормали контакта: v⊥ = |v_отн · n|.
    /// Езда по дороге и мягкие приземления удара почти не дают, а падение с эстакады — даёт:
    /// свободное падение с высоты h разгоняет до v = √(2gh), то есть 9 м/с — это примерно 4 м.
    ///   v⊥ ≤ safeSpeed              — без повреждений;
    ///   safeSpeed &lt; v⊥ &lt; fatalSpeed — урон damagePerSpeed за каждый м/с сверх safeSpeed;
    ///   v⊥ ≥ fatalSpeed или 0 HP     — взрыв.
    /// Если картинг улетел ниже fallLimitY (за край мира) — тоже взрыв.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class KartCrash : MonoBehaviour
    {
        [SerializeField] private float _maxHealth = 100f;
        [SerializeField] private float _safeSpeed = 5f;
        [SerializeField] private float _fatalSpeed = 9f;
        [SerializeField] private float _damagePerSpeed = 20f;
        [SerializeField] private float _fallLimitY = -20f;
        [SerializeField] private GameObject _explosionPrefab;
        [SerializeField] private float _explosionScale = 1.5f;
        [Tooltip("Что выключить после взрыва: управление, двигатель.")]
        [SerializeField] private Behaviour[] _disableOnCrash;

        private Rigidbody _rb;
        private float _health;

        public float Health01 => _health / _maxHealth;
        public bool Destroyed { get; private set; }
        public float LastImpact { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _health = _maxHealth;
        }

        private void FixedUpdate()
        {
            if (!Destroyed && _rb.position.y < _fallLimitY) Explode();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Destroyed) return;

            // Полотно трассы (дорога, площадка): считаем только контакты сверху — приземление.
            // Боковой контакт с ним — это стык двух поверхностей, а не удар
            bool trackSurface = collision.collider.GetComponentInParent<RaceSurface>() != null;
            float impact = 0f;
            for (int i = 0; i < collision.contactCount; i++)
            {
                Vector3 normal = collision.GetContact(i).normal;
                if (trackSurface && Mathf.Abs(normal.y) < 0.5f) continue;
                impact = Mathf.Max(impact, Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal)));
            }
            LastImpact = impact;

            if (impact >= _fatalSpeed) _health = 0f;
            else if (impact > _safeSpeed) _health -= (impact - _safeSpeed) * _damagePerSpeed;

            if (_health <= 0f) Explode();
        }

        public void Explode()
        {
            if (Destroyed) return;
            _health = 0f;
            Destroyed = true;
            RaceExplosion.Spawn(_explosionPrefab, transform.position, _explosionScale);

            foreach (Behaviour behaviour in _disableOnCrash)
                if (behaviour != null) behaviour.enabled = false;
            foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = false;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.isKinematic = true;
        }
    }
}
