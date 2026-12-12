using UnityEngine;

[CreateAssetMenu(menuName="Mansion/Lost Chronicle")]
public sealed class ChroniclePuzzleData : ScriptableObject
{
    public enum Memory { Promise, Letter, Eclipse, Betrayal, Departure, Reunion }
    [System.Serializable]
    public class Entry
    {
        public Memory id;
        public string title;
        [TextArea] public string description;
        public Sprite sprite;
    }
    public Entry[] events;
    public ChronicleEvidenceData[] evidence;
    public Memory[] solution;

    // Each event owns one nibble. Locations 0..5 are pool sockets, 6..11 timeline sockets.
    public const int Start=0x304152;
    public static int Location(int board,int id) => (board>>(4*id))&15;
    static int Put(int board,int id,int slot) => (board&~(15<<(4*id)))|(slot<<(4*id));
    public static int Swap(int board,int id,int target)
    {
        int from=Location(board,id);
        for(int i=0;i<6;i++) if(Location(board,i)==target) board=Put(board,i,from);
        return Put(board,id,target);
    }
    public static bool Filled(int board)
    {
        for(int i=0;i<6;i++) if(Location(board,i)<6) return false;
        return true;
    }
    public bool Matches(int board)
    {
        for(int i=0;i<6;i++) if(Location(board,(int)solution[i])!=6+i) return false;
        return true;
    }
}
