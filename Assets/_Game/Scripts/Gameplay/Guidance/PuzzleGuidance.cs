using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;
using UnityEngine.InputSystem;

public sealed class PuzzleGuidance : NetworkBehaviour
{
    public ResonancePuzzleController resonance;
    public ChroniclePuzzleController library;
    public ReflectionPuzzleController mirror;
    public SeparationPuzzleController trust;
    public EclipseBossController boss;
    [Header("Seconds without progress")]
    public float highlightAfter=30,demonstrateAfter=60,explainAfter=90;
    public Sprite[] icons;
    public Color gold,violet,good;
    public GameObject strip,tutorial,toast;
    public TMP_Text instruction,caption,roleLabel;
    public Image role,action,example,notice,marker,hold;
    public Image[] signals,gateIcons,balanceIcons;
    public Image guideArrow;
    public Image[] sealOwners;
    public Image pulseSignal,holdHint;
    public Button signalButton;
    public TMP_Text direction;
    public Transform libraryConsole;
    public AudioSource feedback;
    public RectTransform[] targets;
    public Image focus;
    public LineRenderer refuge;
    public Camera ownerCamera;
    static readonly string[] Names={"Ready","Wait","Look here","Activate","Help","Correct","Try again"};
    static readonly string[] Basic={"Watch partner   /   [4] Signal","Find 3 books   /   [J] Journal","Drag six cards. Both confirm.","Pick your mirrors. Turn the arrows.","Tell them your gate. Set theirs.","Hold [E] for your sibling.","Both adjust. Match the center.","[E] Alternate crystals.","Dodge. Both charge in the opening.","[E] Match 60% or more.","Meet in the circle. Both press [Q]."};
    static readonly string[] More={"Send 4 just before the small hand enters the arc. Press on their signal.","Follow your symbol to unread books. Use J to review.","Arrow means before. Empty boxes count events between.","Follow the tip to the diamond. Linked mirrors turn together.","Show your symbol with keys 1 / 2 / 3. Set the one they send.","Light holds first. Dark crosses and holds the far lever.","Move toward the band. Each sibling must adjust, then confirm.","Follow the symbol on the next seal. Use your own crystal.","Step outside the wave or marks. Return on the lightning sign.","Each press adds 20. Match for 5 seconds. After 100 comes 20.","Both stand near the moon. Each press Q once and stay close."};
    static readonly int[] Gestures={5,23,13,9,11,13,22,6,5,22,11};
    int step=-1,learned,progress=-1,shown=-1;
    float next,changed,until,manualUntil,toastUntil,cooldown;
    Transform target;
    PlayerInteraction player;
    Transform sibling;
    int crossed;
    float holdGoal;
    void FindSibling()
    {
        if(sibling)return;
        foreach(var obj in NetworkManager.SpawnManager.SpawnedObjectsList)
            if(obj.IsPlayerObject&&!obj.IsOwner){sibling=obj.transform;break;}
    }
    bool previousWrong;
    int previousMiss,previousDial;

    int lane=>IsHost?1:2;
    public override void OnNetworkSpawn()
    {
        strip.SetActive(true);
        role.sprite=icons[lane-1];role.color=IsHost?gold:violet;
        marker.rectTransform.sizeDelta=new Vector2(56,56);
        roleLabel.text=IsHost?"Light":"Dark";
    }
    public override void OnNetworkDespawn()
    {
        strip.SetActive(false);tutorial.SetActive(false);toast.SetActive(false);
        marker.enabled=focus.enabled=hold.enabled=refuge.enabled=false;
    }
    public void Cue()=>Send(3);
    public void Help()=>manualUntil=Time.unscaledTime+6;
    public void Send(int index)
    {
        if(!IsSpawned||Time.unscaledTime<cooldown||index<0||index>=7)return;
        cooldown=Time.unscaledTime+.45f;
        SignalRpc((byte)index);
    }
    [Rpc(SendTo.ClientsAndHost,RequireOwnership=false)]
    void SignalRpc(byte index,RpcParams rpc=default)
    {
        if(index>=7)return;
        bool mine=rpc.Receive.SenderClientId==NetworkManager.LocalClientId;
        bool dial=step==4&&index<3;
        Notify(dial?index:3+index,(mine?"You: ":"Partner: ")+(dial?((TrustSymbol)index).ToString():Names[index]),mine?.7f:1.55f);
    }
    void Notify(int id,string text,float time)
    {
        toastUntil=Time.unscaledTime+time;
        toast.SetActive(true);notice.sprite=icons[id];caption.text=text;
        notice.color=id==10?new Color(1,.38f,.34f):id==8?good:gold;
        if(feedback&&feedback.clip){feedback.pitch=id==10?.7f:1.25f;feedback.Play();}
    }
    void Update()
    {
        if(!IsSpawned||!resonance.IsSpawned||!library.IsSpawned||!mirror.IsSpawned||!trust.IsSpawned||!boss.IsSpawned)return;
        var local=PlayerInteraction.LocalPlayer;
        if(!local)return;
        if(UIManager.Instance && UIManager.Instance.IsWillOpen)
        {
            strip.SetActive(false);tutorial.SetActive(false);toast.SetActive(false);
            marker.enabled=focus.enabled=false;
            return;
        }
        if(boss.State.phase==EclipseBossState.Defeated)
        {
            if(strip.activeSelf)Refresh(Time.unscaledTime);
            return;
        }
        if(player!=local){player=local;ownerCamera=local.GetComponentInChildren<Camera>(true);}
        float now=Time.unscaledTime;
        var key=Keyboard.current;
        if(key!=null)
        {
            if(key.hKey.wasPressedThisFrame)Help();
            for(int i=0;i<7;i++)if(key[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)Send(i);
            if(key.jKey.wasPressedThisFrame&&resonance.Complete&&!library.Complete)
            {
                if(library.ui.board.activeSelf)library.ui.Close();
                else if(library.ui.reading.activeSelf||library.ui.journal.Ready)library.ui.Notebook();
                else if(library.ui.journal.Count>0)library.ui.Open();
            }
        }
        if(now>=next)
        {
            next=now+.1f;
            if(toast.activeSelf&&now>toastUntil)toast.SetActive(false);
            Refresh(now);
        }
        if(tutorial.activeSelf)
        {
            action.transform.localScale=Vector3.one*(1+.07f*Mathf.Sin(now*5));
            if(now-changed>=demonstrateAfter||now<manualUntil)
                example.rectTransform.anchoredPosition=new Vector2(9*Mathf.Sin(now*4),0);
        }
        if(guideArrow&&!marker.enabled)guideArrow.enabled=false;
        if(focus.enabled)
        {
            focus.canvasRenderer.SetAlpha(.52f+.28f*Mathf.Sin(now*5));
            if(now-changed>=demonstrateAfter||now<manualUntil)
            {
                if(step==2)
                {
                    var board=library.ui;
                    for(int i=0;i<6;i++)if(ChroniclePuzzleData.Location(library.Board,i)<6)
                    {
                        var start=board.cards[i].drag.rect.position;
                        focus.transform.position=Vector3.Lerp(start,start-Vector3.up*Screen.height*.29f,Mathf.SmoothStep(0,1,Mathf.Repeat(now*.65f,1)));
                        break;
                    }
                }
                else if(step==3||step==4)focus.transform.localRotation=Quaternion.Euler(0,0,40*Mathf.Sin(now*4));
            }
        }
        else focus.transform.localRotation=Quaternion.identity;
        if(hold.enabled)hold.fillAmount=Mathf.MoveTowards(hold.fillAmount,holdGoal,Time.unscaledDeltaTime*2);
        if(holdHint.enabled)holdHint.transform.localScale=Vector3.one*(1+.07f*Mathf.Sin(now*4));
        if(marker.enabled&&target&&ownerCamera)
        {
            Vector3 point=ownerCamera.WorldToViewportPoint(target.position+Vector3.up*.52f);
            if(point.z<0){point.x=point.x>.5f?0:1;point.y=.5f;}
            bool edge=point.x<.045f||point.x>.955f;
            if(guideArrow)
            {
                guideArrow.enabled=edge;
                guideArrow.rectTransform.localRotation=Quaternion.Euler(0,0,point.x<.5f?180:0);
            }
            marker.rectTransform.anchorMin=marker.rectTransform.anchorMax=new Vector2(Mathf.Clamp(point.x,.045f,.955f),Mathf.Clamp(point.y,.14f,.82f));
            marker.rectTransform.anchoredPosition=Vector2.zero;
        }
    }

    void Refresh(float now)
    {
        bool dark=!IsHost;
        int n=0,value=0,icon=lane-1;
        bool visible=false,understood=false,holding=false;
        Transform goal=null;
        RectTransform control=null;
        var u=library.ui;
        var s=trust.State;
        var w=boss.State;
        refuge.enabled=false;
        if(!resonance.Complete)
        {
            var r=resonance.State;
            visible=resonance.ui.panel.activeSelf;
            if(visible && previousMiss!=resonance.ui.misses)
            {
                previousMiss=resonance.ui.misses;Notify(10,"Try again",.7f);
            }
            if(visible && pulseSignal)
            {
                bool near=resonance.ui.NearArc;
                pulseSignal.color=near?good:gold;
                pulseSignal.transform.localScale=Vector3.one*(near?1.24f:1);
            }
            goal=(dark?resonance.effects.darkCrystal:resonance.effects.lightCrystal).transform;
            value=r.progress*4+r.success;
            understood=r.progress>0||(r.success&lane)!=0;
            control=(RectTransform)resonance.ui.button.transform;
        }
        else if(!library.Complete)
        {
            n=u.journal.Ready?2:1;
            visible=n==2?u.board.activeSelf:u.reading.activeSelf||u.board.activeSelf;
            value=u.journal.Count;
            if(n==1)
            {
                for(int i=0;i<3;i++)if(!u.journal.Found(i)){goal=(dark?u.journal.darkEvidenceBooks:u.journal.lightEvidenceBooks)[i].transform;break;}
                icon=23;understood=value>1||u.board.activeSelf;
            }
            else
            {
                goal=libraryConsole;
                for(int i=0;i<6;i++)if(ChroniclePuzzleData.Location(library.Board,i)>=6)value++;
                understood=value>3;
                control=value==9?(RectTransform)u.confirm.transform:u.cards[0].drag.rect;
            }
            if(library.Failed&&!previousWrong)Notify(10,ChroniclePuzzleData.Score(library.Board)+" / 6",1.3f);
            previousWrong=library.Failed;
        }
        else if(!mirror.Done)
        {
            n=3;goal=dark?mirror.effects.darkCrystal:mirror.effects.lightCrystal;
            var view=mirror.views[dark?1:0];
            visible=view.gameObject.activeSelf;
            value=mirror.Stage*12+(mirror.light.Connected?5:0)+(mirror.dark.Connected?5:0);
            understood=mirror.Bits!=mirror.stages[mirror.Stage].initial||mirror.Stage>0;
            control=(RectTransform)view.grid.mirrors[mirror.Stage*4+(dark?1:0)].transform;
        }
        else if(!trust.Done)
        {
            var list=dark?trust.darkMechanisms:trust.lightMechanisms;
            if(s.aligned!=3)
            {
                n=4;value=s.aligned;visible=trust.blind.gameObject.activeSelf;
                if(previousDial!=trust.blind.misses){previousDial=trust.blind.misses;Notify(10,"Try again",.8f);}
                gateIcons[0].sprite=icons[(int)(dark?trust.darkDoorSymbol:trust.lightDoorSymbol)];
                gateIcons[1].sprite=icons[dark?0:1];
                goal=list[0].transform;understood=(s.aligned&lane)!=0;
                if(understood)icon=4;
            }
            else if(s.crossed!=3)
            {
                n=5;value=s.crossed;
                bool can=s.CanHold(lane);
                goal=can?list[1].transform:(dark?trust.darkCheckpoints:trust.lightCheckpoints)[0].transform;
                visible=true;holding=(s.holds&lane)!=0;understood=holding||s.Open(lane);
                icon=can?13:s.Open(lane)?12:4;
            }
            else
            {
                n=6;value=s.contributors*4+s.confirmed;
                visible=trust.frequency.gameObject.activeSelf;goal=list[2].transform;
                understood=(s.contributors&lane)!=0;
                control=s.Stable?(RectTransform)trust.frequency.confirm.transform:trust.frequency.fill.rectTransform;
                balanceIcons[0].enabled=(s.contributors&1)!=0;balanceIcons[1].enabled=(s.contributors&2)!=0;
            }
        }
        else
        {
            n=w.phase==EclipseBossState.EclipsePulse?8:w.phase==EclipseBossState.Purification?w.ready==1?10:9:7;
            visible=w.Active;
            goal=(dark?boss.effects.darkCrystal:boss.effects.lightCrystal).transform;
            if(!w.Active)goal=(dark?trust.darkCheckpoints:trust.lightCheckpoints)[1].transform;
            if(n==10){goal=boss.patterns.arenaCenter;icon=11;}
            else if(w.Active&&!w.CanUse(lane))icon=4;
            value=w.seals+w.links*5+w.lightEnergy+w.darkEnergy+w.restored;
            understood=n==7?w.seals>=lane:n==8?w.links>0||(w.contributions&lane)!=0:n==9?(dark?w.darkEnergy:w.lightEnergy)>0:(w.restored&lane)!=0;
            bool danger=w.Active&&(int)w.pattern<3;
            refuge.enabled=danger||n==10;
            if(refuge.enabled)
            {
                var center=boss.patterns.arenaCenter.position+Vector3.up*.12f;
                bool marks=danger&&w.pattern==EclipseHazard.Marks;
                if(marks)
                {
                    float best=-1;
                    Vector3 spot=center;
                    for(int i=0;i<8;i++)
                    {
                        var test=center+Quaternion.Euler(0,22.5f+45*i,0)*Vector3.forward*4.6f;
                        float margin=Mathf.Min((test-w.markA).sqrMagnitude,(test-w.markB).sqrMagnitude);
                        if(margin>best){best=margin;spot=test;}
                    }
                    center=spot;
                }
                refuge.transform.position=center;
                refuge.transform.localScale=Vector3.one*(marks?1:n==10?2.45f:boss.patterns.arenaRadius+.8f);
            }
            if(danger){goal=null;icon=12;}
            if(n==7 && w.Active)
            {
                for(int i=0;i<4;i++)
                {
                    if(sealOwners!=null&&i<sealOwners.Length)
                    {
                        sealOwners[i].sprite=icons[i<w.seals?8:i%2];
                        sealOwners[i].color=i<w.seals?good:i%2==0?gold:violet;
                        sealOwners[i].transform.localScale=Vector3.one*(i==w.seals?1.18f:1);
                    }
                }
            }
            if(w.Active && w.CanUse(lane))marker.transform.localScale=Vector3.one*(1.15f+.15f*Mathf.Sin(now*5));
            else marker.transform.localScale=Vector3.one;
        }
        bool done=w.phase==EclipseBossState.Defeated;
        strip.SetActive(!done);
        if(done){toast.SetActive(false);direction.text="";if(guideArrow)guideArrow.enabled=false;if(holdHint)holdHint.enabled=false;marker.enabled=focus.enabled=hold.enabled=false;tutorial.SetActive(false);return;}
        if(s.crossed!=crossed)
        {
            if(((s.crossed^crossed)&(3-lane))!=0)Notify(8,"Partner safe",1.5f);
            crossed=s.crossed;
        }
        if(n!=step)
        {
            if(step>=0&&n>step&&now>=toastUntil)Notify(2,"Complete",1);
            step=n;progress=value;changed=now;shown=-1;until=0;manualUntil=0;
            for(int i=0;i<3;i++)signals[i].sprite=icons[n==4?i:i+3];
        }
        if(value>progress)
        {
            progress=value;changed=now;
            if(now>=toastUntil)Notify(8,"Progress",.8f);
        }
        if(visible&&shown!=step){shown=step;until=now+5;changed=now;}
        if(understood)learned|=1<<step;
        if(!visible&&goal&&now-changed>=highlightAfter&&step<7)
            marker.transform.localScale=Vector3.one*(1.17f+.16f*Mathf.Sin(now*4));
        else if(step<7)marker.transform.localScale=Vector3.one;
        bool learnedHere=(learned&(1<<step))!=0;
        float idle=now-changed;
        bool manual=now<manualUntil;
        bool assist=idle>=highlightAfter;
        bool show=manual||visible&&(!learnedHere&&now<until||idle>=demonstrateAfter&&idle%15<5);
        tutorial.SetActive(show);
        if(show)
        {
            action.sprite=icons[Gestures[n]];example.sprite=icons[n==5?14:n==10?2:lane-1];
            instruction.text=idle>=explainAfter||manual?More[n]:Basic[n];
        }
        target=goal;
        marker.enabled=goal&&!Cursor.visible;
        marker.sprite=icons[icon];marker.color=icon==12?good:role.color;
        if(holding)
        {
            FindSibling();
            if(!hold.enabled)hold.fillAmount=0;
            var checkpoint=(dark?trust.lightCheckpoints:trust.darkCheckpoints)[0];
            float end=checkpoint.transform.position.z;
            holdGoal=sibling?Mathf.Lerp(.08f,.98f,Mathf.InverseLerp(end-6,end,sibling.position.z)):.08f;
        }
        hold.enabled=holding;
        if(holdHint)
        {
            holdHint.enabled=n==5;
            if(n==5)
            {
                holdHint.sprite=icons[holding?11:icon];
                holdHint.color=s.Open(lane)?good:role.color;
                direction.text=s.CanHold(lane)?(holding?"Hold...":"[E] Hold"):s.Open(lane)?"Go":"Wait";
            }
            else direction.text="";
        }
        if(!control&&step<targets.Length)control=targets[step];
        focus.enabled=visible&&control&&control.gameObject.activeInHierarchy&&(show||assist);
        if(focus.enabled)focus.transform.position=control.position+Vector3.up*Screen.height*.033f;
    }
}
