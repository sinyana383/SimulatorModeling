using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class TrajectoryRenderer : MonoBehaviour
{
    [Header("Отрисовка")]
    [SerializeField] private int _pointCount = 30; // 30 точек покрывают 3 сек полета
    [SerializeField] private float _timeStep = 0.1f;
    [SerializeField] private float _widthLine = 0.2f;
    
    private LineRenderer _line;

    private void Awake()
    {
        _line = GetComponent<LineRenderer>();
        
        _line.useWorldSpace = true;
        _line.startWidth = _widthLine;
    }

    public void DrawVacuum(Vector3 startPos, Vector3 startVelocity)
    {
        if (_pointCount < 2) _pointCount = 2;
        _line.positionCount = _pointCount;

        for (int i = 0; i < _pointCount; i++)
        {
            float t = i*_timeStep;
            
            // x = x0 + v0t + 1/2*a*t^2
            Vector3 position = startPos + t * startVelocity + Physics.gravity * (0.5f * (t * t));
            
            _line.SetPosition(i, position);
        }
    }
}
