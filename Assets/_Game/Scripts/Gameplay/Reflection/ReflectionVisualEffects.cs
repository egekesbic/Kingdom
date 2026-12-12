using UnityEngine;

public sealed class ReflectionVisualEffects : MonoBehaviour
{
    public Transform lightCrystal,darkCrystal,centralCrystal,centralRing,ringBack;
    public Transform[] physicalMirrors,anchors,hinges;
    public LineRenderer[] lightBeamRenderers,darkBeamRenderers;
    public ParticleSystem completionParticles;
    public AudioSource completionAudio;
    public PostProcessingController post;
    Quaternion[] rest=new Quaternion[4],open=new Quaternion[4];
    Vector3 origin;

    void Awake()
    {
        origin=centralCrystal.position;
        for(int i=0;i<4;i++)
        {
            rest[i]=physicalMirrors[i].localRotation;
            open[i]=hinges[i].localRotation;
            hinges[i].localRotation=Quaternion.identity;
        }
    }

    public void Apply(ReflectionPuzzleController p,ReflectionPuzzleData d)
    {
        StopAllCoroutines();
        Draw(lightBeamRenderers,p.light,d,lightCrystal,p.Done);
        Draw(darkBeamRenderers,p.dark,d,darkCrystal,p.Done);
        StartCoroutine(Animate(p.Bits,p.Done));
        if(!p.Done) return;
        completionParticles.Play();
        completionAudio.Play();
        if(post) post.PlayPuzzleCompleteEffect();
    }

    void Draw(LineRenderer[] lines,ReflectionBeamSolver ray,ReflectionPuzzleData d,Transform source,bool done)
    {
        int count=0;
        Vector3 last=source.position;
        foreach(int cell in ray.path)
        {
            char c=d.At(cell);
            if(c<'1'||c>'4') continue;
            if(count>=lines.Length-1) break;
            Vector3 next=anchors[c-'1'].position;
            Segment(lines[count++],last,next);
            last=next;
        }
        if(ray.Connected) Segment(lines[count++],last,centralCrystal.position);
        for(int i=count;i<lines.Length;i++) lines[i].enabled=false;
        if(done) StartCoroutine(Follow(lines[count-1]));
    }
    static void Segment(LineRenderer line,Vector3 a,Vector3 b)
    {
        line.enabled=true;
        line.SetPosition(0,a);
        line.SetPosition(1,b);
    }
    System.Collections.IEnumerator Follow(LineRenderer line)
    {
        for(float t=0;t<2;t+=Time.deltaTime)
        {
            line.SetPosition(1,centralCrystal.position);
            yield return null;
        }
        line.SetPosition(1,centralCrystal.position);
    }
    System.Collections.IEnumerator Animate(int bits,bool done)
    {
        for(float t=0;t<1.4f;t+=Time.deltaTime)
        {
            for(int i=0;i<4;i++)
            {
                var m=physicalMirrors[i];
                var goal=rest[i]*Quaternion.Euler(0,90*ReflectionMirrorState.Facing(bits,i,false),0);
                m.localRotation=Quaternion.RotateTowards(m.localRotation,goal,420*Time.deltaTime);
                if(done) hinges[i].localRotation=Quaternion.RotateTowards(hinges[i].localRotation,open[i],95*Time.deltaTime);
            }
            if(done) centralCrystal.position=origin+Vector3.up*Mathf.SmoothStep(0,.45f,t);
            yield return null;
        }
        while(done)
        {
            centralRing.Rotate(0,0,24*Time.deltaTime);
            ringBack.Rotate(0,0,24*Time.deltaTime);
            yield return null;
        }
    }
}
