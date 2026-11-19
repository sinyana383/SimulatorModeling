using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Демо (занятие 13, вне зачёта): сопротивление воздуха, антикрыло, граунд-эффект.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class KartAero : MonoBehaviour
    {
        [Header("Aero drag")]
        [SerializeField] private float _airDensity = 1.225f;
        [SerializeField] private float _dragCoefficient = 0.9f;   // Cx
        [SerializeField] private float _frontalArea = 0.6f;       // A, м²

        [Header("Rear wing")]
        [SerializeField] private Transform _rearWing;
        [SerializeField] private float _wingArea = 0.4f;                 // м²
        [SerializeField] private float _liftCoefficientSlope = 0.05f;    // k, на градус
        [SerializeField] private float _wingAngleDeg = 10f;              // угол атаки
        [SerializeField] private float _wingDragRatio = 0f;              // доля прижима, уходящая в сопротивление

        [Header("Ground effect")]
        [SerializeField] private float _groundEffectStrength = 300f;   // Cge
        [SerializeField] private float _groundRayLength = 1.0f;
        [SerializeField] private float _groundRayOffset = 0.3f;

        private Rigidbody _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            ApplyDrag();
            ApplyWingDownforce();
            ApplyGroundEffect();
        }

        private void ApplyDrag()
        {
            Vector3 velocity = _rb.linearVelocity;
            float speed = velocity.magnitude;
            if (speed < 0.01f) return;

            float dragForce = 0.5f * _airDensity * _dragCoefficient * _frontalArea * speed * speed;
            _rb.AddForce(-velocity.normalized * dragForce, ForceMode.Force);
        }

        private void ApplyWingDownforce()
        {
            if (_rearWing == null) return;

            float speed = _rb.linearVelocity.magnitude;
            if (speed < 0.01f) return;

            float cl = _liftCoefficientSlope * _wingAngleDeg;
            float downforce = 0.5f * _airDensity * cl * _wingArea * speed * speed;

            _rb.AddForceAtPosition(-transform.up * downforce, _rearWing.position, ForceMode.Force);
            if (_wingDragRatio > 0f)
                _rb.AddForce(-_rb.linearVelocity.normalized * downforce * _wingDragRatio, ForceMode.Force);
        }

        private void ApplyGroundEffect()
        {
            Vector3 origin = transform.position + transform.up * _groundRayOffset;
            if (!Physics.Raycast(origin, -transform.up, out RaycastHit hit, _groundRayLength + _groundRayOffset)) return;

            float height = Mathf.Max(hit.distance - _groundRayOffset, 0.01f);
            _rb.AddForce(-transform.up * (_groundEffectStrength / height), ForceMode.Force);
        }
    }
}
