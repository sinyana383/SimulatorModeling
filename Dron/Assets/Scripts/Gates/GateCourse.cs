using UnityEngine;

/// <summary>Трасса из ворот: порядок прохождения, счётчик и время от первых до последних ворот.</summary>
// Помощник из задания. Добавлено: учёт касаний перекладин — по заданию касание не «чистый» пролёт.
// Пройденная, но задетая рамка красится красной
public sealed class GateCourse : MonoBehaviour
{
    private static readonly Color PendingColor = new Color(0.9f, 0.9f, 0.9f);
    private static readonly Color NextColor = new Color(1f, 0.8f, 0.1f);
    private static readonly Color PassedColor = new Color(0.2f, 0.8f, 0.3f);
    private static readonly Color TouchedColor = new Color(0.9f, 0.2f, 0.2f);

    [SerializeField] private Rigidbody _vehicle;
    [SerializeField] private Gate[] _gates;

    private bool _running;

    public int Passed { get; private set; }
    public int Total => _gates.Length;
    public bool Finished => Passed >= _gates.Length;
    public float Elapsed { get; private set; }
    public int Touches { get; private set; }
    public bool Clean => Touches == 0;

    private void Awake()
    {
        for (int i = 0; i < _gates.Length; i++) _gates[i].Bind(this, i);
        RefreshColors();
    }

    private void Update()
    {
        if (_running && !Finished) Elapsed += Time.deltaTime;
    }

    public void OnGateEntered(Gate gate, Rigidbody body)
    {
        if (body != _vehicle || Finished || gate.Index != Passed) return;
        if (Vector3.Dot(body.linearVelocity, gate.transform.forward) <= 0f) return;

        _running = true;
        Passed++;
        RefreshColors();

        if (Finished)
            Debug.Log($"Трасса пройдена за {Elapsed:F2} с, касаний: {Touches}" + (Clean ? " — чистый пролёт" : ""));
    }

    // Касание считаем, пока трасса не закончена: после финиша можно спокойно садиться
    public void OnGateTouched(Gate gate, Rigidbody body)
    {
        if (body != _vehicle || Finished) return;

        Touches++;
        gate.MarkTouched();
        RefreshColors();
        Debug.Log($"Касание рамки {gate.name}: пролёт не чистый");
    }

    private void RefreshColors()
    {
        for (int i = 0; i < _gates.Length; i++)
        {
            Color passed = _gates[i].Touched ? TouchedColor : PassedColor;
            _gates[i].SetColor(i < Passed ? passed : i == Passed ? NextColor : PendingColor);
        }
    }
}
