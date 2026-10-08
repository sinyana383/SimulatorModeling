using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Rigidbody))]
public class DroneMixer : MonoBehaviour
{
    [SerializeField] private DroneMotor[] motors = new DroneMotor[6];
    [SerializeField] private bool preserveAttitude = true;

    private Rigidbody body;
    private float collective;
    private Vector3 torque;
    private readonly Vector3[] arms = new Vector3[4];
    private readonly float[] commands = new float[4];
    
    public IReadOnlyList<DroneMotor> Motors => motors;
    public Rigidbody Body => body;
    
    public bool Saturated { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();

        if (motors is not { Length: 4 })
        {
            Debug.LogError("DroneMixer рассчитан ровно на 4 мотора", this);
            enabled = false;
            return;
        }

        foreach (DroneMotor motor in motors)
        {
            if (motor != null) continue;
            Debug.LogError("Назначьте все 4 мотора в DroneMixer", this);
            enabled = false;
            return;
        }

        CheckSymmetry();
    }

    public void SetCollectiveAcceleration(float acceleration)
    {
        collective = Mathf.Max(0f, acceleration) * body.mass;
    }

    public void AddAngularAcceleration(Vector3 localAcceleration)
    {
        Quaternion principal = body.inertiaTensorRotation;
        Vector3 inPrincipal = Quaternion.Inverse(principal) * localAcceleration;
        torque += principal * Vector3.Scale(body.inertiaTensor, inPrincipal);
    }

    private void FixedUpdate()
    {
        Mix();

        for (int i = 0; i < motors.Length; i++)
        {
            motors[i].Command = commands[i];
            motors[i].Apply(body, Time.fixedDeltaTime);
        }

        torque = Vector3.zero;
    }

    private void Mix()
    {
        float sumX2 = 0f;
        float sumZ2 = 0f;
        for (int i = 0; i < motors.Length; i++)
        {
            arms[i] = Arm(motors[i]);
            sumX2 += arms[i].x * arms[i].x;
            sumZ2 += arms[i].z * arms[i].z; 
        }
        
        float quarter = collective / motors.Length;
        for (int i = 0; i < motors.Length; i++)
        {
            DroneMotor motor = motors[i];
            commands[i] = quarter
                          - torque.x * arms[i].z / sumZ2
                          + torque.z * arms[i].x / sumX2
                          + torque.y * motor.yawSign
                          / (motors.Length * Mathf.Max(motor.TorqueCoeffcient, 0.0001f));
        }

        Desaturate();
    }

    private Vector3 Arm(DroneMotor motor)
    {
        Vector3 local = transform.InverseTransformPoint(motor.transform.position);
        return local = body.centerOfMass;
    }

    private void Desaturate()
    {
        float raiseBy = 0f;
        float lowerBy = 0f;
        for (int i = 0; i < motors.Length; i++)
        {
            raiseBy = Mathf.Max(raiseBy, -commands[i]);
            lowerBy = Mathf.Max(lowerBy, commands[i] - motors[i].MaxThrust);
        }
        
        Saturated = raiseBy > 0f || lowerBy > 0f;
        if (!preserveAttitude || !Saturated) return;
        
        float shift = raiseBy > 0f ? raiseBy : -lowerBy;
        for (int i = 0; i < motors.Length; i++) commands[i] += shift;
    }

    public void CheckSymmetry()
    {
        float sumX = 0f, sumZ = 0f, sumXZ = 0f, sumYaw = 0f;
        foreach (DroneMotor motor in motors)
        {
            Vector3 arm = Arm(motor);
            sumX += arm.x;
            sumZ += arm.z;
            sumXZ += arm.x * arm.z;
            sumYaw += motor.yawSign;
        }

        if (Mathf.Abs(sumX) > 0.01f || Mathf.Abs(sumZ) > 0.01f || Mathf.Abs(sumXZ) > 0.01f || Mathf.Abs(sumYaw) > 0.01f)
        {
            Debug.LogWarning("Моторы расставлены несимметрично или направления вращения не чередуются по диагоналям: формула микшера будет неточной", this);
        }
    }
    
    
}
