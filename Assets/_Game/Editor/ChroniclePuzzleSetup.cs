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

public static partial class ChroniclePuzzleSetup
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
    static TMP_Text Page(Transform parent,out ScrollRect scroll,float x,float y,float w,float h,int font)
    {
        var viewport=Art(parent,"ReadingViewport",Color.clear,x,y,w,h);
        viewport.raycastTarget=true;
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll=viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal=false;
        scroll.viewport=viewport.rectTransform;
        var text=Label(viewport.transform,"EvidenceContentText","",0,1,1,0);
        text.enableAutoSizing=false;
        text.fontSize=font;
        text.color=Ink;
        text.alignment=TextAlignmentOptions.TopLeft;
        text.rectTransform.pivot=new Vector2(.5f,1);
        text.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        scroll.content=text.rectTransform;
        return text;
    }
    static ChroniclePuzzleUI Build(RectTransform canvas,ChroniclePuzzleController p)
    {
        var c=canvas.gameObject.AddComponent<Canvas>();
        c.renderMode=RenderMode.ScreenSpaceOverlay;
        c.sortingOrder=55;
        var scaler=canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new(1920,1080);
        scaler.matchWidthOrHeight=.5f;
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        var u=canvas.gameObject.AddComponent<ChroniclePuzzleUI>();
        u.puzzle=p;
        var veil=Art(canvas,"BackgroundOverlay",new Color(0,0,0,.79f));
        veil.raycastTarget=true;
        u.overlay=veil.gameObject;
        var read=Node(canvas,"EvidenceReadingPanel",.2f,.15f,.6f,.7f);
        u.reading=read.gameObject;
        Art(read,"DecorativeFrameImage",Gold);
        Art(read,"ParchmentBackgroundImage",Paper,.008f,.012f,.984f,.976f);
        Art(read,"OldBookImage",Wood,.055f,.29f,.26f,.45f);
        u.bookImage=Art(read,"EvidenceIllustrationImage",Gold,.075f,.32f,.22f,.39f);
        u.bookTitle=Label(read,"EvidenceTitleText","",.05f,.79f,.9f,.15f,48);
        u.bookTitle.color=Ink;
        u.bookContent=Page(read,out u.scroll,.36f,.25f,.57f,.45f,32);
        Action(read,"Close","Close",u.Close,.38f,.06f,.24f,.11f);
        var board=Node(canvas,"ChroniclePanel",.025f,.045f,.95f,.91f);
        u.board=board.gameObject;
        Art(board,"DecorativeFrameImage",Gold);
        Art(board,"BackgroundImage",Wood,.004f,.007f,.992f,.986f);
        Art(board,"HeaderImage",Ink,.01f,.87f,.98f,.11f);
        Label(board,"TitleText","THE LOST CHRONICLE",.03f,.88f,.4f,.09f,42).color=Gold;
        Label(board,"InstructionsText","Drag memories into the lower row, earliest to latest. Share clues with your sibling.",.45f,.88f,.52f,.09f,24);
        var pool=Node(board,"EventCardContainer",.018f,.535f,.705f,.295f);
        var timeline=Node(board,"TimelineContainer",.018f,.165f,.705f,.295f);
        var links=Node(board,"TimelineConnectionImages",.018f,.472f,.705f,.055f);
        u.slots=new ChronicleTimelineSlot[12];
        for(int i=0;i<12;i++)
        {
            int k=i%6;
            var slot=Art(i<6?pool:timeline,(i<6?"Pool":"Slot")+(k+1).ToString("00"),Ink,(k+.035f)/6,0,.93f/6,1);
            slot.raycastTarget=true;
            u.slots[i]=slot.gameObject.AddComponent<ChronicleTimelineSlot>();
            u.slots[i].index=i;
            if(i<6) continue;
            Label(links,"Ordinal"+k,(k+1).ToString(),k/6f,0,1f/6,1,24).color=Gold;
            if(k<5) Art(links,"Link"+k,Gold,(k+.72f)/6,.47f,.56f/6,.06f);
        }
        u.cards=new ChronicleEventCardUI[6];
        foreach(var entry in p.data.events)
        {
            int id=(int)entry.id;
            var holder=u.slots[ChroniclePuzzleData.Location(ChroniclePuzzleData.Start,id)];
            var card=Node(holder.transform,entry.id+"Card");
            var view=u.cards[id]=card.gameObject.AddComponent<ChronicleEventCardUI>();
            var drag=view.drag=card.gameObject.AddComponent<ChronicleDragHandler>();
            drag.group=card.gameObject.AddComponent<CanvasGroup>();
            drag.rect=card;
            drag.id=id;
            drag.ui=u;
            Art(card,"DecorativeFrameImage",Gold);
            drag.selection=Art(card,"SelectionImage",Violet).gameObject;
            drag.selection.SetActive(false);
            Art(card,"CardBackgroundImage",Paper,.026f,.017f,.948f,.966f).raycastTarget=true;
            view.illustration=Art(card,"EventIllustrationImage",new Color(.43f,.27f,.23f),.28f,.61f,.44f,.30f);
            view.title=Label(card,"EventTitleText",entry.title,.05f,.42f,.90f,.17f,23);
            view.description=Label(card,"Description",entry.description,.075f,.05f,.85f,.36f,17);
            view.title.color=view.description.color=Ink;
        }
        var page=Node(board,"EvidenceJournal",.735f,.165f,.245f,.665f);
        var j=u.journal=page.gameObject.AddComponent<ChronicleEvidenceJournal>();
        Art(page,"JournalBackgroundImage",Paper);
        j.count=Label(page,"EvidenceCountText","",.04f,.87f,.92f,.1f,23);
        j.count.color=Ink;
        j.icon=Art(page,"EvidenceIconImage",Wood,.37f,.65f,.26f,.18f);
        j.locked=Art(page,"LockedEvidenceImage",Wood,.43f,.65f,.14f,.10f).gameObject;
        Art(j.locked.transform,"Shackle",Wood,.18f,.95f,.64f,.65f);
        Art(j.locked.transform,"Inset",Paper,.32f,1,.36f,.44f);
        j.title=Label(page,"EvidenceTitleText","",.04f,.5f,.92f,.13f);
        j.title.color=Ink;
        j.content=Page(page,out j.scroll,.075f,.16f,.85f,.32f,23);
        var nav=Node(page,"PageTurns",.05f,.035f,.9f,.095f).gameObject.AddComponent<HorizontalLayoutGroup>();
        nav.spacing=10;
        nav.childControlWidth=nav.childControlHeight=true;
        Action(nav.transform,"Previous","Previous",j.Previous,0,0,1,1);
        Action(nav.transform,"Next","Next",j.Next,0,0,1,1);
        u.lightMark=Art(board,"LightConfirmationImage",Gold,.025f,.062f,.018f,.033f);
        u.darkMark=Art(board,"DarkConfirmationImage",Violet,.175f,.062f,.018f,.033f);
        u.lightStatus=Label(board,"LightStatus","",.045f,.04f,.125f,.08f,23);
        u.lightStatus.color=Gold;
        u.darkStatus=Label(board,"DarkStatus","",.195f,.04f,.125f,.08f,23);
        u.darkStatus.color=Violet;
        u.status=Label(board,"StatusText","",.33f,.04f,.275f,.08f,23);
        u.confirm=Action(board,"Confirm","Confirm",p.Confirm,.62f,.04f,.12f,.08f);
        u.reset=Action(board,"Reset","Reset",p.ResetBoard,.75f,.04f,.11f,.08f);
        Action(board,"Close","Close",u.Close,.87f,.04f,.11f,.08f);
        u.dragLayer=Node(board,"DragLayer");
        var done=Node(canvas,"CompletionPanel");
        u.completion=done.gameObject;
        Art(done,"BackgroundImage",Ink).raycastTarget=true;
        Art(done,"EclipseImage",Gold,.46f,.63f,.08f,.14f);
        Label(done,"CompletionText","CHRONICLE RESTORED",.2f,.48f,.6f,.12f,46).color=Gold;
        Label(done,"MessageText","You remembered the pain, but forgot the truth. Only together could you restore what was lost.",.23f,.27f,.54f,.18f,32);
        foreach(var panel in new[]{u.overlay,u.reading,u.board,u.completion}) panel.SetActive(false);
        return u;
    }

    [MenuItem("Tools/Mansion/Install Lost Chronicle")]
    public static void Install()
    {
        if(Application.isPlaying) throw new System.Exception("Leave Play Mode first");
        var scene=SceneManager.GetSceneByName("GameScene");
        if(!scene.isLoaded||scene.isDirty) throw new System.Exception("Open a saved GameScene first");
        if(scene.GetRootGameObjects().Any(o=>o.name=="LostChronicleCanvas")) return;
        Prepare();
        var previous=SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(scene);
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        try
        {
            var room=scene.GetRootGameObjects().Single(o=>o.name=="Mansion_Generated").transform.Find("02_Library");
            var root=new GameObject("The Lost Chronicle",typeof(NetworkObject));
            Undo.RegisterCreatedObjectUndo(root,"Install Lost Chronicle");
            var p=root.AddComponent<ChroniclePuzzleController>();
            p.data=AssetDatabase.LoadAssetAtPath<ChroniclePuzzleData>("Assets/_Game/Settings/LostChronicle.asset");
            var canvas=Node(null,"LostChronicleCanvas");
            Undo.RegisterCreatedObjectUndo(canvas.gameObject,"Install Chronicle UI");
            p.ui=Build(canvas,p);
            var j=p.ui.journal;
            j.lightEvidenceBooks=new ChronicleEvidenceInteractable[3];
            j.darkEvidenceBooks=new ChronicleEvidenceInteractable[3];
            var fx=p.effects=root.AddComponent<ChronicleVisualEffects>();
            var shared=room.Find("Puzzle/SharedVisuals");
            fx.chronicleTable=shared.Find("Symbol Console");
            fx.chronicleCrystal=shared.Find("Library Crystal");
            fx.crystalRenderer=fx.chronicleCrystal.GetComponent<Renderer>();
            var exit=room.Find("Doors/Open Double Door X0 Z24");
            fx.leftHinge=exit.Find("Left Hinge");
            fx.rightHinge=exit.Find("Right Hinge");
            fx.post=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<PostProcessingController>(true)).FirstOrDefault();
            foreach(var target in new[]{fx.chronicleTable,fx.chronicleCrystal})
            {
                if(!target.GetComponents<Collider>().Any(b=>b.enabled)) Undo.AddComponent<BoxCollider>(target.gameObject);
                Undo.AddComponent<ChroniclePuzzleInteractable>(target.gameObject).puzzle=p;
            }
            var shelves=room.Find("Decorations").GetComponentsInChildren<Transform>()
                .Where(t=>t.name=="Shelf Books"&&Mathf.Abs(t.position.y-1.33f)<.05f)
                .OrderBy(t=>t.position.x>0).ThenBy(t=>t.position.z).ToArray();
            if(shelves.Length!=6) throw new System.Exception("Expected six middle shelf book groups");
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Settings/Reflection/Thread.mat");
            fx.energyLineRenderers=new LineRenderer[6];
            for(int i=0;i<6;i++)
            {
                var shelf=shelves[i];
                var center=shelf.GetComponent<Renderer>().bounds.center;
                center.x=i<3?-4.82f:4.82f;
                var hit=new GameObject("Memory "+p.data.evidence[i].evidenceId);
                Undo.RegisterCreatedObjectUndo(hit,"Bind evidence");
                hit.transform.position=center;
                hit.transform.SetParent(shelf,true);
                hit.AddComponent<BoxCollider>().size=new Vector3(.16f,.66f,1.48f);
                var book=hit.AddComponent<ChronicleEvidenceInteractable>();
                book.puzzle=p;
                book.evidence=p.data.evidence[i];
                (i<3?j.lightEvidenceBooks:j.darkEvidenceBooks)[i%3]=book;
                var line=fx.energyLineRenderers[i]=new GameObject("Thread "+book.evidence.evidenceId).AddComponent<LineRenderer>();
                line.transform.SetParent(root.transform);
                line.enabled=false;
                line.sharedMaterial=material;
                line.positionCount=2;
                line.startWidth=line.endWidth=.018f;
                line.startColor=line.endColor=i<3?Gold:Violet;
                line.SetPosition(0,center);
                line.SetPosition(1,fx.crystalRenderer.bounds.center);
            }
            var effect=new GameObject("Memory Release");
            effect.transform.SetParent(root.transform);
            effect.transform.position=fx.crystalRenderer.bounds.center+Vector3.up*.3f;
            fx.completionAudioSource=effect.AddComponent<AudioSource>();
            fx.completionAudioSource.playOnAwake=false;
            fx.completionAudioSource.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/SFX/ReflectionChord.wav");
            fx.completionAudioSource.pitch=.8f;
            fx.completionParticles=effect.AddComponent<ParticleSystem>();
            var main=fx.completionParticles.main;
            main.loop=false;
            main.playOnAwake=false;
            main.duration=2;
            main.startSpeed=.7f;
            main.startLifetime=1.5f;
            main.startSize=.04f;
            main.startColor=new ParticleSystem.MinMaxGradient(Gold,Violet);
            effect.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;
            if(!fx.post||!material||!fx.completionAudioSource.clip||!fx.leftHinge||!fx.rightHinge)
                throw new System.Exception("Check PostProcessingController, audio, thread and door references");
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Could not save GameScene");
            Undo.CollapseUndoOperations(group);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
        finally { SceneManager.SetActiveScene(previous); }
    }
}
