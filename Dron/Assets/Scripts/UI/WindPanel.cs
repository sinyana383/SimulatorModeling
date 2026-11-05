using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Панель «Воздух» (Canvas в сцене, слева снизу): галочки «Сопротивление» и «Ветер», ползунки направления,
// скорости и порывов ветра. Сами галочки и ползунки собраны в сцене — их видно и в режиме редактирования;
// скрипт во время игры передаёт их значения в DroneAirDrag и показывает текущий ветер.
// Клавиши G / V по-прежнему работают — галочки просто повторяют их состояние
public class WindPanel : MonoBehaviour
{
    [SerializeField] private DroneAirDrag airDrag;

    [Header("Галочки")]
    [SerializeField] private Toggle dragToggle;
    [SerializeField] private Toggle windToggle;

    [Header("Ветер")]
    [SerializeField] private Slider directionSlider;   // градусы, куда дует: 0 — вдоль коридора (+Z), 90 — вправо (+X)
    [SerializeField] private Slider speedSlider;       // м/с
    [SerializeField] private Slider gustSlider;        // м/с, сила порывов
    [SerializeField] private Text directionLabel;
    [SerializeField] private Text speedLabel;
    [SerializeField] private Text gustLabel;
    [SerializeField] private Text currentLabel;
    [SerializeField] private float maxSpeed = 10f;
    [SerializeField] private float maxGust = 3f;

    private void Start()
    {
        if (airDrag == null) return;

        // Начальные значения ползунков — из того, что задано в Inspector у DroneAirDrag.
        // Направление считаем по горизонтальной части ветра: Atan2(x, z) — угол от +Z по часовой (вид сверху)
        Vector3 wind = airDrag.WindVelocity;
        Vector3 horizontal = new Vector3(wind.x, 0f, wind.z);
        float direction = Mathf.Atan2(wind.x, wind.z) * Mathf.Rad2Deg;
        if (direction < 0f) direction += 360f;

        SetupSlider(directionSlider, 0f, 360f, direction);
        SetupSlider(speedSlider, 0f, maxSpeed, horizontal.magnitude);
        SetupSlider(gustSlider, 0f, maxGust, airDrag.GustStrength);
        dragToggle.SetIsOnWithoutNotify(airDrag.DragEnabled);
        windToggle.SetIsOnWithoutNotify(airDrag.WindEnabled);

        // Подписки из кода: игрок двигает ползунок — Unity вызывает функцию с новым значением
        dragToggle.onValueChanged.AddListener(on => airDrag.DragEnabled = on);
        windToggle.onValueChanged.AddListener(on => airDrag.WindEnabled = on);
        directionSlider.onValueChanged.AddListener(_ => ApplyWind());
        speedSlider.onValueChanged.AddListener(_ => ApplyWind());
        gustSlider.onValueChanged.AddListener(value => airDrag.GustStrength = value);
    }

    private static void SetupSlider(Slider slider, float min, float max, float value)
    {
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(value);
    }

    // Направление + скорость → вектор ветра. Вертикальную часть (если задана в Inspector) не трогаем
    private void ApplyWind()
    {
        float angle = directionSlider.value * Mathf.Deg2Rad;
        Vector3 horizontal = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * speedSlider.value;
        airDrag.WindVelocity = horizontal + Vector3.up * airDrag.WindVelocity.y;
    }

    private void Update()
    {
        if (airDrag == null) return;

        // G / V могли переключить режим с клавиатуры — галочки показывают текущее состояние
        dragToggle.SetIsOnWithoutNotify(airDrag.DragEnabled);
        windToggle.SetIsOnWithoutNotify(airDrag.WindEnabled);

        directionLabel.text = $"Направление: {directionSlider.value:F0}° ({DirectionName(directionSlider.value)})";
        speedLabel.text = $"Скорость: {speedSlider.value:F1} м/с";
        gustLabel.text = $"Порывы: ±{gustSlider.value:F1} м/с";
        currentLabel.text = BuildCurrent();

        ReleaseUiFocus();
    }

    private string BuildCurrent()
    {
        if (!airDrag.WindEnabled) return "Ветер выключен";

        Vector3 w = airDrag.CurrentWind;
        string current = $"Сейчас: ({w.x:F1}, {w.y:F1}, {w.z:F1}) м/с";
        // Ветер давит на дрон только через сопротивление — без него он ни на что не влияет
        if (!airDrag.DragEnabled) current += "\n<color=#e44>без сопротивления ветер не действует</color>";
        return current;
    }

    // Подпись к углу относительно коридора рамок (он идёт вдоль +Z)
    private static string DirectionName(float degrees)
    {
        string[] names = { "по коридору", "вперёд-вправо", "вправо", "назад-вправо",
                           "навстречу", "назад-влево", "влево", "вперёд-влево" };
        int sector = Mathf.RoundToInt(degrees / 45f) % 8;
        return names[sector];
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
