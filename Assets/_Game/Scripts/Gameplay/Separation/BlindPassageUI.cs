using UnityEngine;
using UnityEngine.UI;
using TMPro;
public sealed class BlindPassageUI : MonoBehaviour
{
    public SeparationPuzzleController puzzle;
    public TMP_Text instructions,status;
    public RectTransform dial;
    public Image[] symbols;
    public Image selection,header;
    public Color gold,violet;
    public int misses { get; private set; }
    int index;
    float angle;
    public void Open()
    {
        gameObject.SetActive(true);
        header.color=selection.color=puzzle.Lane==1?gold:violet;
        instructions.text="My gate: "+(puzzle.Lane==1?puzzle.lightDoorSymbol:puzzle.darkDoorSymbol)+
            "   /   Set their gate.";
        Draw();
    }
    public void Left()=>Rotate(-1);
    public void Right()=>Rotate(1);
    void Rotate(int step)
    {
        index=(index+step+3)%3;
        angle=index*120;
        Draw();
    }
    void Draw()
    {
        for(int i=0;i<3;i++) symbols[i].color=i==index?header.color:new Color(.24f,.2f,.32f);
        status.text="Selected: "+(TrustSymbol)index;
    }
    void Update()
    {
        var target=Quaternion.Euler(0,0,angle);
        if(dial.localRotation!=target) dial.localRotation=Quaternion.RotateTowards(dial.localRotation,target,460*Time.deltaTime);
    }
    public void Confirm()
    {
        if(index!=(int)(puzzle.Lane==1?puzzle.darkDoorSymbol:puzzle.lightDoorSymbol))
        {
            misses++;
            status.text="Try another symbol.";
            puzzle.effects.errorAudio.Play();
            return;
        }
        puzzle.Send(TrustAction.Align,index);
    }
}
