using UnityEngine;
[System.Serializable]
public class ChronicleEvidenceData
{
    public string evidenceId;
    public CharacterRole requiredCharacterRole;
    public string evidenceTitle;
    [TextArea] public string evidenceContent;
    public Sprite evidenceSprite;
}
