using UnityEngine;

// Зона ветра на трассе: коробка-триггер, внутри которой к общему ветру добавляется свой (windVelocity, мировые оси).
// Дует только через сопротивление воздуха (DroneAirDrag) — без G ветер зоны дрон не сносит, как и общий ветер.
// Внутри зоны всегда летят «пылинки» со скоростью этого ветра — игрок видит, куда сдует, ещё до входа.
// Называется WindArea, а не WindZone: WindZone — уже готовый компонент Unity (для деревьев и частиц)
[RequireComponent(typeof(BoxCollider))]
public class WindArea : MonoBehaviour
{
    [SerializeField] private Vector3 windVelocity = new Vector3(5f, 0f, 0f);   // м/с
    [SerializeField] private ParticleSystem streaks;                            // пылинки внутри зоны
    [SerializeField, Min(0f)] private float ratePerSpeed = 12f;                 // частиц/с на 1 м/с ветра

    public Vector3 WindVelocity => windVelocity;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void Start()
    {
        if (streaks == null) return;

        // Ветер зоны постоянный — скорость и плотность пылинок выставляем один раз
        ParticleSystem.VelocityOverLifetimeModule velocity = streaks.velocityOverLifetime;
        velocity.x = windVelocity.x;
        velocity.y = windVelocity.y;
        velocity.z = windVelocity.z;
        ParticleSystem.EmissionModule emission = streaks.emission;
        emission.rateOverTime = windVelocity.magnitude * ratePerSpeed;
    }

    // Триггер срабатывает от коллайдера дрона; attachedRigidbody — корень Drone, где висит DroneAirDrag
    private void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out DroneAirDrag air))
            air.EnterArea(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out DroneAirDrag air))
            air.ExitArea(this);
    }

    // В режиме редактирования зона видна в Scene: голубая коробка и стрелка ветра
    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        Gizmos.color = new Color(0.3f, 0.7f, 1f, 0.8f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
        Gizmos.matrix = Matrix4x4.identity;
        Vector3 centre = transform.TransformPoint(box.center);
        Gizmos.DrawLine(centre, centre + windVelocity * 0.5f);
        Gizmos.DrawSphere(centre + windVelocity * 0.5f, 0.15f);
    }
}
