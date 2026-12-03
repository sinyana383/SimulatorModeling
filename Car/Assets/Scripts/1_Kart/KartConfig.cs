using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Конфиг картинга. Если назначен в KartController, параметры загружаются из него в Awake.</summary>
    [CreateAssetMenu(fileName = "KartConfig", menuName = "SimulationCourse/Kart Config")]
    public sealed class KartConfig : ScriptableObject
    {
        [Header("Body")]
        public float Mass = 220f;

        [Header("Tyres")]
        public float FrictionCoefficient = 1.0f;     // μ
        public float FrontLateralStiffness = 400f;   // Cα передней оси, Н·с/м
        public float RearLateralStiffness = 500f;    // Cα задней оси, Н·с/м
        public float RollingResistance = 2f;         // Н·с/м на колесо

        [Header("Steering")]
        public float MaxSteerAngle = 30f;

        [Header("Engine")]
        [Tooltip("X = rpm, Y = момент при полном газе (Н·м).")]
        public AnimationCurve TorqueCurve = new AnimationCurve(
            new Keyframe(1000f, 25f),
            new Keyframe(3000f, 38f),
            new Keyframe(5000f, 40f),
            new Keyframe(6500f, 35f),
            new Keyframe(8000f, 15f));
        public float FlywheelInertia = 0.2f;         // J, кг·м²
        public float MaxRpm = 8000f;

        [Header("Drivetrain")]
        public float GearRatio = 12f;
        public float WheelRadius = 0.3f;
    }
}
