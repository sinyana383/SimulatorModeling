using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Простая камера за картингом.</summary>
    public sealed class KartCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 3f, -6f);
        [SerializeField] private float _positionSmoothing = 5f;
        [SerializeField] private float _lookHeight = 0.5f;

        private void LateUpdate()
        {
            if (_target == null) return;

            // Камера следует за курсом корпуса только по рысканью, чтобы не качалась вместе с ним.
            Quaternion yaw = Quaternion.Euler(0f, _target.eulerAngles.y, 0f);
            Vector3 desired = _target.position + yaw * _offset;
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-_positionSmoothing * Time.deltaTime));
            transform.LookAt(_target.position + Vector3.up * _lookHeight);
        }
    }
}
