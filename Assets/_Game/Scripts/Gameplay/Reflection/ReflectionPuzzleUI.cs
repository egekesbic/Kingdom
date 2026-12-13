using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ReflectionPuzzleUI : MonoBehaviour
{
    public ReflectionPuzzleController puzzle;
    public bool shadow;
    public GameObject overlay;
    public ReflectionGridUI grid;
    public TMP_Text stageText, instructions, selection;
    public Image[] indicators;
    public Color active, inactive;
    int chosen;
    bool opened;
    void Awake()
    {
        foreach(var image in GetComponentsInChildren<Image>(true))
        {
            if(!image.sprite||image==grid.impact||image.name=="Owner"||image.name=="Turn") continue;
            image.color=Color.white;
            if(image.name=="MirrorSurface" || image.name=="LockIcon")
                foreach(Transform detail in image.transform) detail.gameObject.SetActive(false);
        }
    }
    public void Open()
    {
        if(!UIManager.Instance.TryOpenExternalPanel(Close)) return;
        opened=true;
        chosen=shadow?1:0;
        overlay.SetActive(true);
        gameObject.SetActive(true);
        Render(false);
    }
    public void Close()
    {
        if(!opened) return;
        opened=false;
        overlay.SetActive(false);
        gameObject.SetActive(false);
        if(UIManager.Instance) UIManager.Instance.CloseExternalPanel(Close);
    }
    void OnDisable(){ if(opened) Close(); }
    public void SelectMirror(int id)
    {
        if(!opened||puzzle.Done||id%2!=(shadow?1:0)) return;
        chosen=id;
        UpdateSelection();
    }
    void UpdateSelection()
    {
        int link=puzzle.stages[puzzle.Stage].links[chosen];
        selection.text="Mirror "+(chosen+1)+(link==0?"    <   >":(link<0?"  /  Opposite to ":"  /  Turns with ")+Mathf.Abs(link));
        for(int i=0;i<4;i++) grid.mirrors[4*puzzle.Stage+i].selected.enabled=i==chosen;
    }
    public void Left(){if(!puzzle.Aligned)puzzle.Move(chosen,-1);}
    public void Right(){if(!puzzle.Aligned)puzzle.Move(chosen,1);}
    public void ResetStage()=>puzzle.Move(-1,0);
    public void Refresh(){ if(opened&&!puzzle.Done) Render(true); }
    void Render(bool animate)
    {
        var p=puzzle;
        stageText.text=$"{p.Stage+1} / {p.stages.Length}    {p.stages[p.Stage].title}";
        instructions.text=p.Aligned?"Both Beams Aligned":p.light.Connected?"Light Connected":p.dark.Connected?"Dark Connected":"Alignment Required";
        for(int i=0;i<2;i++)
        {
            bool hit=(i==0?p.light:p.dark).Connected;
            indicators[i].color=indicators[i].sprite ? new Color(1,1,1,hit?1:.45f) : hit?active:inactive;
        }
        grid.Draw(p,shadow,chosen,animate);
        UpdateSelection();
    }
}
