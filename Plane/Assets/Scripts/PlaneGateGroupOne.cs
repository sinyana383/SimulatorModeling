using UnityEngine;

// Рамка трассы: триггер в проёме. Засчитывается, только если самолёт летит в сторону forward рамки
// и рамка идёт по порядку (проверяет PlaneCourseGroupOne). Перекладины — только картинка, без коллайдеров:
// столкновение с ними самолёт бы не пережил, а моделировать разрушение в задании не нужно
[RequireComponent(typeof(BoxCollider))]
public class PlaneGateGroupOne : MonoBehaviour
{
    [SerializeField] private Renderer[] _frame;

    private PlaneCourseGroupOne _course;

    public int Index { get; private set; }

    public void Bind(PlaneCourseGroupOne course, int index)
    {
        _course = course;
        Index = index;
        GetComponent<BoxCollider>().isTrigger = true;
    }

    public void SetColor(Color color)
    {
        foreach (Renderer part in _frame) part.material.color = color;
    }

    // У самолёта несколько коллайдеров (фюзеляж и три колеса) — триггер сработает для каждого,
    // но курс засчитывает рамку один раз: следующий вызов уже не совпадёт с номером ожидаемой рамки
    private void OnTriggerEnter(Collider other)
    {
        if (_course == null || other.attachedRigidbody == null) return;
        _course.OnGateEntered(this, other.attachedRigidbody);
    }

    // Проём рамки виден в Scene и в режиме редактирования
    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.5f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
        Gizmos.DrawLine(box.center, box.center + Vector3.forward * 15f);
    }
}
