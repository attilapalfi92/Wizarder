using System.Collections.Generic;
using UnityEngine;

// The palace straddles the old riverbed. All routes are written in metres from
// the north approach, with the third coordinate increasing towards the throne.
internal static partial class SunkenCrown
{
    internal static Vector3 P(float x,float h,float south)=>new(728+x,118+h,-1112-south);

    internal static readonly Vector3 Boss=P(0,.07f,145);
    internal static readonly Vector3[] Watch={
        P(-11,0,16), P(16,0,24),
        P(-27,0,44), P(23,0,47),
        P(-38,8,50), P(62,8,36),
        P(11,.07f,65), P(45,0,65),
        P(-62,8,80), P(-17,0,91), P(-7,16,86),
        P(17,0,99), P(62,8,106), P(-43,0,112),
        P(27,8,122), P(46,0,136)
    };
    internal static readonly Vector3[] Secrets={P(-76,8,85),P(43,.07f,85)};
    internal static readonly string[] SecretDoors={"Seal of the ebb","Seal of the flood"};
    internal const string Gate="The sluice of dawn",Throne="The sluice of dusk";

    // Nothing in this set demands demolition. In particular, losing all the
    // elevated bridges still leaves two routes to the final court on foot.
    internal static readonly Vector3[][] Routes={
        River(-1), River(1), Ascent(-1), Ascent(1),
        new[]{
            P(0,0,0),P(0,0,20),P(-32,0,20),P(-56,8,20),P(-62,8,20),
            P(-62,8,50),P(62,8,50),P(62,8,122),P(-62,8,122),
            P(-62,8,128),P(-62,0,152),P(-62,0,157),P(-45,0,157),
            P(-45,0,137),P(0,.07f,137),Boss
        },
        new[]{
            P(-88,0,101),P(-17,0,101),P(-17,0,65),
            P(17,0,65),P(88,0,65)
        },
        new[]{
            P(-62,8,50),P(-62,8,122),P(62,8,122),
            P(62,8,128),P(62,0,152),P(62,0,157),
            P(45,0,157),P(45,0,137),P(0,.07f,137),Boss
        },
        new[]{P(-45,0,109),P(45,0,109)}
    };
    static Vector3[] River(int side)=>new[]{
        P(0,0,0),P(0,0,20),P(27*side,0,20),P(27*side,0,53),
        P(17*side,0,53),P(17*side,0,109),P(45*side,0,109),
        P(45*side,0,137),P(0,.07f,137),Boss
    };
    static Vector3[] Ascent(int side)=>new[]{
        P(0,0,0),P(0,0,20),P(32*side,0,20),P(56*side,8,20),
        P(62*side,8,20),P(62*side,8,50),P(27*side,8,50),
        P(27*side,8,56),P(27*side,16,80),P(27*side,16,86),
        P(-27*side,16,86),P(-27*side,16,92),P(-27*side,8,116),
        P(-27*side,8,122),P(-27*side,8,128),P(-27*side,0,152),
        P(-27*side,0,156),P(0,.07f,156),Boss
    };

    internal static IEnumerable<string> Populate(Breakables props,Transform parent)
    {
        var builder=new Palace(props,parent);
        builder.Walls();
        yield return "Gates of the Crown";
        builder.Galleries();
        yield return "The high aqueduct";
        builder.Interior();
        yield return "The Sunken Crown";
    }
    sealed partial class Palace
    {
        readonly Breakables props;
        readonly Transform parent;
        readonly Material stone=new(Resources.Load<Shader>("EastreachStone"));
        internal Palace(Breakables props,Transform parent){this.props=props;this.parent=parent;}
        internal void Walls()=>Enclosure();
        internal void Galleries()=>Causeways();
        internal void Interior()=>ThroneRoom();
        partial void Enclosure();
        partial void Causeways();
        partial void ThroneRoom();
    }
}
