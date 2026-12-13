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

public static partial class ResonancePuzzleSetup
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



    static Image Disc(Transform t,string name,Color color,float inset=0)
    {
        var img=Art(t,name,color,inset,inset,1-2*inset,1-2*inset);
        img.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        return img;
    }
    static RectTransform Square(Transform t,string name,float x,float y,float w,float h)
    {
        var r=Node(t,name,x,y,w,h);
        r.gameObject.AddComponent<AspectRatioFitter>().aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        return r;
    }
    static ResonanceClock Clock(Transform parent,ResonancePuzzleUI ui,bool small)
    {
        var frame=small?Node(parent,"PartnerClock",.655f,.37f,.29f,.4f):Node(parent,"MainClock",.205f,.23f,.47f,.56f);
        var face=Square(frame,"Dial",0,0,1,1);
        var clock=frame.gameObject.AddComponent<ResonanceClock>();
        clock.outer=Disc(face,"OuterRingImage",Gold);
        Disc(face,"ClockBackgroundImage",Ink,.013f);
        if(small)
        {
            var zone=clock.zone=Disc(face,"TargetZoneImage",Violet,.025f);
            zone.type=Image.Type.Filled;zone.fillMethod=Image.FillMethod.Radial360;
            zone.fillOrigin=(int)Image.Origin360.Top;zone.fillClockwise=true;
            zone.fillAmount=.25f;
        }
        Disc(face,"InnerRingImage",Wood,small?.126f:.081f);
        Disc(face,"Obsidian",new Color(.052f,.045f,.096f),small?.135f:.09f);
        var ticks=Art(face,"ClockMarkingsImage",Color.clear).transform;
        for(int i=0;i<48;i++)
        {
            var mark=Node(ticks,"Division "+i);
            mark.localRotation=Quaternion.Euler(0,0,-7.5f*i);
            bool hour=i%4==0;
            Art(mark,"Tick",hour?Paper:new Color(.46f,.36f,.25f),hour?.495f:.498f,.898f,hour?.01f:.004f,hour?.065f:.032f);
            if(hour&&!small)
            {
                string number=new[]{"XII","I","II","III","IV","V","VI","VII","VIII","IX","X","XI"}[i/4];
                var label=Label(mark,"Hour",number,.45f,.823f,.1f,.062f,25);
                label.color=Paper;label.rectTransform.localRotation=Quaternion.Euler(0,0,7.5f*i);
            }
        }
        var needle=Art(face,"RotatingNeedleImage",Paper,.492f,.5f,.016f,.446f);
        needle.preserveAspect=false;
        clock.needle=needle.rectTransform;
        clock.needle.pivot=new(.5f,0);
        clock.needle.offsetMin=clock.needle.offsetMax=Vector2.zero;
        Art(clock.needle,"Tip",Paper,-.65f,.94f,2.3f,.074f).rectTransform.localRotation=Quaternion.Euler(0,0,45);
        clock.symbol=Disc(face,small?"PartnerSymbolImage":"CenterSymbolImage",Gold,.38f);
        clock.label=Label(face,"Inscription","SUN",.403f,.454f,.194f,.092f,24);
        clock.label.color=Ink;
        if(!small)
        {
            ui.success=Disc(face,"SuccessFlashImage",new Color(1,.82f,.35f,.48f));
            ui.failure=Disc(face,"FailureFlashImage",new Color(.9f,.12f,.17f,.46f));
            ui.success.enabled=ui.failure.enabled=false;
        }
        else ui.partnerStatus=Label(frame,"PartnerStatusText","PARTNER",0,-.17f,1,.135f,22);
        return clock;
    }
    static void BuildUI(ResonancePuzzleController p)
    {
        var root=Node(p.transform,"EclipseResonanceCanvas");
        var c=root.gameObject.AddComponent<Canvas>();
        c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=175;
        var scaler=root.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new(1920,1080);scaler.matchWidthOrHeight=.5f;
        root.gameObject.AddComponent<GraphicRaycaster>();
        var u=p.ui=root.gameObject.AddComponent<ResonancePuzzleUI>();
        u.puzzle=p;
        u.light=new(){accent=Gold,background=new Color(.129f,.076f,.061f)};
        u.dark=new(){accent=Violet,background=new Color(.055f,.041f,.113f)};
        u.sound=Sound(root,"Clock Chime",1);u.correct=u.wrong=u.sound.clip;
        var shade=Art(root,"BackgroundOverlay",new Color(.015f,.009f,.03f,.76f));
        shade.raycastTarget=true;u.overlay=shade.gameObject;
        var panel=Node(root,"ResonancePanel",.07f,.055f,.86f,.89f);
        u.panel=panel.gameObject;panel.gameObject.AddComponent<CanvasGroup>();
        Art(panel,"DecorativeFrameImage",Gold);
        u.background=Art(panel,"BackgroundImage",Ink,.003f,.005f,.994f,.99f);
        u.header=Art(panel,"HeaderImage",Gold,.055f,.891f,.89f,.003f);
        Label(panel,"TitleText","E C L I P S E    R E S O N A N C E",.1f,.902f,.8f,.08f,42).color=Paper;
        u.instructions=Label(panel,"InstructionsText","",.055f,.80f,.89f,.075f,28);
        u.roundText=Label(panel,"RoundText","",.026f,.61f,.195f,.12f,25);u.roundText.color=Paper;
        u.main=Clock(panel,u,false);u.partner=Clock(panel,u,true);
        var progress=Node(panel,"ProgressContainer",.046f,.314f,.16f,.29f);
        var disc=Square(progress,"Eclipse",0,0,1,1);
        Disc(disc,"Track",Wood);
        u.eclipse=Disc(disc,"EclipseCenterImage",Gold);
        u.eclipse.type=Image.Type.Filled;u.eclipse.fillMethod=Image.FillMethod.Radial360;
        Disc(disc,"Moon",Ink,.05f);
        var row=Node(progress,"Pulses",-.06f,-.21f,1.12f,.105f);
        var layout=row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing=5;layout.childControlHeight=layout.childControlWidth=true;
        u.slots=new Image[8];
        for(int i=0;i<8;i++)u.slots[i]=Art(row,"ResonanceSlot0"+(i+1),Gold);
        u.lightStatus=Art(panel,"LightStatusImage",Gold,.295f,.156f,.014f,.026f);
        u.darkStatus=Art(panel,"DarkStatusImage",Violet,.692f,.156f,.014f,.026f);
        u.status=Label(panel,"StatusText","",.315f,.132f,.37f,.075f,25);
        u.button=Action(panel,"Resonance","RESONATE",p.Strike,.37f,.031f,.26f,.091f);
        var bg=Art(u.button.transform,"BackgroundImage",Wood);
        bg.transform.SetAsFirstSibling();
        u.button.targetGraphic=bg;
        Art(u.button.transform,"IconImage",Gold,.06f,.39f,.04f,.22f).rectTransform.localRotation=Quaternion.Euler(0,0,45);
        u.button.GetComponentInChildren<TMP_Text>().name="LabelText";
        Action(panel,"Close","Close",p.Close,.82f,.036f,.14f,.07f);
        var wait=Node(root,"WaitingPanel",.22f,.34f,.56f,.32f);u.waiting=wait.gameObject;
        Art(wait,"BackgroundImage",Ink);
        Label(wait,"WaitingText","Waiting for your partner...",.05f,.46f,.9f,.39f,39).color=Paper;
        Action(wait,"Close","Close",p.Close,.34f,.12f,.32f,.24f);
        var end=Node(root,"CompletionPanel",.18f,.61f,.64f,.34f);u.completion=end.gameObject;
        Art(end,"BackgroundImage",Ink);
        Disc(Square(Node(end,"Medallion",.45f,.76f,.1f,.18f),"Moon",0,0,1,1),"EclipseImage",Gold);
        Label(end,"CompletionText","RESONANCE COMPLETE",.04f,.46f,.92f,.27f,46).color=Gold;
        Label(end,"MessageText","Neither light nor darkness can find harmony alone. Your strength lies in each other.",.07f,.08f,.86f,.33f,29).color=Paper;
        foreach(var go in new[]{u.panel,u.overlay,u.waiting,u.completion})go.SetActive(false);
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
    static LineRenderer Line(Transform parent,string name,Material mat,Color tint)
    {
        var line=At(parent,name,Vector3.zero).AddComponent<LineRenderer>();
        line.sharedMaterial=mat;line.useWorldSpace=true;
        line.positionCount=2;line.startColor=line.endColor=tint;
        line.widthMultiplier=.062f;line.enabled=false;
        line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return line;
    }

    const string Exit="01_EntranceHall/Doors/Open Double Door X0 Z12";
    static Renderer BindCrystal(Transform room,bool dark,ResonancePuzzleController p)
    {
        var t=room.Find(dark?"DarkOnlyVisuals/Crystal":"LightOnlyVisuals/Crystal");
        if(t.GetComponent<IInteractable>()!=null)throw new System.InvalidOperationException("Unexpected crystal binding.");
        var interaction=Undo.AddComponent<ResonanceInteractable>(t.gameObject);
        interaction.role=dark?CharacterRole.Dark:CharacterRole.Light;interaction.puzzle=p;
        if(!t.GetComponent<Collider>())Undo.AddComponent<BoxCollider>(t.gameObject);
        EditorUtility.SetDirty(interaction);
        return t.GetComponent<Renderer>();
    }
    [MenuItem("Tools/Mansion/Install Eclipse Resonance")]
    public static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!="Assets/_Game/Scenes/GameScene.unity" || scene.isDirty)
            throw new System.InvalidOperationException("Open a saved GameScene in Edit Mode.");
        var roots=scene.GetRootGameObjects();
        if(roots.Any(r=>r.GetComponent<ResonancePuzzleController>())){ResonancePuzzleValidator.Validate();return;}
        var mansion=roots.Single(r=>r.name=="Mansion_Generated").transform;
        var room=mansion.Find("01_EntranceHall/Puzzle");
        const string path="Assets/_Game/Settings/Resonance.asset";
        var data=AssetDatabase.LoadAssetAtPath<ResonancePuzzleData>(path);
        if(!data){data=ScriptableObject.CreateInstance<ResonancePuzzleData>();AssetDatabase.CreateAsset(data,path);}
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        try
        {
            var root=new GameObject("Eclipse Resonance",typeof(NetworkObject));
            Undo.RegisterCreatedObjectUndo(root,"Install Resonance");
            var p=root.AddComponent<ResonancePuzzleController>();
            p.data=data;
            var fx=p.effects=root.AddComponent<ResonanceVisualEffects>();
            fx.lightCrystal=BindCrystal(room,false,p);fx.darkCrystal=BindCrystal(room,true,p);
            fx.eclipseSymbol=room.Find("SharedVisuals/Floor Crescent").GetComponent<Renderer>();
            fx.gold=Gold;fx.violet=Violet;
            var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Settings/Reflection/Thread.mat");
            fx.lightEnergy=Line(root.transform,"Solar Thread",mat,Gold);
            fx.darkEnergy=Line(root.transform,"Lunar Thread",mat,Violet);
            fx.lightEnergy.SetPosition(0,fx.lightCrystal.transform.position);
            fx.darkEnergy.SetPosition(0,fx.darkCrystal.transform.position);
            fx.particles=Spark(root.transform,fx.eclipseSymbol.bounds.center+Vector3.up*.16f,Gold,mat);
            fx.particles.transform.rotation=Quaternion.Euler(-90,0,0);
            fx.audioSource=Sound(root.transform,"Resonance Complete",1);
            fx.post=Object.FindFirstObjectByType<ReflectionPuzzleController>().effects.post;
            BuildUI(p);
            PuzzleDoorSetup.Bind(Exit,InteractionAccess.Everyone,p,p.onPuzzleCompleted);
            p.exitDoor=mansion.Find(Exit).GetComponent<RoleRestrictedDoor>();
            ResonancePuzzleValidator.Validate();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new System.InvalidOperationException("Save failed");
            Undo.CollapseUndoOperations(group);
        }
        catch{Undo.RevertAllDownToGroup(group);throw;}
    }
}
