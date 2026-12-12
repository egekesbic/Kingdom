using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ChronicleTimelineSlot : MonoBehaviour,IDropHandler
{
    public int index;
    public void OnDrop(PointerEventData e)
    {
        if(e.pointerDrag && e.pointerDrag.TryGetComponent<ChronicleDragHandler>(out var drag)) drag.Drop(index);
    }
}
