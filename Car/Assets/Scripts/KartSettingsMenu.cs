using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    /// <summary>
    /// Меню настроек картинга (необязательная часть задания): ползунки μ, Cα передней/задней оси,
    /// maxSteerAngle, maxRpm, J, передаточного числа и радиуса колеса. Открывается клавишей Tab.
    /// </summary>
    public sealed class KartSettingsMenu : MonoBehaviour
    {
        [SerializeField] private KartController _kart;
        [SerializeField] private bool _visible;

        private Rect _window = new Rect(0f, 0f, 380f, 470f);

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
                _visible = !_visible;
        }

        private void OnGUI()
        {
            if (_kart == null) return;

            if (!_visible)
            {
                GUI.Label(new Rect(Screen.width - 230f, 10f, 220f, 22f), "Tab — настройки картинга");
                return;
            }

            _window.x = Screen.width - _window.width - 10f;
            _window.y = 10f;
            _window = GUI.Window(42, _window, DrawWindow, "Настройки картинга (Tab)");
        }

        private void DrawWindow(int id)
        {
            KartEngine engine = _kart.Engine;
            GUILayout.Space(4f);

            _kart.FrictionCoefficient = Slider("μ (коэфф. трения)", _kart.FrictionCoefficient, 0.1f, 2f, "0.00");
            _kart.FrontLateralStiffness = Slider("Cα передней оси, Н·с/м", _kart.FrontLateralStiffness, 0f, 2000f, "0");
            _kart.RearLateralStiffness = Slider("Cα задней оси, Н·с/м", _kart.RearLateralStiffness, 0f, 2000f, "0");
            _kart.MaxSteerAngle = Slider("Max Steer Angle, °", _kart.MaxSteerAngle, 5f, 45f, "0");
            if (engine != null)
            {
                float maxRpm = Slider("Max Rpm", engine.MaxRpm, 4000f, 12000f, "0");
                if (!Mathf.Approximately(maxRpm, engine.MaxRpm)) engine.SetMaxRpm(maxRpm);
                engine.FlywheelInertia = Slider("J маховика, кг·м²", engine.FlywheelInertia, 0.02f, 2f, "0.00");
            }
            _kart.GearRatio = Slider("Передаточное число", _kart.GearRatio, 4f, 20f, "0.0");
            _kart.WheelRadius = Slider("Радиус колеса, м", _kart.WheelRadius, 0.15f, 0.5f, "0.00");

            GUILayout.Space(6f);
            float vmax = engine != null ? engine.MaxRpm * 2f * Mathf.PI * _kart.WheelRadius / (60f * _kart.GearRatio) : 0f;
            GUILayout.Label($"Расчётный потолок скорости: {vmax:0.0} м/с ({vmax * 3.6f:0} км/ч)");
        }

        private static float Slider(string label, float value, float min, float max, string format)
        {
            GUILayout.Label($"{label}: {value.ToString(format)}");
            return GUILayout.HorizontalSlider(value, min, max);
        }
    }
}
