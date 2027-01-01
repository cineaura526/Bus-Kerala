using UnityEngine;

// Animates named parts of the imported model, and allows a keyboard test drive.
[RequireComponent(typeof(BusController))]
public class BusRig : MonoBehaviour
{
    public Transform steeringWheel, driverCamera;
    public Transform[] doors;
    public Vector3 doorOpenOffset;
    public Vector3[] doorClosed;
    BusController bus;
    Quaternion steeringStart;
    bool open, inside;

    void Start()
    {
        bus = GetComponent<BusController>();
        steeringStart = steeringWheel.localRotation;
    }

    // WASD drive, Shift clutch, E/Q gears, P brake, O doors, C camera
    void Update()
    {
        bus.throttle = Input.GetKey(KeyCode.W) && !open ? 1f : 0f;
        bus.brake = Input.GetKey(KeyCode.S) ? 1f : 0f;
        bus.clutch = Input.GetKey(KeyCode.LeftShift) ? 1f : 0f;
        bus.steer = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        if (Input.GetKeyDown(KeyCode.E)) bus.Shift(1);
        if (Input.GetKeyDown(KeyCode.Q)) bus.Shift(-1);
        if (Input.GetKeyDown(KeyCode.P)) bus.ToggleParkingBrake();
        if (Input.GetKeyDown(KeyCode.O) && bus.SpeedKmh < 1f) open = !open;
        if (Input.GetKeyDown(KeyCode.C)) inside = !inside;

        // Turns about the column, taken to be the model's forward axis
        Vector3 axis = steeringWheel.parent.InverseTransformDirection(transform.forward);
        steeringWheel.localRotation = Quaternion.AngleAxis(-bus.steer * 450f, axis) * steeringStart;
        for (int i = 0; i < doors.Length; i++)
        {
            Vector3 goal = doorClosed[i] + (open ? doors[i].parent.InverseTransformVector(transform.TransformVector(doorOpenOffset)) : Vector3.zero);
            doors[i].localPosition = Vector3.MoveTowards(doors[i].localPosition, goal, Time.deltaTime * 2f);
        }
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam) return;
        if (inside) cam.transform.SetPositionAndRotation(driverCamera.position, transform.rotation);
        else
        {
            cam.transform.position = transform.position - transform.forward * 17f + Vector3.up * 7f;
            cam.transform.LookAt(transform.position + Vector3.up * 2f);
        }
    }
}
