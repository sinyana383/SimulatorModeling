using UnityEngine;

// Рамка трассы: триггер-коробка в проёме. Перекладины — только картинка, без коллайдеров:
// задеть рамку не страшно. Засчитывает рамку PlaneCourseGroupOne
[RequireComponent(typeof(BoxCollider))]
public class PlaneGateGroupOne : MonoBehaviour
{
    [SerializeField] private Renderer[] _frame;

    private PlaneCourseGroupOne _course;
    private int _index;

    public void Bind(PlaneCourseGroupOne course, int index)
    {
        _course = course;
        _index = index;
        GetComponent<BoxCollider>().isTrigger = true;
    }

    public void SetColor(Color color)
    {
        foreach (Renderer part in _frame) part.material.color = color;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody != null) _course.OnGateEntered(_index, other.attachedRigidbody);
    }
}
