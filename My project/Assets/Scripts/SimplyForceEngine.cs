using System;
using UnityEngine;

[RequireComponent (typeof(ForceVisualizer))]
public class SimplyForceEngine : MonoBehaviour
{
    [Header("Физические параметры")] [SerializeField]
    private float _mass = 1.0f;
    [SerializeField] private Vector3 _velocity;
    [SerializeField] private bool _useGravity = true;
    [SerializeField] private float _dragCoefficient = 0.1f;
    
    [Header("Постоянные силы")]
    [SerializeField] private Vector3 _windForce = new Vector3(5f, 0.0f, 0.0f);
    [SerializeField] private Vector3 _magnetForce = new Vector3(0, 3, 0);
    
    private Vector3 _netForce;
    private ForceVisualizer _visualizer;
    private Vector3 _previousPosition;
    
    public enum  IntegrationMethod {Euler, Verlet}
    public IntegrationMethod Method = IntegrationMethod.Euler;

    private void Start()
    {
        _visualizer = GetComponent<ForceVisualizer>();
        float dt = Time.fixedDeltaTime;

        _previousPosition =
            transform.position - _velocity * dt;
    }

    private void ApplyForce(Vector3 force, Color color, string name)
    {
        _netForce += force;
        _visualizer.AddForce(force, color, name);
    }

    private void FixedUpdate() // 50 раз в сек независимо от fps
    {
        _netForce = Vector3.zero;
        _visualizer.Forces.Clear();

        if (_useGravity)
        {
            Vector3 gravity = Vector3.down * (9.81f * _mass);
            ApplyForce(gravity, Color.green, "Gravity");
        }
        
        //сопротивление воздуха Fd=-k*|v|*|v|
        if (_velocity.magnitude > 0.01f)
        {
            Vector3 drag =-_velocity.normalized * 
                          (_dragCoefficient * _velocity.sqrMagnitude); // квадратичная зависимость
            
            ApplyForce(drag, Color.red, "Drag");
        }
        
        ApplyForce(_windForce, Color.blue, "Wind");
        ApplyForce(_magnetForce, Color.yellow, "Magnet");

        Vector3 acceleration = _netForce / _mass;   //второй закон Ньютона
        MethodIntegration(acceleration);
        
        _visualizer.AddForce(_netForce, Color.cyan, "NetForce");
    }
    
    // m*(d^x/dt^2) = F(x,v,t)
    // Верле и Эйлер методы интегрирования
    private void MethodIntegration(Vector3 acceleration)
    {
        switch (Method)
        {
            case IntegrationMethod.Euler:
                _velocity += acceleration * Time.fixedDeltaTime;  // с помощью fixedDeltaTime мы находим первообразную??
                transform.position += _velocity * Time.fixedDeltaTime;
                break;
            case IntegrationMethod.Verlet:
                float dt = Time.fixedDeltaTime;

                Vector3 currentPosition = transform.position;

                Vector3 newPosition =
                    2f * currentPosition
                    - _previousPosition
                    + acceleration * dt * dt;

                _velocity = (newPosition - currentPosition) / dt;

                _previousPosition = currentPosition;
                transform.position = newPosition;
                
                break;
        }
    }
}
