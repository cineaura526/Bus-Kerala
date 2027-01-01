using UnityEngine;

// Keeps a gap, brakes for obstacles and stops at red lights.
[RequireComponent(typeof(Rigidbody))]
public class TrafficCar : MonoBehaviour
{
    public float cruise = 9f, min = -290f, max = 1290f;
    public bool alongX;
    float speed;
    Rigidbody body;

    void Start() => body = GetComponent<Rigidbody>();

    void FixedUpdate()
    {
        Vector3 dir = transform.forward, p = body.position;
        float target = cruise;
        if (Physics.BoxCast(p + dir * 2.2f, new Vector3(0.8f, 0.5f, 0.1f), dir, out RaycastHit hit, transform.rotation, 14f))
            target = cruise * Mathf.Clamp01((hit.distance - 3f) / 11f);
        if (!alongX && dir.z < 0f && Time.time % 16f > 10f)
            foreach (float light in new[] { 450f, 720f })
            {
                float gap = p.z - light - 3f;
                if (gap > 0f && gap < 20f) target = Mathf.Min(target, cruise * Mathf.Clamp01((gap - 1f) / 19f));
            }
        speed = Mathf.MoveTowards(speed, target, (target < speed ? 12f : 3f) * Time.fixedDeltaTime);
        p += dir * speed * Time.fixedDeltaTime;
        float a = alongX ? p.x : p.z;
        if (a > max) a = min; else if (a < min) a = max;
        if (alongX) p.x = a; else p.z = a;
        body.MovePosition(p);
    }
}
