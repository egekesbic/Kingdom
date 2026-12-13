using UnityEngine;
using TMPro;
using System.Collections;
public sealed class SeparationVisualEffects : MonoBehaviour
{
    public TMP_Text[] clues;
    public Transform[] handles;
    public GameObject[] crystals;
    public AudioSource startAudio,successAudio,errorAudio;
    public ParticleSystem[] bursts;
    public void Clue(bool show,int lane,TrustSymbol symbol)
    {
        for(int i=0;i<2;i++)
        {
            clues[i].gameObject.SetActive(show&&i+1==lane);
            if(i+1==lane) clues[i].text=symbol.ToString().ToUpperInvariant();
        }
    }
    public void Apply(SeparationPuzzleController p,SeparationPuzzleData old,SeparationPuzzleData s)
    {
        bool change=s.aligned!=old.aligned||s.crossed!=old.crossed;
        if(change) successAudio.Play();
        if(s.holds!=old.holds && s.holds!=0) startAudio.Play();
        for(int i=0;i<2;i++)
        {
            int lane=i+1;
            crystals[i].SetActive(s.crossed==3);
            p.energyLines[i].enabled=p.Done;
            if(change && lane==p.Lane) bursts[i].Play();
        }
        if(old.complete!=0) return;
        StopAllCoroutines();
        StartCoroutine(Turn(s));
        if(p.Done && old.complete==0) StartCoroutine(Flow(p.energyLines));
    }
    IEnumerator Flow(LineRenderer[] lines)
    {
        for(float t=0;t<1;t+=Time.deltaTime*.65f)
        {
            foreach(var line in lines)
            {
                var middle=new Vector3(Mathf.Sign(line.transform.position.x)*2.5f,1.35f,54);
                line.SetPosition(1,Vector3.Lerp(line.transform.position,middle,t*3));
                line.SetPosition(2,t<1f/3?line.GetPosition(1):Vector3.Lerp(middle,new Vector3(0,1.3f,60.43f),(t*3-1)*.5f));
            }
            yield return null;
        }
        foreach(var line in lines) line.SetPosition(2,new Vector3(0,1.3f,60.43f));
    }
    IEnumerator Turn(SeparationPuzzleData s)
    {
        bool moving;
        do
        {
            moving=false;
            for(int i=0;i<handles.Length;i++)
            {
                bool active=((i<2?s.aligned:s.holds)&(i%2+1))!=0;
                var target=Quaternion.Euler(active?42:-25,0,0);
                if(handles[i].localRotation==target) continue;
                moving=true;
                handles[i].localRotation=Quaternion.RotateTowards(handles[i].localRotation,target,180*Time.deltaTime);
            }
            if(moving) yield return null;
        } while(moving);
    }
}
