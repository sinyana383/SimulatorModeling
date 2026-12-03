using System.Collections.Generic;
using System.Linq;
using SimulationCourse;
using SimulationCourse.RaceEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Собирает сцену заезда Assets/Scenes/KartRace.unity (меню Tools → Kart → Build Race Scene).
/// Трасса начинается на земле и поднимается вверх:
///   старт на земле → подъём → площадка-развилка (6 м) →
///     простой маршрут: широкая пологая дорога, рамки +1;
///     сложный маршрут: узкая крутая дорога до 18 м, тесные повороты, рамки +3 →
///   площадка-слияние (12 м) → подъём к финишу (14 м), финишная рамка на ровном участке +5.
/// Ограждений нет: съехал с эстакады — падение и взрыв (KartCrash).
/// Дороги — сгенерированные меши с материалом Quick Racing Circuits, окружение — пиксельный террейн Strata.
/// Сцена Kart.unity (сдача задания №4) не меняется: картинг для заезда — префаб-копия из неё.
/// </summary>
public static class KartRaceSceneBuilder
{
    private const string Root = "Assets/Race";
    private const string ScenePath = "Assets/Scenes/KartRace.unity";
    private const string KartScenePath = "Assets/Scenes/Kart.unity";
    private const string KartPrefabPath = Root + "/KartRacer.prefab";
    private const string RoadMaterialSource = "Assets/SafwaneTalouzte/Quick Racing Circuits Material-Shader/Material/RacingCircuits1.mat";
    private const string ExplosionPath = "Assets/VFX/FX_Explosion_A_1_air.prefab";
    private const string GateMaterialPath = "Assets/Materials/Gate.mat";

    private const float Lift = 0.08f;        // дорога чуть выше земли, чтобы не мерцала с террейном
    private const float Thickness = 0.5f;    // толщина полотна эстакады
    private const float Step = 1f;           // шаг точек дороги, м
    // Стыки дороги и площадки: поверхность «выше по ходу» на 2 см выше следующей и заходит на неё на 1 м,
    // поэтому картинг на стыке чуть спрыгивает вниз, а не цепляется корпусом за ребро
    private const float SeamDrop = 0.02f;
    private const float SeamOverlap = 1f;

    private sealed class Road
    {
        public string Name;
        public Vector3[] Control;            // первая и последняя точки — «фантомные», задают направление на концах
        public float Width;
        public RaceRoute Route;
        public bool StartsOnPlatform, EndsOnPlatform;
        public List<Vector3> Points;
        public List<Vector3> Forward;
        public List<float> Distance;
        public float Length => Distance[Distance.Count - 1];
    }

    private static readonly Road SharedRoad = new Road
    {
        Name = "Road_Start", Width = 8f, Route = RaceRoute.Shared, EndsOnPlatform = true,
        Control = new[] { V(0, 0, -135), V(0, 0, -120), V(0, 0, -85), V(0, 2.5f, -58), V(0, 5, -38), V(0, 6, -25), V(0, 6, -15) }
    };

    private static readonly Road EasyRoad = new Road
    {
        Name = "Road_Easy", Width = 8f, Route = RaceRoute.Easy, StartsOnPlatform = true, EndsOnPlatform = true,
        Control = new[] { V(8, 6, -15), V(8, 6, -5), V(10, 6.3f, 10), V(22, 7, 30), V(34, 8, 50), V(36, 9, 70),
            V(26, 10.5f, 90), V(12, 11.6f, 105), V(8, 12, 115), V(8, 12, 125) }
    };

    private static readonly Road HardRoad = new Road
    {
        Name = "Road_Hard", Width = 4.5f, Route = RaceRoute.Hard, StartsOnPlatform = true, EndsOnPlatform = true,
        Control = new[] { V(-8, 6, -15), V(-8, 6, -5), V(-10, 6.5f, 10), V(-22, 8.5f, 24), V(-40, 11.5f, 32), V(-56, 14.5f, 45),
            V(-60, 17, 62), V(-50, 18, 80), V(-32, 17, 92), V(-18, 14.5f, 102), V(-10, 12.5f, 110), V(-8, 12, 115), V(-8, 12, 125) }
    };

    private static readonly Road FinishRoad = new Road
    {
        Name = "Road_Finish", Width = 8f, Route = RaceRoute.Shared, StartsOnPlatform = true, EndsOnPlatform = true,
        Control = new[] { V(0, 12, 125), V(0, 12, 135), V(0, 13, 150), V(0, 14, 163), V(0, 14, 175), V(0, 14, 185) }
    };

    // Площадки: центр верхней грани и размер по X/Z
    private static readonly (string name, Vector3 top, Vector2 size)[] Platforms =
    {
        ("Platform_Fork", V(0, 6, -15), new Vector2(30, 20)),
        ("Platform_Merge", V(0, 12, 125), new Vector2(30, 20)),
        ("Platform_Finish", V(0, 14, 193), new Vector2(24, 36)),   // длинная: после финиша есть где остановиться
    };

    private static Vector3 V(float x, float y, float z) => new Vector3(x, y + Lift, z);

    [MenuItem("Tools/Kart/Build Race Scene")]
    public static void BuildMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build(true);
    }

    public static string Build(bool withTerrain)
    {
        EnsureFolder(Root);
        EnsureFolder(Root + "/Meshes");
        EnsureFolder(Root + "/Materials");

        // 1. Новая сцена
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);

        // 2. Картинг — префаб-копия из сцены задания (Kart.unity остаётся как есть)
        GameObject kartPrefab = MakeKartPrefab(scene);

        // 3. Материалы
        Material roadShared = RoadMaterial("Road_Shared", new Color(0.85f, 0.15f, 0.1f));
        Material roadEasy = RoadMaterial("Road_Easy", new Color(0.15f, 0.7f, 0.25f));
        Material roadHard = RoadMaterial("Road_Hard", new Color(0.9f, 0.1f, 0.1f));
        Material concrete = LitMaterial("Race_Concrete", new Color(0.58f, 0.56f, 0.52f));
        Material platformMat = LitMaterial("Race_Platform", new Color(0.36f, 0.36f, 0.4f));
        Material backdrop = LitMaterial("Race_Backdrop", new Color(0.33f, 0.5f, 0.26f));
        Material gateMat = AssetDatabase.LoadAssetAtPath<Material>(GateMaterialPath) ?? LitMaterial("Race_Gate", Color.white);
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // 4. Свет, туман, фон за краем террейна
        var sun = Object.FindAnyObjectByType<Light>();
        if (sun != null) { sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f); sun.shadows = LightShadows.Soft; }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 160f;
        RenderSettings.fogEndDistance = 520f;
        RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.88f);

        var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
        back.name = "Backdrop";
        back.transform.position = new Vector3(0f, -0.65f, 0f);
        back.transform.localScale = new Vector3(4000f, 1f, 4000f);
        back.GetComponent<Renderer>().sharedMaterial = backdrop;
        back.isStatic = true;

        // 5. Дороги, площадки, опоры
        var track = new GameObject("Track").transform;
        foreach (Road road in new[] { SharedRoad, EasyRoad, HardRoad, FinishRoad })
        {
            Sample(road);
            Material mat = road.Route == RaceRoute.Easy ? roadEasy : road.Route == RaceRoute.Hard ? roadHard : roadShared;
            BuildRoadObject(road, track, mat, concrete);
            BuildPillars(road, track, concrete);
        }
        foreach (var p in Platforms) BuildPlatform(p.name, p.top, p.size, track, platformMat, concrete);

        // 6. Рамки
        var gatesRoot = new GameObject("Gates").transform;
        var gates = new List<RaceGate>
        {
            Gate(gatesRoot, "Gate_S1", SharedRoad, 0.12f, 1, RaceRoute.Shared, 1, false, "+1", gateMat, font),
            Gate(gatesRoot, "Gate_S2", SharedRoad, 0.62f, 2, RaceRoute.Shared, 1, false, "+1", gateMat, font),
        };
        float[] at = { 0.2f, 0.5f, 0.8f };
        for (int i = 0; i < 3; i++)
        {
            gates.Add(Gate(gatesRoot, $"Gate_Easy{i + 1}", EasyRoad, at[i], 3 + i, RaceRoute.Easy, 1, false, "+1", gateMat, font));
            gates.Add(Gate(gatesRoot, $"Gate_Hard{i + 1}", HardRoad, at[i] + 0.02f, 3 + i, RaceRoute.Hard, 3, false, "+3", gateMat, font));
        }
        gates.Add(Gate(gatesRoot, "Gate_Finish", FinishRoad, 0.88f, 6, RaceRoute.Shared, 1, true, "ФИНИШ", gateMat, font));

        // Указатели на развилке
        Sign(track, "ПРОСТОЙ\n+1 за рамку", V(11, 9.5f, -6), new Color(0.4f, 0.95f, 0.45f), font);
        Sign(track, "СЛОЖНЫЙ\n+3 за рамку", V(-11, 9.5f, -6), new Color(1f, 0.4f, 0.35f), font);

        // 7. Окружение Strata
        if (withTerrain)
        {
            var footprints = new[] { SharedRoad, EasyRoad, HardRoad, FinishRoad }
                .Select(r => new RaceTerrainBuilder.Footprint { Points = r.Points, HalfWidth = r.Width * 0.5f }).ToList();
            var rects = Platforms.Select(p => new Rect(p.top.x - p.size.x / 2, p.top.z - p.size.y / 2, p.size.x, p.size.y)).ToList();
            RaceTerrainBuilder.Build("RaceWorld", Root + "/Terrain/RaceWorld", 320, 384, footprints, rects);
            SceneManager.SetActiveScene(scene);
        }

        // 8. Картинг, камера, игровая логика и интерфейс
        var kart = (GameObject)PrefabUtility.InstantiatePrefab(kartPrefab, scene);
        kart.name = "Kart";
        kart.transform.SetPositionAndRotation(V(0, 0, -112), Quaternion.identity);
        var controller = kart.GetComponent<KartController>();
        var engine = kart.GetComponent<KartEngine>();
        var body = kart.GetComponent<Rigidbody>();
        var crash = kart.GetComponent<KartCrash>() ?? kart.AddComponent<KartCrash>();
        if (kart.GetComponent<RaceGateContact>() == null) kart.AddComponent<RaceGateContact>();
        Set(crash, "_explosionPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPath));
        SetArray(crash, "_disableOnCrash", new Object[] { controller, engine });

        Camera cam = Camera.main;
        cam.farClipPlane = 2500f;
        cam.transform.position = kart.transform.position + new Vector3(0f, 3f, -6f);
        cam.transform.LookAt(kart.transform.position + Vector3.up * 0.5f);
        Set(cam.gameObject.AddComponent<KartCameraFollow>(), "_target", kart.transform);
        cam.gameObject.AddComponent<PixelLook>();

        var game = new GameObject("Race");
        var score = game.AddComponent<RaceScore>();
        var course = game.AddComponent<RaceCourse>();
        Set(course, "_vehicle", body);
        SetArray(course, "_gates", gates.ToArray());
        Set(course, "_score", score);
        Set(course, "_crash", crash);
        var hud = game.AddComponent<RaceHud>();
        Set(hud, "_course", course);
        Set(hud, "_score", score);
        Set(hud, "_crash", crash);
        Set(game.AddComponent<KartTelemetry>(), "_kart", controller);
        Set(game.AddComponent<KartSettingsMenu>(), "_kart", controller);
        var controls = new SerializedObject(game.AddComponent<ControlsPanel>());
        controls.FindProperty("_extra").stringValue = "R — начать заново\nP — пиксельный режим (вкл / выкл)";
        controls.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings(KartScenePath, ScenePath);
        AssetDatabase.SaveAssets();

        return $"Race scene built: easy {EasyRoad.Length:0} m, hard {HardRoad.Length:0} m, gates {gates.Count}";
    }

    // ───────────────────────────── картинг ─────────────────────────────

    private static GameObject MakeKartPrefab(Scene raceScene)
    {
        Scene kartScene = EditorSceneManager.OpenScene(KartScenePath, OpenSceneMode.Additive);
        GameObject source = kartScene.GetRootGameObjects().First(g => g.name == "Kart");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, KartPrefabPath);
        EditorSceneManager.CloseScene(kartScene, true);
        SceneManager.SetActiveScene(raceScene);
        return prefab;
    }

    // ───────────────────────────── дороги ─────────────────────────────

    private static void Sample(Road road)
    {
        Vector3[] c = road.Control;
        var dense = new List<Vector3>();
        for (int i = 1; i < c.Length - 2; i++)
            for (int k = 0; k < 32; k++)
                dense.Add(CatmullRom(c[i - 1], c[i], c[i + 1], c[i + 2], k / 32f));
        dense.Add(c[c.Length - 2]);

        // Равномерные точки через Step метров по длине
        var pts = new List<Vector3> { dense[0] };
        float carried = 0f;
        for (int i = 1; i < dense.Count; i++)
        {
            Vector3 a = dense[i - 1], b = dense[i];
            float seg = Vector3.Distance(a, b);
            while (carried + seg >= Step)
            {
                a = Vector3.Lerp(a, b, (Step - carried) / seg);
                pts.Add(a);
                seg = Vector3.Distance(a, b);
                carried = 0f;
            }
            carried += seg;
        }
        if (Vector3.Distance(pts[pts.Count - 1], dense[dense.Count - 1]) > 0.3f) pts.Add(dense[dense.Count - 1]);
        else pts[pts.Count - 1] = dense[dense.Count - 1];

        // Сплайн Catmull-Rom перед подъёмом немного «проседает» вниз — не даём дороге уйти под землю
        for (int i = 0; i < pts.Count; i++)
            if (pts[i].y < Lift) pts[i] = new Vector3(pts[i].x, Lift, pts[i].z);

        if (road.EndsOnPlatform)
        {
            Vector3 f = c[c.Length - 1] - c[c.Length - 3];
            pts.Add(pts[pts.Count - 1] + new Vector3(f.x, 0f, f.z).normalized * SeamOverlap);
        }
        if (road.StartsOnPlatform)
        {
            Vector3 f = c[2] - c[0];
            pts.Insert(0, pts[0] - new Vector3(f.x, 0f, f.z).normalized * SeamOverlap);
            // Начало дороги на 2·SeamDrop ниже площадки, плавно возвращаемся к расчётной высоте за 10 м
            float along = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0) along += Vector3.Distance(pts[i - 1], pts[i]);
                if (along > 10f) break;
                pts[i] -= Vector3.up * (2f * SeamDrop * (1f - along / 10f));
            }
        }

        road.Points = pts;
        road.Forward = new List<Vector3>();
        road.Distance = new List<float>();
        float d = 0f;
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 f = i == 0 ? c[2] - c[0]
                : i == pts.Count - 1 ? c[c.Length - 1] - c[c.Length - 3]
                : pts[i + 1] - pts[i - 1];
            road.Forward.Add(f.normalized);
            if (i > 0) d += Vector3.Distance(pts[i - 1], pts[i]);
            road.Distance.Add(d);
        }
    }

    private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
    }

    private static Vector3 Right(Vector3 forward)
    {
        Vector3 flat = new Vector3(forward.x, 0f, forward.z).normalized;
        return Vector3.Cross(Vector3.up, flat).normalized;
    }

    /// <summary>
    /// Полотно дороги: верх (подмеш 0, гоночный материал) и бока с низом (подмеш 1, бетон).
    /// UV верха — как ждёт шейдер Quick Racing Circuits: U — поперёк дороги (0 слева … 1 справа),
    /// V — вдоль, в ширинах дороги, чтобы поребрики и разметка не растягивались.
    /// Поперечного уклона нет: дорога горизонтальна поперёк, наклонена только вдоль.
    /// </summary>
    private static void BuildRoadObject(Road road, Transform parent, Material top, Material sides)
    {
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var triTop = new List<int>();
        var triSide = new List<int>();
        float half = road.Width * 0.5f;
        int n = road.Points.Count;
        Vector3 down = Vector3.down * Thickness;

        // Пять полос вершин на каждую точку: верх (L,R), левый бок (L, L↓), правый бок (R, R↓), низ (L↓, R↓)
        for (int i = 0; i < n; i++)
        {
            Vector3 p = road.Points[i], r = Right(road.Forward[i]) * half;
            Vector3 l = p - r, rr = p + r;
            float vCoord = road.Distance[i] / road.Width;
            v.Add(l); uv.Add(new Vector2(0f, vCoord));
            v.Add(rr); uv.Add(new Vector2(1f, vCoord));
            v.Add(l); uv.Add(new Vector2(0f, vCoord));
            v.Add(l + down); uv.Add(new Vector2(1f, vCoord));
            v.Add(rr); uv.Add(new Vector2(0f, vCoord));
            v.Add(rr + down); uv.Add(new Vector2(1f, vCoord));
            v.Add(l + down); uv.Add(new Vector2(0f, vCoord));
            v.Add(rr + down); uv.Add(new Vector2(1f, vCoord));
        }
        const int S = 8;
        for (int i = 0; i < n - 1; i++)
        {
            int a = i * S, b = (i + 1) * S;
            // верх (смотрит вверх)
            triTop.AddRange(new[] { a + 0, b + 0, a + 1, a + 1, b + 0, b + 1 });
            // левый бок (смотрит влево)
            triSide.AddRange(new[] { a + 2, a + 3, b + 2, b + 2, a + 3, b + 3 });
            // правый бок (смотрит вправо)
            triSide.AddRange(new[] { a + 4, b + 4, a + 5, a + 5, b + 4, b + 5 });
            // низ (смотрит вниз)
            triSide.AddRange(new[] { a + 6, a + 7, b + 6, b + 6, a + 7, b + 7 });
        }

        var mesh = new Mesh { name = road.Name };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(v);
        mesh.SetUVs(0, uv);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(triTop, 0);
        mesh.SetTriangles(triSide, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        string path = $"{Root}/Meshes/{road.Name}.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);

        var go = new GameObject(road.Name);
        go.transform.SetParent(parent, false);
        go.isStatic = true;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = new[] { top, sides };
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        go.AddComponent<RaceSurface>();
    }

    private static void BuildPillars(Road road, Transform parent, Material mat)
    {
        for (int i = 4; i < road.Points.Count - 2; i += 8)
        {
            Vector3 p = road.Points[i];
            float h = p.y - Thickness;
            if (h < 1.2f) continue;
            float w = Mathf.Min(1f, road.Width * 0.15f);
            Box(parent, $"{road.Name}_Pillar", new Vector3(p.x, h * 0.5f, p.z), new Vector3(w, h, w), mat, true)
                .transform.rotation = Quaternion.LookRotation(new Vector3(road.Forward[i].x, 0f, road.Forward[i].z));
        }
    }

    private static void BuildPlatform(string name, Vector3 top, Vector2 size, Transform parent, Material topMat, Material pillarMat)
    {
        Box(parent, name, top - Vector3.up * (SeamDrop + Thickness * 0.5f), new Vector3(size.x, Thickness, size.y), topMat, true)
            .AddComponent<RaceSurface>();
        float h = top.y - Thickness;
        if (h < 1f) return;
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Box(parent, name + "_Pillar", new Vector3(top.x + sx * (size.x * 0.5f - 1.5f), h * 0.5f, top.z + sz * (size.y * 0.5f - 1.5f)),
                    new Vector3(1.2f, h, 1.2f), pillarMat, true);
    }

    // ───────────────────────────── рамки ─────────────────────────────

    private static RaceGate Gate(Transform parent, string name, Road road, float fraction, int order, RaceRoute route,
        int points, bool finish, string label, Material frameMat, Font font)
    {
        int i = Mathf.Clamp(road.Distance.FindIndex(d => d >= fraction * road.Length), 1, road.Points.Count - 2);
        Vector3 f = road.Forward[i];
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(road.Points[i], Quaternion.LookRotation(new Vector3(f.x, 0f, f.z)));

        float inner = road.Width + 0.6f;                // проём чуть шире дороги
        const float height = 3f, bar = 0.3f;
        var trigger = go.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, height * 0.5f, 0f);
        trigger.size = new Vector3(inner, height, 1f);

        var frame = new List<GameObject>
        {
            Box(go.transform, "PostL", new Vector3(-(inner + bar) * 0.5f, height * 0.5f, 0f), new Vector3(bar, height, bar), frameMat, true, true),
            Box(go.transform, "PostR", new Vector3((inner + bar) * 0.5f, height * 0.5f, 0f), new Vector3(bar, height, bar), frameMat, true, true),
            Box(go.transform, "TopBar", new Vector3(0f, height + bar * 0.5f, 0f), new Vector3(inner + 2f * bar, bar, bar), frameMat, true, true),
        }.Select(b => b.GetComponent<Renderer>()).ToArray();

        var gate = go.AddComponent<RaceGate>();
        var so = new SerializedObject(gate);
        so.FindProperty("_order").intValue = order;
        so.FindProperty("_route").enumValueIndex = (int)route;
        so.FindProperty("_points").intValue = points;
        so.FindProperty("_isFinish").boolValue = finish;
        var arr = so.FindProperty("_frame");
        arr.arraySize = frame.Length;
        for (int k = 0; k < frame.Length; k++) arr.GetArrayElementAtIndex(k).objectReferenceValue = frame[k];
        so.ApplyModifiedPropertiesWithoutUndo();

        Text3D(go.transform, label, new Vector3(0f, height + 0.9f, 0f), finish ? new Color(1f, 0.85f, 0.2f) : Color.white, font, 0.22f);
        return gate;
    }

    private static void Sign(Transform parent, string text, Vector3 position, Color color, Font font)
    {
        var holder = new GameObject("Sign " + text).transform;
        holder.SetParent(parent, false);
        holder.position = position;
        Text3D(holder, text, Vector3.zero, color, font, 0.22f);
    }

    private static void Text3D(Transform parent, string text, Vector3 localPos, Color color, Font font, float size)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = font;
        tm.fontSize = 64;
        tm.characterSize = size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
    }

    // ───────────────────────────── помощники ─────────────────────────────

    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material mat, bool collider, bool local = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        if (local) go.transform.localPosition = position; else go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static Material RoadMaterial(string name, Color kerb)
    {
        var source = AssetDatabase.LoadAssetAtPath<Material>(RoadMaterialSource);
        var m = new Material(source) { name = name };
        if (m.HasProperty("_KerbColor")) m.SetColor("_KerbColor", kerb);
        // В шейдере KerbBorderSize — доля ширины под асфальтом по центру, остальное — поребрики по краям
        if (m.HasProperty("_KerbBorderSize")) m.SetFloat("_KerbBorderSize", 0.78f);
        return SaveMaterial(m);
    }

    private static Material LitMaterial(string name, Color color)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", 0.15f);
        return SaveMaterial(m);
    }

    private static Material SaveMaterial(Material m)
    {
        string path = $"{Root}/Materials/{m.name}.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(Object target, string field, Object[] values)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    private static void AddToBuildSettings(params string[] paths)
    {
        var list = EditorBuildSettings.scenes.ToList();
        foreach (string p in paths)
            if (!list.Any(s => s.path == p)) list.Add(new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
