using System.Collections.Generic;
using UnityEngine;

// Builds Kochi (z 300-900), Alappuzha (900-1300) and Munnar (1300-2650) at runtime.
public class World : MonoBehaviour
{
    public int Fines { get; private set; }
    Material baseMaterial;
    readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
    readonly List<Transform> people = new List<Transform>();
    readonly List<(float z, Renderer lamp)> lights = new List<(float, Renderer)>();
    Transform bus;
    float lastZ;
    int livery;

    Material Mat(Color c)
    {
        if (!materials.TryGetValue(c, out var m)) materials[c] = m = new Material(baseMaterial) { color = c };
        return m;
    }

    GameObject Shape(PrimitiveType type, Vector3 pos, Vector3 scale, Color c, bool solid = false)
    {
        var o = GameObject.CreatePrimitive(type);
        o.transform.position = pos;
        o.transform.localScale = scale;
        o.GetComponent<Renderer>().sharedMaterial = Mat(c);
        if (!solid) Destroy(o.GetComponent<Collider>());
        return o;
    }

    static Vector3 Hill(float z)
    {
        float t = Mathf.Clamp01((z - 1300f) / 1200f);
        float x = 20f * Mathf.Sin(t * Mathf.PI * 6f) * Mathf.Sin(t * Mathf.PI);
        return new Vector3(x, 60f * Mathf.SmoothStep(0f, 1f, t), z);
    }

    public void Build(Transform player)
    {
        bus = player;
        baseMaterial = bus.GetComponentInChildren<Renderer>().sharedMaterial;
        Color grass = new Color(0.2f, 0.45f, 0.2f), road = new Color(0.18f, 0.18f, 0.2f),
              water = new Color(0.1f, 0.35f, 0.5f), leaf = new Color(0.1f, 0.35f, 0.15f);

        Shape(PrimitiveType.Cube, new Vector3(0, -0.55f, 600), new Vector3(600, 1, 600), grass, true);
        Shape(PrimitiveType.Cube, new Vector3(0, -0.05f, 800), new Vector3(12, 0.1f, 1000), road, true);
        for (float z = 320; z < 900; z += 30)
            foreach (float x in new[] { -18f, 18f })
            {
                float h = Random.Range(5f, 22f);
                Shape(PrimitiveType.Cube, new Vector3(x, h / 2, z), new Vector3(10, h, 18), Random.ColorHSV(0, 1, 0.2f, 0.5f, 0.6f, 0.9f), true);
            }

        Shape(PrimitiveType.Cube, new Vector3(0, -0.55f, 1100), new Vector3(20, 1, 400), grass, true);
        Shape(PrimitiveType.Cube, new Vector3(0, -1.5f, 1100), new Vector3(600, 1, 400), water, true);
        for (float z = 910; z < 1300; z += 20)
            foreach (float x in new[] { -9f, 9f })
            {
                Shape(PrimitiveType.Cylinder, new Vector3(x, 3.5f, z), new Vector3(0.4f, 3.5f, 0.4f), road, true);
                Shape(PrimitiveType.Sphere, new Vector3(x, 7, z), new Vector3(5, 1, 5), leaf);
                if (z % 80 < 20) Shape(PrimitiveType.Cube, new Vector3(x * 4, -0.5f, z), new Vector3(5, 2, 14), new Color(0.45f, 0.3f, 0.15f));
            }

        for (float z = 1300; z < 2650; z += 6)
        {
            Vector3 a = Hill(z), b = Hill(z + 6), mid = (a + b) / 2;
            Quaternion q = Quaternion.LookRotation(b - a);
            var slab = Shape(PrimitiveType.Cube, mid + q * Vector3.down * 0.5f, new Vector3(13, 1, 6.6f), road, true);
            slab.transform.rotation = q;
            foreach (float x in new[] { -6.7f, 6.7f })
            {
                var wall = Shape(PrimitiveType.Cube, mid + q * new Vector3(x, 0.4f, 0), new Vector3(0.4f, 0.8f, 6.6f), Color.white, true);
                wall.transform.rotation = q;
            }
            Shape(PrimitiveType.Cube, new Vector3(mid.x, mid.y / 2 - 1.2f, mid.z), new Vector3(30, mid.y + 0.2f, 6), grass);
            if (z % 24 < 6)
                foreach (float x in new[] { -12f, 12f })
                    Shape(PrimitiveType.Sphere, mid + new Vector3(x, 1, 0), new Vector3(5, 3, 5), leaf);
        }

        foreach (float z in new[] { 450f, 720f })
        {
            Shape(PrimitiveType.Cylinder, new Vector3(-7, 2.5f, z), new Vector3(0.2f, 2.5f, 0.2f), road);
            Shape(PrimitiveType.Cube, new Vector3(-3, 0.03f, z), new Vector3(6, 0.02f, 0.4f), Color.white);
            lights.Add((z, Shape(PrimitiveType.Sphere, new Vector3(-7, 5.3f, z), Vector3.one, Color.green).GetComponent<Renderer>()));
        }

        foreach (float z in new[] { -180f, -60f, 80f, 220f, 600f, 1100f })
            for (int i = 0; i < 4; i++)
                people.Add(Shape(PrimitiveType.Capsule, new Vector3(-9 - i, 0.9f, z + i), new Vector3(0.5f, 0.9f, 0.5f), Color.HSVToRGB(Random.value, 0.7f, 0.8f)).transform);
    }

    public void NextLivery()
    {
        // KSRTC-style red, private blue, private green, tourist white
        Color[] colours = { new Color(0.65f, 0.08f, 0.08f), new Color(0.05f, 0.2f, 0.65f), new Color(0.05f, 0.45f, 0.2f), Color.white };
        int previous = livery;
        livery = (livery + 1) % colours.Length;
        foreach (var r in bus.GetComponentsInChildren<Renderer>())
            if (r.sharedMaterial.name.StartsWith("Red") || r.sharedMaterial == Mat(colours[previous]))
                r.sharedMaterial = Mat(colours[livery]);
    }

    void Update()
    {
        bool red = Time.time % 16f > 10f;
        float z = bus.position.z + 5.5f;
        foreach (var light in lights)
        {
            light.lamp.sharedMaterial = Mat(red ? Color.red : Color.green);
            if (red && lastZ < light.z && z >= light.z) Fines++;
        }
        lastZ = z;
        for (int i = 0; i < people.Count; i++)
        {
            Vector3 p = people[i].position;
            p.x = -9f - i % 4 - Mathf.PingPong(Time.time + i, 3f);
            people[i].position = p;
        }
    }
}
