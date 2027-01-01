using UnityEngine;
using UnityEngine.UI;

public class DrivingHUD : MonoBehaviour
{
    public BusController bus;
    public TouchControl wheel, gas, brake, clutch;
    public Button gearUp, gearDown, park, view, horn;
    public Text readout;
    public Camera cam;
    public BusAudio sound;
    bool interior;

    void Start()
    {
        Application.targetFrameRate = 60;
        gearUp.onClick.AddListener(() => bus.Shift(1));
        gearDown.onClick.AddListener(() => bus.Shift(-1));
        park.onClick.AddListener(bus.ToggleParkingBrake);
        view.onClick.AddListener(() => interior = !interior);
        horn.onClick.AddListener(sound.Horn);
    }

    void Update()
    {
        // Keyboard for Editor testing: W gas, S brake, Shift clutch, E/Q gears, P, C, H
        bus.throttle = Input.GetKey(KeyCode.W) ? 1f : gas.Value;
        bus.brake = Input.GetKey(KeyCode.S) ? 1f : brake.Value;
        bus.clutch = Input.GetKey(KeyCode.LeftShift) ? 1f : clutch.Value;
        float key = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        bus.steer = key != 0f ? key : wheel.Value;
        if (Input.GetKeyDown(KeyCode.E)) bus.Shift(1);
        if (Input.GetKeyDown(KeyCode.Q)) bus.Shift(-1);
        if (Input.GetKeyDown(KeyCode.P)) bus.ToggleParkingBrake();
        if (Input.GetKeyDown(KeyCode.C)) interior = !interior;
        if (Input.GetKeyDown(KeyCode.H)) sound.Horn();

        string gear = bus.Gear < 0 ? "R" : bus.Gear == 0 ? "N" : bus.Gear.ToString();
        readout.text = $"{bus.SpeedKmh:0} km/h   Gear {gear}   {bus.Rpm:0} rpm   Fuel {bus.fuelLitres:0} L" +
                       (bus.ParkingBrake ? "   PARKING BRAKE" : "");
    }

    void LateUpdate()
    {
        Transform t = bus.transform;
        if (interior)
        {
            cam.transform.SetPositionAndRotation(t.TransformPoint(0.6f, 2.6f, 4.6f), t.rotation);
            return;
        }
        Vector3 goal = t.position - t.forward * 17f + Vector3.up * 7f;
        cam.transform.position = Vector3.Lerp(cam.transform.position, goal, 1f - Mathf.Exp(-5f * Time.deltaTime));
        cam.transform.LookAt(t.position + Vector3.up * 2f);
    }
}
