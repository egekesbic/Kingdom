using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using Unity.Netcode;
using TMPro;

public static partial class ReflectionPuzzleSetup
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
    static void Action(Transform parent,string name,string text,UnityAction callback)
    {
        var face=Art(parent,name,new Color(.28f,.21f,.31f));
        Label(face.transform,"Label",text,.04f,.05f,.92f,.9f,24);
        UnityEventTools.AddPersistentListener(Click(face).onClick,callback);
    }
    static ReflectionPuzzleUI Panel(ReflectionPuzzleController p,Transform canvas,GameObject overlay,bool dark)
    {
        Color accent=dark?Violet:Gold;
        var panel=Node(canvas,dark?"DarkPanel":"LightPanel",.05f,.04f,.9f,.92f);
        var ui=panel.gameObject.AddComponent<ReflectionPuzzleUI>();
        ui.puzzle=p;
        ui.overlay=overlay;
        ui.shadow=dark;
        ui.active=Color.white;
        ui.inactive=new Color(.32f,.31f,.39f);
        Art(panel,"DecorativeFrameImage",accent);
        Art(panel,"BackgroundImage",Ink,.004f,.007f,.992f,.986f);
        Art(panel,"HeaderImage",dark?new Color(.19f,.12f,.26f):new Color(.26f,.17f,.11f),.01f,.87f,.98f,.115f);
        Label(panel,"TitleText",dark?"FRACTURED REFLECTION   /   SHADOW":"FRACTURED REFLECTION   /   LIGHT",.03f,.88f,.6f,.09f,42).color=accent;
        ui.stageText=Label(panel,"StageText","",.65f,.88f,.32f,.09f);
        Label(panel,"InstructionsText",(dark?"Choose mirror 2 or 4.":"Choose mirror 1 or 3.")+"  Point the diamond toward the next cell. Align both beams.",.03f,.79f,.95f,.07f);
        var board=Node(panel,"PuzzleGrid",.03f,.04f,.57f,.73f);
        var fit=board.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio=1;
        fit.aspectMode=AspectRatioFitter.AspectMode.HeightControlsWidth;
        var grid=ui.grid=board.gameObject.AddComponent<ReflectionGridUI>();
        Art(board,"GridBackgroundImage",Color.black);
        int n=p.stages.Length, capacity=0;
        grid.boards=new GameObject[n];
        grid.mirrors=new ReflectionMirrorUI[4*n];
        grid.receiverOn=new Image[n];
        grid.receiverOff=new Image[n];
        for(int s=0;s<n;s++)
        {
            var data=p.stages[s];
            var root=Node(board,"Stage"+(s+1)+"Grid");
            grid.boards[s]=root.gameObject;
            float w=1f/data.Width,h=1f/data.rows.Length;
            for(int i=0;i<data.Count;i++)
            {
                char c=data.At(i);
                bool wall=c=='#'||c==(dark?'v':'g');
                var cell=Art(root,"Cell "+i,wall?new Color(.045f,.036f,.056f):new Color(.18f,.17f,.24f),
                    (i%data.Width+.025f)*w,1-(i/data.Width+.975f)*h,w*.95f,h*.95f).rectTransform;
                if(wall)
                {
                    Art(cell,"Wall",c=='#'?Color.gray:accent,.12f,.37f,.76f,.26f);
                    continue;
                }
                if(c=='L'||c=='D')
                {
                    bool mine=(c=='D')==dark;
                    Art(cell,c=='L'?"LightEmitter":"DarkEmitter",mine?accent:Color.gray,.24f,.24f,.52f,.52f);
                    Label(cell,"Direction",c=='L'?">":"<",0,0,1,1).color=Ink;
                }
                if(c=='R')
                {
                    var receiver=Art(cell,"Receiver",Gold,.16f,.16f,.68f,.68f);
                    receiver.transform.localRotation=Quaternion.Euler(0,0,45);
                    grid.receiverOn[s]=Art(receiver.transform,"Active",Color.white,.2f,.2f,.6f,.6f);
                    grid.receiverOff[s]=Art(receiver.transform,"Passive",Ink,.2f,.2f,.6f,.6f);
                }
                if(c<'1'||c>'4') continue;
                int id=c-'1';
                bool own=(id%2==1)==dark;
                var m=grid.mirrors[s*4+id]=cell.gameObject.AddComponent<ReflectionMirrorUI>();
                var rim=Art(cell,"MirrorFrame",own?accent:Color.gray,.04f,.04f,.92f,.92f);
                var b=Click(rim);
                b.interactable=own;
                if(own) UnityEventTools.AddIntPersistentListener(b.onClick,ui.SelectMirror,id);
                m.selected=Art(cell,"Selected",Color.white,.07f,.07f,.86f,.86f);
                Art(cell,"Backing",Ink,.12f,.12f,.76f,.76f);
                m.surface=Art(cell,"MirrorSurface",Color.clear,.12f,.12f,.76f,.76f);
                var tip=Art(m.surface.transform,"DirectionDiamond",accent,.405f,.73f,.19f,.19f);
                tip.transform.localRotation=Quaternion.Euler(0,0,45);
                Label(cell,"Number",(id+1).ToString(),.25f,.25f,.5f,.5f);
                if(!own)
                {
                    var pad=Art(cell,"LockIcon",Color.white,.7f,.13f,.19f,.17f);
                    Art(pad.transform,"Shackle",Color.white,.15f,.9f,.7f,.7f);
                    Art(pad.transform,"Inset",Ink,.3f,1,.4f,.4f);
                }
            }
            root.gameObject.SetActive(false);
            for(int state=0;state<256;state++)
            {
                var trace=new ReflectionBeamSolver();
                trace.Trace(data,state,dark);
                capacity=Mathf.Max(capacity,trace.path.Count-1);
            }
        }
        var pool=Node(board,"BeamContainer");
        grid.segments=new RectTransform[capacity];
        for(int i=0;i<capacity;i++)
        {
            var seg=Art(pool,(dark?"Dark Beam ":"Light Beam ")+i,new Color(accent.r,accent.g,accent.b,.72f));
            grid.segments[i]=seg.rectTransform;
            seg.gameObject.SetActive(false);
        }
        var selection=Art(panel,"MirrorSelectionPanel",new Color(.16f,.12f,.2f),.61f,.54f,.35f,.2f);
        Art(selection.transform,"SelectedMirrorImage",accent,.03f,.19f,.015f,.62f);
        ui.selection=Label(selection.transform,"SelectedMirror","",.06f,.1f,.91f,.8f);
        ui.instructions=Label(panel,"Alignment","",.61f,.425f,.35f,.09f);
        ui.indicators=new Image[2];
        for(int i=0;i<2;i++)
        {
            var status=ui.indicators[i]=Art(panel,(i==0?"Light":"Dark")+"ReceiverStatusImage",Color.gray,.61f+i*.18f,.34f,.17f,.065f);
            Label(status.transform,"Role",i==0?"Light":"Dark",0,0,1,1).color=Ink;
        }
        var actions=Node(panel,"Actions",.61f,.05f,.35f,.26f).gameObject.AddComponent<VerticalLayoutGroup>();
        actions.childControlWidth=actions.childControlHeight=true;
        actions.spacing=6;
        Action(actions.transform,"RotateLeftButton","Rotate Left",ui.Left);
        Action(actions.transform,"RotateRightButton","Rotate Right",ui.Right);
        Action(actions.transform,"ResetButton","Reset Stage",ui.ResetStage);
        Action(actions.transform,"CloseButton","Close",ui.Close);
        panel.gameObject.SetActive(false);
        return ui;
    }

    [MenuItem("Tools/Mansion/Install Fractured Reflection")]
    public static void Install()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(Application.isPlaying||scene.name!="GameScene"||scene.isDirty) throw new System.Exception("Open a saved GameScene in Edit Mode.");
        if(GameObject.Find("FracturedReflectionCanvas")) return;
        var stages=Stages();
        var room=GameObject.Find("Mansion_Generated/03_MirrorRoom").transform;
        var visuals=room.Find("Puzzle/SharedVisuals");
        var root=new GameObject("Fractured Reflection",typeof(NetworkObject));
        Undo.RegisterCreatedObjectUndo(root,"Reflection");
        var p=root.AddComponent<ReflectionPuzzleController>();
        p.stages=stages;
        var canvas=Node(null,"FracturedReflectionCanvas");
        Undo.RegisterCreatedObjectUndo(canvas.gameObject,"Reflection Canvas");
        var c=canvas.gameObject.AddComponent<Canvas>();
        c.renderMode=RenderMode.ScreenSpaceOverlay;
        c.sortingOrder=60;
        var scale=canvas.gameObject.AddComponent<CanvasScaler>();
        scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new(1920,1080);
        scale.matchWidthOrHeight=.5f;
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        var overlay=Art(canvas,"BackgroundOverlay",new Color(0,0,0,.8f));
        overlay.raycastTarget=true;
        overlay.gameObject.SetActive(false);
        p.views=new[]{Panel(p,canvas,overlay.gameObject,false),Panel(p,canvas,overlay.gameObject,true)};
        var final=Node(canvas,"CompletionPanel");
        p.completionPanel=final.gameObject;
        Art(final,"BackgroundImage",Ink,.15f,.27f,.7f,.46f);
        Art(final,"EclipseImage",Gold,.475f,.59f,.05f,.09f);
        Label(final,"CompletionText","REFLECTIONS ALIGNED",.18f,.46f,.64f,.1f,45);
        Label(final,"MessageText","A reflection reveals only one side of the truth. Together, you can see the whole.",.2f,.3f,.6f,.14f);
        final.gameObject.SetActive(false);
        var fx=p.effects=root.AddComponent<ReflectionVisualEffects>();
        fx.post=Object.FindFirstObjectByType<PostProcessingController>();
        fx.centralCrystal=visuals.Find("Receiver Crystal");
        fx.centralRing=visuals.Find("Receiver Ring");
        fx.ringBack=visuals.Find("Receiver Ring Back");
        fx.physicalMirrors=new Transform[4];
        fx.anchors=new Transform[4];
        fx.hinges=new Transform[4];
        for(int i=0;i<4;i++)
        {
            var pivot=fx.physicalMirrors[i]=visuals.Find("MagicMirror_"+(char)('A'+i)+"/RotationPivot");
            fx.anchors[i]=pivot.Find("BeamAnchor");
            fx.hinges[i]=room.Find("Doors/Open Double Door X"+(i<2?"-":"")+"2.5 Z36/"+(i%2==0?"Left":"Right")+" Hinge");
            if(!fx.hinges[i]) throw new System.Exception("Check mirror room doors");
        }
        fx.lightCrystal=Bind(room,"Light",p.views[0]);
        fx.darkCrystal=Bind(room,"Dark",p.views[1]);
        fx.lightBeamRenderers=Lines(root.transform,"Gold",Gold);
        fx.darkBeamRenderers=Lines(root.transform,"Violet",Violet);
        var spark=new GameObject("Alignment Chime");
        spark.transform.SetParent(root.transform);
        spark.transform.position=fx.centralCrystal.position+Vector3.up*.45f;
        fx.completionAudio=spark.AddComponent<AudioSource>();
        fx.completionAudio.playOnAwake=false;
        fx.completionAudio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/SFX/ReflectionChord.wav");
        fx.completionParticles=spark.AddComponent<ParticleSystem>();
        var main=fx.completionParticles.main;
        main.loop=false;
        main.playOnAwake=false;
        main.duration=1.5f;
        main.startSize=.045f;
        main.startLifetime=1.2f;
        main.startSpeed=1.3f;
        main.startColor=new ParticleSystem.MinMaxGradient(Gold,Violet);
        spark.GetComponent<ParticleSystemRenderer>().sharedMaterial=fx.lightBeamRenderers[0].sharedMaterial;
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Save failed");
    }
    static Transform Bind(Transform room,string role,ReflectionPuzzleUI view)
    {
        var crystal=room.Find("Puzzle/"+role+"OnlyVisuals/Crystal");
        if(!crystal.GetComponent<Collider>()) Undo.AddComponent<BoxCollider>(crystal.gameObject);
        Undo.AddComponent<ReflectionInteractable>(crystal.gameObject).view=view;
        return crystal;
    }
    static LineRenderer[] Lines(Transform parent,string label,Color color)
    {
        string path="Assets/_Game/Settings/Reflection/Thread.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat)
        {
            mat=new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat,path);
        }
        var lines=new LineRenderer[6];
        for(int i=0;i<lines.Length;i++)
        {
            var line=lines[i]=new GameObject(label+" Link "+i).AddComponent<LineRenderer>();
            line.transform.SetParent(parent);
            line.enabled=false;
            line.sharedMaterial=mat;
            line.positionCount=2;
            line.startWidth=line.endWidth=.022f;
            line.startColor=line.endColor=color;
            line.useWorldSpace=true;
        }
        return lines;
    }
}
