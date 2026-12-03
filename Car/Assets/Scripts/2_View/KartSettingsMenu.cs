using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Меню настроек картинга (необязательная часть задания): ползунки μ, Cα передней/задней оси,
    /// угла руля, maxRpm, J маховика, передаточного числа и радиуса колеса. Значения меняются сразу, во время езды.
    /// Окно всегда на экране; его можно перетащить мышью за заголовок. Описание каждого ползунка — в CarTheory.md.
    /// </summary>
    public sealed class KartSettingsMenu : MonoBehaviour
    {
        [SerializeField] private KartController _kart;
        [SerializeField] private float _width = 290f;

        private Rect _window;
        private bool _placed;

        private void OnGUI()
        {
            if (_kart == null) return;

            // Первый раз ставим окно справа, под панелью «Управление»; дальше его двигает пользователь.
            // Ставим на событии Layout — IMGUI требует, чтобы окно было и в Layout, и в Repaint одного кадра
            if (!_placed)
            {
                if (Event.current.type != EventType.Layout) return;
                float top = ControlsPanel.Bottom > 0f ? ControlsPanel.Bottom + 10f : 170f;
                _window = new Rect(Screen.width - _width - 10f, top, _width, 10f);
                _placed = true;
            }

            _window = GUILayout.Window(42, _window, DrawWindow, "Настройки картинга (перетащи за заголовок)",
                GUILayout.Width(_width));

            // Не даём утащить окно за край экрана
            _window.x = Mathf.Clamp(_window.x, 0f, Mathf.Max(0f, Screen.width - _window.width));
            _window.y = Mathf.Clamp(_window.y, 0f, Mathf.Max(0f, Screen.height - 24f));
        }

        private void DrawWindow(int id)
        {
            KartEngine engine = _kart.Engine;

            _kart.FrictionCoefficient = Slider("μ (коэффициент трения)", _kart.FrictionCoefficient, 0.1f, 2f, "0.00");
            _kart.FrontLateralStiffness = Slider("Cα передней оси, Н·с/м", _kart.FrontLateralStiffness, 0f, 2000f, "0");
            _kart.RearLateralStiffness = Slider("Cα задней оси, Н·с/м", _kart.RearLateralStiffness, 0f, 2000f, "0");
            _kart.MaxSteerAngle = Slider("Макс. угол поворота колёс, °", _kart.MaxSteerAngle, 5f, 45f, "0");
            if (engine != null)
            {
                float maxRpm = Slider("Макс. обороты, об/мин", engine.MaxRpm, 4000f, 12000f, "0");
                if (!Mathf.Approximately(maxRpm, engine.MaxRpm)) engine.SetMaxRpm(maxRpm);
                engine.FlywheelInertia = Slider("J маховика, кг·м²", engine.FlywheelInertia, 0.02f, 2f, "0.00");
            }
            _kart.GearRatio = Slider("Передаточное число", _kart.GearRatio, 4f, 20f, "0.0");
            _kart.WheelRadius = Slider("Радиус колеса, м", _kart.WheelRadius, 0.15f, 0.5f, "0.00");

            float vmax = engine != null ? engine.MaxRpm * 2f * Mathf.PI * _kart.WheelRadius / (60f * _kart.GearRatio) : 0f;
            GUILayout.Label($"Расчётный потолок скорости: {vmax:0.0} м/с ({vmax * 3.6f:0} км/ч)");

            GUI.DragWindow();   // окно тянется мышью за любое свободное место
        }

        private static float Slider(string label, float value, float min, float max, string format)
        {
            GUILayout.Label($"{label}: {value.ToString(format)}");
            return GUILayout.HorizontalSlider(value, min, max);
        }
    }
}
