using UnityEngine;
[CreateAssetMenu(menuName="Eclipse/Warden Patterns")]
public sealed class EclipseBossPatternData : ScriptableObject
{
    [Min(1.5f)] public float warning=2.6f;
    [Min(1)] public float rest=3;
    [Min(6)] public float window=12;
    [Min(2)] public float radialTime=4, rotationTime=5;
    [Min(.2f)] public float markTime=1.1f, markRadius=1.65f, stripWidth=.34f;
    public float Duration(EclipseHazard h)=>h==EclipseHazard.Marks?markTime:h==EclipseHazard.Reflection?rotationTime:radialTime;
}
