using UnityEngine;

// Показывает ветер: мелкие полупрозрачные «пылинки» в коробке вокруг дрона летят со скоростью ветра.
// Частицы в мировых координатах (Simulation Space = World), поэтому их скорость относительно земли —
// это и есть ветер: дрон, который несёт ветром, летит вместе с ними, а дрон против ветра их обгоняет.
// Скорость берём из DroneAirDrag.CurrentWind каждый кадр — сдвинул ползунок ветра, и пылинки сразу полетели по-новому.
// Объект не дочерний дрону: иначе коробка поворачивалась бы с корпусом
[RequireComponent(typeof(ParticleSystem))]
public class WindParticles : MonoBehaviour
{
    [SerializeField] private DroneAirDrag airDrag;
    [SerializeField] private Transform follow;                 // дрон: коробка с частицами едет за ним
    [SerializeField, Min(0f)] private float ratePerSpeed = 25f; // частиц в секунду на 1 м/с ветра: сильнее ветер — гуще

    private ParticleSystem particles;

    private void Awake()
    {
        particles = GetComponent<ParticleSystem>();
    }

    private void LateUpdate()
    {
        if (airDrag == null || particles == null) return;

        if (follow != null) transform.position = follow.position;

        // Только общий ветер с панели: у зон ветра (WindArea) свои пылинки внутри зоны
        Vector3 wind = airDrag.GlobalWind;

        // Velocity over Lifetime в мировых осях меняет скорость и уже летящих частиц — новый ветер подхватывает все сразу
        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.x = wind.x;
        velocity.y = wind.y;
        velocity.z = wind.z;

        // Нет ветра — новые частицы не рождаются, старые долетают и гаснут (без резкого исчезновения)
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = wind.magnitude * ratePerSpeed;
    }
}
