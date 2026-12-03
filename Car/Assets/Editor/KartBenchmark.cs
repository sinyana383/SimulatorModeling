using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SimulationCourse;

/// <summary>
/// Прогоняет ориентиры задания №4 без Play Mode: копия картинга симулируется в отдельной preview-сцене,
/// ввод подаётся напрямую. Меню: Tools → Kart → Run Benchmark.
/// </summary>
public static class KartBenchmark
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static Scene _ps; static PhysicsScene _phys; static KartController _c; static KartEngine _e; static Rigidbody _rb;
    static float _maxRpm, _maxRearLat;

    [MenuItem("Tools/Kart/Run Benchmark")]
    public static void RunMenu() { Debug.Log(Run()); }

    static void Call(object o, string m) { o.GetType().GetMethod(m, F).Invoke(o, null); }
    static void SetF(string n, object v) { typeof(KartController).GetField(n, F).SetValue(_c, v); }

    static void Setup()
    {
        if (_ps.IsValid()) EditorSceneManager.ClosePreviewScene(_ps);
        _ps = EditorSceneManager.NewPreviewScene();
        var ground = Object.Instantiate(GameObject.Find("Ground"));
        var kart = Object.Instantiate(GameObject.Find("Kart"));
        SceneManager.MoveGameObjectToScene(ground, _ps);
        SceneManager.MoveGameObjectToScene(kart, _ps);
        kart.transform.SetPositionAndRotation(new Vector3(0, 0, -150), Quaternion.identity);
        _phys = _ps.GetPhysicsScene();
        _c = kart.GetComponent<KartController>(); _e = kart.GetComponent<KartEngine>(); _rb = kart.GetComponent<Rigidbody>();
        Call(_e, "Awake"); Call(_c, "Awake");
        Step(0, 0, false, 1f);
    }

    static void Step(float thr, float steer, bool hb, float seconds)
    {
        SetF("_throttleInput", thr); SetF("_steerInput", steer); SetF("_handbrake", hb);
        Call(_c, "RotateFrontWheels");
        int n = Mathf.RoundToInt(seconds / Time.fixedDeltaTime);
        for (int i = 0; i < n; i++)
        {
            Call(_c, "FixedUpdate");
            _phys.Simulate(Time.fixedDeltaTime);
            _maxRpm = Mathf.Max(_maxRpm, _e.CurrentRpm);
            var w = _c.Wheels;
            _maxRearLat = Mathf.Max(_maxRearLat, Mathf.Max(Mathf.Abs(w[2].VLat), Mathf.Abs(w[3].VLat)));
        }
    }

    static float Speed() => _rb.linearVelocity.magnitude;
    static float Tilt() => Vector3.Angle(_c.transform.up, Vector3.up);

    public static string Run()
    {
        var sb = new StringBuilder("=== Kart benchmark ===\n");
        var prev = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        try
        {
            // 1. Разгон 12 с
            Setup(); _maxRpm = 0;
            for (int k = 1; k <= 6; k++)
            {
                Step(1, 0, false, 2f);
                sb.AppendFormat("  t={0,2}s  v={1,5:0.0} м/с  rpm={2,5:0}  M={3,3:0} Н·м  limiter={4:0.00}\n", k * 2, _c.ForwardSpeed, _e.CurrentRpm, _c.EngineTorque, _e.RevLimiterFactor);
            }
            float v12 = Speed();
            bool okA = v12 > 12f && v12 < 25f && _maxRpm <= _e.MaxRpm + 0.01f && _e.CurrentRpm > 4000f;
            sb.AppendFormat("[{0}] Разгон: v(12 с)={1:0.00} м/с (12..25), max rpm={2:0} (≤{3:0}), rpm в конце={4:0} (>4000)\n", okA ? "OK" : "FAIL", v12, _maxRpm, _e.MaxRpm, _e.CurrentRpm);

            // 2. Торможение после разгона
            Step(-1, 0, false, 4f);
            float vb = Speed();
            Step(-1, 0, false, 2f);
            bool okB = vb < 1f && _c.ForwardSpeed > -0.05f;
            sb.AppendFormat("[{0}] Тормоз: v через 4 с = {1:0.000} м/с (<1); ещё 2 с на S: v_fwd = {2:0.000} (назад не едет)\n", okB ? "OK" : "FAIL", vb, _c.ForwardSpeed);

            // 3. Резкий руль на скорости
            foreach (float thr in new[] { 0f, 1f })
            {
                Setup(); Step(1, 0, false, 6f);
                float v0 = Speed(); float yaw0 = _c.transform.eulerAngles.y;
                Step(thr, 1, false, 1.5f);
                float dyaw = Mathf.Abs(Mathf.DeltaAngle(yaw0, _c.transform.eulerAngles.y));
                sb.AppendFormat("[{0}] Руль (газ {1}): v0={2:0.0} м/с, поворот корпуса за 1.5 с = {3:0.0}° (>15), крен {4:0.0}°\n", dyaw > 15f ? "OK" : "FAIL", thr, v0, dyaw, Tilt());
            }

            // 4. Ручник в повороте
            float[] lat = new float[2];
            for (int h = 0; h < 2; h++)
            {
                Setup(); Step(1, 0, false, 5f);
                Step(0.5f, -0.6f, false, 0.5f);
                _maxRearLat = 0;
                Step(0.5f, -0.6f, h == 1, 1.5f);
                lat[h] = _maxRearLat;
            }
            sb.AppendFormat("[{0}] Ручник: max |v_lat| задних без ручника = {1:0.00}, с ручником = {2:0.00} м/с, разница {3:0.00} (≥1.5)\n", lat[1] - lat[0] >= 1.5f ? "OK" : "FAIL", lat[0], lat[1], lat[1] - lat[0]);

            // 5. Покой
            Setup(); Step(0, 0, false, 3f);
            sb.AppendFormat("[{0}] Покой: v={1:0.000} м/с, rpm={2:0}, N(FL)={3:0} Н, N(RL)={4:0} Н\n", Speed() < 0.05f ? "OK" : "FAIL", Speed(), _e.CurrentRpm, _c.NormalForce(0), _c.NormalForce(2));
        }
        finally
        {
            if (_ps.IsValid()) EditorSceneManager.ClosePreviewScene(_ps);
            Physics.simulationMode = prev;
        }
        return sb.ToString();
    }
}
