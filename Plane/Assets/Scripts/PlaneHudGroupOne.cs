using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Телеметрия самолёта на Canvas в сцене (слева сверху): скорость, высота, угол атаки, вертикальная скорость,
// газ и тяга, крен/тангаж/курс, перегрузка и индикатор срыва.
// Обычный UI Text, а не TextMeshPro: в проекте не импортированы TMP Essentials (как и в дроне).
// R перезапускает сцену — удобно повторять взлёт на приёме
[RequireComponent(typeof(Rigidbody))]
public class PlaneHudGroupOne : MonoBehaviour
{
    [SerializeField] private PlaneControllerGroupOne _controller;
    [SerializeField] private PlaneEngineGroupOne _engine;
    [Tooltip("Крылья, по которым показываем срыв (левое и правое).")]
    [SerializeField] private AeroSurfaceGroupOne[] _wings;
    [SerializeField] private Text _statusText;

    private Rigidbody _body;
    private Vector3 _previousVelocity;
    private float _gForce = 1f;

    public float GForce => _gForce;

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _previousVelocity = _body.linearVelocity;
    }

    private void FixedUpdate()
    {
        // Ускорение по разности скоростей за шаг физики (в Update шаг другой — было бы неверно)
        Vector3 acceleration = (_body.linearVelocity - _previousVelocity) / Time.fixedDeltaTime;
        _previousVelocity = _body.linearVelocity;
        // Перегрузка — то, что чувствует пилот: (a − g) на ось «вверх» самолёта, в долях g.
        // Стоим или летим ровно: a = 0 → 1 g
        _gForce = Vector3.Dot(acceleration - Physics.gravity, transform.up) / -Physics.gravity.y;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        if (_statusText == null) return;
        _statusText.text = BuildStatus();
    }

    private string BuildStatus()
    {
        Vector3 v = _body.linearVelocity;
        // Угол атаки корпуса — между хордой (forward) и потоком, а не тангаж
        float aoa = AeroMath.AngleOfAttack(transform.InverseTransformDirection(v)) * Mathf.Rad2Deg;
        if (v.magnitude < 0.5f) aoa = 0f; // на месте поток не определён, Atan2(0, 0) дал бы мусор
        float pitch = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
        float roll = Mathf.Atan2(-transform.right.y, transform.up.y) * Mathf.Rad2Deg;

        bool stalled = false;
        foreach (AeroSurfaceGroupOne wing in _wings)
            stalled |= wing.StallDepth > 0f;

        string stall = stalled ? "\n<color=#ff4444><b><size=40>СВАЛИВАНИЕ</size></b></color>" : "";

        return $"Скорость: {v.magnitude:0.0} м/с ({v.magnitude * 3.6f:0} км/ч)\n" +
               $"Высота: {transform.position.y:0} м\n" +
               $"Угол атаки: {aoa:0.0}°\n" +
               $"Вертикальная: {v.y:0.0} м/с\n" +
               $"Газ: {_controller.ThrottleLevel * 100f:0} %   Тяга: {_engine.Thrust / 1000f:0.00} кН\n" +
               $"Крен: {roll:0}°   Тангаж: {pitch:0}°   Курс: {transform.eulerAngles.y:0}°\n" +
               $"Перегрузка: {_gForce:0.0} g" + stall;
    }
}
