using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Панель «Управление» в правом верхнем углу экрана (OnGUI).
    /// Общие клавиши картинга заданы по умолчанию; клавиши конкретной сцены (R, P в заезде) дописываются в Extra.
    /// Окно настроек стоит под этой панелью — см. Bottom. Все панели всегда на экране.
    /// </summary>
    public sealed class ControlsPanel : MonoBehaviour
    {
        [TextArea(3, 10)]
        [SerializeField] private string _keys =
            "W / S — газ / тормоз\n" +
            "A / D — руль\n" +
            "Пробел — ручник (вкл / выкл)\n" +
            "Настройки — окно ниже, тянется мышью";
        [Tooltip("Клавиши, которые есть только в этой сцене.")]
        [TextArea(1, 6)]
        [SerializeField] private string _extra = "";
        [SerializeField] private float _width = 270f;

        /// <summary>Нижний край панели на экране (для окна настроек, которое рисуется под ней).</summary>
        public static float Bottom { get; private set; }

        private void OnGUI()
        {
            string text = "<b>Управление</b>\n" + _keys +
                          (string.IsNullOrEmpty(_extra) ? "" : "\n" + _extra);
            float width = Mathf.Min(_width, Screen.width * 0.45f);
            Rect r = HudDrawer.Draw(text, Screen.width - width - 10f, 10f, width);
            Bottom = r.yMax;
        }

        private void OnDisable() => Bottom = 0f;
    }
}
