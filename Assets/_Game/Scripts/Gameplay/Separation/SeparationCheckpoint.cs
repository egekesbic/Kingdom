using UnityEngine;

// Sample the local owner instead of depending on remote CharacterController triggers.
public sealed class SeparationCheckpoint : MonoBehaviour
{
    public BoxCollider barrier;
    public GameObject bars;
    bool armed, sent;
    public void ResetPoint()
    {
        armed=sent=false;
        if(barrier) SetOpen(false);
    }
    void SetOpen(bool open)
    {
        if(barrier.enabled==open) barrier.enabled=!open;
        if(bars.activeSelf==open) bars.SetActive(!open);
    }
    public bool Sample(Vector3 p,bool open)
    {
        if(sent) return false;
        bool insideLane=Mathf.Abs(p.x-transform.position.x)<2.5f;
        if(barrier)
        {
            if(open) armed=true;
            if(!open && (!insideLane || p.z<barrier.transform.position.z-.8f)) armed=false;
            SetOpen(armed);
            if(!armed) return false;
        }
        if(!insideLane || p.z<transform.position.z) return false;
        sent=true;
        return true;
    }
}
