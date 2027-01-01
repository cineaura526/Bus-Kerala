using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Interior, bus types, junctions, layout editor, graphics and Android settings.
public class Upgrades : MonoBehaviour
{
    BusController bus;
    Material baseMaterial;
    Transform steering;
    GameObject coach, privateTrim;
    readonly List<RectTransform> controls = new List<RectTransform>();
    readonly List<Vector2> defaults = new List<Vector2>();
    readonly List<GameObject> handles = new List<GameObject>();
    int type;
    bool editing, lowQuality;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() => UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) =>
    {
        if (GameObject.Find("Bus")) new GameObject("Upgrades").AddComponent<Upgrades>();
    };

    Material Mat(Color c, float gloss = 0.2f)
    {
        var m = new Material(baseMaterial) { color = c, enableInstancing = true };
        m.SetFloat("_Glossiness", gloss);
        m.SetFloat("_Smoothness", gloss);
        return m;
    }

    Transform Shape(Transform parent, Vector3 pos, Vector3 size, Material m, bool solid = false)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.transform.SetParent(parent, false);
        o.transform.localPosition = pos;
        o.transform.localScale = size;
        o.GetComponent<Renderer>().sharedMaterial = m;
        if (!solid) Destroy(o.GetComponent<Collider>());
        return o.transform;
    }

    void Start()
    {
        bus = GameObject.Find("Bus").GetComponent<BusController>();
        var t = bus.transform;
        baseMaterial = bus.GetComponentInChildren<Renderer>().sharedMaterial;
        Material seat = Mat(new Color(0.1f, 0.2f, 0.45f)), dark = Mat(new Color(0.04f, 0.04f, 0.05f), 0.5f),
                 metal = Mat(new Color(0.7f, 0.7f, 0.72f), 0.8f);

        // Interior: seats, hand rails, dashboard, dials and steering wheel
        for (float z = -4.8f; z < 3f; z += 1.1f)
            foreach (float x in new[] { -0.8f, 0.8f })
            {
                Shape(t, new Vector3(x, 2.3f, z), new Vector3(0.8f, 0.15f, 0.5f), seat);
                Shape(t, new Vector3(x, 2.65f, z - 0.25f), new Vector3(0.8f, 0.7f, 0.12f), seat);
            }
        foreach (float x in new[] { -0.35f, 0.35f })
            Shape(t, new Vector3(x, 3.2f, -0.8f), new Vector3(0.05f, 0.05f, 8f), metal);
        foreach (float x in new[] { 0.45f, 0.75f })
            Shape(t, new Vector3(x, 2.32f, 4.93f), new Vector3(0.18f, 0.1f, 0.04f), metal);
        steering = new GameObject("SteeringWheel").transform;
        steering.SetParent(t, false);
        steering.localPosition = new Vector3(0.6f, 2.3f, 4.85f);
        for (int i = 0; i < 16; i++)
        {
            float a = i * 22.5f * Mathf.Deg2Rad;
            var piece = Shape(steering, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.25f, new Vector3(0.05f, 0.11f, 0.05f), dark);
            piece.localRotation = Quaternion.Euler(0, 0, i * 22.5f);
        }
        Shape(steering, Vector3.zero, new Vector3(0.48f, 0.04f, 0.04f), dark);

        // Extra bodywork for the coach and private types
        coach = new GameObject("Coach");
        coach.transform.SetParent(t, false);
        Shape(coach.transform, new Vector3(0, 3.8f, -1), new Vector3(1.8f, 0.45f, 3.5f), Mat(Color.white, 0.6f));
        Shape(coach.transform, new Vector3(0, 1.6f, 5.6f), new Vector3(2.4f, 1.2f, 0.25f), dark);
        privateTrim = new GameObject("Private");
        privateTrim.transform.SetParent(t, false);
        foreach (float x in new[] { -1.27f, 1.27f })
            Shape(privateTrim.transform, new Vector3(x, 1.6f, 0), new Vector3(0.03f, 0.25f, 10.8f), Mat(Color.yellow));
        Shape(privateTrim.transform, new Vector3(0, 3.7f, -2), new Vector3(2.2f, 0.12f, 4f), metal);
        SetType(PlayerPrefs.GetInt("busType", 0));

        // Junctions with side roads and cross traffic in Kochi
        Material road = Mat(new Color(0.18f, 0.18f, 0.2f)), paint = Mat(Color.white);
        foreach (float z in new[] { 335f, 635f })
        {
            Shape(null, new Vector3(0, -0.04f, z), new Vector3(240, 0.1f, 10), road, true);
            foreach (float x in new[] { -8f, 8f })
                Shape(null, new Vector3(x, 0.03f, z), new Vector3(0.4f, 0.02f, 10), paint);
            foreach (int side in new[] { -1, 1 })
            {
                var car = Shape(null, new Vector3(side * 60, 0.8f, z + side * 2.5f), new Vector3(1.8f, 1.4f, 4), Mat(Color.HSVToRGB(Random.value, 0.7f, 0.7f), 0.7f), true);
                car.rotation = Quaternion.Euler(0, -side * 90, 0);
                car.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                var ai = car.gameObject.AddComponent<TrafficCar>();
                ai.alongX = true; ai.min = -115; ai.max = 115;
            }
        }

        foreach (var light in FindObjectsOfType<Light>())
            if (light.type == LightType.Directional) light.shadows = LightShadows.Soft;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        QualitySettings.vSyncCount = 0;
        Camera.main.farClipPlane = 600;
        SetQuality(PlayerPrefs.GetInt("low", 0) == 1);

        var hud = FindObjectOfType<DrivingHUD>();
        foreach (Component c in new Component[] { hud.wheel, hud.gas, hud.brake, hud.clutch, hud.gearUp, hud.gearDown, hud.park, hud.view, hud.horn })
        {
            var r = (RectTransform)c.transform;
            controls.Add(r);
            defaults.Add(r.anchoredPosition);
            r.anchoredPosition = new Vector2(PlayerPrefs.GetFloat(r.name + "x", r.anchoredPosition.x), PlayerPrefs.GetFloat(r.name + "y", r.anchoredPosition.y));
            r.localScale = Vector3.one * PlayerPrefs.GetFloat(r.name + "s", 1f);
        }
    }

    void SetType(int value)
    {
        type = value % 3; // 0 ordinary, 1 private, 2 tourist coach
        privateTrim.SetActive(type == 1);
        coach.SetActive(type == 2);
        bus.GetComponent<Rigidbody>().mass = type == 2 ? 13000 : type == 1 ? 9500 : 11000;
        bus.engineTorque = type == 2 ? 900 : type == 1 ? 680 : 700;
        PlayerPrefs.SetInt("busType", type);
    }

    void SetQuality(bool low)
    {
        lowQuality = low;
        QualitySettings.shadowDistance = low ? 0 : 60;
        QualitySettings.antiAliasing = low ? 0 : 2;
        Application.targetFrameRate = low ? 30 : 60;
        PlayerPrefs.SetInt("low", low ? 1 : 0);
    }

    void ToggleEdit()
    {
        editing = !editing;
        if (editing)
            foreach (var r in controls)
            {
                var o = new GameObject("Handle", typeof(Image), typeof(LayoutHandle));
                o.GetComponent<Image>().color = new Color(1, 0.8f, 0, 0.4f);
                var h = (RectTransform)o.transform;
                h.SetParent(r, false);
                h.anchorMin = Vector2.zero; h.anchorMax = Vector2.one;
                h.offsetMin = h.offsetMax = Vector2.zero;
                handles.Add(o);
            }
        else
        {
            handles.ForEach(Destroy);
            handles.Clear();
            foreach (var r in controls)
            {
                PlayerPrefs.SetFloat(r.name + "x", r.anchoredPosition.x);
                PlayerPrefs.SetFloat(r.name + "y", r.anchoredPosition.y);
                PlayerPrefs.SetFloat(r.name + "s", r.localScale.x);
            }
            PlayerPrefs.Save();
        }
    }

    void Resize(float step)
    {
        var r = LayoutHandle.Selected;
        if (r) r.localScale = Vector3.one * Mathf.Clamp(r.localScale.x + step, 0.6f, 1.6f);
    }

    void Update() => steering.localRotation = Quaternion.Euler(30, 0, -bus.steer * 450);

    bool Button(int column, string text) => GUI.Button(new Rect(20 + column * 190, 330, 180, 70), text);

    void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(Vector3.one * (Screen.width / 1920f));
        GUI.skin.button.fontSize = 28;
        if (Button(0, editing ? "Save layout" : "Edit layout")) ToggleEdit();
        if (Button(1, new[] { "Ordinary", "Private", "Tourist" }[type]) && bus.SpeedKmh < 1f) SetType(type + 1);
        if (Button(2, lowQuality ? "Quality: Low" : "Quality: High")) SetQuality(!lowQuality);
        if (!editing) return;
        if (Button(3, "Smaller")) Resize(-0.1f);
        if (Button(4, "Bigger")) Resize(0.1f);
        if (Button(5, "Reset"))
            for (int i = 0; i < controls.Count; i++)
            {
                controls[i].anchoredPosition = defaults[i];
                controls[i].localScale = Vector3.one;
            }
    }
}
