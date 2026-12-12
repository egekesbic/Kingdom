using UnityEngine;
using UnityEngine.UI;

public class ReflectionMirrorUI : MonoBehaviour
{
    public Image surface, selected;
    public void Show(int direction,bool chosen,bool animate)
    {
        selected.enabled=chosen;
        var q=Quaternion.Euler(0,0,-90*direction);
        StopAllCoroutines();
        if(animate && isActiveAndEnabled) StartCoroutine(Rotate(q));
        else surface.transform.localRotation=q;
    }
    System.Collections.IEnumerator Rotate(Quaternion goal)
    {
        Quaternion start=surface.transform.localRotation;
        for(float t=0;t<1;t+=Time.unscaledDeltaTime*6)
        {
            surface.transform.localRotation=Quaternion.Slerp(start,goal,Mathf.SmoothStep(0,1,t));
            yield return null;
        }
        surface.transform.localRotation=goal;
    }
}
