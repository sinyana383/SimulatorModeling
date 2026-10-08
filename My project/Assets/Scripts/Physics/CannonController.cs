using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class CannonController : MonoBehaviour
{
    [SerializeField] private Transform _muzzle;
    [SerializeField] private TrajectoryRenderer _trajectoryRenderer;
    [SerializeField] private GameObject _projectilePregub;
    
    [SerializeField] private float _launchSpeed;

    [Header("Физика воздуха")] [SerializeField]
    private float _mass = 1f;
    [SerializeField] private float _radius = 0.1f;                  
    [SerializeField] private float _dragCoefficient = 0.47f;
    [SerializeField] private float _airDensity = 1.225f;        // кг/м^3
    [SerializeField] private Vector3 _wind = Vector3.zero;
    
    private void Awake()
    {
        if (_trajectoryRenderer == null) 
            _trajectoryRenderer = GetComponent<TrajectoryRenderer>();
    }

    private void HandleFireInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.spaceKey.wasPressedThisFrame)
            Fire();
    }

    private void Fire()
    {
        if (_projectilePregub == null || _muzzle == null) return;

        Vector3 initialVelocity = _muzzle.forward * _launchSpeed;

        GameObject core = Instantiate(_projectilePregub, _muzzle.position, Quaternion.identity);
        
        QuadricDrag drag = core.GetComponent<QuadricDrag>();
        drag.SetPhysicalParams(_mass, _radius, _dragCoefficient, _airDensity, _wind, initialVelocity);
    }

    private void Update()
    {
        HandleFireInput();
        UpdateTrajectory();
    }

    private void UpdateTrajectory()
    {
        if (_muzzle == null || _trajectoryRenderer == null) return;

        Vector3 initialVelocity = _muzzle.forward * _launchSpeed;
        _trajectoryRenderer.DrawVacuum(_muzzle.position, initialVelocity);
    }
}
