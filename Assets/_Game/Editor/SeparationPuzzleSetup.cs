using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using Unity.Netcode;
using TMPro;
using System.Linq;
using UnityEngine.SceneManagement;

public static partial class SeparationPuzzleSetup
{
    static readonly Color Ink=new(.08f,.067f,.12f), Gold=new(.95f,.71f,.32f), Violet=new(.72f,.5f,.98f);
    static RectTransform Node(Transform parent,string name,float x=0,float y=0,float w=1,float h=1)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.anchorMin=new(x,y);
        r.anchorMax=new(x+w,y+h);
        r.offsetMin=r.offsetMax=Vector2.zero;
        return r;
    }
    static Image Art(Transform parent,string name,Color tint,float x=0,float y=0,float w=1,float h=1)
    {
        var image=Node(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
        image.color=tint;
        image.raycastTarget=false;
        image.preserveAspect=true;
        return image;
    }
    static TMP_Text Label(Transform parent,string name,string text,float x,float y,float w,float h,int max=30)
    {
        var label=Node(parent,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        label.text=text;
        label.alignment=TextAlignmentOptions.Center;
        label.enableAutoSizing=true;
        label.fontSizeMin=8;
        label.fontSizeMax=max;
        label.raycastTarget=false;
        return label;
    }
    static Button Click(Image image)
    {
        image.raycastTarget=true;
        var b=image.gameObject.AddComponent<Button>();
        b.targetGraphic=image;
        b.navigation=new Navigation{mode=Navigation.Mode.None};
        return b;
    }

    static Color Paper=new(.92f,.82f,.62f),Wood=new(.19f,.115f,.09f);
    static Button Action(Transform parent,string name,string text,UnityAction callback,float x,float y,float w,float h)
    {
        var face=Art(parent,name+"Button",new Color(.31f,.20f,.22f),x,y,w,h);
        Label(face.transform,"Label",text,.04f,.05f,.92f,.9f,25).color=Paper;
        var button=Click(face);
        UnityEventTools.AddPersistentListener(button.onClick,callback);
        return button;
    }

    static RectTransform Panel(Transform parent,string name,string title,out Image header)
    {
        var r=Node(parent,name,.24f,.15f,.52f,.70f);
        r.gameObject.AddComponent<CanvasGroup>();
        Art(r,"DecorativeFrameImage",Gold);
        Art(r,"BackgroundImage",Ink,.004f,.007f,.992f,.986f);
        header=Art(r,"HeaderImage",Gold,.04f,.85f,.92f,.12f);
        Label(r,"TitleText",title,.06f,.86f,.88f,.1f,42).color=Ink;
        r.gameObject.SetActive(false);
        return r;
    }
    static Image Meter(Transform parent,string name,float y,float h)
    {
        var bg=Art(parent,name+"BackgroundImage",Wood,.13f,y,.74f,h);
        var fill=Art(bg.transform,name+"Fill",Gold);
        fill.type=Image.Type.Filled;
        fill.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        fill.fillMethod=Image.FillMethod.Horizontal;
        fill.fillOrigin=0;
        fill.preserveAspect=false;
        return fill;
    }
    static void BuildUI(SeparationPuzzleController p)
    {
        var canvas=Node(p.transform,"SeparationPuzzleCanvas");
        var c=canvas.gameObject.AddComponent<Canvas>();
        c.renderMode=RenderMode.ScreenSpaceOverlay;
        c.sortingOrder=180;
        var scaler=canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new(1920,1080);
        scaler.matchWidthOrHeight=.5f;
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        var overlay=Art(canvas,"BackgroundOverlay",new Color(0,0,0,.72f));
        overlay.raycastTarget=true;
        p.overlay=overlay.gameObject;
        p.overlay.SetActive(false);
        var a=Panel(canvas,"BlindPassagePanel","I     BLIND PASSAGE",out var head);
        var b=p.blind=a.gameObject.AddComponent<BlindPassageUI>();
        b.puzzle=p;
        b.gold=Gold; b.violet=Violet; b.header=head;
        b.instructions=Label(a,"InstructionsText","",.05f,.69f,.9f,.15f);
        var dial=Node(a,"MechanismContainer",.15f,.39f,.7f,.28f);
        Art(dial,"MechanismBackgroundImage",new Color(.14f,.1f,.19f));
        b.dial=Art(dial,"RotatingDialImage",Gold,.47f,.59f,.06f,.27f).rectTransform;
        b.selection=Art(dial,"SelectedSymbolImage",Gold,.36f,.51f,.28f,.025f);
        var row=Node(dial,"Symbols",.02f,.06f,.96f,.39f);
        var layout=row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childControlWidth=layout.childControlHeight=true;
        layout.spacing=8;
        b.symbols=new Image[3];
        for(int i=0;i<3;i++)
        {
            string word=((TrustSymbol)i).ToString();
            var img=b.symbols[i]=Art(row,word+"SymbolImage",Ink);
            Label(img.transform,"Symbol",word,.04f,.05f,.92f,.9f,26).color=Paper;
        }
        Action(a,"RotateLeft","Rotate Left",b.Left,.05f,.42f,.19f,.11f);
        Action(a,"RotateRight","Rotate Right",b.Right,.76f,.42f,.19f,.11f);
        b.status=Label(a,"StatusText","",.05f,.23f,.9f,.13f);
        Action(a,"Confirm","Confirm",b.Confirm,.17f,.065f,.3f,.12f);
        Action(a,"Close","Close",p.Close,.53f,.065f,.3f,.12f);
        var r=Panel(canvas,"SharedFrequencyPanel","III     THE SHARED FREQUENCY",out head);
        var f=p.frequency=r.gameObject.AddComponent<SharedFrequencyUI>();
        f.puzzle=p; f.header=head;
        Label(r,"InstructionsText","Balance your share at 47–53%. Confirm together for three seconds.",.06f,.71f,.88f,.13f);
        Art(r,"EnergyFrameImage",Paper,.125f,.595f,.75f,.08f);
        f.fill=Meter(r,"EnergyGauge",.6f,.07f);
        f.percentage=Label(r,"EnergyPercentageText","",.35f,.44f,.3f,.12f,46);
        Action(r,"DecreaseEnergy","Decrease",f.Decrease,.13f,.45f,.21f,.1f);
        Action(r,"IncreaseEnergy","Increase",f.Increase,.66f,.45f,.21f,.1f);
        f.stability=Art(r,"StabilityIndicatorImage",Gold,.09f,.335f,.034f,.046f);
        f.partner=Art(r,"PartnerStatusImage",Violet,.876f,.335f,.034f,.046f);
        f.status=Label(r,"StatusText","",.13f,.30f,.74f,.11f);
        f.progress=Meter(r,"SynchronizationProgress",.245f,.025f);
        f.confirm=Action(r,"Confirm","Confirm",f.Confirm,.17f,.065f,.3f,.12f);
        Action(r,"Close","Close",p.Close,.53f,.065f,.3f,.12f);
        var end=Node(canvas,"CompletionPanel",.2f,.64f,.6f,.29f);
        p.completionPanel=end.gameObject;
        Art(end,"BackgroundImage",Ink);
        Art(end,"EclipseImage",Gold,.485f,.82f,.03f,.1f);
        Label(end,"CompletionText","THE BOND RESTORED",.04f,.48f,.92f,.3f,45).color=Gold;
        Label(end,"MessageText","Even when your paths divide, your destinies remain bound.",.05f,.1f,.9f,.34f);
        p.completionPanel.SetActive(false);
    }

    static GameObject At(Transform parent,string name,Vector3 position)
    {
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        go.transform.position=position;
        return go;
    }
    static AudioSource Sound(Transform t,string name,float pitch)
    {
        var audio=At(t,name,t.position).AddComponent<AudioSource>();
        audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/SFX/ReflectionChord.wav");
        audio.playOnAwake=false;
        audio.pitch=pitch;
        audio.volume=.28f;
        return audio;
    }
    static ParticleSystem Spark(Transform t,Vector3 pos,Color color,Material mat)
    {
        var ps=At(t,"Bond Sparks",pos).AddComponent<ParticleSystem>();
        ps.Stop();
        var main=ps.main;
        main.loop=false; main.playOnAwake=false; main.duration=.5f;
        main.startSize=.048f; main.startLifetime=.8f; main.startSpeed=1.6f;
        main.startColor=color; main.maxParticles=28;
        var emission=ps.emission;
        emission.rateOverTime=40;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
        return ps;
    }
    static GameObject Gem(Transform t,string name,Vector3 pos,Vector3 size,Material mat)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name;
        go.transform.SetParent(t,false);
        go.transform.position=pos;
        go.transform.localScale=size;
        go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }
    static T Use<T>(SeparationPuzzleController p,Transform t,int lane,bool crystal=false) where T:SeparationMechanismInteractable
    {
        var item=Undo.AddComponent<T>(t.gameObject);
        item.lane=lane; item.puzzle=p; item.crystal=crystal;
        var hit=Undo.AddComponent<BoxCollider>(t.gameObject);
        hit.center=new Vector3(0,1.04f,0); hit.size=new Vector3(.88f,1.14f,.85f);
        EditorUtility.SetDirty(item);
        return item;
    }
    static RoleRestrictedDoor Door(SeparationPuzzleController p,string path,InteractionAccess role,bool final)
    {
        PuzzleDoorSetup.Bind(path,role,p,final?p.onPuzzleCompleted:p.onAligned);
        var d=GameObject.Find("Mansion_Generated/"+path).GetComponent<RoleRestrictedDoor>();
        d.blockingCollider.size=new Vector3(5,3.8f,.3f);
        return d;
    }
    static void Lane(SeparationPuzzleController p,Transform room,int i,Material thread)
    {
        var fx=p.effects;
        bool dark=i==1;
        string side=dark?"Dark":"Light";
        float sign=dark?1:-1,x=2.5f*sign;
        Color tint=dark?Violet:Gold;
        var role=dark?InteractionAccess.DarkOnly:InteractionAccess.LightOnly;
        string prefix="Separation_"+side+"_";
        var group=room.Find("Puzzle/"+side+"OnlyVisuals");
        var first=group.Find(prefix+"Lever_01");
        var second=group.Find(prefix+"Lever_02");
        var last=group.Find(prefix+"FinalSwitch");
        Transform Near(Transform source,string name)=>group.Cast<Transform>().Single(t=>t.name==name && Mathf.Abs(t.position.z-source.position.z)<.1f);
        var mat=Near(first,dark?"Lever Handle":"Gold Cap").GetComponent<Renderer>().sharedMaterial;
        var lane=At(p.transform,side+" Path",Vector3.zero).transform;
        var a=Use<SeparationMechanismInteractable>(p,first,i+1);
        var end=Use<SeparationMechanismInteractable>(p,last,i+1,true);
        fx.handles[i]=Near(first,"Lever Handle");
        fx.handles[i+2]=Near(second,"Lever Handle");
        if(dark)
        {
            var pad=At(lane,"Return Lever",new Vector3(3.53f,.49f,50)).transform;
            foreach(var part in group.Cast<Transform>().Where(t=>Mathf.Abs(t.position.z-46)<.5f))
            {
                var copy=Object.Instantiate(part,pad,true);
                copy.position+=Vector3.forward*4;
                if(part.name=="Lever Handle") fx.handles[3]=copy;
            }
            second=pad;
            var hint=At(lane,"Passage hint",new Vector3(3.53f,1.75f,46)).AddComponent<TextMeshPro>();
            hint.fontSize=2; hint.alignment=TextAlignmentOptions.Center; hint.color=tint;
            hint.text="Cross first. Hold the lever beyond.";
        }
        var hold=Use<SeparationHoldInteractable>(p,second,i+1);
        var firstDoor=Door(p,"04_Separation/"+side+"Path/Portals/Open Double Door X"+(dark?"":"-")+"2.35 Z43",role,false);
        var exit=Door(p,"05_EclipseChamber/Doors/Open Double Door X"+(dark?"":"-")+"2.5 Z54",role,true);
        var clue=fx.clues[i]=At(lane,"Gate Rune",new Vector3(x,1.8f,42.66f)).AddComponent<TextMeshPro>();
        clue.fontSize=5; clue.color=tint; clue.alignment=TextAlignmentOptions.Center;
        clue.rectTransform.sizeDelta=new(3,.8f);
        clue.gameObject.SetActive(false);
        var point=At(lane,"Safe Crossing",new Vector3(x,0,49.19f)).AddComponent<SeparationCheckpoint>();
        var arrival=At(lane,"Eclipse Arrival",new Vector3(x,0,54.85f)).AddComponent<SeparationCheckpoint>();
        var center=room.Find("Puzzle/InteractionAnchors/"+prefix+"Barrier").position;
        var wall=At(lane,"Borrowed Time",center);
        point.barrier=wall.AddComponent<BoxCollider>();
        point.barrier.size=new(5,4,.26f);
        point.bars=At(wall.transform,"Seal",center);
        for(int k=-5;k<=5;k++)
            Gem(point.bars.transform,"Rune",center+Vector3.right*(k*.35f),new(.065f,2.7f,.08f),mat);
        var gem=fx.crystals[i]=Gem(lane,"Resonance Crystal",last.position+Vector3.up*1.22f,new(.32f,.48f,.32f),mat);
        gem.transform.rotation=Quaternion.Euler(35,0,45);
        gem.SetActive(false);
        var line=p.energyLines[i]=At(lane,"Energy",gem.transform.position).AddComponent<LineRenderer>();
        line.sharedMaterial=thread;
        line.positionCount=3;
        line.SetPositions(new[]{gem.transform.position,new Vector3(x,1.35f,54),new Vector3(0,1.3f,60.43f)});
        line.startWidth=.035f; line.endWidth=.012f; line.startColor=tint; line.endColor=tint; line.enabled=false;
        fx.bursts[i]=Spark(lane,new Vector3(x,1.3f,42.5f),tint,thread);
        if(dark)
        {
            p.darkMechanisms=new[]{a,hold,end}; p.darkHoldMechanism=hold; p.darkFinalCrystal=end;
            p.darkCorridorDoors=new[]{firstDoor}; p.darkFinalDoor=exit; p.darkCheckpoints=new[]{point,arrival};
        }
        else
        {
            p.lightMechanisms=new[]{a,hold,end}; p.lightHoldMechanism=hold; p.lightFinalCrystal=end;
            p.lightCorridorDoors=new[]{firstDoor}; p.lightFinalDoor=exit; p.lightCheckpoints=new[]{point,arrival};
        }
    }

    [MenuItem("Tools/Mansion/Install Thread of Trust")]
    public static void Install()
    {
        var s=SceneManager.GetActiveScene();
        if(Application.isPlaying||s.name!="GameScene"||s.isDirty) throw new System.InvalidOperationException("Open a saved GameScene in Edit Mode.");
        if(Object.FindFirstObjectByType<SeparationPuzzleController>()) { SeparationPuzzleValidator.Validate(); return; }
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        try
        {
            var root=new GameObject("The Thread of Trust",typeof(NetworkObject));
            Undo.RegisterCreatedObjectUndo(root,"Install Thread of Trust");
            var p=root.AddComponent<SeparationPuzzleController>();
            p.mirror=Object.FindFirstObjectByType<ReflectionPuzzleController>();
            var fx=p.effects=root.AddComponent<SeparationVisualEffects>();
            fx.clues=new TMP_Text[2]; fx.handles=new Transform[4]; fx.crystals=new GameObject[2];
            fx.bursts=new ParticleSystem[2]; p.energyLines=new LineRenderer[2];
            fx.startAudio=Sound(root.transform,"Start",1.3f);
            fx.errorAudio=Sound(root.transform,"Error",.6f);
            fx.successAudio=Sound(root.transform,"Success",1.1f);
            p.completionAudio=Sound(root.transform,"Completion",1);
            var thread=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Settings/Reflection/Thread.mat");
            p.completionParticles=Spark(root.transform,new Vector3(0,1.6f,55),Gold,thread);
            var room=GameObject.Find("Mansion_Generated/04_Separation").transform;
            for(int i=0;i<2;i++) Lane(p,room,i,thread);
            BuildUI(p);
            SeparationPuzzleValidator.Validate();
            EditorSceneManager.MarkSceneDirty(s);
            if(!EditorSceneManager.SaveScene(s)) throw new System.InvalidOperationException("Save failed");
            Undo.CollapseUndoOperations(group);
        }
        catch { Undo.RevertAllDownToGroup(group); throw; }
    }
}
