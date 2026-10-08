using UnityEngine;

public class DroneMotor : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float maxThrust = 6f;

    [SerializeField] private bool spinsClockwise;

    [SerializeField, Min(0f)] private float torqueCoefficient = 0.05f;

    [SerializeField, Min(0.001f)] private float responseTime = 0.05f;


    [Header("Визуал")] 
    [SerializeField] private Transform propellerVisual;

    [SerializeField, Min(0f)] private float visualDegreesPerNewton = 600f;
    
    public float Command { get; set; }

    public float Thrust { get; private set; }
    public bool Failed { get; set; }
    public float MaxThrust => maxThrust;
    public float TorqueCoeffcient => torqueCoefficient;
    
    public float yawSign => spinsClockwise ? -1 : 1;

    public void Apply(Rigidbody body, float deltaTime)
    {
        float target = Failed ? 0f : Mathf.Clamp(Command, 0f, maxThrust);
        
        float blend = Mathf.Clamp01(deltaTime / responseTime);
        Thrust += (target - Thrust) * blend;

        Vector3 force = transform.up * Thrust;
        body.AddForceAtPosition(force, transform.position, ForceMode.Force);

        Vector3 reaction = transform.up * (yawSign * torqueCoefficient * Thrust);
        body.AddTorque(reaction, ForceMode.Force);
        
        Debug.DrawRay(transform.position, force * 0.1f, Failed ? Color.red : Color.green);
    }

    // Update is called once per frame
    void Update()
    {
        if (propellerVisual == null) return;
        
        float direction = spinsClockwise ? 1f : -1f;
        float step = direction * Thrust * visualDegreesPerNewton * Time.deltaTime;
        propellerVisual.Rotate(Vector3.up, step, Space.Self);
        
    }
}
