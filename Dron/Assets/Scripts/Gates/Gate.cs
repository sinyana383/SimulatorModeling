using UnityEngine;


[RequireComponent(typeof(BoxCollider))]
public sealed class Gate : MonoBehaviour
{
    [SerializeField] private Renderer[] _frame;
    // Прозрачность перекладин: 0 — не видно, 1 — сплошные. Материал gate.mat должен быть Transparent
    [SerializeField, Range(0f, 1f)] private float _alpha = 0.4f;

    private GateCourse _course;

    public int Index { get; private set; }
    public bool Touched { get; private set; }

    public void Bind(GateCourse course, int index)
    {
        _course = course;
        Index = index;
        GetComponent<BoxCollider>().isTrigger = true;
    }

    public void SetColor(Color color)
    {
        // Цвета GateCourse непрозрачные (alpha = 1) — подставляем свою прозрачность,
        // иначе прозрачный материал перекладин стал бы снова сплошным
        color.a = _alpha;
        foreach (Renderer part in _frame) part.material.color = color;
    }

    public void ReportTouch(Rigidbody body)
    {
        if (_course == null) return;
        _course.OnGateTouched(this, body);
    }

    public void MarkTouched()
    {
        Touched = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_course == null || other.attachedRigidbody == null) return;
        _course.OnGateEntered(this, other.attachedRigidbody);
    }
}
