using UnityEngine;

// Бонусная рамка (необязательная): стоит в трудной зоне — у склона, в роторе перевала, в струйном потоке,
// высоко в термике. Пролетел сквозь проём в сторону forward — очки (как попадание по мишени у пушки) и рамка
// взрывается тем же эффектом, что мишень пушки. Пролетел плоскость рядом, но мимо — промах (портит точность).
// Перекладины твёрдые: задел — удар по прочности самолёта. Для финиша бонусные рамки не нужны
[RequireComponent(typeof(BoxCollider))]
public class PlaneBonusFrameGroupOne : MonoBehaviour
{
    [SerializeField] private PlaneScoreGroupOne _score;
    [SerializeField] private Rigidbody _vehicle;
    [SerializeField] private string _title = "бонус";
    [SerializeField, Min(1)] private int _points = 3;
    [SerializeField] private Renderer[] _frame;
    [SerializeField, Min(1f)] private float _missRadius = 60f;

    [Header("Взрыв при сборе (как у мишени пушки)")]
    [SerializeField] private GameObject _explosionPrefab;
    [SerializeField, Min(0.01f)] private float _explosionScale = 1.2f;
    [SerializeField, Range(0.05f, 2f)] private float _explosionSpeed = 0.6f;
    [SerializeField] private float _spinSpeed = 0f; // °/с — медленное вращение «рамки-мишени» вокруг оси Y (0 — стоит)

    private PlaneFrameCrossingGroupOne _crossing;
    private bool _collected;

    public int Points => _points;
    public bool Collected => _collected;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        Color color = _points >= 3 ? new Color(0.75f, 0.3f, 1f) : new Color(0.25f, 0.85f, 1f);
        foreach (Renderer part in _frame) part.material.color = color;
    }

    private void FixedUpdate()
    {
        if (_collected || _vehicle == null) return;

        if (_spinSpeed != 0f) transform.Rotate(0f, _spinSpeed * Time.fixedDeltaTime, 0f, Space.World);

        if (_score != null && _crossing.Crossed(transform, _vehicle.position, _missRadius))
            _score.RegisterMiss($"бонус «{_title}»");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected || other.attachedRigidbody == null || other.attachedRigidbody != _vehicle) return;
        // Только по направлению рамки — сквозь проём «с изнанки» не считается
        if (Vector3.Dot(_vehicle.linearVelocity, transform.forward) <= 0f) return;

        _collected = true;
        if (_score != null) _score.RegisterHit(_points, $"бонус «{_title}»", true);

        PlaneExplosionGroupOne.Spawn(_explosionPrefab, transform.position, _explosionScale, _explosionSpeed);
        // Рамка исчезает целиком (и её твёрдые перекладины тоже), как сбитая мишень
        gameObject.SetActive(false);
    }

    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        Gizmos.color = new Color(0.75f, 0.3f, 1f, 0.6f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
        Gizmos.DrawLine(box.center, box.center + Vector3.forward * 12f);
    }
}
