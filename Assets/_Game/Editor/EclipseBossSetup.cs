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

public static partial class EclipseBossSetup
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


    static Image Fill(Transform t,string name,Color color,float x=0,float w=1)
    {
        var f=Art(t,name,color,x,0,w,1);
        f.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        f.type=Image.Type.Filled;
        f.fillMethod=Image.FillMethod.Horizontal;
        f.fillOrigin=0;
        f.preserveAspect=false;
        return f;
    }
    static void UI(EclipseBossController boss)
    {
        var ui=boss.hud;
        var end=boss.ending;
        var c=Node(boss.transform,"EclipseBossCanvas");
        var canvas=c.gameObject.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=140;
        var scaler=c.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new(1920,1080);scaler.matchWidthOrHeight=.5f;
        c.gameObject.AddComponent<GraphicRaycaster>();
        ui.gold=Gold;ui.violet=Violet;
        ui.flash=Art(c,"StabilityFeedback",new Color(.65f,.08f,.32f,.21f)).gameObject;
        var intro=Node(c,"IntroductionPanel",.14f,.67f,.72f,.28f);
        ui.intro=intro.gameObject;
        Art(intro,"BackgroundImage",new Color(.05f,.035f,.09f,.86f));
        Art(intro,"EclipseSymbolImage",Violet,.49f,.81f,.02f,.09f);
        Label(intro,"BossTitleText","THE ECLIPSE WARDEN",.05f,.40f,.9f,.4f,62).color=Gold;
        Label(intro,"SubtitleText","Father left one last trial. Each of you holds the other's light.",.05f,.09f,.9f,.24f,31).color=Paper;
        var h=Node(c,"BossHUD",0,.74f,1,.26f);
        ui.hud=h.gameObject;
        Art(h,"BossFrameImage",new Color(.055f,.034f,.096f,.85f),.22f,.31f,.56f,.68f);
        Label(h,"BossNameText","THE ECLIPSE WARDEN",.28f,.8f,.44f,.17f,32).color=Gold;
        ui.integrity=Fill(Art(h,"BossIntegrityBackground",Wood,.25f,.735f,.5f,.045f).transform,"BossIntegrityFill",Violet);
        ui.phase=Label(h,"PhaseText","",.31f,.54f,.38f,.17f,26);
        ui.objective=Label(h,"ObjectiveText","",.232f,.33f,.536f,.18f,26);ui.objective.color=Paper;
        ui.warning=Label(h,"WarningText","",.2f,.09f,.6f,.2f,34);ui.warning.color=Gold;
        ui.hint=Label(c,"BondPrompt","",.17f,.27f,.66f,.065f,36);ui.hint.color=Gold;
        var seals=Node(h,"SealContainer",.04f,.56f,.15f,.2f);
        ui.seals=new Image[4];
        for(int i=0;i<4;i++)ui.seals[i]=Art(seals,(i%2==0?"Dark":"Light")+"Seal0"+(1+i/2)+"Image",Gold,i*.25f,0,.18f,1);
        var charges=Node(h,"LocalStabilityContainer",.825f,.59f,.14f,.16f);
        ui.charges=new Image[3];
        for(int i=0;i<3;i++)ui.charges[i]=Art(charges,"StabilityCharge0"+(i+1)+"Image",Gold,i*.34f,0,.25f,1);
        ui.partnerIcon=Art(h,"PartnerStatusImage",Violet,.807f,.36f,.015f,.1f);
        ui.partner=Label(h,"PartnerStatusText","",.83f,.29f,.16f,.24f,23);
        var p=Node(c,"PurificationHUD",.29f,.035f,.42f,.13f);
        ui.purification=p.gameObject;
        Art(p,"BackgroundImage",Ink);
        var bar=Art(p,"EnergyBalanceBackground",Wood,.06f,.62f,.88f,.16f).transform;
        ui.lightFill=Fill(bar,"LightEnergyFill",Gold,0,.49f);ui.lightFill.fillOrigin=1;
        ui.darkFill=Fill(bar,"DarkEnergyFill",Violet,.51f,.49f);
        ui.balance=Art(p,"BalanceIndicatorImage",Paper,.49f,.6f,.02f,.2f);
        ui.progress=Fill(Art(p,"SynchronizationProgressBackground",Wood,.06f,.12f,.88f,.065f).transform,"SynchronizationProgressFill",Paper);
        ui.status=Label(p,"StatusText","",.05f,.23f,.9f,.33f,26);
        var v=Node(c,"VictoryPanel");
        end.victory=v.gameObject;
        Art(v,"BackgroundImage",new Color(.03f,.02f,.06f,.91f)).raycastTarget=true;
        Art(v,"DecorativeFrameImage",Gold,.17f,.23f,.66f,.003f);
        Art(v,"EclipseSymbolImage",Violet,.48f,.80f,.04f,.07f);
        end.title=Label(v,"VictoryTitleText","THE ECLIPSE IS COMPLETE\nTHE BOND IS RESTORED",.12f,.54f,.76f,.22f,62);
        end.title.color=Gold;
        Label(v,"Revelation","The Warden was never your enemy. It was the echo of the quarrel you carried here.",.12f,.44f,.76f,.07f,29).color=Violet;
        end.message=Label(v,"FinalMessageText","",.13f,.26f,.74f,.17f,34);end.message.color=Paper;
        end.returnButton=Action(v,"ReturnToMenu","Return to Main Menu",end.ReturnToMenu,.265f,.11f,.26f,.08f);
        end.creditsButton=Action(v,"Credits","Credits",end.Credits,.55f,.11f,.185f,.08f);
        end.creditsLabel=end.creditsButton.GetComponentInChildren<TMP_Text>();
        foreach(var go in new[]{ui.intro,ui.hud,ui.flash,ui.purification,end.victory})go.SetActive(false);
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
        main.loop=true; main.playOnAwake=false; main.duration=.5f;
        main.startSize=.048f; main.startLifetime=.8f; main.startSpeed=1.6f;
        main.startColor=color; main.maxParticles=28;
        var emission=ps.emission;
        emission.rateOverTime=12;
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

    static LineRenderer Line(Transform parent,string name,Material mat,Color tint)
    {
        var line=At(parent,name,Vector3.zero).AddComponent<LineRenderer>();
        line.sharedMaterial=mat;line.useWorldSpace=true;
        line.positionCount=2;line.startColor=line.endColor=tint;
        line.widthMultiplier=.062f;line.enabled=false;
        line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return line;
    }
    static Renderer Crystal(EclipseBossController boss,Transform room,bool dark)
    {
        var group=room.Find(dark?"DarkOnlyVisuals":"LightOnlyVisuals");
        var pad=group.Find(dark?"Eclipse_Dark_Activation":"Eclipse_Light_Activation");
        var crystal=group.Find("Crystal");
        foreach(var t in new[]{pad,crystal})
        {
            if(t.GetComponent<IInteractable>()!=null) throw new System.InvalidOperationException("Occupied: "+t.name);
            var interact=Undo.AddComponent<EclipseCrystalInteractable>(t.gameObject);
            interact.boss=boss;interact.lane=dark?2:1;
            EditorUtility.SetDirty(interact);
            if(!t.GetComponent<Collider>())
            {
                var hit=Undo.AddComponent<BoxCollider>(t.gameObject);
                hit.size=new Vector3(1.34f,1.4f,1.34f);
            }
        }
        return crystal.GetComponent<Renderer>();
    }

    [MenuItem("Tools/Mansion/Install Eclipse Warden")]
    public static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(Application.isPlaying||scene.name!="GameScene"||scene.isDirty)throw new System.InvalidOperationException("Open a saved GameScene.");
        if(Object.FindFirstObjectByType<EclipseBossController>()){ EclipseBossValidator.Validate();return; }
        var room=GameObject.Find("Mansion_Generated/05_EclipseChamber/Puzzle").transform;
        var monument=room.Find("SharedVisuals/EclipseMonument");
        var thread=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Settings/Reflection/Thread.mat");
        const string path="Assets/_Game/Settings/WardenPatterns.asset";
        var data=AssetDatabase.LoadAssetAtPath<EclipseBossPatternData>(path);
        if(!data){data=ScriptableObject.CreateInstance<EclipseBossPatternData>();AssetDatabase.CreateAsset(data,path);}
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        try
        {
            var root=new GameObject("The Eclipse Warden",typeof(NetworkObject));
            Undo.RegisterCreatedObjectUndo(root,"Install Warden");
            var boss=root.AddComponent<EclipseBossController>();
            var sep=boss.separation=Object.FindFirstObjectByType<SeparationPuzzleController>();
            boss.lightEntranceDoor=sep.lightFinalDoor;boss.darkEntranceDoor=sep.darkFinalDoor;
            boss.hud=root.AddComponent<EclipseBossUI>();
            boss.ending=root.AddComponent<EclipseEndingController>();
            var fx=boss.effects=root.AddComponent<EclipseBossVisualEffects>();
            var h=boss.patterns=root.AddComponent<EclipseBossPatternController>();
            h.data=fx.data=data;
            h.gold=fx.gold=Gold;h.violet=fx.violet=Violet;
            h.arenaCenter=monument.Find("Eclipse Great Circle");
            fx.floor=h.arenaCenter.GetComponent<Renderer>();
            fx.core=monument.Find("Obsidian Moon");
            fx.coreRenderer=fx.core.GetComponent<Renderer>();
            fx.rings=new[]{"Outer Gold Eclipse","Outer Gold Eclipse Back","Inner Bronze Eclipse","Inner Bronze Eclipse Back"}.Select(n=>monument.Find(n)).ToArray();
            fx.lightCrystal=Crystal(boss,room,false);fx.darkCrystal=Crystal(boss,room,true);
            fx.post=sep.mirror.effects.post;
            fx.sounds=Sound(root.transform,"Resonance",1);
            fx.music=Sound(root.transform,"Score",1);fx.music.loop=true;fx.music.volume=.46f;
            fx.bossMusic=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/SFX/Warden.wav");
            fx.victoryMusic=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/SFX/Reunion.wav");
            fx.music.clip=fx.bossMusic;
            fx.intro=fx.transition=fx.sealCompletion=fx.crystalActivation=fx.pulse=fx.warning=fx.bondRestoration=fx.sounds.clip;
            h.warnings=new LineRenderer[2];fx.beams=new LineRenderer[2];fx.particles=new ParticleSystem[2];
            for(int i=0;i<2;i++)
            {
                Color tint=i==0?Gold:Violet;
                h.warnings[i]=Line(root.transform,"Telegraph "+i,thread,tint);
                fx.beams[i]=Line(root.transform,"Crystal Thread "+i,thread,tint);
                fx.particles[i]=Spark(root.transform,fx.core.position+Vector3.up*.8f+Vector3.right*(i==0?-1:1),tint,thread);
            }
            h.warningEffectPrefabs=h.warnings.Select(w=>w.gameObject).ToArray();
            fx.seals=new GameObject[4];
            for(int i=0;i<4;i++)
            {
                float angle=i*Mathf.PI*.5f+Mathf.PI*.25f;
                var pos=fx.core.position+new Vector3(Mathf.Cos(angle)*1.57f,.36f,Mathf.Sin(angle)*1.57f);
                var seal=fx.seals[i]=Gem(root.transform,(i%2==0?"Dark":"Light")+" Seal "+(i<2?"I":"II"),
                    pos,new Vector3(.38f,.54f,.38f),(i%2==0?fx.darkCrystal:fx.lightCrystal).sharedMaterial);
                seal.transform.rotation=Quaternion.Euler(35,0,45);
                seal.SetActive(false);
            }
            UI(boss);
            EclipseBossValidator.Validate();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("GameScene save failed");
            Undo.CollapseUndoOperations(group);
        }
        catch{Undo.RevertAllDownToGroup(group);throw;}
    }
}
