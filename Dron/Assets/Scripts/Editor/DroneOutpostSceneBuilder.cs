using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Сцена «Аванпост в пустыне»: меню Tools → Drone → Build DroneOutpost Scene.
// Берёт DroneGates.unity целиком (дрон с моделью, GateCourse, камера, HUD, ветер, баннер — всё уже настроено)
// и копирует в DroneOutpost.unity. В копии прямой коридор рамок заменяется петляющей трассой:
// слалом вокруг батарей, облёт контейнера, два перекрёстка Corridor_X насквозь, повороты у цилиндров
// и три зоны ветра (WindArea). Окружение — дети Outpost, рамки — Course, зоны ветра — WindAreas
public static class DroneOutpostSceneBuilder
{
    private const string SourcePath = "Assets/Scenes/DroneGates.unity";
    private const string ScenePath = "Assets/Scenes/DroneOutpost.unity";
    private const string Pack = "Assets/Sci-Fi Styled Modular Pack/Prefabs/";

    // Рамки в Corridor_X меньше обычных (5 × 4): проход перекрёстка 4 м в ширину и 3.62 м в высоту
    // (пол 0.19, потолок 3.81). Рамка 3.2 × 2.6 с перекладиной 0.15 снаружи 3.5 × 2.9 — помещается с запасом
    private const float SmallWidth = 3.2f;
    private const float SmallHeight = 2.6f;
    private const float SmallBar = 0.15f;

    private struct GateSpec
    {
        public Vector3 Position;
        public float Yaw;        // куда смотрит +Z рамки — направление пролёта, градусы
        public bool Small;       // маленькая рамка внутри Corridor_X
        public GateSpec(float x, float y, float z, float yaw, bool small = false)
        {
            Position = new Vector3(x, y, z);
            Yaw = yaw;
            Small = small;
        }
    }

    // Трасса (вид сверху: x — вправо, z — вперёд от старта). Центры проёмов на разной высоте
    private static readonly GateSpec[] Gates =
    {
        new GateSpec(0f, 2.5f, 12f, 0f),            // 1: старт, прямо
        new GateSpec(0f, 3.0f, 28f, 0f),            // 2: за слаломной колонной на линии 1→2
        new GateSpec(12f, 3.2f, 38f, 50f),          // 3: вправо, за контейнером; зона бокового ветра
        new GateSpec(16f, 2.0f, 52f, 0f, true),     // 4: вход в первый Corridor_X
        new GateSpec(16f, 2.0f, 60f, 0f, true),     // 5: выход из него
        new GateSpec(2f, 2.0f, 80f, -90f, true),    // 6: поворот налево, вход во второй Corridor_X (по оси X)
        new GateSpec(-4f, 2.0f, 80f, -90f, true),   // 7: выход из него
        new GateSpec(-14f, 3.5f, 92f, 0f),          // 8: поворот направо; зона бокового ветра
        new GateSpec(-14f, 3.0f, 106f, 0f),         // 9: финиш; нисходящий поток
    };

    // Линия «правильного» полёта через все рамки с обходом препятствий — по ней проверяем, что трасса проходима.
    // Это не подсказка игроку, а проверка из правил: где-то должен существовать свободный путь
    private static readonly Vector3[] Route =
    {
        new Vector3(0f, 2.5f, 0f), new Vector3(0f, 2.5f, 12f),
        new Vector3(2.6f, 2.8f, 20f),                                 // справа от колонны из батарей
        new Vector3(0f, 3.0f, 28f),
        new Vector3(3.0f, 3.1f, 36.5f),                               // слева-сверху мимо контейнера
        new Vector3(12f, 3.2f, 38f),
        new Vector3(16f, 2.4f, 45f),                                  // выровняться перед входом в коридор
        new Vector3(16f, 2.0f, 52f), new Vector3(16f, 2.0f, 56f), new Vector3(16f, 2.0f, 60f),
        new Vector3(16f, 2.5f, 68f), new Vector3(13f, 2.5f, 76f), new Vector3(9f, 2.2f, 80f),   // поворот у цилиндра
        new Vector3(2f, 2.0f, 80f), new Vector3(0f, 2.0f, 80f), new Vector3(-4f, 2.0f, 80f),
        new Vector3(-10f, 2.5f, 80f), new Vector3(-13f, 3.0f, 85f),                            // поворот у цилиндра
        new Vector3(-14f, 3.5f, 92f), new Vector3(-14f, 3.0f, 106f), new Vector3(-14f, 2.5f, 114f),
    };

    private static Transform root;

    [MenuItem("Tools/Drone/Build DroneOutpost Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
            !EditorUtility.DisplayDialog("DroneOutpost", $"{ScenePath} уже есть. Пересобрать заново?", "Да", "Отмена"))
            return;

        BuildScene();
    }

    // Сама сборка, без вопросов пользователю (их задаёт Build) — так её можно вызвать и из скрипта
    public static void BuildScene()
    {
        AssetDatabase.DeleteAsset(ScenePath);
        if (!AssetDatabase.CopyAsset(SourcePath, ScenePath))
        {
            Debug.LogError($"Не удалось скопировать {SourcePath}");
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        root = new GameObject("Outpost").transform;

        MakeDesertGround();
        BuildPads();
        Gate[] gates = BuildCourse();
        BuildObstacles();
        BuildCorridors();
        BuildDecor();
        BuildSilos();
        BuildWindAreas();
        SetupDesertSky();

        int blocked = CheckRoute();
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings();

        Debug.Log($"Сцена {ScenePath} собрана: {gates.Length} рамок, {root.childCount} объектов окружения, " +
                  (blocked == 0 ? "путь через все рамки свободен" : $"на пути {blocked} точек с препятствием ближе 0.7 м!"));
    }

    // Белый куб-земля из DroneGates → песок. 1200 м: край земли (600 м) дальше дальности камеры (1000 м по диагонали
    // не достаёт до угла, а туман к 500 м сплошной) — края не видно ни с какой точки трассы
    private static void MakeDesertGround()
    {
        GameObject ground = GameObject.Find("Ground");
        ground.transform.position = new Vector3(0f, -0.5f, 40f);
        ground.transform.localScale = new Vector3(1200f, 1f, 1200f);
        ground.GetComponent<Renderer>().sharedMaterial = LoadDesertSand();
    }

    // Копия Sand из примера пакета, но светлее и менее жёлтая: исходный материал пакета не трогаем
    private static Material LoadDesertSand()
    {
        const string path = "Assets/Materials/DesertSand.mat";
        Material sand = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (sand != null) return sand;

        Material source = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Sci-Fi Styled Modular Pack/Example scenes/Materials/Sand.mat");
        sand = new Material(source) { color = new Color(0.86f, 0.78f, 0.62f) };
        AssetDatabase.CreateAsset(sand, path);
        return sand;
    }

    // Площадка старта под дроном (3 × 3 плитки по 4 м) и площадка посадки за финишной рамкой
    private static void BuildPads()
    {
        for (int x = -1; x <= 1; x++)
        for (int z = -1; z <= 1; z++)
        {
            Place("Floors/floor_2", new Vector3(x * 4f, 0f, z * 4f));
            Place("Floors/floor_5", new Vector3(-14f + x * 4f, 0f, 118f + z * 4f));
        }
    }

    // Рамки DroneGates (прямой коридор) убираем и ставим трассу; GateCourse получает новый список по порядку
    private static Gate[] BuildCourse()
    {
        foreach (Gate old in Object.FindObjectsByType<Gate>(FindObjectsSortMode.None)) Object.DestroyImmediate(old.gameObject);

        Transform course = new GameObject("Course").transform;
        Material material = DroneGatesSceneBuilder.LoadMaterial("gate", new Color(0.9f, 0.9f, 0.9f));
        Gate[] gates = new Gate[Gates.Length];
        for (int i = 0; i < Gates.Length; i++)
        {
            GateSpec spec = Gates[i];
            gates[i] = spec.Small
                ? DroneGatesSceneBuilder.CreateFrame(i + 1, spec.Position, spec.Yaw, material, SmallWidth, SmallHeight, SmallBar)
                : DroneGatesSceneBuilder.CreateFrame(i + 1, spec.Position, spec.Yaw, material, 5f, 4f, 0.25f);
            gates[i].transform.SetParent(course, true);

            // Обычные рамки «висят» между двумя батареями-опорами (в осях рамки x = ±5.5)
            if (spec.Small) continue;
            Quaternion rotation = Quaternion.Euler(0f, spec.Yaw, 0f);
            Vector3 ground = new Vector3(spec.Position.x, 0f, spec.Position.z);
            Place("Machines/Battery_medium", ground + rotation * new Vector3(-5.5f, 0f, 0f), spec.Yaw);
            Place("Machines/Battery_medium", ground + rotation * new Vector3(5.5f, 0f, 0f), spec.Yaw);
        }

        GateCourse gateCourse = Object.FindAnyObjectByType<GateCourse>();
        SerializedObject serialized = new SerializedObject(gateCourse);
        DroneGatesSceneBuilder.SetArray(serialized.FindProperty("_gates"), gates);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return gates;
    }

    // Препятствия прямо на прямой между рамками — их надо облетать
    private static void BuildObstacles()
    {
        // Слалом: колонна из двух батарей (7.8 м — не перепрыгнуть) на линии рамок 1 → 2
        Place("Machines/Battery_medium", new Vector3(0f, 0f, 20f));
        Place("Machines/Battery_medium", new Vector3(0f, 3.88f, 20f));
        // Контейнер (3.1 × 3.5 м) на линии рамок 2 → 3
        Place("Machines/container_big", new Vector3(6f, 0f, 33f), 15f);

        // Цилиндры с внутренней стороны поворотов: срежешь угол — врежешься.
        // Cylinder_16_extended 2 × 2 × 2 м, масштаб (1.5, 3, 1.5) → 3 м в ширину, 6 м в высоту
        foreach (Vector3 position in new[] { new Vector3(11f, 0f, 70f), new Vector3(-9f, 0f, 86f) })
        {
            GameObject pillar = Place("Extended Primitives/Cylinder_16_extended", position);
            pillar.transform.localScale = new Vector3(1.5f, 3f, 1.5f);
        }
    }

    // Два перекрёстка коридоров: первый пролетаем вдоль Z, второй — вдоль X
    private static void BuildCorridors()
    {
        Place("Corridors/Corridor_X", new Vector3(16f, 0f, 56f));
        Place("Corridors/Corridor_X", new Vector3(0f, 0f, 80f));
    }

    // Остальная база — в стороне от трассы, для вида
    private static void BuildDecor()
    {
        Place("Machines/torpedo_docking_station_2_side", new Vector3(-22f, 0f, 30f));
        Place("Corridors/Corridor_T", new Vector3(32f, 0f, 16f));
        Place("Machines/Capacitor", new Vector3(28f, 0f, 40f));
        Place("Machines/generator", new Vector3(27f, 0f, 70f));
        Place("Machines/generator", new Vector3(30f, 0f, 70f));
        Place("Machines/Battery_big", new Vector3(30f, 0f, 90f));
        Place("Machines/shield_generator", new Vector3(-30f, 0f, 62f));
        Place("Machines/container_big", new Vector3(-8f, 0f, 48f));
        Place("Machines/container_small", new Vector3(-5f, 0f, 46f));
        Place("Machines/storage_container_big", new Vector3(-26f, 0f, 104f));
        Place("Machines/storage_container_small", new Vector3(-26f, 1.1f, 104f));
    }

    // Силосы вдали — как цилиндры в примере пакета, только крупнее: задают масштаб и горизонт
    private static void BuildSilos()
    {
        Vector3[] positions =
        {
            new Vector3(-45f, 0f, 30f), new Vector3(-38f, 0f, 75f), new Vector3(-50f, 0f, 120f),
            new Vector3(45f, 0f, 45f), new Vector3(48f, 0f, 100f), new Vector3(35f, 0f, -20f),
            new Vector3(-30f, 0f, -25f), new Vector3(10f, 0f, 145f),
        };
        foreach (Vector3 position in positions)
        {
            GameObject silo = Place("Extended Primitives/Cylinder_16_extended", position);
            silo.transform.localScale = new Vector3(4f, 7f, 4f); // 8 м в ширину, 14 м в высоту
        }
    }

    // Три зоны ветра у рамок. Сила подобрана так, чтобы сносило заметно, но пролёт оставался возможным:
    // боковой ветер 4–4.6 м/с даёт ускорение сноса ≈ ½·ρ·Cd·A·w²/m ≈ 0.9–1.2 м/с² (A = 0.09 м² — бок дрона),
    // за ~1.6 с в зоне — снос 1.1–1.5 м без поправки, а запас в рамке 5 м — 2.2 м с каждой стороны.
    // Нисходящий поток 2.5 м/с бьёт в «крышу» (A = 0.36 м²): ≈ 1.4 м/с² вниз — гасится газом (Space даёт +7 м/с²)
    private static void BuildWindAreas()
    {
        Transform areas = new GameObject("WindAreas").transform;
        CreateWindArea(areas, "CrossWind_Frame3", new Vector3(12f, 3.5f, 38f), new Vector3(8f, 7f, 8f),
            new Vector3(3f, 0f, -3.5f));
        CreateWindArea(areas, "CrossWind_Frame8", new Vector3(-14f, 3.5f, 91f), new Vector3(8f, 7f, 10f),
            new Vector3(4f, 0f, 0f));
        CreateWindArea(areas, "Downdraft_Frame9", new Vector3(-14f, 4f, 104f), new Vector3(8f, 8f, 8f),
            new Vector3(0f, -2.5f, 0f));
    }

    private static void CreateWindArea(Transform parent, string name, Vector3 centre, Vector3 size, Vector3 wind)
    {
        GameObject area = new GameObject(name);
        area.transform.SetParent(parent, false);
        area.transform.position = centre;
        BoxCollider box = area.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;

        // Пылинки зоны — заметнее общих (голубее и плотнее), чтобы зону было видно издалека
        GameObject particles = new GameObject("Streaks");
        particles.transform.SetParent(area.transform, false);
        ParticleSystem streaks = DroneGatesSceneBuilder.SetupWindStreaks(particles, size, new Color(0.35f, 0.6f, 0.95f, 0.7f));

        WindArea windArea = area.AddComponent<WindArea>();
        SerializedObject serialized = new SerializedObject(windArea);
        serialized.FindProperty("windVelocity").vector3Value = wind;
        serialized.FindProperty("streaks").objectReferenceValue = streaks;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // Небо пустыни без шва (правило: дымка земли и горизонт одного цвета).
    // Процедурное небо + туман; цвет тумана берём прямо с отрисованного горизонта неба
    private static void SetupDesertSky()
    {
        string skyPath = "Assets/Materials/DesertSky.mat";
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(sky, skyPath);
        }
        // Нейтральный оттенок и бледная «земля» неба: горизонт выходит светлой дымкой, а не жёлто-зелёной полосой
        sky.SetFloat("_SunSize", 0.04f);
        sky.SetFloat("_AtmosphereThickness", 1f);
        sky.SetColor("_SkyTint", new Color(0.5f, 0.5f, 0.5f));
        sky.SetColor("_GroundColor", new Color(0.78f, 0.76f, 0.72f));
        sky.SetFloat("_Exposure", 1.2f);
        EditorUtility.SetDirty(sky);

        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;

        // Тёплое солнце пустыни
        Light sun = Object.FindAnyObjectByType<Light>();
        if (sun != null && sun.type == LightType.Directional)
        {
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 1.15f;
            sun.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            RenderSettings.sun = sun;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.006f; // к 300 м туман почти сплошной: exp(-(0.006·300)²) ≈ 0.04
        // Сверху (выше ~20 м) видно и небо «под горизонтом» (_GroundColor) — оно тоже должно быть цвета тумана.
        // Два прохода: красим низ неба в цвет горизонта, горизонт от этого чуть меняется — берём его ещё раз
        for (int pass = 0; pass < 2; pass++)
        {
            Color horizon = SampleHorizon();
            sky.SetColor("_GroundColor", horizon);
            RenderSettings.fogColor = horizon;
        }
        DynamicGI.UpdateEnvironment();
    }

    // Рисуем одно небо камерой, смотрящей ровно на горизонт, и берём цвет чуть выше середины кадра
    private static Color SampleHorizon()
    {
        GameObject probe = new GameObject("HorizonProbe");
        Camera camera = probe.AddComponent<Camera>();
        probe.AddComponent<UniversalAdditionalCameraData>(); // без него URP пишет предупреждение в Console
        camera.cullingMask = 0;                    // только небо, без объектов
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.transform.SetPositionAndRotation(new Vector3(0f, 2f, 0f), Quaternion.identity);

        RenderTexture target = new RenderTexture(64, 64, 16);
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        Texture2D pixels = new Texture2D(64, 64, TextureFormat.RGB24, false);
        pixels.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
        // Строки 32–33 из 64 — ровно линия горизонта: именно там затуманенная даль земли встречается с небом
        Color horizon = (pixels.GetPixel(32, 32) + pixels.GetPixel(32, 33)) / 2f;
        horizon.a = 1f;
        RenderTexture.active = null;

        camera.targetTexture = null;
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(pixels);
        Object.DestroyImmediate(probe);
        return horizon;
    }

    // Проверка из правил: трассу можно пройти. Идём по линии Route шагами 0.25 м и смотрим, нет ли
    // в радиусе 0.7 м (полкорпуса 0.3 м + запас 0.4 м) чего-то твёрдого, кроме перекладин рамок.
    // Заодно пишем, сколько точек пути ближе 1.5 м к препятствию — это «тесные» места
    private static int CheckRoute()
    {
        // Только что поставленные объекты физика ещё «не видела»: без SyncTransforms коллайдеры стоят в нуле
        Physics.SyncTransforms();
        int blocked = 0, tight = 0, samples = 0;
        for (int i = 0; i + 1 < Route.Length; i++)
        {
            float length = Vector3.Distance(Route[i], Route[i + 1]);
            for (float t = 0f; t < length; t += 0.25f)
            {
                Vector3 point = Vector3.Lerp(Route[i], Route[i + 1], t / length);
                samples++;
                if (HitsSolid(point, 0.7f))
                {
                    blocked++;
                    Debug.LogWarning($"Путь между точками {i} и {i + 1} упирается в препятствие у {point}");
                }
                else if (HitsSolid(point, 1.5f)) tight++;
            }
        }
        Debug.Log($"Проверка пути: {samples} точек, свободно в радиусе 0.7 м — {samples - blocked}, " +
                  $"из них теснее 1.5 м — {tight}");
        return blocked;
    }

    private static bool HitsSolid(Vector3 point, float radius)
    {
        foreach (Collider collider in Physics.OverlapSphere(point, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (collider.GetComponentInParent<Gate>() != null) continue;      // перекладины — часть задачи, не стена
            if (collider.attachedRigidbody != null) continue;                 // сам дрон
            return true;
        }
        return false;
    }

    private static GameObject Place(string prefab, Vector3 position, float yaw = 0f)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}{prefab}.prefab");
        if (asset == null)
        {
            Debug.LogError($"Нет префаба {prefab}");
            return null;
        }

        // InstantiatePrefab, а не Instantiate: в сцене остаётся связь с префабом пакета
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
        instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        return instance;
    }

    private static void AddToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == ScenePath)) return;

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
