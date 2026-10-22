using System.Collections.Generic;
using UnityEngine;

// Рисует РЕАЛЬНЫЙ путь ядра красной линией, чтобы его можно было сравнить с превью.
// Точка записывается в каждом FixedUpdate — это те же моменты времени (шаг fixedDeltaTime),
// в которые TrajectoryRenderer считает точки превью, поэтому при совпадении физики линии лягут друг на друга
[RequireComponent(typeof(Rigidbody))]
public class CoreTrail : MonoBehaviour
{
    [SerializeField] private Color _color = Color.red;
    [SerializeField] private float _width = 0.1f;     // тоньше превью, чтобы было видно обе линии
    [SerializeField] private float _lifetime = 20f;   // сколько секунд след остаётся в сцене

    private Rigidbody _rigidbody;
    private LineRenderer _line;
    private readonly List<Vector3> _points = new List<Vector3>();
    private bool _landed;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        // След — отдельный объект, а не ребёнок ядра: ядро меняет масштаб (2r) и может быть уничтожено раньше,
        // а след должен остаться
        GameObject trailObject = new GameObject("CoreTrail");
        _line = trailObject.AddComponent<LineRenderer>();
        _line.useWorldSpace = true;
        _line.startWidth = _width;
        _line.endWidth = _width;
        _line.material = new Material(Shader.Find("Sprites/Default")); // этот шейдер красит линию цветом вершин
        // Очередь после превью (3100) и тумана (3000) — красный след всегда рисуется поверх них
        _line.material.renderQueue = 3101;
        _line.startColor = _color;
        _line.endColor = _color;
        _line.positionCount = 0;

        Destroy(trailObject, _lifetime);
    }

    private void FixedUpdate()
    {
        if (_landed) return;
        AddPoint(_rigidbody.position);
    }

    // Первое касание — конец полёта (превью тоже обрывается в точке касания). Дальше ядро катится, это не пишем
    private void OnCollisionEnter(Collision collision)
    {
        if (_landed) return;
        _landed = true;
        AddPoint(_rigidbody.position);
    }

    private void AddPoint(Vector3 point)
    {
        if (_line == null) return; // след уже удалён по времени

        _points.Add(point);
        _line.positionCount = _points.Count;
        _line.SetPosition(_points.Count - 1, point);
    }
}
