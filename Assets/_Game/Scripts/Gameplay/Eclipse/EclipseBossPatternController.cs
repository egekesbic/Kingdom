using UnityEngine;
public sealed class EclipseBossPatternController : MonoBehaviour
{
    public EclipseBossPatternData data;
    public Transform arenaCenter;
    public float arenaRadius=6;
    public LineRenderer[] warnings;
    public Color gold,violet;
    public GameObject[] warningEffectPrefabs;
    int lastHit=-1,lastEpoch=-1;
    double firstSeen;

    public void Clear()
    {
        foreach(var line in warnings) line.enabled=false;
    }
    static Vector3 Floor(Vector3 v){v.y=.13f;return v;}
    static void Circle(LineRenderer line,Vector3 c,float radius)
    {
        line.loop=true; line.positionCount=72;
        for(int i=0;i<72;i++)
        {
            float angle=i*Mathf.PI/36;
            line.SetPosition(i,Floor(c)+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius);
        }
    }
    public bool Draw(WardenState s,double now,Vector3 player)
    {
        if(s.pattern==EclipseHazard.Rest||s.pattern==EclipseHazard.Window) return false;
        float age=(float)(now-s.start)-data.warning;
        float duration=data.Duration(s.pattern);
        float t=Mathf.Clamp01(age/duration);
        bool active=age>=0 && age<duration;
        if(lastEpoch!=s.epoch){lastEpoch=s.epoch;firstSeen=now;}
        var center=Floor(arenaCenter.position);
        var delta=Floor(player)-center;
        bool hit=false;
        for(int i=0;i<2;i++)
        {
            var line=warnings[i];
            line.enabled=true;
            var tint=i==0?gold:violet;
            line.startColor=line.endColor=tint;
            line.widthMultiplier=active?data.stripWidth*2:.075f+.035f*Mathf.Sin(age*9);
            switch(s.pattern)
            {
                case EclipseHazard.Radial:
                    if(i==1 && active){line.enabled=false;break;}
                    float radius=i==1?arenaRadius:Mathf.Lerp(1.7f,arenaRadius,t);
                    Circle(line,center,radius);
                    if(i==0) hit=Mathf.Abs(delta.magnitude-radius)<=data.stripWidth;
                    break;
                case EclipseHazard.Reflection:
                    float angle=t*Mathf.PI*.65f+i*Mathf.PI*.5f;
                    var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    line.loop=false;line.positionCount=2;
                    line.SetPosition(0,center-direction*arenaRadius);
                    line.SetPosition(1,center+direction*arenaRadius);
                    hit|=delta.magnitude<=arenaRadius && Mathf.Abs(delta.x*direction.z-delta.z*direction.x)<data.stripWidth;
                    break;
                case EclipseHazard.Marks:
                    var pos=Floor(i==0?s.markA:s.markB);
                    Circle(line,pos,data.markRadius);
                    hit|=Vector3.Distance(Floor(player),pos)<=data.markRadius;
                    break;
            }
        }
        if(now-firstSeen<Mathf.Min(1.35f,data.warning)||!active||!hit||lastHit==s.epoch) return false;
        lastHit=s.epoch;
        return true;
    }
}
