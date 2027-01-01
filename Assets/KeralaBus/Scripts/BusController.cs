using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BusController : MonoBehaviour
{
    public WheelCollider frontLeft, frontRight, rearLeft, rearRight;
    public Transform[] wheelMeshes; // same order as the colliders above
    public float engineTorque = 700f, brakeTorque = 9000f, maxSteer = 40f;
    public float idleRpm = 600f, maxRpm = 2600f, speedLimit = 80f;
    public float fuelLitres = 200f;

    [HideInInspector] public float throttle, brake, clutch, steer; // inputs
    public int Gear { get; private set; }          // -1 reverse, 0 neutral, 1..6
    public float Rpm { get; private set; }
    public float SpeedKmh { get; private set; }
    public bool ParkingBrake { get; private set; } = true;
    public event System.Action Shifted, Grind, AirRelease;

    readonly float[] ratios = { 6.5f, 3.8f, 2.3f, 1.5f, 1f, 0.78f };
    const float FinalDrive = 5.1f, ReverseRatio = 6f;
    Rigidbody body;
    float engagement, airPressure, steerAngle;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.centerOfMass = new Vector3(0f, 1f, 0f);
        frontLeft.ConfigureVehicleSubsteps(5f, 12, 15);
        Rpm = idleRpm;
    }

    public void Shift(int direction)
    {
        int target = Mathf.Clamp(Gear + direction, -1, 6);
        if (target == Gear) return;
        bool unsafeReverse = target == -1 && SpeedKmh > 3f;
        if (clutch < 0.8f || unsafeReverse) { Grind?.Invoke(); return; }
        Gear = target;
        Shifted?.Invoke();
    }

    public void ToggleParkingBrake()
    {
        ParkingBrake = !ParkingBrake;
        AirRelease?.Invoke();
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        SpeedKmh = Mathf.Abs(transform.InverseTransformDirection(body.GetPointVelocity(body.worldCenterOfMass)).z) * 3.6f;

        engagement = Mathf.MoveTowards(engagement, 1f - clutch, dt * (clutch > 0.5f ? 5f : 1.2f));
        float ratio = Gear > 0 ? ratios[Gear - 1] : Gear < 0 ? -ReverseRatio : 0f;
        float wheelRpm = (rearLeft.rpm + rearRight.rpm) * 0.5f;
        bool driving = ratio != 0f && engagement > 0.05f;

        float target = driving
            ? Mathf.Max(idleRpm, Mathf.Abs(wheelRpm * ratio * FinalDrive))
            : Mathf.Lerp(idleRpm, maxRpm, throttle);
        if (fuelLitres <= 0f) target = 0f;
        Rpm = Mathf.MoveTowards(Rpm, target, 2500f * dt);

        float torque = 0f;
        if (driving && fuelLitres > 0f && !ParkingBrake && Rpm < maxRpm && SpeedKmh < speedLimit)
            torque = throttle * engineTorque * ratio * FinalDrive * engagement * 0.5f;
        rearLeft.motorTorque = rearRight.motorTorque = torque;

        float previous = airPressure;
        airPressure = Mathf.MoveTowards(airPressure, brake, dt * 3f);
        if (previous > 0.3f && brake < 0.05f && previous >= 0.99f) AirRelease?.Invoke();

        float engineBrake = driving && throttle < 0.05f ? 250f * engagement : 0f;
        float front = airPressure * brakeTorque + (ParkingBrake ? brakeTorque * 2f : 0f);
        frontLeft.brakeTorque = frontRight.brakeTorque = front;
        rearLeft.brakeTorque = rearRight.brakeTorque = front + engineBrake;

        float limit = Mathf.Lerp(maxSteer, 10f, SpeedKmh / speedLimit);
        steerAngle = Mathf.MoveTowards(steerAngle, steer * limit, 45f * dt);
        frontLeft.steerAngle = frontRight.steerAngle = steerAngle;

        AntiRoll(frontLeft, frontRight);
        AntiRoll(rearLeft, rearRight);

        if (fuelLitres > 0f)
            fuelLitres = Mathf.Max(0f, fuelLitres - (0.002f + throttle * Rpm / maxRpm * 0.03f) * dt);
    }

    void AntiRoll(WheelCollider left, WheelCollider right)
    {
        float l = Travel(left, out bool lg), r = Travel(right, out bool rg);
        float force = (l - r) * 60000f;
        if (lg) body.AddForceAtPosition(left.transform.up * -force, left.transform.position);
        if (rg) body.AddForceAtPosition(right.transform.up * force, right.transform.position);
    }

    float Travel(WheelCollider w, out bool grounded)
    {
        grounded = w.GetGroundHit(out WheelHit hit);
        if (!grounded) return 1f;
        return (-w.transform.InverseTransformPoint(hit.point).y - w.radius) / w.suspensionDistance;
    }

    void Update()
    {
        WheelCollider[] wheels = { frontLeft, frontRight, rearLeft, rearRight };
        for (int i = 0; i < wheels.Length; i++)
        {
            wheels[i].GetWorldPose(out Vector3 p, out Quaternion q);
            wheelMeshes[i].SetPositionAndRotation(p, q);
        }
    }
}
