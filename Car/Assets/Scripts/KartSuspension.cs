using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Демо (занятие 13, вне зачёта): независимая подвеска (пружина + демпфер) и стабилизаторы.
    /// Для работы корпус/коллайдер нужно приподнять на ход подвески, иначе он опирается на землю сам.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class KartSuspension : MonoBehaviour
    {
        [Header("Suspension points")]
        [SerializeField] private Transform _fl;
        [SerializeField] private Transform _fr;
        [SerializeField] private Transform _rl;
        [SerializeField] private Transform _rr;

        [Header("Suspension settings")]
        [SerializeField] private float _restLength = 0.4f;
        [SerializeField] private float _springTravel = 0.2f;
        [SerializeField] private float _springStiffness = 20000f;
        [SerializeField] private float _damperStiffness = 3500f;
        [SerializeField] private float _wheelRadius = 0.3f;

        [Header("Anti-roll bar")]
        [SerializeField] private float _frontAntiRollStiffness = 8000f;
        [SerializeField] private float _rearAntiRollStiffness = 6000f;

        private Rigidbody _rb;
        private float _lastFlCompression;
        private float _lastFrCompression;
        private float _lastRlCompression;
        private float _lastRrCompression;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            SimulateWheel(_fl, ref _lastFlCompression);
            SimulateWheel(_fr, ref _lastFrCompression);
            SimulateWheel(_rl, ref _lastRlCompression);
            SimulateWheel(_rr, ref _lastRrCompression);
            ApplyAntiRollBars();
        }

        private void SimulateWheel(Transform pivot, ref float lastCompression)
        {
            if (pivot == null) return;
            float maxDistance = _restLength + _springTravel + _wheelRadius;

            if (!Physics.Raycast(pivot.position, -pivot.up, out RaycastHit hit, maxDistance))
            {
                lastCompression = 0f;
                return;
            }

            float currentLength = hit.distance - _wheelRadius;
            currentLength = Mathf.Clamp(currentLength, _restLength - _springTravel, _restLength + _springTravel);

            float compression = _restLength - currentLength;
            float springForce = compression * _springStiffness;
            float compressionVelocity = (compression - lastCompression) / Time.fixedDeltaTime;
            float damperForce = compressionVelocity * _damperStiffness;

            lastCompression = compression;

            _rb.AddForceAtPosition(pivot.up * (springForce + damperForce), pivot.position, ForceMode.Force);
        }

        private void ApplyAntiRollBars()
        {
            ApplyAntiRoll(_fl, _fr, _lastFlCompression, _lastFrCompression, _frontAntiRollStiffness);
            ApplyAntiRoll(_rl, _rr, _lastRlCompression, _lastRrCompression, _rearAntiRollStiffness);
        }

        private void ApplyAntiRoll(Transform left, Transform right, float leftCompression, float rightCompression, float stiffness)
        {
            if (left == null || right == null) return;
            float force = (leftCompression - rightCompression) * stiffness;
            _rb.AddForceAtPosition(left.up * force, left.position, ForceMode.Force);
            _rb.AddForceAtPosition(-right.up * force, right.position, ForceMode.Force);
        }
    }
}
