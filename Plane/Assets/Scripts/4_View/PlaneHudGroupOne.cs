using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// HUD самолёта. Каждая строка — отдельный Text в сцене (HudCanvas): его можно двигать, менять шрифт и
// размер или удалить прямо в инспекторе. Пустое (или удалённое) поле скрипт просто пропускает.
// Слева сверху — телеметрия из задания; внизу — счёт, рамки и прочность; по центру — сообщения.
// R — перезапуск сцены
[RequireComponent(typeof(Rigidbody))]
public class PlaneHudGroupOne : MonoBehaviour
{
    [SerializeField] private PlaneControllerGroupOne _controller;
    [SerializeField] private PlaneEngineGroupOne _engine;
    [SerializeField] private AeroSurfaceGroupOne[] _wings;     // по ним показываем срыв
    [SerializeField] private PlaneWindGroupOne _wind;
    [SerializeField] private PlaneCourseGroupOne _course;
    [SerializeField] private PlaneScoreGroupOne _score;
    [SerializeField] private PlaneHealthGroupOne _health;

    [Header("Телеметрия (слева сверху)")]
    [SerializeField] private Text _speedText;
    [SerializeField] private Text _altitudeText;
    [SerializeField] private Text _aoaText;
    [SerializeField] private Text _verticalText;
    [SerializeField] private Text _throttleText;
    [SerializeField] private Text _attitudeText;
    [SerializeField] private Text _gForceText;
    [SerializeField] private Text _stallText;

    [Header("Внизу и по центру")]
    [SerializeField] private Text _scoreText;
    [SerializeField] private Text _framesText;
    [SerializeField] private Image _healthFill;   // Image Type = Filled
    [SerializeField] private Text _healthText;
    [SerializeField] private Text _messageText;

    private Rigidbody _body;
    private Vector3 _previousVelocity;
    private float _gForce = 1f;

    private void Awake() => _body = GetComponent<Rigidbody>();

    private void FixedUpdate()
    {
        // Перегрузка: (a − g) на ось «вверх» самолёта в долях g. Летим ровно → 1 g
        Vector3 acceleration = (_body.linearVelocity - _previousVelocity) / Time.fixedDeltaTime;
        _previousVelocity = _body.linearVelocity;
        _gForce = Vector3.Dot(acceleration - Physics.gravity, transform.up) / -Physics.gravity.y;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        // Скорость относительно воздуха — её «чувствуют» крылья
        Vector3 v = _body.linearVelocity;
        Vector3 air = v - (_wind != null ? _wind.WindAt(transform.position) : Vector3.zero);
        float aoa = air.magnitude > 0.5f ? AeroMath.AngleOfAttack(transform.InverseTransformDirection(air)) * Mathf.Rad2Deg : 0f;
        float pitch = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
        float roll = Mathf.Atan2(-transform.right.y, transform.up.y) * Mathf.Rad2Deg;

        bool stalled = false;
        foreach (AeroSurfaceGroupOne wing in _wings) stalled |= wing.StallDepth > 0f;

        Show(_speedText, $"Скорость: {air.magnitude:0.0} м/с ({air.magnitude * 3.6f:0} км/ч)");
        Show(_altitudeText, $"Высота: {transform.position.y:0} м");
        Show(_aoaText, $"Угол атаки: {aoa:0.0}°");
        Show(_verticalText, $"Вертикальная: {v.y:0.0} м/с");
        Show(_throttleText, $"Газ: {_controller.ThrottleLevel * 100f:0} %   Тяга: {_engine.Thrust / 1000f:0.00} кН");
        Show(_attitudeText, $"Крен: {roll:0}°   Тангаж: {pitch:0}°   Курс: {transform.eulerAngles.y:0}°");
        Show(_gForceText, $"Перегрузка: {_gForce:0.0} g");
        Show(_stallText, stalled ? "СВАЛИВАНИЕ" : "");

        if (_score != null) Show(_scoreText, $"СЧЁТ: {_score.Score}");
        if (_course != null) Show(_framesText, $"{_course.Passed} / {_course.Total} рамок");

        if (_health != null)
        {
            if (_healthFill != null)
            {
                _healthFill.fillAmount = _health.Health01;
                _healthFill.color = Color.Lerp(Color.red, Color.green, _health.Health01);
            }
            Show(_healthText, $"Прочность: {_health.Health:0}");
        }

        Show(_messageText, Message());
    }

    private string Message()
    {
        if (_health != null && _health.Destroyed) return "САМОЛЁТ РАЗБИТ\nR — заново";
        if (_course != null && _course.Landed) return $"ФИНИШ! Время {_course.Elapsed:0} с";
        if (_score != null && Time.time - _score.LastMessageTime < 2f) return _score.LastMessage;
        return "";
    }

    // Удалённый в сцене Text равен null — тогда строку просто не пишем
    private static void Show(Text text, string value)
    {
        if (text != null) text.text = value;
    }
}
