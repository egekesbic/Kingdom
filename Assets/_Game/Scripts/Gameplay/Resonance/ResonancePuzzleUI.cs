using UnityEngine;
using UnityEngine.UI;
using TMPro;
public sealed class ResonancePuzzleUI : MonoBehaviour
{
    [System.Serializable] public class Palette
    {
        public Color accent,background;
        public Sprite symbol,active,inactive;
    }
    public Palette light,dark;
    public ResonancePuzzleController puzzle;
    public GameObject overlay,panel,waiting,completion;
    public ResonanceClock main,partner;
    public Image background,header,lightStatus,darkStatus,eclipse,success,failure;
    public Image[] slots;
    public Button button;
    public TMP_Text instructions,roundText,status,partnerStatus;
    public AudioSource sound;
    public AudioClip correct,wrong;
    int roundId=-1,pass=-1;
    double unlock,flashEnd;
    bool flashed;
    public bool NearArc { get; private set; }
    public int misses { get; private set; }
    Vector2 home;
    void Awake()
    {
        home=((RectTransform)main.needle.parent).anchoredPosition;
        var colors=button.colors;
        colors.disabledColor=new Color(.55f,.52f,.54f,.52f);
        button.colors=colors;
    }
    public void ShowWaiting()
    {
        Hide();
        overlay.SetActive(true);
        waiting.SetActive(true);
    }
    public void Hide()
    {
        panel.SetActive(false);waiting.SetActive(false);overlay.SetActive(false);
        ClearFlash();
    }
    public void ResetView(){CancelInvoke();Hide();End();roundId=-1;}
    public void Finish()
    {
        completion.SetActive(true);
        Invoke(nameof(End),5);
    }
    void End()=>completion.SetActive(false);
    public void Display(ResonanceRound r)
    {
        if(!r.Playing){ShowWaiting();return;}
        int lane=puzzle.Lane;
        if(roundId!=r.id)
        {
            bool repeat=roundId>=0&&r.Final&&panel.activeSelf&&roundText.text.Contains("PERFECT");
            roundId=r.id;pass=-1;unlock=0;
            var own=lane==1?light:dark;
            var other=lane==1?dark:light;
            overlay.SetActive(true);panel.SetActive(true);waiting.SetActive(false);
            header.color=own.accent;background.color=own.background;
            main.Configure(r,lane,own.accent,own.symbol);
            partner.Configure(r,3-lane,other.accent,other.symbol);
            roundText.text=(r.Final?"PERFECT ECLIPSE":r.progress==0?"INTRODUCTION":r.progress<3?"RESONANCE":"DISTORTION")+
                "     "+(r.progress+1)+" / "+r.total;
            instructions.text=r.Final?"Call the moment together. Strike in the same window.":
                r.progress==0?"Small hand near arc: send 4. On their signal: press RESONATE.":
                r.progress<3?"Two speeds. Call your sibling's window, then listen for yours.":
                "Watch the direction. One hand turns back.";
            for(int i=0;i<slots.Length;i++)
            {
                slots[i].gameObject.SetActive(i<r.total);
                bool lit=i<r.progress;
                slots[i].color=lit?own.accent:new Color(.24f,.2f,.29f);
                if(own.active||own.inactive)slots[i].sprite=lit?own.active:own.inactive;
            }
            eclipse.fillAmount=(float)r.progress/r.total;
            status.text=repeat?"Try the next window together.":"Listen for your sibling's call.";
        }
        lightStatus.color=(r.success&1)!=0?light.accent:Color.gray;
        darkStatus.color=(r.success&2)!=0?dark.accent:Color.gray;
        partnerStatus.text=(r.success&(3-lane))!=0?"PARTNER  •  ALIGNED":"PARTNER   [4]  SIGNAL";
        if((r.success&lane)!=0)status.text="Aligned. Waiting for your partner...";
        button.interactable=false;
    }
    public bool Accept(ResonanceRound r,double now)
    {
        int cycle=ResonanceTimingEvaluator.Pass(r,puzzle.Lane,now);
        if(now<unlock||pass==cycle)return false;
        pass=cycle;
        bool hit=ResonanceTimingEvaluator.Hit(r,puzzle.Lane,now);
        if(!hit)misses++;
        unlock=now+puzzle.data.failedInputCooldown;
        flashEnd=now+.54;flashed=true;
        success.enabled=hit;failure.enabled=!hit;
        status.text=hit?"Resonance sent":"MISALIGNED";
        if(sound&&(hit?correct:wrong))
        {
            sound.pitch=hit?1.18f:.65f;
            sound.PlayOneShot(hit?correct:wrong);
        }
        button.interactable=false;
        return true;
    }
    void ClearFlash()
    {
        flashed=false;failure.enabled=success.enabled=false;
        ((RectTransform)main.needle.parent).anchoredPosition=home;
    }
    void Update()
    {
        if(!panel.activeSelf||!puzzle.IsSpawned)return;
        var r=puzzle.State;
        if(!r.Playing||r.id!=roundId)return;
        double now=puzzle.Now;
        int lane=puzzle.Lane;
        main.Sample(r,lane,now);partner.Sample(r,3-lane,now);
        float lead=ResonanceTimingEvaluator.Angle(r,3-lane,now+.42);
        bool approaching=now>=r.start && Mathf.Abs(Mathf.DeltaAngle(lead,r.Target(3-lane)))<=r.width*.5f;
        NearArc=approaching;
        partner.outer.color=approaching?Color.white:(lane==1?dark.accent:light.accent);
        partnerStatus.color=approaching?light.accent:Color.white;
        bool locked=(r.success&lane)!=0;
        bool can=!locked&&now>=r.start&&now>=unlock&&pass!=ResonanceTimingEvaluator.Pass(r,lane,now);
        if(can!=button.interactable)
        {
            button.interactable=can;
            if(can&&pass>=0)status.text="Listen for your sibling's call.";
        }
        if(!flashed)return;
        float t=Mathf.Clamp01((float)(flashEnd-now)/.54f);
        if(t<=0)
        {
            ClearFlash();
            if(!locked&&!can&&pass>=0)status.text="Wait for the next revolution.";
        }
        else
        {
            var image=success.enabled?success:failure;
            image.canvasRenderer.SetAlpha(t);
            if(failure.enabled)((RectTransform)main.needle.parent).anchoredPosition=home+Vector2.right*(9*t*Mathf.Sin(38*t));
        }
    }
}
