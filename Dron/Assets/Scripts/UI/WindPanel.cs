using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Панель «Воздух» (Canvas в сцене, слева снизу): галочки «Сопротивление» и «Ветер» и три ползунка —
// вектор ветра по осям мира (X — вправо, Y — вверх, Z — вдоль коридора рамок). Сами галочки и ползунки
// собраны в сцене — их видно и в режиме редактирования; скрипт во время игры передаёт их значения в DroneAirDrag.
// Клавиши G / V по-прежнему работают — галочки просто повторяют их состояние
public class WindPanel : MonoBehaviour
{
    [SerializeField] private DroneAirDrag airDrag;

    [Header("Галочки")]
    [SerializeField] private Toggle dragToggle;
    [SerializeField] private Toggle windToggle;

    [Header("Ветер, м/с")]
    [SerializeField] private Slider windXSlider;
    [SerializeField] private Slider windYSlider;
    [SerializeField] private Slider windZSlider;
    [SerializeField] private Text windXLabel;
    [SerializeField] private Text windYLabel;
    [SerializeField] private Text windZLabel;
    [SerializeField] private Text noteLabel;
    [SerializeField] private float maxWind = 10f;          // м/с, ползунки X и Z от -max до +max
    [SerializeField] private float maxVerticalWind = 3f;   // м/с, Y: сильный вертикальный ветер забивает газ (7 м/с²)

    private void Start()
    {
        if (airDrag == null) return;

        // Начальные значения — из того, что задано в Inspector у DroneAirDrag
        Vector3 wind = airDrag.WindVelocity;
        SetupSlider(windXSlider, -maxWind, maxWind, wind.x);
        SetupSlider(windYSlider, -maxVerticalWind, maxVerticalWind, wind.y);
        SetupSlider(windZSlider, -maxWind, maxWind, wind.z);
        dragToggle.SetIsOnWithoutNotify(airDrag.DragEnabled);
        windToggle.SetIsOnWithoutNotify(airDrag.WindEnabled);

        // Подписки из кода: игрок двигает ползунок — Unity вызывает функцию с новым значением
        dragToggle.onValueChanged.AddListener(on => airDrag.DragEnabled = on);
        windToggle.onValueChanged.AddListener(on => airDrag.WindEnabled = on);
        windXSlider.onValueChanged.AddListener(_ => ApplyWind());
        windYSlider.onValueChanged.AddListener(_ => ApplyWind());
        windZSlider.onValueChanged.AddListener(_ => ApplyWind());
    }

    private static void SetupSlider(Slider slider, float min, float max, float value)
    {
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(value);
    }

    private void ApplyWind()
    {
        airDrag.WindVelocity = new Vector3(windXSlider.value, windYSlider.value, windZSlider.value);
    }

    private void Update()
    {
        if (airDrag == null) return;

        // G / V могли переключить режим с клавиатуры — галочки показывают текущее состояние
        dragToggle.SetIsOnWithoutNotify(airDrag.DragEnabled);
        windToggle.SetIsOnWithoutNotify(airDrag.WindEnabled);

        windXLabel.text = $"X = {windXSlider.value:F1} м/с (вправо)";
        windYLabel.text = $"Y = {windYSlider.value:F1} м/с (вверх)";
        windZLabel.text = $"Z = {windZSlider.value:F1} м/с (вдоль коридора)";
        // Ветер давит на дрон только через сопротивление — без него он ни на что не влияет
        Vector3 area = airDrag.AreaWind;
        bool anyWind = airDrag.WindEnabled || area != Vector3.zero;
        string note = anyWind && !airDrag.DragEnabled ? "<color=#e44>без сопротивления ветер не действует</color>" : "";
        // В зоне ветра трассы (WindArea) показываем её ветер — он добавляется к ветру с ползунков
        if (area != Vector3.zero)
            note = $"<color=#6cf>Зона ветра: ({area.x:F1}, {area.y:F1}, {area.z:F1}) м/с</color>" +
                   (note.Length > 0 ? "\n" + note : "");
        noteLabel.text = note;

        ReleaseUiFocus();
    }

    // После клика по галочке/ползунку он остаётся «выбранным», и клавиатура начинает управлять им:
    // W/A/S/D и стрелки двигали бы ползунок, а пробел щёлкал бы галочку вместо газа.
    // Поэтому, как только кнопка мыши отпущена, снимаем выбор (так же сделано в GameHud у пушки)
    private static void ReleaseUiFocus()
    {
        EventSystem eventSystem = EventSystem.current;
        Mouse mouse = Mouse.current;
        if (eventSystem == null || mouse == null) return;

        if (eventSystem.currentSelectedGameObject != null && !mouse.leftButton.isPressed)
            eventSystem.SetSelectedGameObject(null);
    }
}
