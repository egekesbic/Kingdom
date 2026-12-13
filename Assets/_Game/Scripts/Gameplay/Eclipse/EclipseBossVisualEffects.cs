using UnityEngine;

public sealed class EclipseBossVisualEffects : MonoBehaviour
{
    public Transform core;
    public Renderer coreRenderer,lightCrystal,darkCrystal,floor;
    public Transform[] rings;
    public GameObject[] seals;
    public LineRenderer[] beams;
    public ParticleSystem[] particles;
    public PostProcessingController post;
    public AudioSource music,sounds;
    public AudioClip intro,bossMusic,transition,sealCompletion,crystalActivation,pulse,warning,bondRestoration,victoryMusic;
    public Color gold,violet;
    Vector3 origin,size;
    Quaternion[] poses;
    Vector3[] bases;
    float angle,kick;
    double flashUntil;
    MaterialPropertyBlock block;
    int tint;
    void Awake()
    {
        block=new MaterialPropertyBlock();
        tint=Shader.PropertyToID("_BaseColor");
        origin=core.position;size=core.localScale;
        poses=new Quaternion[rings.Length];bases=new Vector3[rings.Length];
        for(int i=0;i<rings.Length;i++){poses[i]=rings[i].rotation;bases[i]=rings[i].position;}
    }
    void Sound(AudioClip clip){if(sounds&&clip)sounds.PlayOneShot(clip);}
    void Music(AudioClip clip){if(!music)return;music.Stop();if(clip){music.clip=clip;music.Play();}}
    void Dye(Renderer r,Color color){r.GetPropertyBlock(block);block.SetColor(tint,color);r.SetPropertyBlock(block);}
    public void React(WardenState old,WardenState s)
    {
        for(int i=0;i<4;i++) seals[i].SetActive(s.phase==EclipseBossState.BrokenSeal&&i>=s.seals);
        if(s.activation!=old.activation)
        {
            flashUntil=Time.unscaledTimeAsDouble+.82;
            kick=.3f;
            Sound(s.seals>old.seals?sealCompletion:crystalActivation);
        }
        if(old.phase!=s.phase)
        {
            if(s.phase==EclipseBossState.Introduction)
            {
                Music(bossMusic);Sound(intro);
                foreach(var ps in particles)ps.Play();
            }
            else if(s.phase==EclipseBossState.Defeated)
            {
                Music(victoryMusic);Sound(bondRestoration);
                if(post) post.PlayEclipseEffect();
                foreach(var ps in particles)ps.Emit(24);
            }
            else {Sound(transition);if(post)post.PlayPuzzleCompleteEffect();}
        }
        if(s.pattern!=old.pattern)
        {
            sounded=false;
            if(s.pattern!=EclipseHazard.Rest&&s.pattern!=EclipseHazard.Window) Sound(warning);
        }
    }
    bool sounded;
    public EclipseBossPatternData data;
    public void Animate(WardenState s,double now)
    {
        float elapsed=(float)(now-s.since);
        bool final=s.phase==EclipseBossState.Defeated;
        bool purify=s.phase==EclipseBossState.Purification;
        if(!sounded&&s.pattern!=EclipseHazard.Rest&&s.pattern!=EclipseHazard.Window&&now-s.start>=data.warning)
        {sounded=true;Sound(pulse);}
        float rise=s.phase==EclipseBossState.Introduction?Mathf.SmoothStep(0,1,elapsed/4):1;
        float offset=rise*(.83f+.085f*Mathf.Sin((float)now*1.6f));
        core.position=origin+Vector3.up*offset;
        kick=Mathf.Max(0,kick-Time.deltaTime);
        core.localScale=size*(1+kick*.32f);
        angle+=Time.deltaTime*(final?6:purify?66:22);
        for(int i=0;i<rings.Length;i++)
        {
            rings[i].position=bases[i]+Vector3.up*offset;
            rings[i].rotation=Quaternion.Euler(0,i<2?angle:-angle,0)*poses[i];
        }
        for(int i=0;i<2;i++)
        {
            var r=i==0?lightCrystal:darkCrystal;
            beams[i].enabled=final||purify||(s.contributions&(i+1))!=0||
                (s.actor==i+1&&Time.unscaledTimeAsDouble<flashUntil);
            if(beams[i].enabled)
            {
                beams[i].SetPosition(0,r.transform.position);
                beams[i].SetPosition(1,core.position);
            }
            if(kick>0&&s.actor==i+1) Dye(r,Color.Lerp(i==0?gold:violet,Color.white,kick*2));
            else r.SetPropertyBlock(null);
        }
        if(final)
        {
            Dye(coreRenderer,Color.Lerp(Color.black,Color.Lerp(violet,gold,.5f+.45f*Mathf.Sin(elapsed*2)),Mathf.Clamp01(elapsed/2)));
            Dye(floor,gold);
        }
    }
    public void StopEffects()
    {
        if(music)music.Stop();
        if(!core)return;
        core.position=origin;core.localScale=size;
        for(int i=0;i<rings.Length;i++){rings[i].position=bases[i];rings[i].rotation=poses[i];}
        foreach(var ps in particles)ps.Stop();
        foreach(var line in beams)line.enabled=false;
        foreach(var seal in seals)seal.SetActive(false);
        foreach(var r in new[]{floor,coreRenderer,lightCrystal,darkCrystal})r.SetPropertyBlock(null);
    }
}
