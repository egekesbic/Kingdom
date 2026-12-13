using UnityEditor;
using UnityEngine;
using System.Linq;

public static class EclipseBossValidator
{
    static void Check(bool ok,string name)
    {
        if(!ok) throw new System.InvalidOperationException("Warden: "+name);
    }
    [MenuItem("Tools/Mansion/Validate Eclipse Warden")]
    public static void Validate()
    {
        var boss=Object.FindObjectsByType<EclipseBossController>(FindObjectsSortMode.None).Single();
        var d=boss.patterns.data;
        var fx=boss.effects;
        Check(boss.separation&&boss.lightEntranceDoor&&boss.darkEntranceDoor&&d,"References");
        Check(fx.core&&fx.coreRenderer&&fx.rings.Length==4&&fx.rings.All(r=>r)&&fx.seals.Length==4&&fx.beams.All(b=>b.sharedMaterial),"Visuals");
        Check(boss.ending.returnButton.onClick.GetPersistentEventCount()==1&&boss.ending.creditsButton.onClick.GetPersistentEventCount()==1,"Buttons");
        Check(!boss.hud.intro.activeSelf&&!boss.hud.hud.activeSelf&&!boss.ending.victory.activeSelf,"Initial UI");
        CheckPatterns(boss.patterns);
        var a=new Vector3(-2,0,56);var b=new Vector3(2,0,56);
        Check(!boss.CanStart(false,a,b)&&!boss.CanStart(true,a,Vector3.zero)&&boss.CanStart(true,a,b),"Arrival");
        var s=new WardenState();
        double now=0;
        void Step(double dt){now+=dt;s.Tick(now,d,a,b);}
        void Use(int lane)=>s.Apply(lane,WardenAction.Crystal,now);
        s.Begin(EclipseBossState.Introduction,now);
        Step(4);Check(!s.Active,"Intro");
        Step(1);Use(2);Use(1);Use(1);Check(s.seals==1,"Order");
        Step(d.rest+.01);Check(s.pattern==EclipseHazard.Marks,"Marks");
        s.Apply(1,WardenAction.Hit,now);s.Apply(1,WardenAction.Hit,now);
        Check(s.light==2,"Immunity");
        for(int i=1;i<=2;i++) EclipseStabilityController.Hit(ref s,1,now+4*i);
        Check(!s.CanUse(1)&&s.light==0,"Unstable");
        s.Apply(2,WardenAction.Revive,now);Check(s.light==1,"Revive");
        Use(2);Use(1);Use(2);Check(s.phase==EclipseBossState.EclipsePulse,"Phase 2");
        s.light=s.dark=1;
        EclipseStabilityController.Hit(ref s,1,now+20);
        EclipseStabilityController.Hit(ref s,2,now+20);
        Check(s.phase==EclipseBossState.Resetting,"Reset");
        Step(24);Check(s.phase==EclipseBossState.EclipsePulse&&s.light==3&&s.seals==4,"Retry");
        for(int i=0;i<3;i++)
        {
            Step(d.rest+.01);Check((int)s.pattern==i,"Pattern");
            Use(1);Check(s.contributions==0,"Early channel");
            Step(d.warning+d.Duration(s.pattern)+.01);Use(1);Use(1);
            Check(s.links==i,"Solo link");Use(2);
        }
        Check(s.phase==EclipseBossState.Purification,"Phase 3");
        for(int i=0;i<3;i++)Use(1);
        Step(7);Check(s.ready==0,"Solo balance");
        for(int i=0;i<3;i++)Use(2);
        Step(4);Use(1);Step(2);Check(s.ready==0&&s.balanceEnd==0,"Break balance");
        Use(2);Step(5.01);Check(s.ready==1,"Balance");
        s.Apply(1,WardenAction.Restore,now);Step(1);Check(s.Active,"Solo Q");
        s.Apply(2,WardenAction.Restore,now);Step(1);int epoch=s.epoch;
        Step(1);Check(s.phase==EclipseBossState.Defeated&&s.epoch==epoch,"Victory once");
        Debug.Log("Warden scene and encounter state checks passed.");
    }
    static void CheckPatterns(EclipseBossPatternController source)
    {
        var temp=EditorUtility.CreateGameObjectWithHideFlags("Warden tests",HideFlags.HideAndDontSave,typeof(EclipseBossPatternController));
        try
        {
            var p=temp.GetComponent<EclipseBossPatternController>();
            p.arenaCenter=source.arenaCenter;
            p.arenaRadius=source.arenaRadius;
            p.data=source.data;
            p.warnings=new LineRenderer[2];
            for(int i=0;i<2;i++)
            {
                var line=EditorUtility.CreateGameObjectWithHideFlags("Test line",HideFlags.HideAndDontSave,typeof(LineRenderer));
                line.transform.SetParent(temp.transform);
                p.warnings[i]=line.GetComponent<LineRenderer>();
            }
            var center=p.arenaCenter.position;
            for(int i=0;i<3;i++)
            {
                var s=new WardenState{epoch=i+1,pattern=(EclipseHazard)i,markA=center+Vector3.right*3,markB=center-Vector3.right*3};
                var target=i==0?center+Vector3.right*1.7f:s.markA;
                Check(!p.Draw(s,.1,target),"Warning safety");
                Check(!p.Draw(s,p.data.warning,center+Vector3.right*(p.arenaRadius+1)),"Safe edge");
                Check(p.Draw(s,p.data.warning,target),"Active pattern");
                Check(!p.Draw(s,p.data.warning,target),"Repeated hit");
            }
        }
        finally{Object.DestroyImmediate(temp);}
    }
}
