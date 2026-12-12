using UnityEngine;

public sealed class ChronicleVisualEffects : MonoBehaviour
{
    public Transform chronicleCrystal,chronicleTable,leftHinge,rightHinge;
    public Renderer crystalRenderer;
    public ParticleSystem completionParticles;
    public AudioSource completionAudioSource;
    public LineRenderer[] energyLineRenderers;
    public PostProcessingController post;
    Quaternion leftOpen,rightOpen;
    void Awake()
    {
        leftOpen=leftHinge.localRotation;
        rightOpen=rightHinge.localRotation;
        leftHinge.localRotation=rightHinge.localRotation=Quaternion.identity;
    }
    public void Play()
    {
        crystalRenderer.enabled=true;
        foreach(var line in energyLineRenderers) line.enabled=true;
        completionParticles.Play();
        completionAudioSource.Play();
        if(post) post.PlayPuzzleCompleteEffect();
        StartCoroutine(Unlock());
    }
    System.Collections.IEnumerator Unlock()
    {
        var start=chronicleCrystal.localPosition;
        float t=0;
        while(t<1)
        {
            t=Mathf.Min(1,t+Time.deltaTime*.65f);
            float f=Mathf.SmoothStep(0,1,t);
            leftHinge.localRotation=Quaternion.Slerp(Quaternion.identity,leftOpen,f);
            rightHinge.localRotation=Quaternion.Slerp(Quaternion.identity,rightOpen,f);
            chronicleCrystal.localPosition=start+Vector3.up*(.3f*f);
            foreach(var line in energyLineRenderers) line.SetPosition(1,crystalRenderer.bounds.center);
            yield return null;
        }
    }
}
