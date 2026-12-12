using UnityEngine;

[CreateAssetMenu(menuName="Mansion/Reflection Stage")]
public class ReflectionPuzzleData : ScriptableObject
{
    public string title;
    [Tooltip("L emits east, D west. # wall, g gold barrier, v violet barrier, R receiver, 1-4 prisms.")]
    public string[] rows;
    [Range(0,255)] public int initial;
    [Tooltip("Per prism: signed target number. Negative reverses the linked turn. Zero means independent.")]
    public int[] links;
    public int Width => rows[0].Length;
    public int Count => Width * rows.Length;
    public char At(int cell) => rows[cell / Width][cell % Width];
    public int Find(char symbol)
    {
        for(int i=0;i<Count;i++) if(At(i)==symbol) return i;
        throw new System.ArgumentException("Missing " + symbol);
    }
}
