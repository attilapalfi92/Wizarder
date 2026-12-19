using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class Glassmere
{
    internal const float Level=34;
    internal static readonly Vector2 Island=new(9,-1064);
    internal static readonly Vector2 Pier=new(-98,-1021),PierEnd=new(-61,-1036);
    static bool Outside(float x,float z)=>x< -154 || x>152 || z< -1211 || z> -903;
    static float Fade(float low,float high,float v)=>SmoothStep(0,1,InverseLerp(low,high,v));
    static float Distance(Vector2 p,Vector2 a,Vector2 b)
    {
        var delta=b-a;
        return (p-a-delta*Clamp01(Vector2.Dot(p-a,delta)/delta.sqrMagnitude)).magnitude;
    }

    // A submerged shelf of glacial till allows wading. A winding line of
    // raised shingle leads to the belfry, even if the timber pier is gone.
    internal static float Bed(float x,float z,float h)
    {
        if(Outside(x,z))return h;
        float d=FarSouth.Lake(x,z);
        var p=new Vector2(x,z);
        float landing=Distance(p,new(-139,-992),Pier);
        if(d>=1.46f && landing>13)return h;
        float silt=.13f*Sin(.121f*x+.09f*z)+.056f*Cos(.36f*z-.24f*x);
        float shelf=Level-.895f+silt+.895f*Fade(.47f,1.047f,d)+1.62f*Fade(1,1.24f,d);
        var bend=new Vector2(-33,-1041);
        float beneath=Distance(p,Pier,PierEnd);
        float path=Min(beneath,Min(Distance(p,PierEnd,bend),Distance(p,bend,Island)));
        float causeway=Level-.144f+.061f*Sin(.206f*x+.083f*z)+silt*.19f;
        shelf=Lerp(Max(shelf,causeway),shelf,Fade(2.71f,10.74f,path));
        var q=p-Island;
        float radius=Sqrt(q.x*q.x+.89f*q.y*q.y)+1.31f*Sin(.33f*x+.078f*z)+.91f*Cos(.45f*z);
        shelf=Lerp(Level+3.91f,shelf,Fade(10.8f,28.3f,radius));
        float bed=Lerp(shelf,h,Fade(1.09f,1.46f,d));
        // Cut a sheltered inlet under the deck. The far end rises to
        // meet its last plank, while the rest lies under open water.
        float inlet=Level-.32f+.074f*silt;
        inlet=Lerp(inlet,Level-.017f,1-Fade(1.63f,4.93f,(p-PierEnd).magnitude));
        bed=Lerp(inlet,bed,Fade(3.87f,16.87f,beneath));
        return Lerp(Lerp(Level+.049f,39,Fade(-98,-139,x)),bed,Fade(2.94f,12.18f,landing));
    }
    internal static float WaterDepth(float x,float z)
    {
        if(Outside(x,z) || FarSouth.Lake(x,z)>1.36f)return 0;
        return Max(0,Level-Marches.Height(x,z));
    }
    internal static float ExcavationFloor(int x,int z,float start)
    {
        if(Outside(x,z))return start-4.8f;
        float bedrock=Level-1.28f;
        if(start>bedrock+4.8f || FarSouth.Lake(x,z)>1.36f)return start-4.8f;
        return Min(start,bedrock);
    }

    static partial void Surface(Transform parent);
    static partial void Bell(Breakables props,Transform parent);
    static partial void Floes(Breakables props,Transform parent);
    internal static IEnumerable<string> Populate(Breakables props,Transform parent)
    {
        yield return "Glassmere";
        Surface(parent);
        Bell(props,parent);
        Floes(props,parent);
    }
}
