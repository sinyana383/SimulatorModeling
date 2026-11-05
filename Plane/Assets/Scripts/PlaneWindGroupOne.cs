using UnityEngine;

// Ветер над всей картой: направление (вектор в осях мира) и сила — скорость ветра, м/с.
// Ветер не толкает самолёт отдельной силой: каждая AeroSurface вычитает его из скорости своей точки
// (скорость относительно ВОЗДУХА), и подъёмная сила/сопротивление сами меняются. Двигатель тоже тянет
// по воздушной скорости. Значения меняет панель «Ветер» (WindPanelGroupOne) во время игры
public class PlaneWindGroupOne : MonoBehaviour
{
    [SerializeField] private bool _enabled = true;
    [Tooltip("Куда дует ветер (оси мира: X — вправо, Y — вверх, Z — вдоль полосы). Длина не важна — нормируется.")]
    [SerializeField] private Vector3 _direction = Vector3.right;
    [SerializeField, Min(0f)] private float _speed;                  // м/с, «сила» ветра

    public bool Enabled
    {
        get => _enabled;
        set => _enabled = value;
    }

    public Vector3 Direction
    {
        get => _direction;
        set => _direction = value;
    }

    public float Speed
    {
        get => _speed;
        set => _speed = Mathf.Max(0f, value);
    }

    // Скорость воздуха, м/с. Нулевое направление — штиль (normalized дал бы ноль, а не NaN)
    public Vector3 Velocity => _enabled ? _direction.normalized * _speed : Vector3.zero;

    // Стрелка ветра в окне Scene: видно направление и в режиме редактирования
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.7f, 1f);
        Vector3 from = transform.position;
        Vector3 to = from + _direction.normalized * (5f + _speed * 2f);
        Gizmos.DrawLine(from, to);
        Gizmos.DrawSphere(to, 1f);
    }
}
