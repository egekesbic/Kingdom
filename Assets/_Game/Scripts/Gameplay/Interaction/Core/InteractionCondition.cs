public enum InteractionAccess
{
    Everyone,
    LightOnly,
    DarkOnly
}

public static class InteractionCondition
{
    public static bool Allows(InteractionAccess access, CharacterRole role)
    {
        return access == InteractionAccess.Everyone ||
               (access == InteractionAccess.LightOnly && role == CharacterRole.Light) ||
               (access == InteractionAccess.DarkOnly && role == CharacterRole.Dark);
    }
}