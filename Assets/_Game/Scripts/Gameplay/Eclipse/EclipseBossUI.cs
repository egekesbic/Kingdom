using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class EclipseBossUI : MonoBehaviour
{
    public GameObject intro,hud,purification,flash;
    public TMP_Text phase,objective,partner,warning,status,hint;
    public Image integrity,partnerIcon,lightFill,darkFill,balance,progress;
    public Image[] seals,charges;
    public Color gold,violet;
    public void Draw(WardenState s,int lane)
    {
        intro.SetActive(s.phase==EclipseBossState.Introduction);
        hud.SetActive(s.Active||s.phase==EclipseBossState.Resetting);
        purification.SetActive(s.phase==EclipseBossState.Purification);
        if(!hud.activeSelf) return;
        bool broken=s.phase==EclipseBossState.BrokenSeal;
        bool other=s.Charges(3-lane)>0;
        partner.text=other?"Sibling  •  "+s.Charges(3-lane)+" / 3":"Sibling unstable  •  Approach to restore";
        partnerIcon.color=other?(lane==1?violet:gold):Color.red;
        for(int i=0;i<3;i++) charges[i].color=i<s.Charges(lane)?(lane==1?gold:violet):Color.gray;
        for(int i=0;i<4;i++)
        {
            seals[i].gameObject.SetActive(broken);
            seals[i].color=i<s.seals?new Color(.2f,.17f,.22f):(i%2==0?violet:gold);
        }
        integrity.fillAmount=1-s.seals*.1f-s.links*.15f;
        warning.text="";
        switch(s.phase)
        {
            case EclipseBossState.Resetting:
                phase.text="REKINDLING";objective.text="The bond bends, but does not break.";break;
            case EclipseBossState.BrokenSeal:
                phase.text="I    BROKEN SEAL     "+s.seals+" / 4";
                objective.text=s.seals%2==0?"Light   [E]   Break shadow seal":"Dark   [E]   Break light seal";break;
            case EclipseBossState.EclipsePulse:
                phase.text="II    ECLIPSE PULSE     "+s.links+" / 3";
                objective.text=s.pattern!=EclipseHazard.Window?"Dodge. Return to crystal.":
                    (s.contributions&lane)!=0?"Channel held • Waiting for your sibling":"Vulnerable • Channel your crystal now";break;
            case EclipseBossState.Purification:
                phase.text="III    PURIFICATION";
                objective.text=s.ready==0?"[E]   Match 60% or more   /   5 s":"Center   +   [Q] together";
                lightFill.fillAmount=s.lightEnergy*.01f;darkFill.fillAmount=s.darkEnergy*.01f;
                balance.color=s.balanceEnd>0||s.ready!=0?gold:Color.gray;
                status.text="Light "+s.lightEnergy+"%     •     Difference "+Mathf.Abs(s.lightEnergy-s.darkEnergy)+"     •     Dark "+s.darkEnergy+"%";
                progress.fillAmount=s.ready!=0?1:0;break;
        }
        if(s.Charges(lane)==0) objective.text="Unstable • Move to your sibling for help";
        last=-1;
    }
    int last;
    public void Clock(WardenState s,double now,EclipseBossPatternData d)
    {
        if(s.balanceEnd>0) progress.fillAmount=1-(float)(s.balanceEnd-now)/5;
        if(!s.Active||s.pattern==EclipseHazard.Rest) return;
        bool window=s.pattern==EclipseHazard.Window;
        int n=Mathf.Max(0,Mathf.CeilToInt((float)(s.start-now)+(window?d.window:d.warning)));
        if(last==n) return;
        last=n;
        string text=s.pattern switch
        {
            EclipseHazard.Radial=>"Pulse   /   Exit the ring",
            EclipseHazard.Reflection=>"Sweep   /   Move outside",
            EclipseHazard.Marks=>"Leave marks   /   Green circle is safe",
            _=>"Bond window"
        };
        warning.text=n==0?text:text+"   "+n;
    }
    public void Hint(int index)=>hint.text=index switch
    {
        1=>"[E] Restore your sibling",2=>"Move closer to the center",3=>"[Q] Restore the Bond",4=>"Stay close • Waiting for your sibling",_=>""
    };
    public void Hit(){flash.SetActive(true);CancelInvoke();Invoke(nameof(Clear),.27f);}
    void Clear()=>flash.SetActive(false);
}
