using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Панель «Воздух» (слева снизу): галочки сопротивления, ветра, турбулентности и видимых рулей,
// три ползунка — вектор общего ветра в м/с, как в панели пушки. Всё собрано в сцене, скрипт только
// передаёт значения в PlaneWindGroupOne
public class WindPanelGroupOne : MonoBehaviour
{
    [SerializeField] private PlaneWindGroupOne _wind;
    [SerializeField] private PlaneControlSurfaceVisualGroupOne _flaps;
    [SerializeField] private Toggle _dragToggle;
    [SerializeField] private Toggle _windToggle;
    [SerializeField] private Toggle _turbulenceToggle;
    [SerializeField] private Toggle _flapsToggle;
    [SerializeField] private Slider _xSlider;
    [SerializeField] private Slider _ySlider;
    [SerializeField] private Slider _zSlider;
    [SerializeField] private Text _xLabel;
    [SerializeField] private Text _yLabel;
    [SerializeField] private Text _zLabel;

    private void Start()
    {
        _dragToggle.isOn = _wind.DragEnabled;
        _windToggle.isOn = _wind.Enabled;
        _turbulenceToggle.isOn = _wind.TurbulenceEnabled;
        _xSlider.value = _wind.WindVelocity.x;
        _ySlider.value = _wind.WindVelocity.y;
        _zSlider.value = _wind.WindVelocity.z;

        _dragToggle.onValueChanged.AddListener(on => _wind.DragEnabled = on);
        _windToggle.onValueChanged.AddListener(on => _wind.Enabled = on);
        _turbulenceToggle.onValueChanged.AddListener(on => _wind.TurbulenceEnabled = on);
        _flapsToggle.onValueChanged.AddListener(on => _flaps.gameObject.SetActive(on));
    }

    private void Update()
    {
        _wind.WindVelocity = new Vector3(_xSlider.value, _ySlider.value, _zSlider.value);
        _xLabel.text = $"X = {_xSlider.value:0.0} м/с (вправо)";
        _yLabel.text = $"Y = {_ySlider.value:0.0} м/с (вверх)";
        _zLabel.text = $"Z = {_zSlider.value:0.0} м/с (вдоль полосы)";

        // После клика ползунок остаётся выбранным, и W/S/A/D двигали бы его, а не самолёт
        if (Mouse.current != null && !Mouse.current.leftButton.isPressed && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }
}
