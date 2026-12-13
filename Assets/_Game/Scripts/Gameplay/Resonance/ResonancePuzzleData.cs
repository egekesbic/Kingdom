using UnityEngine;

[CreateAssetMenu(menuName="Eclipse/Resonance")]
public sealed class ResonancePuzzleData : ScriptableObject
{
    [Header("Seconds per revolution")]
    [Min(2)] public float introductionPeriod=5,normalPeriod=4,advancedPeriod=3.5f;
    [Range(1,1.4f)] public float partnerPeriodMultiplier=1.14f;
    [Header("Target widths in degrees")]
    [Range(25,160)] public float introductionWindow=90,normalWindow=70,advancedWindow=60,finalWindow=110;
    [Header("Timing")]
    [Min(.1f)] public float failedInputCooldown=.6f;
    [Min(.1f)] public float transitionDuration=.5f;
    [Min(.4f)] public float finalTolerance=1.2f;
    [Range(.1f,1)] public float latencyAllowance=.45f;
    [Range(2,8)] public int requiredRounds=5;
}
