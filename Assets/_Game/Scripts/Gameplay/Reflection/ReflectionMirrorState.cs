public static class ReflectionMirrorState
{
    public static int Facing(int bits,int id,bool dark) =>
        ((bits >> (id*2)) * (dark ? -1 : 1)) & 3;

    static int Turn(int bits,int id,int delta)
    {
        int shift=id*2;
        return (bits & ~(3<<shift)) | (((Facing(bits,id,false)+delta)&3)<<shift);
    }

    public static int Move(ReflectionPuzzleData stage,int bits,int id,int delta)
    {
        bits=Turn(bits,id,delta);
        int link=stage.links[id];
        if(link==0) return bits;
        return Turn(bits,System.Math.Abs(link)-1,link<0 ? -delta : delta);
    }
}
