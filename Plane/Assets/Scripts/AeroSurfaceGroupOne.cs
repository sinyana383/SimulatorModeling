using System;
using UnityEngine;

public class AeroSurfaceGroupOne : MonoBehaviour
{
    [SerializeField] private Rigidbody _body;

    [Header("Геометрия")] 
    [SerializeField, Min(0f)] private float _area = 8f;

    [Header("Профиль")] 
    [SerializeField] private float _liftSlope = 5f;

    [SerializeField] private float _zeroLiftAoa = -3f;

    [SerializeField] private float _stallAngle = 15f;

    private void Awake()
    {
        if (_body == null)
            _body = GetComponentInParent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        Vector3 position = transform.position;
        Vector3 velocity = _body.GetPointVelocity(position);
        float speed = velocity.magnitude;
        if (speed < 0.5f) return;

        Vector3 flowDir = velocity / speed;
        Vector3 liftAxis = Vector3.Cross(flowDir, transform.right);
        if (liftAxis.sqrMagnitude < 1e-6f) return ;
        liftAxis.Normalize();

        float aoa = AeroMath.AngleOfAttack(transform.InverseTransformDirection(velocity));
        float alpha = aoa - _zeroLiftAoa * Mathf.Deg2Rad;
        
        float cl = AeroMath.LiftCoefficient(alpha, _liftSlope, _stallAngle * Mathf.Deg2Rad, out _);
        float qS = AeroMath.DynamicPressure(speed) * _area;
        _body.AddForceAtPosition(liftAxis * (qS * cl), position, ForceMode.Force);
        
    }
}
