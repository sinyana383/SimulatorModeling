using UnityEngine;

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
        _previousPosition = transform.position;
    }

    private void ApplyForce(Vector3 force, Color color, string name)
    {
        _netForce += force;
        _visualizer.AddForce(force, color, name);
    }
}
