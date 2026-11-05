using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Сцена «Аванпост в пустыне»: меню Tools → Drone → Build DroneOutpost Scene.
// Берёт DroneGates.unity целиком (дрон, рамки, GateCourse, камера, HUD, ветер, баннер — всё уже настроено)
// и копирует в DroneOutpost.unity; в копии земля становится песком, а вокруг коридора рамок строится аванпост
// из Sci-Fi Styled Modular Pack. Рамки остаются на своих местах — их достижимость уже проверена.
// Всё окружение — дети объекта Outpost: его можно двигать, удалять и дополнять руками
public static class DroneOutpostSceneBuilder
{
    private const string SourcePath = "Assets/Scenes/DroneGates.unity";
    private const string ScenePath = "Assets/Scenes/DroneOutpost.unity";
    private const string Pack = "Assets/Sci-Fi Styled Modular Pack/Prefabs/";

    // Коридор полёта: в этой коробке не должно быть ни одного коллайдера окружения.
    // Рамка снаружи ±2.75 м, плюс запас на снос ветром; по высоте — с запасом над верхом самой высокой рамки (7 м)
    private static readonly Bounds FlightCorridor = new Bounds(new Vector3(0f, 4.9f, 50f), new Vector3(8.8f, 9.2f, 110f));

    // z рамок в DroneGates (FirstGateZ = 12, шаг 15) — у каждой по паре «опор»-батарей
    private static readonly float[] GateZ = { 12f, 27f, 42f, 57f, 72f, 87f };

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
        BuildGatePylons();
        BuildLeftSide();
        BuildRightSide();
        BuildBridge(34.5f);
        BuildBridge(64.5f);
        BuildSilos();
        SetupDesertSky();

        int blocked = CheckFlightCorridor();
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings();

        Debug.Log($"Сцена {ScenePath} собрана: {root.childCount} объектов окружения, " +
                  (blocked == 0 ? "коридор полёта свободен" : $"в коридоре полёта {blocked} лишних коллайдеров!"));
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

    // Площадка старта под дроном (3 × 3 плитки по 4 м) и площадка посадки за последней рамкой
    private static void BuildPads()
    {
        for (int x = -1; x <= 1; x++)
        for (int z = -1; z <= 1; z++)
        {
            Place("Floors/floor_2", new Vector3(x * 4f, 0f, z * 4f));
            Place("Floors/floor_5", new Vector3(x * 4f, 0f, 102f + z * 4f));
        }
    }

    // Каждая рамка «висит» между двумя энергобатареями: так рамки выглядят частью базы
    private static void BuildGatePylons()
    {
        foreach (float z in GateZ)
        {
            Place("Machines/Battery_medium", new Vector3(-5.5f, 0f, z));
            Place("Machines/Battery_medium", new Vector3(5.5f, 0f, z));
        }
    }

    // Слева — жилые модули: перекрёстки коридоров (12 × 12 м) с контейнерами между ними
    private static void BuildLeftSide()
    {
        Place("Corridors/Corridor_X", new Vector3(-17f, 0f, 20f));
        Place("Corridors/Corridor_X", new Vector3(-17f, 0f, 48f));
        Place("Corridors/Corridor_T", new Vector3(-17f, 0f, 76f));
        Place("Machines/container_big", new Vector3(-10f, 0f, 34f));
        Place("Machines/container_small", new Vector3(-9f, 0f, 30f));
        Place("Machines/storage_container_big", new Vector3(-10f, 0f, 62f));
        Place("Machines/storage_container_small", new Vector3(-10f, 1.1f, 62f));
    }

    // Справа — техзона: док торпед, конденсатор, генераторы, склад контейнеров, генератор щита
    private static void BuildRightSide()
    {
        Place("Machines/torpedo_docking_station_2_side", new Vector3(15f, 0f, 18f));
        Place("Machines/Capacitor", new Vector3(13f, 0f, 37f));
        Place("Machines/generator", new Vector3(10.5f, 0f, 50f));
        Place("Machines/generator", new Vector3(13.5f, 0f, 50f));
        Place("Machines/Battery_big", new Vector3(13f, 0f, 62f));
        Place("Machines/container_big", new Vector3(11f, 0f, 74f));
        Place("Machines/container_big", new Vector3(14.5f, 0f, 74f));
        Place("Machines/container_big", new Vector3(11f, 3.1f, 74f), 30f);
        Place("Machines/shield_generator", new Vector3(14f, 0f, 90f));
    }

    // Мост над коридором на высоте 10 м: настил из плиток, перила из полустенок, опоры из кубов по краям.
    // Самая высокая рамка кончается на 7 м, камера сзади-сверху поднимается примерно до 9.5 м — мост выше обоих
    private static void BuildBridge(float z)
    {
        const float deckY = 10f;
        for (float x = -10f; x <= 10f; x += 4f)
        {
            Place("Floors/floor_2", new Vector3(x, deckY, z));
            // Перила по обоим краям настила; полустенка 4 × 2.2 м, толщина вдоль z
            Place("Walls/Half walls/decorative_half_wall_1_LOD", new Vector3(x, deckY + 0.2f, z - 2f));
            Place("Walls/Half walls/decorative_half_wall_1_LOD", new Vector3(x, deckY + 0.2f, z + 2f), 180f);
        }

        // Опоры: столбики кубов 2 × 2 × 2 м до низа настила, далеко от коридора (x = ±13)
        foreach (float x in new[] { -13f, 13f })
            for (float y = 0f; y < deckY; y += 2f)
                Place("Extended Primitives/Cube_1x1_extended", new Vector3(x, y, z));
    }

    // Силосы вдали — как цилиндры в примере пакета, только крупнее: задают масштаб и горизонт
    private static void BuildSilos()
    {
        Vector3[] positions =
        {
            new Vector3(-45f, 0f, 30f), new Vector3(-38f, 0f, 70f), new Vector3(-50f, 0f, 110f),
            new Vector3(40f, 0f, 45f), new Vector3(48f, 0f, 95f), new Vector3(35f, 0f, -20f),
            new Vector3(-30f, 0f, -25f), new Vector3(10f, 0f, 140f),
        };
        foreach (Vector3 position in positions)
        {
            GameObject silo = Place("Extended Primitives/Cylinder_16_extended", position);
            silo.transform.localScale = new Vector3(4f, 7f, 4f); // 8 м в ширину, 14 м в высоту
        }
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

    // Проверка из правил: всё, что игрок должен пролететь, должно быть достижимо — в коридоре нет чужих коллайдеров
    private static int CheckFlightCorridor()
    {
        // Только что поставленные объекты физика ещё «не видела»: без SyncTransforms bounds у коллайдеров
        // остаются в начале координат, и проверка была бы неверной
        Physics.SyncTransforms();
        int blocked = 0;
        foreach (Collider collider in root.GetComponentsInChildren<Collider>())
        {
            if (!collider.bounds.Intersects(FlightCorridor)) continue;
            blocked++;
            Debug.LogWarning($"Коллайдер {collider.name} задевает коридор полёта: {collider.bounds}", collider);
        }
        return blocked;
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
