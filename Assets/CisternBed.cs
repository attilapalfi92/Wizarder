using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

internal static partial class Cistern
{
    static float Fade(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

    // Cut the old butte down between the two roads, keeping its flanks
    // around the back of the towers. Both dry climbs are part of the
    // physical ground. A vanished ramp or arch leaves a continuous path.
    internal static float Bed(float x,float z,float old)
    {
        if(x<672 || x>802 || z> -406 || z< -540)return old;
        float e=x-712,s=-432-z;
        float edge=Max(Max(-28-e,e-78),Max(-s,s-74));
        if(edge<12)
        {
            float west=Gallery*Clamp01((s-18)/26)*(1-Fade(-13,-5,e));
            float east=Gallery*Clamp01((s-36)/26)*Fade(62,66,e);
            float south=Gallery+(Crown-Gallery)*Clamp01((e+18)/32)*(1-Clamp01((e-32)/32));
            float height=Lerp(west+east,south,Fade(54,62,s));
            float inlet=Fade(2,8,e)*(1-Fade(28,34,e))*(1-Fade(3,7,Abs(s-34)));
            // The gauge pools give the channel a transverse plan. The
            // unpaved margins and dry stairs are all above the waterline.
            float basin=Fade(12,16,e)*(1-Fade(24,29,e))*(1-Fade(11,16,Abs(s-34)));
            float cistern=Max(inlet,basin);
            float shelf=height+Channel*cistern;
            float erosion=PerlinNoise(x*.123f,z*.096f)-.5f;
            old=Lerp(32+shelf,old,Fade(1.5f,10.5f+2.7f*erosion,edge));
        }
        if(s<0 && s> -26 && Abs(e)<17)
        {
            float rise=32-5*Clamp01(-s/22);
            old=Lerp(old,rise,(1-Fade(6,17,Abs(e)))*Fade(-26,-22,s));
        }
        else if(s>74 && s<108 && Abs(e-21)<17)
            old=Lerp(old,32+Crown,(1-Fade(6,17,Abs(e-21)))*(1-Fade(103,108,s)));
        return old;
    }
    const int Left=704,Right=748,Top=-450,Bottom=-488;
    static bool InTank(float x,float z)=>x>=Left && x<=Right && z<=Top && z>=Bottom;
    internal static float Depth(float x,float z)=>InTank(x,z)?Max(0,Waterline-Marches.Height(x,z)):0;
    internal static float Floor(int x,int z,float initial)=>InTank(x,z)?
        Clamp(Waterline-1.28f,initial-4.8f,initial):initial-4.8f;

    static void Basin(Transform parent)
    {
        var plane=new Mesh{name="The measuring basin",vertices=new Vector3[]{
            new(Left,Waterline,Top),new(Right,Waterline,Top),
            new(Right,Waterline,Bottom),new(Left,Waterline,Bottom)},
            uv=new Vector2[4],triangles=new[]{0,1,2,0,2,3}};
        var basin=new GameObject("Mineral spring");
        basin.transform.SetParent(parent,false);
        basin.AddComponent<MeshFilter>().sharedMesh=plane;
        var water=basin.AddComponent<MeshRenderer>();
        water.sharedMaterial=new Material(Resources.Load<Shader>("EastreachWater"));
        water.shadowCastingMode=ShadowCastingMode.Off;
    }

    internal static IEnumerable<string> Populate(Breakables props,Transform parent)
    {
        int count=props.buildings.Count;
        Basin(parent);
        var w=new Works(props,parent);
        w.Entrances();
        yield return "The Cistern of Measures";
        w.GalleryWalk();
        yield return "The measuring walk";
        w.Court();
        Debug.Log($"Cistern of Measures built {props.buildings.Count-count} sections");
    }

    sealed partial class Works
    {
        readonly Breakables props;
        readonly Transform parent;
        internal Works(Breakables props,Transform parent)
        {
            this.props=props;this.parent=parent;
            skin.SetFloat("_Salts",1);
        }
        internal void Entrances(){North();South();}
        internal void GalleryWalk(){Crossing();Sluice();}
        internal void Court(){Treasury();Dais();}
        partial void North();
        partial void South();
        partial void Crossing();
        partial void Sluice();
        partial void Treasury();
        partial void Dais();
    }
}
