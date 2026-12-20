using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class Dawnwatch
{
    // Angles sweep east and west from the south end of the theatre.
    // The missing northern bays let all three roads reach the hearth.
    const float Rim=5.04f,Upper=2*Rim,Walk=30.85f;
    // Both the physical treads and the surveyed changes of level use
    // these limits. Flat approaches must stay outside the sloped spans.
    const float Inner=15.6f,Outer=28,BridgeToe=20.75f,BridgeLanding=8.9f;
    internal const float SpanAt=58.76f;
    internal const string Bearing="Harp bearing",Bridge="Cantabile bridge";
    internal static readonly string[] SecretDoors={"Chime screen"};
    internal static readonly Vector3[] Secrets={P(0,Rim,75)};
    internal static readonly Vector3[] SecretApproaches={P(0,Rim,69.5f)};
    internal static readonly Vector3[] Watch={
        Step(-112,Walk,Rim),Step(112,Walk,Rim),P(-7.36f,Upper,SpanAt),P(7.36f,Upper,SpanAt)
    };
    internal static readonly Vector3[][] Routes=Paths();
    static Vector3 N(float x,float h,float south)=>new(x,h,-south);
    static Vector3 Arc(float angle,float radius,float h=0)
        =>N(radius*Sin(angle*Deg2Rad),h,39+radius*Cos(angle*Deg2Rad));
    static Vector3 Step(float angle,float radius,float h=0)=>P(0,0,0)+Arc(angle,radius,h);
    static Vector3[] RimWalk()
    {
        var steps=new List<Vector3>{
            P(0,0,12),P(0,0,24),Step(-108,14.16f),Step(-108,Inner),Step(-108,Outer,Rim)
        };
        for(int a=-108;a<=108;a+=12)steps.Add(Step(a,Walk,Rim));
        steps.Add(Step(108,Outer,Rim));steps.Add(Step(108,Inner));
        steps.Add(Step(108,14.16f));steps.Add(P(0,0,24));steps.Add(P(0,0,12));
        return steps.ToArray();
    }
    static Vector3[][] Paths()
    {
        var circle=new Vector3[25];
        for(int j=0;j<=24;j++)circle[j]=Step(j*15,13.25f);
        return new[]{
            new[]{P(0,0,0),P(0,0,13),P(0,0,39),P(0,0,53),Step(0,Inner),Step(0,Outer,Rim),P(0,Rim,69.5f)},
            RimWalk(),
            new[]{P(0,0,31),Step(60,14.16f),Step(60,Inner),Step(60,Outer,Rim),Step(60,Walk,Rim),
                Step(48,Walk,Rim),P(21.76f,Rim,SpanAt),P(BridgeToe,Rim,SpanAt),P(BridgeLanding,Upper,SpanAt),
                P(8,Upper,SpanAt),P(0,Upper,SpanAt),P(-8,Upper,SpanAt),
                P(-BridgeLanding,Upper,SpanAt),P(-BridgeToe,Rim,SpanAt),P(-21.76f,Rim,SpanAt),Step(-48,Walk,Rim),
                Step(-60,Walk,Rim),Step(-60,Outer,Rim),Step(-60,Inner),Step(-60,14.16f),P(0,0,31)},
            new[]{P(0,0,39),Step(-60,14.16f),Step(-60,Inner),Step(-60,Outer,Rim),Step(-60,Walk,Rim),Step(-48,Walk,Rim),
                Step(-36,Walk,Rim),Step(-24,Walk,Rim),Step(-12,Walk,Rim),
                Step(0,Walk,Rim),Step(0,Outer,Rim),Step(0,Inner),P(0,0,53),P(0,0,39)},
            circle
        };
    }
    internal static IEnumerable<string> Populate(Breakables props,Transform parent)
    {
        var clock=System.Diagnostics.Stopwatch.StartNew();
        var theatre=new Theatre(props,parent);
        int start=props.buildings.Count;
        clock.Stop();
        for(int i=0;i<3;i++)
        {
            yield return i==0?"Dawnwatch":i==1?"The high gallery":"The Last Harp";
            clock.Start();
            theatre.Stage(i);
            clock.Stop();
        }
        Debug.Log($"Dawnwatch built {props.buildings.Count-start} sections in {clock.ElapsedMilliseconds} ms");
    }

    sealed partial class Theatre
    {
        readonly Breakables props;
        readonly Transform parent;
        internal Theatre(Breakables source,Transform owner)
        {
            props=source;parent=owner;
            Materials();
        }
        partial void Materials();
        partial void Bowl();
        partial void Crossing();
        partial void Shrine();
        partial void Harp();
        partial void Towers();
        internal void Stage(int stage)
        {
            if(stage==0)Bowl();
            if(stage==1){Crossing();Shrine();}
            if(stage==2){Harp();Towers();}
        }
    }
}
