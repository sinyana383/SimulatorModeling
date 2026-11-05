using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GateHud : MonoBehaviour
{
    [SerializeField] private GateCourse course;
    [SerializeField] private Rigidbody drone;
    [SerializeField] private DroneAutoLevel autoLevel;
    [SerializeField] private Text statusText;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        if (course == null || drone == null || statusText == null) return;

        statusText.text = BuildStatus();
    }

    private string BuildStatus()
    {
        // Угол между осью up корпуса и вертикалью — тот же наклон, который выравнивает DroneAutoLevel
        float tilt = Vector3.Angle(drone.transform.up, Vector3.up);
        Vector3 velocity = drone.linearVelocity;

        string result = "";
        if (course.Finished)
            result = course.Clean
                ? "\n<color=#4c4><b>ФИНИШ — чистый пролёт!</b></color>"
                : "\n<color=#e44><b>ФИНИШ — с касаниями</b></color>";

        string stabilizer = autoLevel == null ? "нет"
            : autoLevel.Stabilizing ? "<color=#4c4>ВКЛ</color>" : "<color=#e44>ВЫКЛ</color>";

        // <b>, <size>, <color> — rich text у Text (как теги в HTML)
        return $"<size=40><b>Рамки: {course.Passed} / {course.Total}</b></size>\n" +
               $"Время: {course.Elapsed:F2} с\n" +
               $"Касаний: {course.Touches}{result}\n\n" +
               $"Стабилизатор (T): {stabilizer}\n" +
               $"Высота: {drone.position.y:F2} м\n" +
               $"Верт. скорость: {velocity.y:F2} м/с\n" +
               $"Скорость: {velocity.magnitude:F1} м/с\n" +
               $"Наклон: {tilt:F1}°";
    }
}
