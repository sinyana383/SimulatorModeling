using UnityEngine;

// Необязательная бонусная рамка в трудной зоне. Пролетел сквозь проём — очки, и рамка взрывается,
// как мишень у пушки. Перекладины — только картинка, задеть рамку не страшно
public class PlaneBonusFrameGroupOne : MonoBehaviour
{
    [SerializeField] private PlaneScoreGroupOne _score;
    [SerializeField] private Rigidbody _vehicle;
    [SerializeField] private int _number = 1;                 // номер бонусной рамки для сообщения
    [SerializeField] private int _points = 3;
    [SerializeField] private GameObject _explosionPrefab;

    private bool _collected;

    // Триггер-коробка в проёме рамки
    private void OnTriggerEnter(Collider other)
    {
        // У самолёта несколько коллайдеров (фюзеляж, колёса) — каждый вызывает OnTriggerEnter, считаем один раз
        if (_collected || other.attachedRigidbody != _vehicle) return;
        _collected = true;

        _score.Add(_points, $"Бонус {_number}");
        PlaneExplosionGroupOne.Spawn(_explosionPrefab, transform.position, 1.2f);
        gameObject.SetActive(false);
    }
}
