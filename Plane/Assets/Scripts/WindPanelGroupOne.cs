using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Панель «Воздух» (Canvas в сцене, слева снизу) — как панель «Ядро и ветер» у пушки и «Воздух» у дрона:
//   галочки «Сопротивление» (вкл), «Ветер» (выкл), «Турбулентность зон» (вкл), «Рули» (видимые щитки);
//   три ползунка — вектор общего ветра по осям мира, м/с (X — вправо, Y — вверх, Z — вдоль полосы).
// Галочки и ползунки собраны в сцене — их видно в режиме редактирования; скрипт во время игры передаёт значения
// в PlaneWindGroupOne. Клавиши G / V / T делают то же самое — галочки просто повторяют состояние
public class WindPanelGroupOne : MonoBehaviour
{
    [SerializeField] private PlaneWindGroupOne _wind;
    [SerializeField] private PlaneControlSurfaceVisualGroupOne _flaps;

    [Header("Галочки")]
    [SerializeField] private Toggle _dragToggle;
    [SerializeField] private Toggle _windToggle;
    [SerializeField] private Toggle _turbulenceToggle;
    [SerializeField] private Toggle _flapsToggle;

    [Header("Ветер, м/с (оси мира)")]
    [SerializeField] private Slider _directionXSlider;
    [SerializeField] private Slider _directionYSlider;
    [SerializeField] private Slider _directionZSlider;
    [SerializeField] private Text _directionXLabel;
    [SerializeField] private Text _directionYLabel;
    [SerializeField] private Text _directionZLabel;
    [SerializeField] private Text _resultLabel;
    [SerializeField] private float _maxWind = 15f;          // м/с, X и Z: от −max до +max (как у пушки)
    [SerializeField] private float _maxVerticalWind = 5f;   // м/с, Y: сильный вертикальный ветер не даст лететь

    private void Start()
    {
        if (_wind == null) return;

        // Начальные значения — из того, что задано в инспекторе у PlaneWindGroupOne
        Vector3 wind = _wind.WindVelocity;
        SetupSlider(_directionXSlider, -_maxWind, _maxWind, wind.x);
        SetupSlider(_directionYSlider, -_maxVerticalWind, _maxVerticalWind, wind.y);
        SetupSlider(_directionZSlider, -_maxWind, _maxWind, wind.z);
        SyncToggles();

        // Игрок щёлкает галочку или двигает ползунок — Unity вызывает функцию с новым значением
        _dragToggle.onValueChanged.AddListener(on => _wind.DragEnabled = on);
        _windToggle.onValueChanged.AddListener(on => _wind.Enabled = on);
        _turbulenceToggle.onValueChanged.AddListener(on => _wind.TurbulenceEnabled = on);
        if (_flapsToggle != null && _flaps != null) _flapsToggle.onValueChanged.AddListener(on => _flaps.Visible = on);
        _directionXSlider.onValueChanged.AddListener(_ => ApplyWind());
        _directionYSlider.onValueChanged.AddListener(_ => ApplyWind());
        _directionZSlider.onValueChanged.AddListener(_ => ApplyWind());
    }

    private static void SetupSlider(Slider slider, float min, float max, float value)
    {
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(value);
    }

    // SetIsOnWithoutNotify — поставить галочку, не вызывая обработчик (G / V / T могли переключить с клавиатуры)
    private void SyncToggles()
    {
        _dragToggle.SetIsOnWithoutNotify(_wind.DragEnabled);
        _windToggle.SetIsOnWithoutNotify(_wind.Enabled);
        _turbulenceToggle.SetIsOnWithoutNotify(_wind.TurbulenceEnabled);
        if (_flapsToggle != null && _flaps != null) _flapsToggle.SetIsOnWithoutNotify(_flaps.Visible);
    }

    private void ApplyWind()
    {
        _wind.WindVelocity = new Vector3(_directionXSlider.value, _directionYSlider.value, _directionZSlider.value);
    }

    private void Update()
    {
        if (_wind == null) return;

        SyncToggles();
        _directionXLabel.text = $"X = {_directionXSlider.value:F1} м/с (вправо)";
        _directionYLabel.text = $"Y = {_directionYSlider.value:F1} м/с (вверх)";
        _directionZLabel.text = $"Z = {_directionZSlider.value:F1} м/с (вдоль полосы)";

        Vector3 v = _wind.Velocity;
        string text = !_wind.Enabled ? "<color=#aaa>общий ветер выключен</color>"
            : $"<color=#6cf>Ветер: ({v.x:F1}, {v.y:F1}, {v.z:F1}) м/с, |w| = {v.magnitude:F1}</color>";
        if (!_wind.DragEnabled) text += "\n<color=#e44>сопротивление выключено</color>";
        _resultLabel.text = text;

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
