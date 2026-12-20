using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// A ruined church with a buried processional path. Measurements use the
// north gate as a datum, +x east and the third coordinate south. The
// undercroft is carved into the actual terrain, beneath a breakable floor.
internal static partial class HangingAbbey
{
    internal const float Loft=10.5f,Top=19.5f;
    internal static Vector3 P(float x,float height,float south)=>new(-778+x,136+height,-1116-south);
    internal static readonly Vector3 Boss=P(0,0,145);
    internal const string Lattice="The thorn lattice",Choir="The chancel doors",Bearing="Vesper pier";
    internal static readonly string[] SecretDoors={"The painted saints","Gable reliquary"};
    internal static readonly Vector3[] Secrets={P(0,-10,50),P(65,Top,106)};
    internal static readonly Vector3[] Watch={
        P(8,0,15),P(-27,0,23),P(62,0,33),P(-59,0,48),
        P(-51,0,76),P(18,0,39),P(-17,.07f,61),P(0,.07f,70),
        P(-2,.07f,96),P(16,.07f,106),P(-13,-10,59),P(5,-10,75),
        P(12,-10,93),P(58,0,104),P(-48,0,135),
        P(22,Loft,51),P(-22,Loft,91),P(-58,Loft,59),P(9,Top,106)
    };
    internal static float Bed(float x,float z,float y)
    {
        x+=778;
        float s=-1116-z;
        if(Abs(x)>55 || s<40 || s>120)return y;
        float room=Max(Abs(x)-24,Abs(s-80)-34);
        float tunnel=Abs(s-(x<0?62:98));
        float stairs=10*Clamp01((52-Abs(x))/30);
        float dug=10*SmoothStep(0,1,InverseLerp(4,0,room));
        dug=Max(dug,stairs*SmoothStep(0,1,InverseLerp(10,4,tunnel)));
        return y-dug;
    }

    // Four end-to-end circuits. Spells can open the straight central
    // passage and either reliquary. All four paths work before any cast.
    internal static readonly Vector3[][] Routes={
        new[]{P(0,0,0),P(0,0,24),P(-57,0,24),P(-57,0,62),P(-52,0,62),
            P(-22,-10,62),P(-12,-10,62),P(-12,-10,73),P(-5,-10,73),P(-5,-10,90),
            P(12,-10,90),P(12,-10,98),P(22,-10,98),P(52,0,98),P(57,0,98),
            P(57,0,144),P(34,0,144),Boss},
        new[]{P(0,0,0),P(0,0,26),P(61,0,26),P(61,0,16),P(56,0,16),P(26,Loft,16),P(22,Loft,16),
            P(22,Loft,80),P(-22,Loft,80),P(-22,Loft,141),P(-26,Loft,141),
            P(-56,0,141),P(-61,0,141),P(-61,0,151),P(-32,0,151),P(-20,0,151),P(-14,0,145),Boss},
        new[]{P(0,0,0),P(0,0,26),P(61,0,26),P(61,0,16),P(56,0,16),P(26,Loft,16),P(22,Loft,16),
            P(22,Loft,50),P(-58,Loft,50),P(-58,Loft,66),P(-58,Top,94),
            P(-58,Top,106),P(54,Top,106),P(54,Top,113),P(54,Loft,141),
            P(54,Loft,149),P(24,Loft,149),P(24,Loft,155),P(27.1f,Loft,155),P(57.1f,0,155),
            P(61,0,155),P(61,0,144),Boss},
        new[]{P(0,0,0),P(0,0,26),P(58,0,26),P(58,0,51),
            P(38,0,51),P(38,0,80),P(17,.07f,80),P(17,.07f,112),
            P(-17,.07f,112),P(-17,.07f,120),P(-39,0,120),P(-39,0,130),
            P(-61,0,130),P(-61,0,151),P(-14,0,151),P(-14,0,145),Boss}
    };
    internal static IEnumerable<string> Populate(Breakables props,Transform parent)
    {
        var builder=new Works(props,parent);
        var timer=System.Diagnostics.Stopwatch.StartNew();
        int before=props.buildings.Count;
        builder.Foundations();
        timer.Stop();
        yield return "The crypt of thorns";
        timer.Start();
        builder.Enclosure();
        timer.Stop();
        yield return "The hanging abbey";
        timer.Start();
        builder.Nave();
        timer.Stop();
        yield return "The nave";
        timer.Start();
        builder.Galleries();
        timer.Stop();
        yield return "The upper processional";
        timer.Start();
        builder.Finishing();
        Debug.Log($"Hanging Abbey built {props.buildings.Count-before} sections in {timer.ElapsedMilliseconds} ms");
    }
    sealed partial class Works
    {
        readonly Breakables props;
        readonly Transform parent;
        readonly Material stone=new(Resources.Load<Shader>("Abbey"));
        readonly Material glass=new(Resources.Load<Shader>("LanternGlass"));
        internal Works(Breakables props,Transform parent)
        {
            this.props=props;
            this.parent=parent;
            stone.SetFloat("_AbbeyWeather",1);
        }
        internal void Foundations()=>BuildCrypt();
        internal void Enclosure()=>BuildCurtain();
        internal void Nave()=>BuildBasilica();
        internal void Galleries()=>BuildStairs();
        internal void Finishing()=>Furnish();
        partial void BuildCrypt();
        partial void BuildCurtain();
        partial void BuildBasilica();
        partial void BuildStairs();
        partial void Furnish();
    }
}
