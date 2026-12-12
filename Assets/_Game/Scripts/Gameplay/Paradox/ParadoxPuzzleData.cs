using UnityEngine;

[CreateAssetMenu(menuName = "Mansion/Paradox Stage")]
public sealed class ParadoxPuzzleData : ScriptableObject
{
    [SerializeField] private string title;
    [SerializeField] private string[] rows;
    [SerializeField, Range(1, 63)] private int requiredGates;
    public string Title => title;
    public int Width => rows[0].Length;
    public int Height => rows.Length;
    public int RequiredGates => requiredGates;
    public char Tile(int index) => rows[index / Width][index % Width];
    public int Start => Find('S');
    public int Exit => Find('E');

    private int Find(char symbol)
    {
        for (int i = 0; i < Width * Height; i++)
            if (Tile(i) == symbol) return i;
        return -1;
    }

    public void Configure(string stageTitle, string[] layout, int gates)
    {
        title = stageTitle;
        rows = layout;
        requiredGates = gates;
    }

    public static int OpenGates(int bits, int anchor)
    {
        bool a = (bits & 1) != 0, b = (bits & 2) != 0, c = (bits & 4) != 0;
        return (!a ? 1 : 0) | (a ? 2 : 0) | (a != b ? 4 : 0) |
               (a == b ? 8 : 0) | (a != c ? 16 : 0) | (b == c ? 32 : 0) |
               (anchor >= 0 ? 1 << anchor : 0);
    }
}
