using UnityEngine;

// Вращение винтов модели — только картинка, на физику не влияет (тяга по-прежнему суммарная, в DroneLift).
// Скорость пропорциональна тяге: висение (тяга = g) — hoverDegreesPerSecond, Space — быстрее, Left Ctrl — медленнее.
// Соседние винты крутятся в разные стороны, диагональные — в одну, как у настоящего квадрокоптера
public class PropellerSpin : MonoBehaviour
{
    [SerializeField] private DroneLift lift;
    // Порядок: передний левый, передний правый, задний левый, задний правый
    [SerializeField] private Transform[] propellers = new Transform[4];
    [SerializeField, Min(0f)] private float hoverDegreesPerSecond = 1800f;   // 5 об/с — глазу видно вращение

    private void Update()
    {
        if (lift == null) return;

        // Доля от тяги висения: 1 — висим, 0 — моторы выключены
        float throttle = lift.Acceleration / -Physics.gravity.y;
        float step = throttle * hoverDegreesPerSecond * Time.deltaTime;

        for (int i = 0; i < propellers.Length; i++)
        {
            if (propellers[i] == null) continue;
            // 0 (ПЛ) и 3 (ЗП) — по часовой, 1 (ПП) и 2 (ЗЛ) — против: диагонали совпадают
            float direction = i == 0 || i == 3 ? 1f : -1f;
            propellers[i].Rotate(Vector3.up, direction * step, Space.Self);
        }
    }
}
