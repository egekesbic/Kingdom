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

public static partial class PuzzleGuidanceSetup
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



    static Sprite[] icons;
    static Sprite[] Import()
    {
        var names="Sun Moon Eclipse Ready Wait Look Activate Help Correct Retry Wrong Link Arrow Hand Door Promise Letter Betrayal Departure Reunion Slot Finish Balance Book".Split(' ');
        return names.Select(n=>{
            string path="Assets/_Game/Art/PuzzleGlyphs/"+n+".png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer.textureType!=TextureImporterType.Sprite||importer.spriteImportMode!=SpriteImportMode.Single)
            {
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.mipmapEnabled=false;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }).ToArray();
    }
    static Image Icon(Transform t,string name,int id,Color color,float x,float y,float w,float h)
    {
        var image=Art(t,name,color,x,y,w,h);image.sprite=icons[id];return image;
    }
    static void Rect(RectTransform t,float x,float y,float w,float h)
    {
        t.anchorMin=new(x,y);t.anchorMax=new(x+w,y+h);t.offsetMin=t.offsetMax=Vector2.zero;
    }
    static void Shared(PuzzleGuidance g)
    {
        var canvas=Node(g.transform,"PuzzleGuidanceCanvas");
        var c=canvas.gameObject.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=210;
        var scaler=canvas.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new(1920,1080);scaler.matchWidthOrHeight=.5f;
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        var strip=Art(canvas,"Signals",Ink,.218f,0,.564f,.044f).transform;
        g.strip=strip.gameObject;
        g.role=Icon(strip,"Role",0,Gold,.006f,.13f,.043f,.74f);
        g.roleLabel=Label(strip,"RoleText","",.05f,.1f,.07f,.8f,19);
        g.signals=new Image[7];
        for(int i=0;i<7;i++)
        {
            var face=Art(strip,"Signal "+i,Wood,.124f+.106f*i,.07f,.1f,.86f);
            g.signals[i]=Icon(face.transform,"Icon",3+i,Paper,.33f,.065f,.52f,.87f);
            Label(face.transform,"Key",(i+1).ToString(),.04f,.05f,.28f,.9f,21).color=Gold;
            UnityEventTools.AddIntPersistentListener(Click(face).onClick,g.Send,i);
        }
        Action(strip,"Help","H  ?",g.Help,.872f,.07f,.12f,.86f);
        var tip=Art(canvas,"Tutorial",new Color(.06f,.04f,.1f,.96f),.18f,.943f,.64f,.056f).transform;
        g.tutorial=tip.gameObject;
        g.action=Icon(tip,"Gesture",13,Gold,.01f,.08f,.062f,.84f);
        g.example=Icon(tip,"Role",0,Violet,.92f,.08f,.06f,.84f);
        g.instruction=Label(tip,"Hint","",.08f,.1f,.83f,.8f,26);
        var toast=Art(canvas,"Feedback",Ink,.345f,.84f,.31f,.075f).transform;
        g.toast=toast.gameObject;
        g.notice=Icon(toast,"Glyph",8,Gold,.02f,.1f,.16f,.8f);
        g.caption=Label(toast,"Signal","",.185f,.1f,.79f,.8f,28);
        g.marker=Icon(canvas,"Next object",0,Gold,.48f,.48f,.04f,.06f);
        g.focus=Icon(canvas,"Control cue",13,Gold,.48f,.48f,.035f,.055f);
        g.hold=Art(canvas,"Maintain bond",Gold,.473f,.33f,.054f,.096f);
        g.hold.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        g.hold.type=Image.Type.Filled;g.hold.fillMethod=Image.FillMethod.Radial360;
        g.focus.enabled=g.marker.enabled=g.hold.enabled=false;
        g.tutorial.SetActive(false);g.toast.SetActive(false);g.strip.SetActive(false);
        g.feedback=g.gameObject.AddComponent<AudioSource>();g.feedback.playOnAwake=false;
        g.feedback.clip=g.resonance.ui.correct;g.feedback.volume=.22f;
        g.targets=new RectTransform[11];
        g.targets[4]=g.trust.blind.dial;
        g.targets[7]=g.boss.hud.integrity.rectTransform;
        g.targets[9]=g.boss.hud.balance.rectTransform;
    }
    static void Resonance(PuzzleGuidance g)
    {
        var p=g.resonance;
        Undo.RecordObject(p.data,"Five rounds");p.data.requiredRounds=5;p.data.introductionPeriod=5.8f;
        p.data.advancedWindow=68;p.data.finalTolerance=1.35f;p.data.failedInputCooldown=.45f;EditorUtility.SetDirty(p.data);
        var u=p.ui;
        if(!u.light.symbol)u.light.symbol=icons[0];
        if(!u.dark.symbol)u.dark.symbol=icons[1];
        u.lightStatus.sprite??=icons[0];u.darkStatus.sprite??=icons[1];
        Label(u.panel.transform,"Local clock","YOU",.375f,.202f,.13f,.04f,21).color=Paper;
        Icon(u.panel.transform,"Send a cue",6,Gold,.93f,.314f,.042f,.059f);
        Icon(u.waiting.transform,"Waiting",4,Gold,.44f,.815f,.12f,.17f);
        Icon(u.completion.transform,"Crest",2,Paper,.46f,.76f,.08f,.18f);
        EditorUtility.SetDirty(u);
    }
    static void Library(PuzzleGuidance g)
    {
        var p=g.library;var u=p.ui;var j=u.journal;
        g.libraryConsole=Object.FindObjectsByType<ChroniclePuzzleInteractable>(FindObjectsSortMode.None).First(x=>x.name=="Library Crystal").transform;
        Undo.RecordObject(p.data,"Memory icons");
        foreach(var entry in p.data.events)if(!entry.sprite)entry.sprite=icons[new[]{15,16,2,17,18,19}[(int)entry.id]];
        EditorUtility.SetDirty(p.data);
        foreach(var slot in u.slots)
        {
            slot.highlight=Undo.AddComponent<Outline>(slot.gameObject);
            slot.highlight.effectDistance=new(4,-4);slot.highlight.effectColor=Gold;slot.highlight.enabled=false;
            EditorUtility.SetDirty(slot);
        }
        var journal=u.board.transform.Find("EvidenceJournal");
        Rect((RectTransform)journal.Find("ReadingViewport"),.07f,.155f,.86f,.21f);
        Rect((RectTransform)u.reading.transform.Find("ReadingViewport"),.36f,.25f,.93f-.36f,.27f);
        var clues=new[]{new[]{15,12,2},new[]{15,20,20,17},new[]{16,12,2},new[]{17,18},new[]{19,21},new[]{16,10,-1}};
        j.diagrams=new GameObject[12];j.ticks=new Image[3];
        for(int i=0;i<12;i++)
        {
            int k=i%6;
            string id=(k<3?"L":"D")+(k%3+1);
            var row=i<6?Node(journal,id,.035f,.37f,.93f,.13f):Node(u.reading.transform,id,.37f,.56f,.54f,.18f);
            j.diagrams[i]=row.gameObject;
            var list=clues[k];float w=1f/list.Length;
            for(int q=0;q<list.Length;q++)
            {
                int symbol=list[q];
                if(symbol<0)Label(row,"First","1",q*w,0,w,1,42).color=Ink;
                else Icon(row,"Clue "+q,symbol,symbol==10?new Color(.84f,.21f,.17f):i<6?Gold:Ink,q*w+.01f,.04f,w-.02f,.92f);
            }
            row.gameObject.SetActive(false);
        }
        for(int i=0;i<3;i++){j.ticks[i]=Icon(journal,"Found "+i,8,Gold,.04f+i*.095f,.71f,.086f,.08f);j.ticks[i].enabled=false;}
        Action(u.reading.transform,"Journal","[J] Journal",u.Notebook,.65f,.06f,.27f,.11f);
        u.board.transform.Find("InstructionsText").GetComponent<TMP_Text>().text="Drag memories into order.   [J] Journal";
        EditorUtility.SetDirty(j);
    }

    static void Mirrors(PuzzleGuidance g)
    {
        var p=g.mirror;
        Undo.RecordObject(p,"Use two compact boards");
        var stages=p.stages.Take(2).ToArray();
        int[] cols={0,1,3,5,6};
        for(int i=0;i<2;i++)
        {
            var d=stages[i];
            if(d.Width!=7||d.rows.Length!=7)throw new System.Exception("Expected original 7x7 layout");
            var compact=ScriptableObject.CreateInstance<ReflectionPuzzleData>();
            compact.rows=d.rows.Skip(1).Take(5).Select(r=>new string(cols.Select(x=>r[x]).ToArray())).ToArray();
            compact.links=d.links.ToArray();compact.initial=d.initial;compact.title=d.title;
            ReflectionPuzzleValidator.Validate(compact);
            string path="Assets/_Game/Settings/Reflection/Compact"+(i+1)+".asset";
            if(AssetDatabase.LoadAssetAtPath<ReflectionPuzzleData>(path))
            {
                Object.DestroyImmediate(compact);
                compact=AssetDatabase.LoadAssetAtPath<ReflectionPuzzleData>(path);
            }
            else AssetDatabase.CreateAsset(compact,path);
            stages[i]=compact;
        }
        p.stages=stages;EditorUtility.SetDirty(p);
        foreach(var v in p.views)
        {
            var grid=v.grid;
            for(int i=0;i<2;i++)
            {
                var stage=grid.boards[i].transform;
                for(int j=0;j<49;j++)
                {
                    var r=(RectTransform)stage.Find("Cell "+j);
                    int x=System.Array.IndexOf(cols,j%7),y=j/7-1;
                    if(x<0||y<0||y>=5){r.gameObject.SetActive(false);continue;}
                    Rect(r,.2f*x+.005f,.805f-.2f*y,.19f,.19f);
                }
                for(int m=0;m<4;m++)
                {
                    var t=grid.mirrors[4*i+m].transform;
                    Icon(t,"Owner",m%2,m%2==0?Gold:Violet,.12f,.12f,.24f,.24f);
                    if(m%2==(v.shadow?1:0))Icon(t,"Turn",9,Paper,.63f,.12f,.22f,.22f);
                }
            }
            grid.boards[2].SetActive(false);
            grid.links=new RectTransform[4];
            for(int j=0;j<4;j++)grid.links[j]=Art(grid.transform,"Linked "+j,new Color(.93f,.57f,.28f,.61f)).rectTransform;
            grid.impact=Icon(grid.transform,"Impact",10,new Color(1,.32f,.22f),.5f,.5f,0,0);
            grid.impact.rectTransform.sizeDelta=new(30,30);
            v.transform.Find("InstructionsText").GetComponent<TMP_Text>().text="Select your symbol. Turn the tip toward the diamond.";
            for(int j=0;j<2;j++)Icon(v.indicators[j].transform,"Owner",j,Ink,.31f,.04f,.38f,.92f);
            EditorUtility.SetDirty(grid);
        }
    }
    static void Separation(PuzzleGuidance g)
    {
        var t=g.trust;
        for(int i=0;i<3;i++)
        {
            var img=t.blind.symbols[i];
            if(!img.sprite)img.sprite=icons[i];
            var text=img.GetComponentInChildren<TMP_Text>(true);
            if(text)Rect(text.rectTransform,.05f,-.48f,.9f,.42f);
        }
        g.gateIcons=new[]{Icon(t.blind.transform,"Your door",0,Gold,.055f,.711f,.088f,.10f),
            Icon(t.blind.transform,"Other lane",1,Violet,.856f,.711f,.088f,.10f)};
        Rect(t.blind.instructions.rectTransform,.15f,.7f,.7f,.13f);
        var f=t.frequency;
        var gauge=(RectTransform)f.fill.transform.parent;
        Rect(gauge,.135f,.577f,.73f,.12f);
        Rect((RectTransform)f.transform.Find("EnergyFrameImage"),.13f,.571f,.74f,.132f);
        Art(gauge,"Balance window",new Color(.25f,1,.54f,.65f),.47f,-.04f,.06f,1.08f);
        Icon(f.transform,"Balance",22,Paper,.45f,.702f,.10f,.112f);
        f.transform.Find("InstructionsText").gameObject.SetActive(false);
        g.balanceIcons=new[]{Icon(f.transform,"Light contribution",0,Gold,.27f,.72f,.09f,.09f),
            Icon(f.transform,"Dark contribution",1,Violet,.64f,.72f,.09f,.09f)};
        f.transform.Find("DecreaseEnergyButton/Label").GetComponent<TMP_Text>().text="-";
        f.transform.Find("IncreaseEnergyButton/Label").GetComponent<TMP_Text>().text="+";
        if(!f.stability.sprite)f.stability.sprite=icons[8];
        if(!f.partner.sprite)f.partner.sprite=icons[11];
    }
    static void Warden(PuzzleGuidance g)
    {
        var b=g.boss;var h=b.hud;
        var line=new GameObject("Safe perimeter").AddComponent<LineRenderer>();
        line.transform.SetParent(g.transform);
        line.transform.position=b.patterns.arenaCenter.position+Vector3.up*.12f;
        g.refuge=line;line.loop=true;line.positionCount=80;line.useWorldSpace=false;
        line.sharedMaterial=b.patterns.warnings[0].sharedMaterial;
        line.startColor=line.endColor=g.good;line.widthMultiplier=.022f;
        for(int i=0;i<80;i++)line.SetPosition(i,Quaternion.Euler(0,i*4.5f,0)*Vector3.forward);
        line.enabled=false;
        Rect((RectTransform)h.purification.transform,.23f,.06f,.54f,.17f);
        Icon(h.purification.transform,"Solar",0,Gold,.01f,.53f,.05f,.3f);
        Icon(h.purification.transform,"Lunar",1,Violet,.94f,.53f,.05f,.3f);
        if(!h.partnerIcon.sprite)h.partnerIcon.sprite=icons[11];
        foreach(var charge in h.charges)if(!charge.sprite)charge.sprite=icons[2];
        if(!h.balance.sprite)h.balance.sprite=icons[11];
        foreach(var bar in h.seals)bar.preserveAspect=true;
        var data=b.patterns.data;
        Undo.RecordObject(data,"Warden telegraphs");
        data.warning=Mathf.Max(3,data.warning);
        EditorUtility.SetDirty(data);
    }
    [MenuItem("Tools/Mansion/Install Puzzle Guidance")]
    public static void Install()
    {
        var s=SceneManager.GetActiveScene();
        if(Application.isPlaying||s.name!="GameScene"||s.isDirty)throw new System.Exception("A saved GameScene is required.");
        if(Object.FindFirstObjectByType<PuzzleGuidance>()){Refine();return;}
        icons=Import();
        if(icons.Any(x=>!x))throw new System.Exception("Missing glyph");
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        try
        {
            var root=new GameObject("Puzzle Guidance",typeof(NetworkObject));
            Undo.RegisterCreatedObjectUndo(root,"Puzzle guidance");
            var g=root.AddComponent<PuzzleGuidance>();
            g.gold=Gold;g.violet=Violet;g.good=new Color(.39f,.94f,.69f);g.icons=icons;
            g.resonance=Object.FindFirstObjectByType<ResonancePuzzleController>();
            g.library=Object.FindFirstObjectByType<ChroniclePuzzleController>();
            g.mirror=Object.FindFirstObjectByType<ReflectionPuzzleController>();
            g.trust=Object.FindFirstObjectByType<SeparationPuzzleController>();
            g.boss=Object.FindFirstObjectByType<EclipseBossController>();
            foreach(var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                Undo.RegisterFullObjectHierarchyUndo(canvas.gameObject,"Improve puzzle canvas");
            Shared(g);Resonance(g);Library(g);Mirrors(g);Separation(g);Warden(g);Details(g);
            Validate();
            EditorSceneManager.MarkSceneDirty(s);
            if(!EditorSceneManager.SaveScene(s))throw new System.Exception("Save failed");
            foreach(var d in new ScriptableObject[]{g.resonance.data,g.library.data,g.boss.patterns.data})AssetDatabase.SaveAssetIfDirty(d);
            Undo.CollapseUndoOperations(group);
        }
        catch{Undo.RevertAllDownToGroup(group);throw;}
    }
    public static void Refine()
    {
        var scene=SceneManager.GetActiveScene();
        if(Application.isPlaying||scene.name!="GameScene"||scene.isDirty)throw new System.Exception("Save GameScene first");
        var g=Object.FindFirstObjectByType<PuzzleGuidance>();
        if(!g.guideArrow)
        {
            icons=g.icons;
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            try
            {
                Undo.RegisterFullObjectHierarchyUndo(g.gameObject,"Cue icons");
                Undo.RegisterFullObjectHierarchyUndo(g.boss.gameObject,"Seal cues");
                Undo.RegisterFullObjectHierarchyUndo(g.resonance.gameObject,"Timing cues");
                Details(g);
                Validate();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");
                Undo.CollapseUndoOperations(group);
            }
            catch{Undo.RevertAllDownToGroup(group);throw;}
        }
        else Validate();
    }
    static void Details(PuzzleGuidance g)
    {
        var canvas=g.strip.transform.parent;
        g.guideArrow=Icon(g.marker.transform,"Turn",12,Paper,.17f,1,.66f,.55f);
        g.guideArrow.enabled=false;
        g.holdHint=Icon(canvas,"Hold cue",13,Gold,.475f,.35f,.05f,.06f);
        g.holdHint.enabled=false;
        g.direction=Label(canvas,"Passage","",.4f,.275f,.2f,.052f,26);
        var u=g.resonance.ui;
        g.pulseSignal=u.panel.transform.Find("Send a cue").GetComponent<Image>();
        Rect(g.pulseSignal.rectTransform,.91f,.297f,.069f,.09f);
        g.signalButton=Click(g.pulseSignal);
        UnityEventTools.AddPersistentListener(g.signalButton.onClick,g.Cue);
        if(!u.lightStatus.sprite)u.lightStatus.sprite=icons[0];
        if(!u.darkStatus.sprite)u.darkStatus.sprite=icons[1];
        var h=g.boss.hud;
        g.sealOwners=new Image[4];
        for(int i=0;i<4;i++)
        {
            g.sealOwners[i]=Icon(h.seals[i].transform,"Resonator",i%2,Paper,-.1f,1.08f,1.2f,.95f);
            if(!h.seals[i].sprite)h.seals[i].sprite=icons[2];
        }
        var gate=g.trust.blind.transform;
        Icon(gate,"Your gate",14,Paper,.016f,.713f,.05f,.094f);
        Icon(gate,"Partner gate",14,Paper,.935f,.713f,.05f,.094f);
        var label=g.trust.frequency.transform.Find("InstructionsText").GetComponent<TMP_Text>();
        label.gameObject.SetActive(true);
        Rect(label.rectTransform,.08f,.728f,.18f,.08f);
        label.text="Both adjust, then confirm";
        EditorUtility.SetDirty(g);
    }

    public static string Validate()
    {
        var g=Object.FindFirstObjectByType<PuzzleGuidance>();
        if(g.icons.Any(x=>!x)||g.mirror.stages.Length!=2||g.resonance.data.requiredRounds!=5||
            g.library.ui.journal.diagrams.Length!=12||g.signals.Length!=7)throw new System.Exception("Missing guidance");
        ResonancePuzzleValidator.Validate();
        foreach(var stage in g.mirror.stages) ReflectionPuzzleValidator.Validate(stage);
        SeparationPuzzleValidator.Validate();EclipseBossValidator.Validate();
        return ChroniclePuzzleValidator.Check();
    }
}
