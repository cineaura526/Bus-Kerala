using UnityEngine;
using UnityEngine.EventSystems;

// Hold button for pedals; with isWheel set, a draggable steering wheel.
public class TouchControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    public bool isWheel;
    public float Value { get; private set; }
    float lastAngle, turn;
    bool held;

    float Angle(PointerEventData e)
    {
        Vector2 centre = RectTransformUtility.WorldToScreenPoint(null, transform.position);
        Vector2 d = e.position - centre;
        return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
    }

    public void OnPointerDown(PointerEventData e)
    {
        held = true;
        if (isWheel) lastAngle = Angle(e); else Value = 1f;
    }

    public void OnDrag(PointerEventData e)
    {
        if (!isWheel) return;
        float a = Angle(e);
        turn = Mathf.Clamp(turn - Mathf.DeltaAngle(lastAngle, a), -450f, 450f);
        lastAngle = a;
    }

    public void OnPointerUp(PointerEventData e)
    {
        held = false;
        if (!isWheel) Value = 0f;
    }

    void Update()
    {
        if (!isWheel) return;
        if (!held) turn = Mathf.MoveTowards(turn, 0f, 360f * Time.deltaTime);
        transform.localEulerAngles = new Vector3(0f, 0f, -turn);
        Value = turn / 450f;
    }
}
