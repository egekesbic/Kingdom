using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ChronicleDragHandler : MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler
{
    public ChroniclePuzzleUI ui;
    public RectTransform rect;
    public CanvasGroup group;
    public GameObject selection;
    public int id;
    bool dragging;
    uint revision;
    Vector2 offset;
    public void OnBeginDrag(PointerEventData e)
    {
        if(!ui.board.activeInHierarchy||ui.puzzle.Complete||e.button!=PointerEventData.InputButton.Left) return;
        revision=ui.puzzle.Revision;
        dragging=true;
        group.blocksRaycasts=false;
        selection.SetActive(true);
        foreach(var slot in ui.slots)if(slot.highlight)slot.highlight.enabled=slot.index!=ChroniclePuzzleData.Location(ui.puzzle.Board,id);
        var size=rect.rect.size;
        rect.SetParent(ui.dragLayer,true);
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
        rect.sizeDelta=size;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(ui.dragLayer,e.position,e.pressEventCamera,out var point);
        offset=(Vector2)rect.localPosition-point;
    }
    public void OnDrag(PointerEventData e)
    {
        if(dragging && RectTransformUtility.ScreenPointToLocalPointInRectangle(ui.dragLayer,e.position,e.pressEventCamera,out var point))
            {
            var p=point+offset;
            var bounds=ui.dragLayer.rect;
            p.x=Mathf.Clamp(p.x,bounds.xMin,bounds.xMax);
            p.y=Mathf.Clamp(p.y,bounds.yMin,bounds.yMax);
            rect.localPosition=p;
        }
    }
    public void Drop(int target)
    {
        if(dragging) ui.puzzle.Drop(id,target,revision);
    }
    public void OnEndDrag(PointerEventData e) { if(dragging) Return(); }
    public void Return()
    {
        if(dragging)foreach(var slot in ui.slots)if(slot.highlight)slot.highlight.enabled=false;
        dragging=false;
        group.blocksRaycasts=true;
        selection.SetActive(false);
        rect.SetParent(ui.slots[ChroniclePuzzleData.Location(ui.puzzle.Board,id)].transform,false);
        rect.anchorMin=Vector2.zero;
        rect.anchorMax=Vector2.one;
        rect.offsetMin=rect.offsetMax=Vector2.zero;
    }
}
