using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Сборка сцены задания №2 «Дрон сквозь рамки» одной кнопкой: меню Tools → Drone → Build DroneGates Scene.
// Создаёт Assets/Scenes/DroneGates.unity: землю, дрона из занятий 4–5, коридор из рамок, GateCourse, камеру и HUD.
// После сборки всё — обычные объекты сцены: их можно двигать и настраивать руками в Inspector
public static class DroneGatesSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/DroneGates.unity";

    // Размеры рамки из эталонной сцены: проём 5 × 4 м, перекладина 0.25 м
    private const float OpeningWidth = 5f;
    private const float OpeningHeight = 4f;
    private const float BarThickness = 0.25f;
    private const float TriggerDepth = 0.5f;

    // Рамки вдоль +Z с шагом 15 м, центры проёмов на разной высоте
    private const float FirstGateZ = 12f;
    private const float GateStep = 15f;
    private static readonly float[] GateHeights = { 2.5f, 4f, 3f, 5f, 3.5f, 4.5f };

    private static readonly Vector3 DroneStart = new Vector3(0f, 2.5f, 0f);

    [MenuItem("Tools/Drone/Build DroneGates Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
            !EditorUtility.DisplayDialog("DroneGates", $"{ScenePath} уже есть. Пересобрать заново?", "Да", "Отмена"))
            return;

        // DefaultGameObjects — сразу с Main Camera и Directional Light
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        Material white = LoadMaterial("whilte", Color.white);
        Material indigo = LoadMaterial("indigo", new Color(0.15f, 0.16f, 0.43f));
        Material orange = LoadMaterial("orange", new Color(1f, 0.55f, 0f));
        Material red = LoadMaterial("red", new Color(0.9f, 0.1f, 0.1f));
        Material gateMaterial = LoadMaterial("gate", new Color(0.9f, 0.9f, 0.9f));

        CreateGround(white);
        Rigidbody drone = CreateDrone(indigo, orange, red);

        Gate[] gates = new Gate[GateHeights.Length];
        for (int i = 0; i < gates.Length; i++)
        {
            Vector3 position = new Vector3(0f, GateHeights[i], FirstGateZ + i * GateStep);
            gates[i] = CreateFrame(i + 1, position, gateMaterial);
        }

        GateCourse course = CreateCourse(drone, gates);
        CreateCamera(drone.transform);
        CreateHud(course, drone);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();

        Selection.activeGameObject = drone.gameObject;
        Debug.Log($"Сцена {ScenePath} собрана: {gates.Length} рамок, дрон в {DroneStart}");
    }

    private static void CreateGround(Material material)
    {
        // Как в занятии 4: куб 200 × 1 × 200, верх на y = 0. Сдвинут по Z, чтобы покрыть весь коридор
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.position = new Vector3(0f, -0.5f, 40f);
        ground.transform.localScale = new Vector3(200f, 1f, 200f);
        ground.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static Rigidbody CreateDrone(Material bodyMaterial, Material rotorMaterial, Material noseMaterial)
    {
        GameObject drone = new GameObject("Drone");
        drone.transform.position = DroneStart;

        // Параметры из занятия 4. Одинаковые с DroneManual / DroneAutoLevel — иначе сравнение нечестное
        Rigidbody body = drone.AddComponent<Rigidbody>();
        body.mass = 1f;
        body.linearDamping = 0f;
        body.angularDamping = 1f;
        body.useGravity = true;
        body.isKinematic = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        // Перекладина тонкая (0.25 м): непрерывная проверка, чтобы быстрый дрон не «проскочил» касание
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        BoxCollider collider = drone.AddComponent<BoxCollider>();
        collider.size = new Vector3(0.6f, 0.15f, 0.6f);

        // Визуальные части без коллайдеров: столкновения считает только BoxCollider корня
        CreateVisual(drone.transform, "Body", PrimitiveType.Cube, Vector3.zero,
            new Vector3(0.45f, 0.12f, 0.45f), bodyMaterial);
        int rotor = 1;
        foreach (float x in new[] { -0.3f, 0.3f })
        foreach (float z in new[] { -0.3f, 0.3f })
        {
            CreateVisual(drone.transform, $"Rotor{rotor++}", PrimitiveType.Cylinder, new Vector3(x, 0.08f, z),
                new Vector3(0.3f, 0.01f, 0.3f), rotorMaterial);
        }
        // Красный нос показывает «вперёд» (+Z)
        CreateVisual(drone.transform, "Nose", PrimitiveType.Cube, new Vector3(0f, 0f, 0.3f),
            new Vector3(0.1f, 0.1f, 0.2f), noseMaterial);

        drone.AddComponent<DroneLift>();
        drone.AddComponent<DroneManualAttitude>();
        drone.AddComponent<DroneAutoLevel>();
        drone.AddComponent<DroneGateContact>();

        return body;
    }

    private static void CreateVisual(Transform parent, string name, PrimitiveType type, Vector3 localPosition,
        Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static Gate CreateFrame(int number, Vector3 position, Material material)
    {
        // Корень рамки: его +Z — направление пролёта, BoxCollider-триггер заполняет проём
        GameObject root = new GameObject($"Frame{number}");
        root.transform.position = position;

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(OpeningWidth, OpeningHeight, TriggerDepth);

        // Перекладины снаружи проёма; верх и низ шире на две толщины — закрывают углы
        float sideX = (OpeningWidth + BarThickness) / 2f;
        float barY = (OpeningHeight + BarThickness) / 2f;
        float outerWidth = OpeningWidth + 2f * BarThickness;
        Renderer[] bars =
        {
            CreateBar(root.transform, "Top", new Vector3(0f, barY, 0f),
                new Vector3(outerWidth, BarThickness, BarThickness), material),
            CreateBar(root.transform, "Bottom", new Vector3(0f, -barY, 0f),
                new Vector3(outerWidth, BarThickness, BarThickness), material),
            CreateBar(root.transform, "Left", new Vector3(-sideX, 0f, 0f),
                new Vector3(BarThickness, OpeningHeight, BarThickness), material),
            CreateBar(root.transform, "Right", new Vector3(sideX, 0f, 0f),
                new Vector3(BarThickness, OpeningHeight, BarThickness), material),
        };

        Gate gate = root.AddComponent<Gate>();
        SerializedObject serialized = new SerializedObject(gate);
        SetArray(serialized.FindProperty("_frame"), bars);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return gate;
    }

    // Коллайдер куба оставляем: именно о перекладину дрон может удариться
    private static Renderer CreateBar(Transform parent, string name, Vector3 localPosition, Vector3 localScale,
        Material material)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = name;
        bar.transform.SetParent(parent, false);
        bar.transform.localPosition = localPosition;
        bar.transform.localScale = localScale;
        Renderer renderer = bar.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    private static GateCourse CreateCourse(Rigidbody drone, Gate[] gates)
    {
        GameObject root = new GameObject("GateCourse");
        GateCourse course = root.AddComponent<GateCourse>();

        SerializedObject serialized = new SerializedObject(course);
        serialized.FindProperty("_vehicle").objectReferenceValue = drone;
        SetArray(serialized.FindProperty("_gates"), gates);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return course;
    }

    private static void CreateCamera(Transform drone)
    {
        // Та же схема, что у Drone.prefab: CameraRig (DroneCamera) → CameraPivot (наклон) → Main Camera (дистанция)
        GameObject rig = new GameObject("CameraRig");
        rig.transform.position = drone.position;

        GameObject pivot = new GameObject("CameraPivot");
        pivot.transform.SetParent(rig.transform, false);
        pivot.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);

        Camera camera = Camera.main;
        camera.transform.SetParent(pivot.transform, false);
        camera.transform.localPosition = new Vector3(0f, 0f, -7f);
        camera.transform.localRotation = Quaternion.identity;
        // Без этого компонента URP пишет в Console предупреждение про additional camera data
        if (!camera.TryGetComponent(out UniversalAdditionalCameraData _))
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>();

        DroneCamera droneCamera = rig.AddComponent<DroneCamera>();
        SerializedObject serialized = new SerializedObject(droneCamera);
        serialized.FindProperty("target").objectReferenceValue = drone;
        serialized.FindProperty("cameraPivot").objectReferenceValue = pivot.transform;
        serialized.FindProperty("cameraTransform").objectReferenceValue = camera.transform;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateHud(GateCourse course, Rigidbody drone)
    {
        GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Text status = CreatePanel(canvasObject.transform, "StatusPanel", new Vector2(0f, 1f),
            new Vector2(20f, -20f), new Vector2(460f, 420f), "");

        CreatePanel(canvasObject.transform, "ControlsPanel", new Vector2(1f, 1f),
            new Vector2(-20f, -20f), new Vector2(420f, 330f),
            "<b>Управление</b>\n" +
            "Space / Left Ctrl — газ ↑ / ↓\n" +
            "W / S — тангаж (нос вниз / вверх)\n" +
            "A / D — крен\n" +
            "Q / E — рыскание\n" +
            "T — стабилизатор вкл / выкл\n" +
            "R — начать заново\n" +
            "ПКМ + мышь — камера, колёсико — зум");

        GateHud hud = canvasObject.AddComponent<GateHud>();
        SerializedObject serialized = new SerializedObject(hud);
        serialized.FindProperty("course").objectReferenceValue = course;
        serialized.FindProperty("drone").objectReferenceValue = drone;
        serialized.FindProperty("autoLevel").objectReferenceValue = drone.GetComponent<DroneAutoLevel>();
        serialized.FindProperty("statusText").objectReferenceValue = status;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // Полупрозрачная панель в углу экрана (corner — якорь: (0,1) слева сверху, (1,1) справа сверху) с текстом внутри
    private static Text CreatePanel(Transform canvas, string name, Vector2 corner, Vector2 offset, Vector2 size,
        string content)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = corner;
        panelRect.anchorMax = corner;
        panelRect.pivot = corner;
        panelRect.anchoredPosition = offset;
        panelRect.sizeDelta = size;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(panel.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 12f);
        textRect.offsetMax = new Vector2(-16f, -12f);

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 26;
        text.color = Color.white;
        text.supportRichText = true;
        text.alignment = TextAnchor.UpperLeft;
        text.text = content;
        return text;
    }

    private static void SetArray(SerializedProperty array, IReadOnlyList<Object> items)
    {
        array.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    // Берём материал из Assets/Materials, а если его нет — создаём (URP Lit) и сохраняем туда же
    private static Material LoadMaterial(string name, Color color)
    {
        string path = $"Assets/Materials/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // R в GateHud перезагружает сцену по buildIndex — для этого сцена должна быть в Build Settings
    private static void AddToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == ScenePath)) return;

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
