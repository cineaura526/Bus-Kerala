using UnityEngine;
using UnityEngine.EventSystems;

// Covers a control while editing, so dragging moves it instead of pressing it.
public class LayoutHandle : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public static RectTransform Selected;
    public void OnPointerDown(PointerEventData e) => Selected = (RectTransform)transform.parent;
    public void OnDrag(PointerEventData e)
    {
        var target = (RectTransform)transform.parent;
        target.anchoredPosition += e.delta / target.GetComponentInParent<Canvas>().scaleFactor;
    }
    public void OnPointerUp(PointerEventData e) { }
    public void OnPointerClick(PointerEventData e) { }
}
