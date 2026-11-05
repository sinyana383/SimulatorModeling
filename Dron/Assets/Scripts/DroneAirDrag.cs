using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


// F = -1/2 * rho * Cd * A * |v_отн| * v_отн,  v_отн = v - ветер
[RequireComponent(typeof(Rigidbody))]
public class DroneAirDrag : MonoBehaviour
{
    [Header("Сопротивление воздуха")]
    [SerializeField] private bool drag = true;
    [SerializeField, Min(0f)] private float airDensity = 1.225f;
    [SerializeField, Min(0f)] private float dragCoefficient = 1f;    // плоский корпус-коробка
    // Площади граней корпуса в его осях, м^2: по X и Z — бок 0.6 × 0.15, по Y — верх 0.6 × 0.6 (как BoxCollider)
    [SerializeField] private Vector3 faceArea = new Vector3(0.09f, 0.36f, 0.09f);

    [Header("Ветер")]
    [SerializeField] private bool wind = false;
    [SerializeField] private Vector3 windVelocity = new Vector3(4f, 0f, 0f);  // м/с, по умолчанию боковой (поперёк коридора)

    private Rigidbody body;

    private readonly List<WindArea> areas = new List<WindArea>();


    public bool DragEnabled { get => drag; set => drag = value; }
    public bool WindEnabled { get => wind; set => wind = value; }
    public Vector3 WindVelocity { get => windVelocity; set => windVelocity = value; }
    public Vector3 GlobalWind => wind ? windVelocity : Vector3.zero;
    public Vector3 AreaWind { get; private set; }                       
    public Vector3 CurrentWind { get; private set; }                    // полный ветер = GlobalWind + AreaWind
    public Vector3 DragForce { get; private set; }

    public void EnterArea(WindArea area)
    {
        if (!areas.Contains(area)) areas.Add(area);
    }

    public void ExitArea(WindArea area)
    {
        areas.Remove(area);
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        
        body.linearDamping = 0f;
    }
    
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.gKey.wasPressedThisFrame) drag = !drag;
        if (keyboard.vKey.wasPressedThisFrame) wind = !wind;
    }

    private void FixedUpdate()
    {
       
        Vector3 areaWind = Vector3.zero;
        foreach (WindArea area in areas) areaWind += area.WindVelocity;
        AreaWind = areaWind;
        CurrentWind = GlobalWind + areaWind;
        DragForce = drag ? ComputeDrag(body.linearVelocity - CurrentWind) : Vector3.zero;

        
        if (drag) body.AddForce(DragForce, ForceMode.Force);
    }

    private Vector3 ComputeDrag(Vector3 relativeVelocity)
    {
        float speed = relativeVelocity.magnitude;
        if (speed < 1e-6f) return Vector3.zero;
        
        Vector3 local = transform.InverseTransformDirection(relativeVelocity / speed);
        float area = faceArea.x * Mathf.Abs(local.x)
                     + faceArea.y * Mathf.Abs(local.y)
                     + faceArea.z * Mathf.Abs(local.z);

        return -0.5f * airDensity * dragCoefficient * area * speed * relativeVelocity;
    }
}
