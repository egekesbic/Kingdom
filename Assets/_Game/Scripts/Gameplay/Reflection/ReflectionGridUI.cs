using UnityEngine;
using UnityEngine.UI;

public class ReflectionGridUI : MonoBehaviour
{
    public RectTransform[] segments;
    public GameObject[] boards;
    public ReflectionMirrorUI[] mirrors;
    public Image[] receiverOn, receiverOff;
    public Image impact;
    public RectTransform[] links;
    int previous=-1;
    public void Draw(ReflectionPuzzleController p,bool shadow,int choice,bool animate)
    {
        int stage=p.Stage;
        var d=p.stages[stage];
        var ray=shadow?p.dark:p.light;
        for(int i=0;i<boards.Length;i++) boards[i].SetActive(stage==i);
        receiverOn[stage].enabled=ray.Connected;
        receiverOff[stage].enabled=!ray.Connected;
        for(int i=0;i<4;i++)
            mirrors[4*stage+i].Show(ReflectionMirrorState.Facing(p.Bits,i,shadow),i==choice,animate&&previous==stage);
        if(impact)
        {
            int cell=ray.path[ray.path.Count-1];
            impact.enabled=!ray.Connected;
            var point=new Vector2((cell%d.Width+.5f)/d.Width,1-(cell/d.Width+.5f)/d.rows.Length);
            impact.rectTransform.anchorMin=impact.rectTransform.anchorMax=point;
            impact.rectTransform.anchoredPosition=Vector2.zero;
            for(int i=0;i<4;i++)
            {
                int link=d.links[i];var bar=links[i];
                bar.gameObject.SetActive(link!=0);
                if(link==0)continue;
                int a=d.Find((char)('1'+i)),b=d.Find((char)('0'+Mathf.Abs(link)));
                Vector2 pos=new((a%d.Width+.5f)/d.Width,1-(a/d.Width+.5f)/d.rows.Length);
                Vector2 v=new((b%d.Width-a%d.Width)/(float)d.Width,(a/d.Width-b/d.Width)/(float)d.rows.Length);
                Vector2 span=new(Mathf.Max(.01f,v.magnitude-.17f)*.5f,0);
                bar.anchorMin=pos+v*.5f-span;
                bar.anchorMax=pos+v*.5f+span;
                bar.anchoredPosition=Vector2.zero;
                bar.sizeDelta=new Vector2(0,3);
                bar.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg);
            }
        }
        previous=stage;
        for(int i=0;i<segments.Length;i++)
        {
            var r=segments[i];
            bool used=i+1<ray.path.Count;
            r.gameObject.SetActive(used);
            if(!used) continue;
            int a=ray.path[i], b=ray.path[i+1];
            Vector2 start=new((a%d.Width+.5f)/d.Width,1-(a/d.Width+.5f)/d.rows.Length);
            Vector2 end=new((b%d.Width+.5f)/d.Width,1-(b/d.Width+.5f)/d.rows.Length);
            Vector2 inset=a/d.Width==b/d.Width?new Vector2(0,.004f):new Vector2(.004f,0);
            r.anchorMin=Vector2.Min(start,end)-inset;
            r.anchorMax=Vector2.Max(start,end)+inset;
            r.offsetMin=r.offsetMax=Vector2.zero;
        }
    }
}
