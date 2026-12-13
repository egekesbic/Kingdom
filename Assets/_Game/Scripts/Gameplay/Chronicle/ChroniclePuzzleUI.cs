using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class ChroniclePuzzleUI : MonoBehaviour
{
    public ChroniclePuzzleController puzzle;
    public ChronicleEvidenceJournal journal;
    public GameObject overlay,reading,board,completion;
    public TMP_Text bookTitle,bookContent,status,lightStatus,darkStatus;
    public ScrollRect scroll;
    public Image bookImage,lightMark,darkMark;
    public RectTransform dragLayer;
    public ChronicleTimelineSlot[] slots;
    public ChronicleEventCardUI[] cards;
    public Button confirm,reset;
    bool opened,shadow;
    uint displayed;
    public static void Illustrate(Image image,Sprite art)
    {
        if(art) { image.sprite=art; image.color=Color.white; }
    }
    public void Initialize(ChroniclePuzzleController controller)
    {
        puzzle=controller;
        shadow=!controller.IsHost;
        journal.Initialize(shadow);
        foreach(var item in controller.data.events) cards[(int)item.id].Bind(item);
        
    }
    bool Begin()
    {
        if(!UIManager.Instance.TryOpenExternalPanel(Close)) return false;
        opened=true;
        overlay.SetActive(true);
        return true;
    }
    public void Read(ChronicleEvidenceInteractable book)
    {
        if(!Begin()) return;
        journal.Collect(book);
        var item=book.evidence;
        journal.Diagram(item.evidenceId,true);
        bookTitle.text=item.evidenceTitle;
        bookContent.text=item.evidenceContent;
        bookImage.sprite=book.Illustration;
        bookImage.enabled=bookImage.sprite;
        bookImage.color=Color.white;
        reading.SetActive(true);
        scroll.StopMovement();
        scroll.content.anchoredPosition=Vector2.zero;
    }
    public void Notebook()
    {
        if(reading.activeSelf){reading.SetActive(false);board.SetActive(true);journal.ShowPage();Arrange();Refresh();}
        else if(!opened&&journal.Count>0)Open();
    }
    public void Open()
    {
        if(!Begin()) return;
        board.SetActive(true);
        journal.ShowPage();
        Arrange();
        Refresh();
    }
    void Arrange()
    {
        displayed=puzzle.Revision;
        foreach(var card in cards) card.drag.Return();
    }
    public void Refresh()
    {
        if(!board.activeSelf) return;
        if(displayed!=puzzle.Revision||puzzle.Complete) Arrange();
        bool l=puzzle.Confirmed(false),d=puzzle.Confirmed(true);
        lightStatus.text=l?"Light Confirmed":"Light Pending";
        darkStatus.text=d?"Dark Confirmed":"Dark Pending";
        lightMark.enabled=l;
        darkMark.enabled=d;
        bool filled=ChroniclePuzzleData.Filled(puzzle.Board);
        confirm.interactable=!puzzle.Complete && filled && journal.Ready && !puzzle.Confirmed(shadow);
        reset.interactable=!puzzle.Complete;
        status.text=puzzle.Failed?ChroniclePuzzleData.Score(puzzle.Board)+" / 6 clues match":!journal.Ready?"Collect your three memories.":
            !filled?"Fill all six places.":puzzle.Confirmed(shadow)?"Waiting for your sibling.":"Confirm your shared timeline.";
    }
    public void Close()
    {
        if(!opened) return;
        opened=false;
        if(board.activeSelf) Arrange();
        board.SetActive(false);
        reading.SetActive(false);
        overlay.SetActive(false);
        if(UIManager.Instance) UIManager.Instance.CloseExternalPanel(Close);
    }
    public void Restore()
    {
        completion.SetActive(true);
        Invoke(nameof(Finish),4);
    }
    void Finish(){completion.SetActive(false); Close();}
    public void Shutdown(){CancelInvoke(); Finish();}
    void OnDisable()=>Shutdown();
}
