using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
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
        AddAirControls();
        AddUxElements();
        UseDroneModel();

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
        drone.AddComponent<DroneAirDrag>();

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
        return CreateFrame(number, position, 0f, material, OpeningWidth, OpeningHeight, BarThickness);
    }

    // Рамка любого размера и поворота (yaw — куда смотрит её +Z, т.е. куда надо пролетать).
    // Нужна сцене DroneOutpost: там трасса петляет, а внутри Corridor_X стоят рамки поменьше
    internal static Gate CreateFrame(int number, Vector3 position, float yaw, Material material,
        float openingWidth, float openingHeight, float barThickness)
    {
        // Корень рамки: его +Z — направление пролёта, BoxCollider-триггер заполняет проём
        GameObject root = new GameObject($"Frame{number}");
        root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(openingWidth, openingHeight, TriggerDepth);

        // Перекладины снаружи проёма; верх и низ шире на две толщины — закрывают углы
        float sideX = (openingWidth + barThickness) / 2f;
        float barY = (openingHeight + barThickness) / 2f;
        float outerWidth = openingWidth + 2f * barThickness;
        Renderer[] bars =
        {
            CreateBar(root.transform, "Top", new Vector3(0f, barY, 0f),
                new Vector3(outerWidth, barThickness, barThickness), material),
            CreateBar(root.transform, "Bottom", new Vector3(0f, -barY, 0f),
                new Vector3(outerWidth, barThickness, barThickness), material),
            CreateBar(root.transform, "Left", new Vector3(-sideX, 0f, 0f),
                new Vector3(barThickness, openingHeight, barThickness), material),
            CreateBar(root.transform, "Right", new Vector3(sideX, 0f, 0f),
                new Vector3(barThickness, openingHeight, barThickness), material),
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
        // GraphicRaycaster обязателен: без него EventSystem не находит под мышью ни одной галочки и ползунка
        GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Text status = CreatePanel(canvasObject.transform, "StatusPanel", new Vector2(0f, 1f),
            new Vector2(20f, -20f), new Vector2(460f, 420f), "");

        CreatePanel(canvasObject.transform, "ControlsPanel", new Vector2(1f, 1f),
            new Vector2(-20f, -20f), new Vector2(560f, 400f),
            "<b>Управление</b>\n" +
            "Space / Left Ctrl — газ ↑ / ↓\n" +
            "W / S — тангаж (нос вниз / вверх)\n" +
            "A / D — крен\n" +
            "Q / E — рыскание\n" +
            "T — стабилизатор вкл / выкл\n" +
            "G — сопротивление воздуха вкл / выкл\n" +
            "V — ветер вкл / выкл\n" +
            "R — начать заново\n" +
            "ПКМ + мышь — камера, колёсико — зум\n" +
            "Ветер — панель «Воздух» слева снизу");

        GateHud hud = canvasObject.AddComponent<GateHud>();
        SerializedObject serialized = new SerializedObject(hud);
        serialized.FindProperty("course").objectReferenceValue = course;
        serialized.FindProperty("drone").objectReferenceValue = drone;
        serialized.FindProperty("autoLevel").objectReferenceValue = drone.GetComponent<DroneAutoLevel>();
        serialized.FindProperty("statusText").objectReferenceValue = status;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private const string DroneModelPath = "Assets/Models/DroneModel.fbx";
    private static readonly string[] PlaceholderParts = { "Body", "Rotor1", "Rotor2", "Rotor3", "Rotor4", "Nose" };
    private static readonly string[] PropellerNames =
        { "Propeller_FrontLeft", "Propeller_FrontRight", "Propeller_BackLeft", "Propeller_BackRight" };

    // Ветка drone/model: вместо примитивов-заглушек — модель из Blender (Assets/Models/DroneModel.fbx).
    // Модель уменьшена так, что вместе с винтами помещается в BoxCollider 0.6 × 0.15 × 0.6 — физика та же,
    // а касание рамки видно ровно тогда, когда его засчитывают. Заглушки не удаляются, а прячутся в PlaceholderVisual
    [MenuItem("Tools/Drone/Use Drone Model")]
    public static void UseDroneModel()
    {
        GameObject drone = GameObject.Find("Drone");
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(DroneModelPath);
        if (drone == null || asset == null)
        {
            Debug.LogError($"Нужны Drone в открытой сцене и {DroneModelPath}");
            return;
        }
        if (drone.transform.Find("DroneModel") != null) return;

        // Примитивы-заглушки — в отдельный выключенный объект: включите его, чтобы вернуть старый вид
        GameObject placeholder = new GameObject("PlaceholderVisual");
        Undo.RegisterCreatedObjectUndo(placeholder, "Create PlaceholderVisual");
        placeholder.transform.SetParent(drone.transform, false);
        foreach (string part in PlaceholderParts)
        {
            Transform child = drone.transform.Find(part);
            if (child != null) Undo.SetTransformParent(child, placeholder.transform, "Move placeholder");
        }
        placeholder.SetActive(false);

        // Модель — дочерний объект без поворота и сдвига: её +Z совпадает с «вперёд» корня (так экспортирована)
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, drone.transform);
        Undo.RegisterCreatedObjectUndo(model, "Create DroneModel");
        model.name = "DroneModel";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        // Камера от первого лица — у объектива красной камеры спереди (модель кончается на z ≈ 0.17)
        Transform anchor = drone.transform.Find(FpvAnchorName);
        if (anchor != null)
        {
            Undo.RecordObject(anchor, "Move FpvAnchor");
            anchor.localPosition = new Vector3(0f, 0.06f, 0.18f);
        }

        // Не через ??: в редакторе GetComponent вместо null возвращает «пустышку», и ?? её не заменит
        if (!drone.TryGetComponent(out PropellerSpin spin)) spin = Undo.AddComponent<PropellerSpin>(drone);
        SerializedObject serialized = new SerializedObject(spin);
        serialized.FindProperty("lift").objectReferenceValue = drone.GetComponent<DroneLift>();
        SerializedProperty propellers = serialized.FindProperty("propellers");
        propellers.arraySize = PropellerNames.Length;
        for (int i = 0; i < PropellerNames.Length; i++)
            propellers.GetArrayElementAtIndex(i).objectReferenceValue = model.transform.Find(PropellerNames[i]);
        serialized.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(drone.scene);
        Debug.Log("Дрон теперь с моделью DroneModel; заглушки спрятаны в Drone/PlaceholderVisual — сохраните сцену");
    }

    private const string FpvAnchorName = "FpvAnchor";
    private const string CameraLine = "C — камера: от 3-го / 1-го лица";

    // Ветка drone/ux в уже открытой сцене: баннер финиша, камера на носу (C), прозрачные перекладины.
    // Можно запускать повторно — то, что уже есть, не дублируется
    [MenuItem("Tools/Drone/Add Finish Banner, FPV Camera, Transparent Frames")]
    public static void AddUxElements()
    {
        GameObject droneObject = GameObject.Find("Drone");
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        GateCourse course = Object.FindAnyObjectByType<GateCourse>();
        DroneCamera droneCamera = Object.FindAnyObjectByType<DroneCamera>();
        if (droneObject == null || canvas == null || course == null || droneCamera == null)
        {
            Debug.LogError("Нужны Drone, Canvas, GateCourse и DroneCamera в открытой сцене");
            return;
        }

        AddFpvAnchor(droneObject.transform, droneCamera);
        if (Object.FindAnyObjectByType<FinishBanner>() == null) CreateFinishBanner(canvas.transform, course);
        MakeGatesTransparent();
        AddControlsLine(CameraLine);

        EditorSceneManager.MarkSceneDirty(droneObject.scene);
        Debug.Log("Добавлены баннер финиша, камера от первого лица (C) и прозрачные рамки — сохраните сцену");
    }

    // Точка на носу дрона чуть впереди красного Nose (он кончается на z = 0.4), чтобы нос не закрывал вид
    private static void AddFpvAnchor(Transform drone, DroneCamera droneCamera)
    {
        Transform anchor = drone.Find(FpvAnchorName);
        if (anchor == null)
        {
            anchor = new GameObject(FpvAnchorName).transform;
            Undo.RegisterCreatedObjectUndo(anchor.gameObject, "Create FpvAnchor");
            anchor.SetParent(drone, false);
            anchor.localPosition = new Vector3(0f, 0.05f, 0.42f);
            anchor.localRotation = Quaternion.identity;
        }

        SerializedObject serialized = new SerializedObject(droneCamera);
        serialized.FindProperty("firstPersonAnchor").objectReferenceValue = anchor;
        serialized.ApplyModifiedProperties();
    }

    private static void CreateFinishBanner(Transform canvas, GateCourse course)
    {
        // Внизу по центру; ширина 800, чтобы не залезать на панель «Воздух» слева снизу (она до x = 540)
        Text unused = CreatePanel(canvas, "FinishBanner", new Vector2(0.5f, 0f), new Vector2(0f, 60f),
            new Vector2(800f, 170f), "");
        GameObject banner = unused.transform.parent.gameObject;
        Object.DestroyImmediate(unused.gameObject); // у баннера свои два текста вместо одного общего
        Undo.RegisterCreatedObjectUndo(banner, "Create FinishBanner");
        CanvasGroup group = banner.AddComponent<CanvasGroup>();

        // Пример текста для режима редактирования; во время игры баннер скрыт до финиша
        Text title = CreateBannerText(banner.transform, "Title", "<color=#4c4>ФИНИШ! Чистый пролёт!</color>", 56,
            new Vector2(0f, 0.45f), Vector2.one);
        Text details = CreateBannerText(banner.transform, "Details", "Время: 0.00 с   ·   Касаний: 0", 32,
            Vector2.zero, new Vector2(1f, 0.45f));

        FinishBanner finish = banner.AddComponent<FinishBanner>();
        SerializedObject serialized = new SerializedObject(finish);
        serialized.FindProperty("course").objectReferenceValue = course;
        serialized.FindProperty("group").objectReferenceValue = group;
        serialized.FindProperty("titleText").objectReferenceValue = title;
        serialized.FindProperty("detailsText").objectReferenceValue = details;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // Текст баннера по центру, растянутый на свою полосу (anchorMin/anchorMax — доли высоты баннера)
    private static Text CreateBannerText(Transform banner, string name, string content, int fontSize,
        Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(banner, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Text text = textObject.GetComponent<Text>();
        StyleText(text, content);
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }

    // Материал перекладин — URP Lit в режиме Transparent (то же, что Surface Type = Transparent в Inspector).
    // Цвет и прозрачность во время игры задаёт Gate.SetColor; здесь alpha — для вида в режиме редактирования
    private static void MakeGatesTransparent()
    {
        Material material = LoadMaterial("gate", new Color(0.9f, 0.9f, 0.9f));
        Undo.RecordObject(material, "Transparent gate material");

        material.SetFloat("_Surface", 1f);   // 1 — Transparent
        material.SetFloat("_Blend", 0f);     // 0 — Alpha: обычное смешивание по прозрачности
        material.SetOverrideTag("RenderType", "Transparent");
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);    // прозрачное не пишет глубину — иначе закрывало бы то, что за рамкой
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetShaderPassEnabled("DepthOnly", false);
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        Color color = material.color;
        color.a = 0.4f; // как _alpha по умолчанию в Gate
        material.color = color;
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
    }

    private static void AddControlsLine(string line)
    {
        GameObject controls = GameObject.Find("ControlsPanel");
        if (controls == null) return;

        Text text = controls.GetComponentInChildren<Text>();
        if (text.text.Contains(line)) return;

        Undo.RecordObject(text, "Controls text");
        text.text += "\n" + line;
        // Ещё одна строка (~26 px) — панель выше, чтобы ничего не обрезалось
        RectTransform rect = controls.GetComponent<RectTransform>();
        Undo.RecordObject(rect, "Resize ControlsPanel");
        rect.sizeDelta += new Vector2(0f, 30f);
    }

    // Панель «Воздух» + частицы ветра + EventSystem в уже открытой сцене (Drone с DroneAirDrag и Canvas должны быть).
    // Отдельный пункт меню — чтобы добавить их, не пересобирая сцену и не теряя ручные правки
    [MenuItem("Tools/Drone/Add Wind Panel And Particles")]
    public static void AddAirControls()
    {
        GameObject droneObject = GameObject.Find("Drone");
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        DroneAirDrag airDrag = droneObject != null ? droneObject.GetComponent<DroneAirDrag>() : null;
        if (airDrag == null || canvas == null)
        {
            Debug.LogError("Нужны Drone с DroneAirDrag и Canvas в открытой сцене");
            return;
        }
        if (Object.FindAnyObjectByType<WindPanel>() != null)
        {
            Debug.LogWarning("Панель «Воздух» уже есть в сцене");
            return;
        }

        CreateEventSystem();
        // Старые сцены собраны без GraphicRaycaster — мышь не видела UI
        if (!canvas.TryGetComponent(out GraphicRaycaster _)) Undo.AddComponent<GraphicRaycaster>(canvas.gameObject);
        CreateWindPanel(canvas.transform, airDrag);
        CreateWindParticles(airDrag);

        EditorSceneManager.MarkSceneDirty(droneObject.scene);
        Debug.Log("Добавлены панель «Воздух», частицы ветра и EventSystem — сохраните сцену");
    }

    // Без EventSystem галочки и ползунки не реагируют на мышь. Модуль ввода — от Input System
    // (старый StandaloneInputModule не работает: в проекте включён только Input System Package)
    private static void CreateEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");
    }

    private static void CreateWindPanel(Transform canvas, DroneAirDrag airDrag)
    {
        Text title = CreatePanel(canvas, "WindPanel", new Vector2(0f, 0f), new Vector2(20f, 20f),
            new Vector2(520f, 370f), "<b>Воздух</b>");
        title.raycastTarget = false; // текст на всю панель не должен перехватывать клики по ползункам
        Transform panel = title.transform.parent;
        Undo.RegisterCreatedObjectUndo(panel.gameObject, "Create WindPanel");

        // Спрайты стандартного UI (как у GameObject → UI → Slider)
        DefaultControls.Resources resources = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
        };

        Toggle dragToggle = CreateToggle(panel, resources, "DragToggle", "Сопротивление воздуха (G)", -50f);
        Toggle windToggle = CreateToggle(panel, resources, "WindToggle", "Ветер (V)", -85f);
        // Ветер задаётся вектором: по ползунку на каждую ось мира (X — вправо, Y — вверх, Z — вдоль коридора)
        Vector3 wind = airDrag.WindVelocity;
        Text windXLabel = CreateLabel(panel, "WindXLabel", $"X = {wind.x:F1} м/с", -122f);
        Slider windXSlider = CreateSlider(panel, resources, "WindXSlider", -155f);
        Text windYLabel = CreateLabel(panel, "WindYLabel", $"Y = {wind.y:F1} м/с", -182f);
        Slider windYSlider = CreateSlider(panel, resources, "WindYSlider", -215f);
        Text windZLabel = CreateLabel(panel, "WindZLabel", $"Z = {wind.z:F1} м/с", -242f);
        Slider windZSlider = CreateSlider(panel, resources, "WindZSlider", -275f);
        Text noteLabel = CreateLabel(panel, "NoteLabel", "", -302f);
        noteLabel.rectTransform.sizeDelta = new Vector2(480f, 56f);

        // Значения в Edit mode — из DroneAirDrag, чтобы панель и в редакторе показывала правду.
        // Диапазоны те же, что выставит WindPanel.Start: ±10 м/с по горизонтали, ±3 м/с по вертикали
        SetSlider(windXSlider, -10f, 10f, wind.x);
        SetSlider(windYSlider, -3f, 3f, wind.y);
        SetSlider(windZSlider, -10f, 10f, wind.z);
        dragToggle.isOn = airDrag.DragEnabled;
        windToggle.isOn = airDrag.WindEnabled;

        WindPanel windPanel = panel.gameObject.AddComponent<WindPanel>();
        SerializedObject serialized = new SerializedObject(windPanel);
        serialized.FindProperty("airDrag").objectReferenceValue = airDrag;
        serialized.FindProperty("dragToggle").objectReferenceValue = dragToggle;
        serialized.FindProperty("windToggle").objectReferenceValue = windToggle;
        serialized.FindProperty("windXSlider").objectReferenceValue = windXSlider;
        serialized.FindProperty("windYSlider").objectReferenceValue = windYSlider;
        serialized.FindProperty("windZSlider").objectReferenceValue = windZSlider;
        serialized.FindProperty("windXLabel").objectReferenceValue = windXLabel;
        serialized.FindProperty("windYLabel").objectReferenceValue = windYLabel;
        serialized.FindProperty("windZLabel").objectReferenceValue = windZLabel;
        serialized.FindProperty("noteLabel").objectReferenceValue = noteLabel;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // Строка панели: якорь слева сверху, отступ 20 px, y — от верха панели (отрицательный)
    private static void PlaceRow(RectTransform rect, float y, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(20f, y);
        rect.sizeDelta = new Vector2(480f, height);
    }

    // Навигация клавиатурой выключена: иначе W/A/S/D и стрелки двигали бы выбранный ползунок вместо дрона
    private static void DisableNavigation(Selectable selectable)
    {
        selectable.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private static Toggle CreateToggle(Transform panel, DefaultControls.Resources resources, string name, string label,
        float y)
    {
        GameObject toggleObject = DefaultControls.CreateToggle(resources);
        toggleObject.name = name;
        toggleObject.transform.SetParent(panel, false);
        PlaceRow(toggleObject.GetComponent<RectTransform>(), y, 28f);

        Text text = toggleObject.GetComponentInChildren<Text>();
        StyleText(text, label);
        // Подпись справа от квадратика: отступ 28 px, как в стандартном Toggle, но на всю ширину строки
        text.rectTransform.offsetMin = new Vector2(28f, 0f);
        text.rectTransform.offsetMax = Vector2.zero;

        Toggle toggle = toggleObject.GetComponent<Toggle>();
        DisableNavigation(toggle);
        return toggle;
    }

    private static Slider CreateSlider(Transform panel, DefaultControls.Resources resources, string name, float y)
    {
        GameObject sliderObject = DefaultControls.CreateSlider(resources);
        sliderObject.name = name;
        sliderObject.transform.SetParent(panel, false);
        PlaceRow(sliderObject.GetComponent<RectTransform>(), y, 20f);

        Slider slider = sliderObject.GetComponent<Slider>();
        DisableNavigation(slider);
        return slider;
    }

    private static Text CreateLabel(Transform panel, string name, string content, float y)
    {
        GameObject labelObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(panel, false);
        PlaceRow(labelObject.GetComponent<RectTransform>(), y, 28f);

        Text text = labelObject.GetComponent<Text>();
        StyleText(text, content);
        text.raycastTarget = false;
        return text;
    }

    private static void StyleText(Text text, string content)
    {
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 22;
        text.color = Color.white;
        text.supportRichText = true;
        text.alignment = TextAnchor.MiddleLeft;
        text.text = content;
    }

    private static void SetSlider(Slider slider, float min, float max, float value)
    {
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
    }

    private static void CreateWindParticles(DroneAirDrag airDrag)
    {
        GameObject particlesObject = new GameObject("WindParticles");
        particlesObject.transform.position = airDrag.transform.position;
        Undo.RegisterCreatedObjectUndo(particlesObject, "Create WindParticles");
        // Коробка 24 × 8 × 24 м вокруг дрона: пылинки видны и рядом, и впереди по курсу
        SetupWindStreaks(particlesObject, new Vector3(24f, 8f, 24f), new Color(0.4f, 0.55f, 0.75f, 0.5f));

        WindParticles windParticles = particlesObject.AddComponent<WindParticles>();
        SerializedObject serialized = new SerializedObject(windParticles);
        serialized.FindProperty("airDrag").objectReferenceValue = airDrag;
        serialized.FindProperty("follow").objectReferenceValue = airDrag.transform;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // Система «пылинок-чёрточек» в коробке boxSize: общий вид для ветра у дрона и для зон ветра (WindArea).
    // Скорость частиц (Velocity over Lifetime, мировые оси) и плотность задают скрипты во время игры
    internal static ParticleSystem SetupWindStreaks(GameObject particlesObject, Vector3 boxSize, Color startColor)
    {
        ParticleSystem particles = particlesObject.AddComponent<ParticleSystem>();

        // Мелкие полупрозрачные пылинки живут 3 с; World — чтобы летели относительно земли, а не за дроном
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = 3f;
        main.startSpeed = 0f; // скорость задаёт только Velocity over Lifetime = ветер
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        // Голубовато-серые, а не белые: на белой земле и светлом небе белые не видно
        main.startColor = startColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 1500;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f; // включает скрипт (WindParticles / WindArea) во время игры

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxSize;

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = 0f;
        velocity.y = 0f;
        velocity.z = 0f;

        // Плавно появляются и гаснут — без мигания
        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f),
                    new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;

        // Stretch — пылинка вытягивается вдоль скорости в чёрточку: сразу видно, куда дует
        ParticleSystemRenderer renderer = particlesObject.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.15f;
        renderer.lengthScale = 1f;
        renderer.sharedMaterial = LoadParticleMaterial();
        return particles;
    }

    // Стандартный прозрачный материал частиц URP (мягкий кружок). Если пакет его не нашёл — свой, в Assets/Materials
    private static Material LoadParticleMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
        return material != null ? material : LoadMaterial("windParticle", Color.white);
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

    internal static void SetArray(SerializedProperty array, IReadOnlyList<Object> items)
    {
        array.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    // Берём материал из Assets/Materials, а если его нет — создаём (URP Lit) и сохраняем туда же
    internal static Material LoadMaterial(string name, Color color)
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
