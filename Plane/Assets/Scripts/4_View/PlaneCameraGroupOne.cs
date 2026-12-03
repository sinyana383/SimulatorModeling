using UnityEngine;
using UnityEngine.InputSystem;

// Камера, которая следует за самолётом: сзади и чуть выше, без крена (горизонт не заваливается).
// C — вид из кабины: камера стоит в кабине и поворачивается вместе с корпусом
public class PlaneCameraGroupOne : MonoBehaviour
{
    [SerializeField] private Transform _target;

    [Header("Вид сзади")]
    [SerializeField] private float _distance = 14f;     // м за хвостом
    [SerializeField] private float _height = 4f;        // м над самолётом
    [SerializeField] private float _lookAhead = 6f;     // м перед носом — точка, куда смотрит камера
    [SerializeField] private float _followSharpness = 5f; // 1/с, чем больше — тем жёстче привязка

    [Header("Кабина (C)")]
    [SerializeField] private Transform _cockpitAnchor;  // пустой объект в кабине

    private bool _cockpit;

    private void LateUpdate()
    {
        if (_target == null) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.cKey.wasPressedThisFrame && _cockpitAnchor != null)
            _cockpit = !_cockpit;

        // LateUpdate идёт после интерполяции Rigidbody, поэтому позиция самолёта плавная, без дрожания
        if (_cockpit)
        {
            transform.SetPositionAndRotation(_cockpitAnchor.position, _cockpitAnchor.rotation);
            return;
        }

        transform.position = Vector3.Lerp(transform.position, DesiredPosition(),
            1f - Mathf.Exp(-_followSharpness * Time.deltaTime));
        transform.rotation = Quaternion.LookRotation(_target.position + _target.forward * _lookAhead - transform.position, Vector3.up);
    }

    // Куда встать: позади по курсу самолёта. Берём только горизонтальную часть носа, иначе при крутом
    // наборе или пикировании камера оказывается под самолётом или над ним
    private Vector3 DesiredPosition()
    {
        Vector3 back = Vector3.ProjectOnPlane(-_target.forward, Vector3.up);
        if (back.sqrMagnitude < 1e-4f) back = -transform.forward; // нос вертикально — оставляем прежнее направление
        back.Normalize();
        return _target.position + back * _distance + Vector3.up * _height;
    }

    // Чтобы камера и в Edit-режиме стояла там же, где будет в игре (вызывается из инспектора: ⋮ → Snap)
    [ContextMenu("Snap To Target")]
    private void SnapToTarget()
    {
        if (_target == null) return;
        transform.position = DesiredPosition();
        transform.rotation = Quaternion.LookRotation(_target.position + _target.forward * _lookAhead - transform.position, Vector3.up);
    }
}
