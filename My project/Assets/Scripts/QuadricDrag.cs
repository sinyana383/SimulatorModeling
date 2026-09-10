using System;
using UnityEngine;

public class QuadricDrag : MonoBehaviour
{
    private float _mass = 1f;
    [SerializeField] private float _radius = 0.1f;                  
    [SerializeField] private float _dragCoefficient = 0.47f;
    [SerializeField] private float _airDensity = 1.225f;        // кг/м^3
    [SerializeField] private Vector3 _wind = Vector3.zero;
    private Rigidbody _rigidbody;
    private float _area;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        Destroy(gameObject, 5.5f);
    }

    private void FixedUpdate()
    {
        Vector3 vRel = _rigidbody.linearVelocity - _wind;
        float speed = vRel.magnitude;
        
        if (speed < 1e-6f) return;
        Vector3 drag = -0.5f * _airDensity * _dragCoefficient * _area * speed * vRel;
        _rigidbody.AddForce(drag, ForceMode.Force);
    }

    public void SetPhysicalParams(float m, float r, float cd, float rho, Vector3 wind, Vector3 initialVelocity)
    {
        _mass = Mathf.Max(0.001f, m);
        _radius = Math.Max(0.001f, r);
        _dragCoefficient = Math.Max(0f, cd);
        _airDensity = Math.Max(0f, rho);
        _wind = wind;

        _rigidbody.mass = _mass;
        _rigidbody.linearDamping = 0f;
        _rigidbody.useGravity = true;
        _rigidbody.linearVelocity = initialVelocity;
        _area = Mathf.PI * _radius * _radius;
    }
}
