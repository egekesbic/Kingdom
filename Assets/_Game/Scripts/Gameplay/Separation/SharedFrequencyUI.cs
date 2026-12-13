using UnityEngine;
using UnityEngine.UI;
using TMPro;
public sealed class SharedFrequencyUI : MonoBehaviour
{
    public SeparationPuzzleController puzzle;
    public Image fill,progress,stability,partner,header;
    public TMP_Text percentage,status;
    public Button confirm;
    public void Increase()=>puzzle.Send(TrustAction.Step,1);
    public void Decrease()=>puzzle.Send(TrustAction.Step,-1);
    public void Confirm()=>puzzle.Send(TrustAction.Confirm);
    public void Draw()
    {
        var s=puzzle.State;
        int lane=puzzle.Lane;
        int n=lane==1?s.energy:100-s.energy;
        fill.color=header.color=lane==1?puzzle.blind.gold:puzzle.blind.violet;
        fill.fillAmount=n*.01f;
        percentage.text=n+"%";
        confirm.interactable=s.Stable && s.contributors==3 && (s.panels&lane)!=0 && (s.confirmed&lane)==0;
        stability.color=s.Stable?Color.green:Color.gray;
        partner.color=(s.confirmed&(3-lane))!=0?Color.green:Color.gray;
        status.text=s.deadline>0?"Synchronizing...":!s.Stable?(n<47?"+   Increase":"-   Decrease"):s.contributors!=3?((s.contributors&lane)==0?"Move one step":"Partner must move"):s.panels!=3?
            "Waiting for your sibling":(s.confirmed&lane)!=0?"Awaiting second confirmation":"Stable. Confirm the bond.";
        progress.fillAmount=0;
    }
    void Update()
    {
        double end=puzzle.State.deadline;
        if(end>0) progress.fillAmount=Mathf.Clamp01(1-(float)(end-puzzle.Now)/3);
    }
}
