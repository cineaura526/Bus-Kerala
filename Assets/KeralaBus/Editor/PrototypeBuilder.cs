using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class PrototypeBuilder
{
    static Material Mat(string name, Color colour)
    {
        string path = $"Assets/KeralaBus/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        var source = GameObject.CreatePrimitive(PrimitiveType.Cube);
        m = new Material(source.GetComponent<Renderer>().sharedMaterial) { color = colour };
        Object.DestroyImmediate(source);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static GameObject Shape(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, bool solid = false)
    {
        var o = GameObject.CreatePrimitive(type);
        o.transform.SetParent(parent, false);
        o.transform.localPosition = pos;
        o.transform.localScale = scale;
        o.GetComponent<Renderer>().sharedMaterial = m;
        if (!solid) Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }

    [MenuItem("Kerala Bus/Build Prototype Scene")]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        Material grass = Mat("Grass", new Color(0.2f, 0.45f, 0.2f)), road = Mat("Road", new Color(0.18f, 0.18f, 0.2f)),
            red = Mat("Red", new Color(0.65f, 0.08f, 0.08f)), cream = Mat("Cream", new Color(0.95f, 0.9f, 0.7f)),
            dark = Mat("Dark", new Color(0.05f, 0.07f, 0.09f));

        Shape(PrimitiveType.Cube, null, new Vector3(0, -0.55f, 0), new Vector3(600, 1, 600), grass, true);
        Shape(PrimitiveType.Cube, null, new Vector3(0, -0.04f, 0), new Vector3(12, 0.1f, 600), road);
        for (int z = -290; z < 300; z += 12)
        {
            Shape(PrimitiveType.Cube, null, new Vector3(0, 0.02f, z), new Vector3(0.2f, 0.02f, 4), cream);
            float x = (z / 12) % 2 == 0 ? 11 : -11;
            Shape(PrimitiveType.Cylinder, null, new Vector3(x, 3, z), new Vector3(0.5f, 3, 0.5f), dark, true);
            Shape(PrimitiveType.Sphere, null, new Vector3(x, 6.5f, z), new Vector3(4, 1.5f, 4), grass);
        }

        var root = new GameObject("Bus");
        root.transform.position = new Vector3(-3, 0, -250);
        var body = root.AddComponent<Rigidbody>();
        body.mass = 11000;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 2.1f, 0);
        box.size = new Vector3(2.5f, 2.6f, 11);
        var t = root.transform;
        Shape(PrimitiveType.Cube, t, new Vector3(0, 1.5f, 0), new Vector3(2.5f, 1.3f, 11), red);
        Shape(PrimitiveType.Cube, t, new Vector3(0, 3.45f, 0), new Vector3(2.5f, 0.25f, 11), cream);
        for (float z = -5.4f; z <= 5.5f; z += 1.8f)
            foreach (float x in new[] { -1.2f, 1.2f })
                Shape(PrimitiveType.Cube, t, new Vector3(x, 2.75f, z), new Vector3(0.1f, 1.2f, 0.12f), cream);
        Shape(PrimitiveType.Cube, t, new Vector3(0, 2.15f, 5.2f), new Vector3(2.3f, 0.25f, 0.5f), dark);

        var bus = root.AddComponent<BusController>();
        var colliders = new WheelCollider[4];
        bus.wheelMeshes = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            var holder = new GameObject("WheelCollider" + i);
            holder.transform.SetParent(t, false);
            holder.transform.localPosition = new Vector3(i % 2 == 0 ? -1.15f : 1.15f, 0.75f, i < 2 ? 3.6f : -3.2f);
            var w = holder.AddComponent<WheelCollider>();
            w.radius = 0.52f;
            w.mass = 150;
            w.suspensionDistance = 0.25f;
            w.suspensionSpring = new JointSpring { spring = 220000, damper = 22000, targetPosition = 0.5f };
            colliders[i] = w;
            var visual = new GameObject("Wheel" + i).transform;
            visual.SetParent(t, false);
            var tyre = Shape(PrimitiveType.Cylinder, visual, Vector3.zero, new Vector3(1.04f, 0.18f, 1.04f), dark);
            tyre.transform.localRotation = Quaternion.Euler(0, 0, 90);
            bus.wheelMeshes[i] = visual;
        }
        bus.frontLeft = colliders[0]; bus.frontRight = colliders[1];
        bus.rearLeft = colliders[2]; bus.rearRight = colliders[3];

        var canvasObject = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var c = canvasObject.transform;

        var hud = canvasObject.AddComponent<DrivingHUD>();
        hud.bus = bus;
        hud.cam = Camera.main;
        hud.sound = root.AddComponent<BusAudio>();
        hud.sound.bus = bus;

        hud.wheel = Panel(c, "STEER\n|", new Vector2(0, 0), new Vector2(230, 230), new Vector2(360, 360)).AddComponent<TouchControl>();
        hud.wheel.isWheel = true;
        var bottomRight = new Vector2(1, 0);
        hud.gas = Panel(c, "GAS", bottomRight, new Vector2(-140, 200), new Vector2(200, 320)).AddComponent<TouchControl>();
        hud.brake = Panel(c, "BRAKE", bottomRight, new Vector2(-370, 150), new Vector2(220, 220)).AddComponent<TouchControl>();
        hud.clutch = Panel(c, "CLUTCH", bottomRight, new Vector2(-610, 150), new Vector2(220, 220)).AddComponent<TouchControl>();
        hud.gearUp = Press(c, "GEAR +", bottomRight, new Vector2(-140, 450));
        hud.gearDown = Press(c, "GEAR -", bottomRight, new Vector2(-370, 450));
        var topRight = new Vector2(1, 1);
        hud.park = Press(c, "PARK", topRight, new Vector2(-130, -80));
        hud.view = Press(c, "VIEW", topRight, new Vector2(-350, -80));
        hud.horn = Press(c, "HORN", topRight, new Vector2(-570, -80));

        var label = new GameObject("Readout", typeof(Text)).GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 36;
        label.raycastTarget = false;
        Place(label.gameObject, c, new Vector2(0, 1), new Vector2(520, -90), new Vector2(1000, 120));
        hud.readout = label;

        EditorSceneManager.SaveScene(scene, "Assets/KeralaBus/Prototype.unity");
    }

    static void Place(GameObject o, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var r = (RectTransform)o.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    static GameObject Panel(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var o = new GameObject(text, typeof(Image));
        o.GetComponent<Image>().color = new Color(0, 0, 0, 0.55f);
        Place(o, parent, anchor, pos, size);
        var t = new GameObject("Text", typeof(Text)).GetComponent<Text>();
        t.text = text;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 36;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        Place(t.gameObject, o.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return o;
    }

    static Button Press(Transform parent, string text, Vector2 anchor, Vector2 pos) =>
        Panel(parent, text, anchor, pos, new Vector2(200, 110)).AddComponent<Button>();
}
