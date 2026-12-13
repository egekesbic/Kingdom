using UnityEngine;
using UnityEngine.UI;
using TMPro;
public sealed class ResonanceClock : MonoBehaviour
{
    public RectTransform needle;
    public Image symbol,outer,zone;
    public TMP_Text label;
    public void Configure(ResonanceRound r,int lane,Color tint,Sprite sprite)
    {
        symbol.color=outer.color=tint;
        if(sprite)symbol.sprite=sprite;
        label.text=sprite?"":lane==1?"SUN":"MOON";
        if(!zone)return;
        zone.fillAmount=r.width/360;
        zone.rectTransform.localRotation=Quaternion.Euler(0,0,-r.Target(lane)+r.width*.5f);
        zone.color=tint;
    }
    public void Sample(ResonanceRound r,int lane,double now)=>
        needle.localRotation=Quaternion.Euler(0,0,-ResonanceTimingEvaluator.Angle(r,lane,now));
}
