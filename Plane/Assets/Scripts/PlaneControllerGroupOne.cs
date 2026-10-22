using UnityEngine;
using UnityEngine.Serialization;

public class PlaneControllerGroupOne : MonoBehaviour
{
    [SerializeField] private Rigidbody _body;
    [FormerlySerializedAs("_centerOfmass")] [SerializeField] private Vector3 _centerOfMass = Vector3.zero;
    [SerializeField] private Vector3 _inertiaTensor = new(2000f, 2500f, 1500f);

    private void Awake()
    {
        if (_body == null)
            _body = GetComponent<Rigidbody>();
        
        _body.centerOfMass = _centerOfMass;
        _body.inertiaTensor = _inertiaTensor;
        _body.inertiaTensorRotation = Quaternion.identity;

        _body.linearVelocity = Vector3.forward * 45f;
    }
}
