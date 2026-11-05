using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Панель «Ветер» (Canvas в сцене, слева снизу): галочка «Ветер», три ползунка направления (вектор в осях мира)
// и ползунок силы, м/с. Галочки и ползунки собраны в сцене — их видно в режиме редактирования;
// скрипт во время игры передаёт значения в PlaneWindGroupOne (как WindPanel у дрона и GameHud у пушки)
public class WindPanelGroupOne : MonoBehaviour
{
    [SerializeField] private PlaneWindGroupOne _wind;
    [SerializeField] private Toggle _windToggle;

    [Header("Направление (оси мира)")]
    [SerializeField] private Slider _directionXSlider;
    [SerializeField] private Slider _directionYSlider;
    [SerializeField] private Slider _directionZSlider;
    [SerializeField] private Text _directionXLabel;
    [SerializeField] private Text _directionYLabel;
    [SerializeField] private Text _directionZLabel;

    [Header("Сила")]
    [SerializeField] private Slider _speedSlider;
    [SerializeField] private Text _speedLabel;
    [SerializeField] private Text _resultLabel;
    [SerializeField] private float _maxSpeed = 15f;          // м/с; ~40% от скорости полёта — уже ощутимо

    private void Start()
    {
        if (_wind == null) return;

        // Начальные значения — из того, что задано в инспекторе у PlaneWindGroupOne
        Vector3 direction = _wind.Direction;
        SetupSlider(_directionXSlider, -1f, 1f, direction.x);
        SetupSlider(_directionYSlider, -1f, 1f, direction.y);
        SetupSlider(_directionZSlider, -1f, 1f, direction.z);
        SetupSlider(_speedSlider, 0f, _maxSpeed, _wind.Speed);
        _windToggle.SetIsOnWithoutNotify(_wind.Enabled);

        // Игрок двигает ползунок — Unity вызывает функцию с новым значением
        _windToggle.onValueChanged.AddListener(on => _wind.Enabled = on);
        _directionXSlider.onValueChanged.AddListener(_ => ApplyWind());
        _directionYSlider.onValueChanged.AddListener(_ => ApplyWind());
        _directionZSlider.onValueChanged.AddListener(_ => ApplyWind());
        _speedSlider.onValueChanged.AddListener(_ => ApplyWind());
    }

    private static void SetupSlider(Slider slider, float min, float max, float value)
    {
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(value);
    }

    private void ApplyWind()
    {
        _wind.Direction = new Vector3(_directionXSlider.value, _directionYSlider.value, _directionZSlider.value);
        _wind.Speed = _speedSlider.value;
    }

    private void Update()
    {
        if (_wind == null) return;

        _directionXLabel.text = $"X = {_directionXSlider.value:F2} (вправо)";
        _directionYLabel.text = $"Y = {_directionYSlider.value:F2} (вверх)";
        _directionZLabel.text = $"Z = {_directionZSlider.value:F2} (вдоль полосы)";
        _speedLabel.text = $"Сила: {_speedSlider.value:F1} м/с";

        // Итоговый вектор — то, что вычитается из скорости каждой поверхности
        Vector3 v = _wind.Velocity;
        _resultLabel.text = !_wind.Enabled ? "<color=#aaa>ветер выключен</color>"
            : _wind.Direction == Vector3.zero ? "<color=#e44>направление (0, 0, 0) — штиль</color>"
            : $"<color=#6cf>Ветер: ({v.x:F1}, {v.y:F1}, {v.z:F1}) м/с</color>";

        ReleaseUiFocus();
    }

    // После клика ползунок остаётся «выбранным», и клавиатура начинает двигать его: A/D и W/S управляли бы
    // ползунком вместо самолёта. Как только кнопка мыши отпущена, снимаем выбор (так же у дрона и пушки)
    private static void ReleaseUiFocus()
    {
        EventSystem eventSystem = EventSystem.current;
        Mouse mouse = Mouse.current;
        if (eventSystem == null || mouse == null) return;

        if (eventSystem.currentSelectedGameObject != null && !mouse.leftButton.isPressed)
            eventSystem.SetSelectedGameObject(null);
    }
}
