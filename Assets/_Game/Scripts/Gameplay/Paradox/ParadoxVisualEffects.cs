using UnityEngine;

public static class ParadoxVisualEffects
{
    public static void Play(Transform light, Transform dark, Renderer lightRenderer, Renderer darkRenderer,
        Renderer symbol, LineRenderer lightLine, LineRenderer darkLine, ParticleSystem particles, AudioSource audio)
    {
        if (particles != null) particles.Play();
        if (audio != null) audio.Play();
        if (symbol == null) return;
        symbol.enabled = true;
        SetLine(lightLine, light, lightRenderer, symbol.bounds.center);
        SetLine(darkLine, dark, darkRenderer, symbol.bounds.center);
    }

    private static void SetLine(LineRenderer line, Transform origin, Renderer crystal, Vector3 target)
    {
        if (line == null || origin == null) return;
        Vector3 start = crystal != null ? crystal.bounds.center : origin.position;
        line.positionCount = 2;
        line.SetPosition(0, line.useWorldSpace ? start : line.transform.InverseTransformPoint(start));
        line.SetPosition(1, line.useWorldSpace ? target : line.transform.InverseTransformPoint(target));
        line.enabled = true;
    }
}

