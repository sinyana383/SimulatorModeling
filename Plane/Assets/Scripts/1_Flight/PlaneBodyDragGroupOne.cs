using UnityEngine;

// Сопротивление фюзеляжа — та же формула, что у ядра в пушке (QuadraticDrag):
//   F = −½ · ρ · Cd · A · |v_отн| · v_отн,   v_отн = v − w
// A — площадь корпуса поперёк потока: лоб 1 м², бок и брюхо по 4,9 м² (как у дрона).
// Крылья и оперение своё сопротивление считают сами в AeroSurface.
[RequireComponent(typeof(Rigidbody))]
public class PlaneBodyDragGroupOne : MonoBehaviour
{
    [SerializeField] private PlaneWindGroupOne _air;
    [SerializeField] private float _dragCoefficient = 0.25f;
    [SerializeField] private Vector3 _faceArea = new Vector3(4.9f, 4.9f, 1.0f); // м²: бок, верх, лоб

    private Rigidbody _body;

    private void Awake() => _body = GetComponent<Rigidbody>();

    private void FixedUpdate()
    {
        if (!_air.DragEnabled) return;

        Vector3 v = _body.linearVelocity - _air.WindAt(transform.position);
        if (v.sqrMagnitude < 1e-6f) return;

        Vector3 dir = transform.InverseTransformDirection(v.normalized);
        float area = _faceArea.x * Mathf.Abs(dir.x) + _faceArea.y * Mathf.Abs(dir.y) + _faceArea.z * Mathf.Abs(dir.z);

        _body.AddForce(-0.5f * AeroMath.AirDensity * _dragCoefficient * area * v.magnitude * v);
    }
}
