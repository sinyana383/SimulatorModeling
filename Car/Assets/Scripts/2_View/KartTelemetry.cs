using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Телеметрия картинга: скорость, rpm, момент, Fx задней оси, Fy передней оси, v_lat колёс.</summary>
    public sealed class KartTelemetry : MonoBehaviour
    {
        [SerializeField] private KartController _kart;
        [SerializeField] private GateCourse _course;

        private void OnGUI()
        {
            if (_kart == null || _kart.Engine == null) return;

            WheelState[] w = _kart.Wheels;
            float rearFx = w[KartController.RearLeft].Fx + w[KartController.RearRight].Fx;
            float frontFy = w[KartController.FrontLeft].Fy + w[KartController.FrontRight].Fy;
            float speed = _kart.ForwardSpeed;
            KartEngine engine = _kart.Engine;

            string course = _course != null
                ? $"\nКонтрольные точки: {_course.Passed}/{_course.Total}   Время: {_course.Elapsed:0.0} с" +
                  (_course.Finished ? "   <b>КРУГ ПРОЙДЕН</b>" : "")
                : "";

            string redZone = engine.RevLimiterFactor < 1f ? $"   <color=#ff5050>ОГРАНИЧИТЕЛЬ ×{engine.RevLimiterFactor:0.00}</color>" : "";

            HudDrawer.Draw(
                $"Скорость: {speed:0.0} м/с ({speed * 3.6f:0} км/ч)\n" +
                $"Обороты: {engine.CurrentRpm:0} / {engine.MaxRpm:0} об/мин   Момент: {_kart.EngineTorque:0} Н·м{redZone}\n" +
                $"Fx задней оси: {rearFx:0} Н   Fy передней оси: {frontFy:0} Н\n" +
                $"v_lat колёс (ПЛ ПП ЗЛ ЗП): {w[0].VLat:0.0}  {w[1].VLat:0.0}  {w[2].VLat:0.0}  {w[3].VLat:0.0} м/с\n" +
                $"Ручник: {(_kart.HandbrakeActive ? "<b>ВКЛ</b>" : "выкл")}" + course);
        }
    }
}
