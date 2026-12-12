using UnityEngine;
using UnityEditor;
using static ChroniclePuzzleData;

public static partial class ChroniclePuzzleSetup
{
    public static string Prepare()
    {
        const string path="Assets/_Game/Settings/LostChronicle.asset";
        var data=AssetDatabase.LoadAssetAtPath<ChroniclePuzzleData>(path);
        if(data) return ChroniclePuzzleValidator.Validate(data);
        data=ScriptableObject.CreateInstance<ChroniclePuzzleData>();
        data.solution=(Memory[])System.Enum.GetValues(typeof(Memory));
        string[] descriptions={
            "Two hands share a single candle. Neither will face the dark alone.",
            "A folded confession bears Father's unbroken seal.",
            "The sun disappears behind a silver rim above the manor.",
            "A familiar voice speaks a secret meant for two.",
            "A trunk sits on the carriage step. One seat is empty.",
            "Two worn keys turn together in the old lock."
        };
        data.events=new Entry[6];
        for(int i=0;i<6;i++) data.events[i]=new Entry{id=(Memory)i,title="The "+(Memory)i,description=descriptions[i]};
        string[] names={"The Promise","A Broken Memory","The Hidden Letter","The Departure","The Final Memory","The Forgotten Letter"};
        string[] hints={
            "The Promise was made before the Eclipse.",
            "Exactly two events occurred between the Promise and the Betrayal, with the Betrayal occurring later.",
            "The Letter was written before the Eclipse.",
            "The Departure occurred immediately after the Betrayal.",
            "The Reunion was the final event.",
            "The Letter was not the first event."
        };
        data.evidence=new ChronicleEvidenceData[6];
        for(int i=0;i<6;i++) data.evidence[i]=new ChronicleEvidenceData{
            evidenceId=(i<3?"L":"D")+(i%3+1),requiredCharacterRole=i<3?CharacterRole.Light:CharacterRole.Dark,
            evidenceTitle=names[i],evidenceContent=hints[i]};
        string report=ChroniclePuzzleValidator.Validate(data);
        AssetDatabase.CreateAsset(data,path);
        return report;
    }
}
