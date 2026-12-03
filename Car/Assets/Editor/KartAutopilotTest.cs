using System.Collections.Generic;
using System.Reflection;
using SimulationCourse;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Проверка трассы автопилотом в Play Mode (меню Tools → Kart → Autopilot …).
/// Автопилот подаёт газ/руль прямо в KartController (как будто нажаты клавиши) и едет по осевой линии дорог:
/// Easy — простой маршрут, Hard — сложный, Fall — съезжает с эстакады на сложном маршруте (проверка падения и взрыва).
/// Итог пишется в консоль. Для игры не нужен.
/// </summary>
public static class KartAutopilotTest
{
    private const string ModeKey = "KartAutopilot.Mode";

    [MenuItem("Tools/Kart/Autopilot: Easy route")] private static void Easy() => Start("Easy");
    [MenuItem("Tools/Kart/Autopilot: Hard route")] private static void Hard() => Start("Hard");
    [MenuItem("Tools/Kart/Autopilot: Fall off")] private static void Fall() => Start("Fall");

    public static void Start(string mode)
    {
        EditorPrefs.SetString(ModeKey, mode);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    private static void Hook()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            string mode = EditorPrefs.GetString(ModeKey, "");
            EditorPrefs.DeleteKey(ModeKey);
            if (string.IsNullOrEmpty(mode)) return;
            var kart = Object.FindAnyObjectByType<KartController>();
            if (kart == null) { Debug.LogWarning("Autopilot: картинг не найден"); return; }
            kart.gameObject.AddComponent<KartAutopilot>().Mode = mode;
        };
    }
}

[DefaultExecutionOrder(-100)]   // раньше KartController: ввод подаём до его FixedUpdate
public sealed class KartAutopilot : MonoBehaviour
{
    private const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;

    public string Mode = "Easy";

    private KartController _kart;
    private Rigidbody _rb;
    private RaceCourse _course;
    private RaceScore _score;
    private KartCrash _crash;
    private readonly List<Vector3> _path = new List<Vector3>();
    private int _cursor;
    private float _time;
    private bool _reported;
    private FieldInfo _throttle, _steer;
    private MethodInfo _rotate;
    private float _minY = float.MaxValue, _maxY = float.MinValue, _maxSpeed;

    private void Start()
    {
        _kart = GetComponent<KartController>();
        _rb = GetComponent<Rigidbody>();
        _course = FindAnyObjectByType<RaceCourse>();
        _score = FindAnyObjectByType<RaceScore>();
        _crash = GetComponent<KartCrash>();
        _throttle = typeof(KartController).GetField("_throttleInput", F);
        _steer = typeof(KartController).GetField("_steerInput", F);
        _rotate = typeof(KartController).GetMethod("RotateFrontWheels", F);

        string branch = Mode == "Easy" ? "Road_Easy" : "Road_Hard";
        foreach (string road in new[] { "Road_Start", branch, "Road_Finish" })
            AddRoad(road);
        Time.timeScale = 2f;
        Debug.Log($"Autopilot [{Mode}]: путь {_path.Count} точек");
    }

    private void AddRoad(string name)
    {
        // Меш берём из ассета: в Play Mode статический батчинг склеивает дороги в один нечитаемый меш
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Race/Meshes/{name}.asset");
        if (mesh == null) return;
        Vector3[] v = mesh.vertices;
        for (int i = 0; i + 1 < v.Length; i += 8) _path.Add((v[i] + v[i + 1]) * 0.5f);   // середина между левым и правым краем
    }

    private void FixedUpdate()
    {
        if (_reported) return;
        _time += Time.fixedDeltaTime;
        _minY = Mathf.Min(_minY, _rb.position.y);
        _maxY = Mathf.Max(_maxY, _rb.position.y);
        _maxSpeed = Mathf.Max(_maxSpeed, _rb.linearVelocity.magnitude);

        if (_crash != null && _crash.Destroyed) { Report("взорвался"); return; }
        if (_course != null && _course.Finished) { Report("финиш"); return; }
        if (_time > 90f) { Report("время вышло"); return; }

        // Ближайшая точка пути впереди и точка «прицела» в нескольких метрах дальше
        Vector3 pos = _rb.position;
        for (int k = 0; k < 20 && _cursor + 1 < _path.Count; k++)
            if (Flat(_path[_cursor + 1] - pos).sqrMagnitude < Flat(_path[_cursor] - pos).sqrMagnitude) _cursor++;
            else break;
        float speed = Vector3.Dot(_rb.linearVelocity, transform.forward);
        int look = Mathf.Clamp(_cursor + Mathf.RoundToInt(4f + speed * 0.35f), 0, _path.Count - 1);
        Vector3 target = _path[look];

        // Скорость по кривизне впереди: чем круче поворот, тем медленнее
        Vector3 a = Flat(_path[Mathf.Min(_cursor + 4, _path.Count - 1)] - _path[_cursor]);
        Vector3 b = Flat(_path[Mathf.Min(_cursor + 14, _path.Count - 1)] - _path[Mathf.Min(_cursor + 4, _path.Count - 1)]);
        float bend = a.sqrMagnitude > 0.01f && b.sqrMagnitude > 0.01f ? Vector3.Angle(a, b) : 0f;
        float wanted = Mode == "Easy" ? Mathf.Lerp(14f, 7f, bend / 40f) : Mathf.Lerp(11f, 5f, bend / 40f);

        float steer = Mathf.Clamp(Vector3.SignedAngle(Flat(transform.forward), Flat(target - pos), Vector3.up) / 30f, -1f, 1f);
        float throttle = Mathf.Clamp((wanted - speed) * 0.6f, -1f, 1f);

        // Fall: на сложном маршруте после первой рамки резко уходим вправо с эстакады
        if (Mode == "Fall" && _course != null && _course.Passed >= 3) { steer = 1f; throttle = 1f; }

        _throttle.SetValue(_kart, throttle);
        _steer.SetValue(_kart, steer);
        _rotate.Invoke(_kart, null);
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    private void Report(string reason)
    {
        _reported = true;
        Time.timeScale = 1f;
        string route = _course != null ? _course.Route.ToString() : "?";
        Debug.Log($"AUTOPILOT RESULT [{Mode}]: {reason}; t={_time:0.0} c; очки={(_score ? _score.Score : 0)}; " +
                  $"рамки={(_course ? _course.Passed : 0)}; маршрут={route}; касаний={(_course ? _course.Touches : 0)}; " +
                  $"время трассы={(_course ? _course.Elapsed : 0):0.0} c; y∈[{_minY:0.0};{_maxY:0.0}]; vmax={_maxSpeed:0.0} м/с; " +
                  $"прочность={(_crash ? _crash.Health01 * 100f : 100f):0}%; последний удар={(_crash ? _crash.LastImpact : 0):0.0} м/с; " +
                  $"позиция={_rb.position}");
    }
}
