using System;
using UnityEngine;

public class CannonController : MonoBehaviour
{
    [SerializeField] private Transform _muzzle;
    [SerializeField] private TrajectoryRenderer _trajectoryRenderer;
    
    [SerializeField] private float _launchSpeed;
    
    private void Awake()
    {
        if (_trajectoryRenderer == null) 
            _trajectoryRenderer = GetComponent<TrajectoryRenderer>();
    }

    private void Update()
    {
        // HandlFireInput();
        UpdateTrajectory();
    }

    private void UpdateTrajectory()
    {
        if (_muzzle == null || _trajectoryRenderer == null) return;

        Vector3 initialVelocity = _muzzle.forward * _launchSpeed;
        _trajectoryRenderer.DrawVacuum(_muzzle.position, initialVelocity);
    }
}
