using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Интерфейс поверх игры (Canvas в сцене): счёт слева сверху, управление справа сверху,
// панель «Ядро и ветер» слева снизу. Сами панели, галочка и ползунки собраны в сцене — их видно и в режиме
// редактирования. Скрипт во время игры обновляет числа и передаёт значения ползунков в пушку и в рендерер.
// Текст управления не меняется — он написан прямо в сцене
public class GameHud : MonoBehaviour
{
    [SerializeField] private CannonController _cannon;
    [SerializeField] private TargetSpawner _spawner;
    [SerializeField] private TrajectoryRenderer _trajectory;

    [Header("Счёт")]
    [SerializeField] private TMP_Text _scoreText;

    [Header("Ядро")]
    [SerializeField] private Toggle _randomToggle;
    [SerializeField] private Slider _massSlider;
    [SerializeField] private Slider _radiusSlider;
    [SerializeField] private TMP_Text _massLabel;
    [SerializeField] private TMP_Text _radiusLabel;
    [SerializeField] private TMP_Text _rangeLabel;
    // Ручные диапазоны шире случайных (2–6 кг, 0.1–0.2 м), чтобы можно было, например, удвоить радиус
    [SerializeField] private float _minMass = 1f;
    [SerializeField] private float _maxMass = 10f;
    [SerializeField] private float _minRadius = 0.05f;
    [SerializeField] private float _maxRadius = 0.4f;

    [Header("Ветер")]
    [SerializeField] private Slider _windXSlider;
    [SerializeField] private Slider _windYSlider;
    [SerializeField] private Slider _windZSlider;
    [SerializeField] private TMP_Text _windXLabel;
    [SerializeField] private TMP_Text _windYLabel;
    [SerializeField] private TMP_Text _windZLabel;
    [SerializeField] private float _maxWind = 15f; // м/с, ползунки от -max до +max

    private void Start()
    {
        if (_cannon == null || _trajectory == null) return;

        SetupSlider(_massSlider, _minMass, _maxMass, _cannon.NextMass);
        SetupSlider(_radiusSlider, _minRadius, _maxRadius, _cannon.NextRadius);
        Vector3 wind = _trajectory.Wind;
        SetupSlider(_windXSlider, -_maxWind, _maxWind, wind.x);
        SetupSlider(_windYSlider, -_maxWind, _maxWind, wind.y);
        SetupSlider(_windZSlider, -_maxWind, _maxWind, wind.z);

        // SetIsOnWithoutNotify — поставить галочку, не вызывая обработчик (он подключается ниже)
        _randomToggle.SetIsOnWithoutNotify(_cannon.IsRandomProjectile);

        // Подписки из кода: когда игрок двигает ползунок, Unity вызывает эти функции с новым значением
        _randomToggle.onValueChanged.AddListener(OnRandomChanged);
        _massSlider.onValueChanged.AddListener(_cannon.SetManualMass);
        _radiusSlider.onValueChanged.AddListener(_cannon.SetManualRadius);
        _windXSlider.onValueChanged.AddListener(_ => ApplyWind());
        _windYSlider.onValueChanged.AddListener(_ => ApplyWind());
        _windZSlider.onValueChanged.AddListener(_ => ApplyWind());

        RefreshInteractable();
    }

    private static void SetupSlider(Slider slider, float min, float max, float value)
    {
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(value);
    }

    private void OnRandomChanged(bool random)
    {
        if (!random)
        {
            // Переход в ручной режим: начинаем с той пары, что видна сейчас на ползунках
            _cannon.SetManualMass(_massSlider.value);
            _cannon.SetManualRadius(_radiusSlider.value);
        }

        _cannon.SetRandomProjectile(random);
        RefreshInteractable();
    }

    // В случайном режиме ползунки m и r только показывают значения — двигать их нельзя
    private void RefreshInteractable()
    {
        bool manual = !_cannon.IsRandomProjectile;
        _massSlider.interactable = manual;
        _radiusSlider.interactable = manual;
    }

    private void ApplyWind()
    {
        _trajectory.Wind = new Vector3(_windXSlider.value, _windYSlider.value, _windZSlider.value);
    }

    private void Update()
    {
        if (_cannon == null || _spawner == null || _trajectory == null) return;

        _scoreText.text = BuildScore();

        // В случайном режиме ползунки показывают пару, выпавшую для следующего ядра
        if (_cannon.IsRandomProjectile)
        {
            _massSlider.SetValueWithoutNotify(_cannon.NextMass);
            _radiusSlider.SetValueWithoutNotify(_cannon.NextRadius);
        }

        _massLabel.text = $"m = {_cannon.NextMass:F2} кг";
        _radiusLabel.text = $"r = {_cannon.NextRadius:F3} м";
        _rangeLabel.text = $"Дальность по превью: <b>{_cannon.PredictedRange:F1} м</b>";

        Vector3 wind = _trajectory.Wind;
        _windXLabel.text = $"X = {wind.x:F1}";
        _windYLabel.text = $"Y = {wind.y:F1}";
        _windZLabel.text = $"Z = {wind.z:F1}";

        ReleaseUiFocus();
    }

    // После клика по галочке/ползунку он остаётся «выбранным», и клавиатура начинает управлять им:
    // стрелки двигали бы ползунок вместо ствола. Поэтому, как только кнопка мыши отпущена, снимаем выбор
    private static void ReleaseUiFocus()
    {
        EventSystem eventSystem = EventSystem.current;
        Mouse mouse = Mouse.current;
        if (eventSystem == null || mouse == null) return;

        if (eventSystem.currentSelectedGameObject != null && !mouse.leftButton.isPressed)
            eventSystem.SetSelectedGameObject(null);
    }

    private string BuildScore()
    {
        int shots = _cannon.ShotsCount;
        int hits = _spawner.HitsCount;
        // Точность в процентах; до первого выстрела делить на 0 нельзя
        int accuracy = shots > 0 ? Mathf.RoundToInt(100f * hits / shots) : 0;

        // <b>, <size> — теги форматирования TextMeshPro (как в HTML)
        return $"<size=140%><b>СЧЁТ: {hits}</b></size>\n" +
               $"Точность: {accuracy}%";
    }
}
