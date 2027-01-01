using UnityEngine;

// Starts by itself in the prototype scene: route, passengers, money, traffic, fuel, weather.
public class GameSystems : MonoBehaviour
{
    readonly float[] stops = { -180f, -60f, 80f, 220f, 600f, 1100f, 2580f };
    readonly string[] names = { "Depot", "Market Junction", "School", "Town Gate", "Kochi", "Alappuzha", "Munnar" };
    BusController bus;
    Light sun;
    ParticleSystem rain;
    Transform[] traffic;
    int next, riders, money, trips;
    float boarding, fineTimer;
    World world;
    int seenFines;
    bool career = true, night, raining, fog;
    string message = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnLoaded;
        Create();
    }

    static void OnLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Create();

    static void Create()
    {
        if (GameObject.Find("Bus") && !GameObject.Find("GameSystems")) new GameObject("GameSystems").AddComponent<GameSystems>();
    }

    void Start()
    {
        bus = GameObject.Find("Bus").GetComponent<BusController>();
        sun = FindObjectOfType<Light>();
        money = PlayerPrefs.GetInt("money", 0);
        trips = PlayerPrefs.GetInt("trips", 0);
        var material = GameObject.Find("Bus").GetComponentInChildren<Renderer>().sharedMaterial;
        foreach (float z in stops)
        {
            var sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sign.transform.position = new Vector3(-6.2f, z > 2000f ? 61.5f : 1.5f, z);
            sign.transform.localScale = new Vector3(0.4f, 3f, 2f);
            sign.GetComponent<Renderer>().sharedMaterial = material;
        }
        world = gameObject.AddComponent<World>();
        world.Build(bus.transform);
        traffic = new Transform[8];
        for (int i = 0; i < traffic.Length; i++)
        {
            var car = GameObject.CreatePrimitive(PrimitiveType.Cube);
            car.transform.position = new Vector3(3f, 0.8f, -200f + i * 185f);
            car.transform.localScale = new Vector3(1.8f, 1.4f, 4f);
            car.AddComponent<Rigidbody>().isKinematic = true;
            car.transform.rotation = Quaternion.Euler(0, 180, 0);
            car.AddComponent<TrafficCar>();
            traffic[i] = car.transform;
        }
        rain = new GameObject("Rain").AddComponent<ParticleSystem>();
        rain.Stop();
        var main = rain.main;
        main.startLifetime = 1f;
        main.startSpeed = 0f;
        main.startSize = 0.06f;
        main.maxParticles = 1500;
        main.gravityModifier = 3f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = rain.emission;
        emission.rateOverTime = 1200f;
        var shape = rain.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(40f, 1f, 40f);
        rain.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
    }

    void Update()
    {
        rain.transform.position = bus.transform.position + Vector3.up * 15f;
        fineTimer -= Time.deltaTime;
        if (world.Fines > seenFines)
        {
            seenFines = world.Fines;
            if (career) Earn(-500);
            message = "Red light: fine Rs 500";
        }
        float z = bus.transform.position.z;
        if (career && Mathf.Abs(z) < 50f && bus.SpeedKmh > 40f && fineTimer <= 0f)
        {
            Earn(-200);
            fineTimer = 8f;
            message = "Over 40 km/h in town: fine Rs 200";
        }
        if (next >= stops.Length) return;
        bool atStop = Mathf.Abs(z - stops[next]) < 8f && bus.transform.position.x < -1f;
        if (atStop && bus.SpeedKmh < 1f && bus.ParkingBrake)
        {
            boarding += Time.deltaTime;
            message = "Passengers boarding and leaving...";
            if (boarding < 3f) return;
            boarding = 0f;
            bool last = next == stops.Length - 1;
            int off = last ? riders : Random.Range(0, riders + 1);
            int on = last ? 0 : Random.Range(3, 10);
            riders += on - off;
            if (career) Earn(on * 25);
            message = $"{off} got off, {on} got on";
            if (last) { trips++; PlayerPrefs.SetInt("trips", trips); message = "Trip complete"; }
            next++;
        }
        else
        {
            boarding = 0f;
            if (z > stops[next] + 15f) { next++; message = "Stop missed"; }
        }
    }

    void Earn(int amount)
    {
        money += amount;
        PlayerPrefs.SetInt("money", money);
    }

    bool Button(int column, string text) => GUI.Button(new Rect(20 + column * 190, 160, 180, 70), text);

    void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(Vector3.one * (Screen.width / 1920f));
        GUI.skin.label.fontSize = GUI.skin.button.fontSize = 28;
        string goal = next < stops.Length ? $"Next: {names[next]} (stop in left lane, apply PARK)" : "Route finished";
        GUI.Label(new Rect(20, 240, 1400, 40), $"{goal}   Riders {riders}   Rs {money}   Trips {trips}");
        GUI.Label(new Rect(20, 280, 1400, 40), message);
        if (Button(0, career ? "Career" : "Free drive")) career = !career;
        if (Button(1, "Day / Night"))
        {
            night = !night;
            sun.intensity = night ? 0.08f : 1f;
            RenderSettings.ambientIntensity = night ? 0.3f : 1f;
        }
        if (Button(2, "Rain"))
        {
            raining = !raining;
            if (raining) rain.Play(); else rain.Stop();
        }
        if (Button(3, "Fog")) { fog = !fog; RenderSettings.fog = fog; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.015f; }
        if (Button(4, "Refuel") && Mathf.Abs(bus.transform.position.z - stops[0]) < 15f && bus.SpeedKmh < 1f)
        {
            int litres = Mathf.CeilToInt(200f - bus.fuelLitres);
            if (career) litres = Mathf.Clamp(money / 100, 0, litres);
            if (career) Earn(-litres * 100);
            bus.fuelLitres = Mathf.Min(200f, bus.fuelLitres + litres);
        }
        if (Button(6, "Livery")) world.NextLivery();
        if (Button(5, "Restart route"))
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
}
