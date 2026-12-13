using UnityEngine;
using System.Collections;
public sealed class ResonanceVisualEffects : MonoBehaviour
{
    public Renderer lightCrystal,darkCrystal,eclipseSymbol;
    public LineRenderer lightEnergy,darkEnergy;
    public ParticleSystem particles;
    public AudioSource audioSource;
    public PostProcessingController post;
    public Color gold,violet;
    public void Complete()
    {
        if(post)post.PlayPuzzleCompleteEffect();
        if(audioSource&&audioSource.clip)audioSource.Play();
        particles.Play();
        StartCoroutine(Flow());
    }
    IEnumerator Flow()
    {
        var block=new MaterialPropertyBlock();
        void Glow(Renderer r,Color color)
        {
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor",color);
            block.SetColor("_EmissionColor",color*.3f);
            r.SetPropertyBlock(block);
        }
        Glow(lightCrystal,gold);Glow(darkCrystal,violet);
        var target=eclipseSymbol.bounds.center+Vector3.up*.12f;
        lightEnergy.enabled=darkEnergy.enabled=true;
        for(float t=0;t<1;t+=Time.deltaTime)
        {
            lightEnergy.SetPosition(1,Vector3.Lerp(lightCrystal.transform.position,target,t));
            darkEnergy.SetPosition(1,Vector3.Lerp(darkCrystal.transform.position,target,t));
            yield return null;
        }
        lightEnergy.SetPosition(1,target);darkEnergy.SetPosition(1,target);
        Glow(eclipseSymbol,gold);
    }
}
