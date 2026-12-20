using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The glasshouses extend west from the last island of Lanternglass Fen.
// Positive north is the right-hand side as one looks in through the gate.
internal static partial class LanternKilns
{
    internal const float Gallery=5.4f;
    internal static Vector3 P(float north,float rise,float west)=>new(-205-west,-.65f+rise,-62+north);
    internal static Vector3 Gate=>P(0,0,0);
    internal static Vector3 Boss=>P(0,0,65);
    internal static readonly Vector3[] Watch={
        P(11,0,5),P(-16,0,13),P(10,0,23),P(18,0,40),P(0,Gallery,30.5f),P(-9,0,34)
    };
    internal static readonly Vector3[] Secrets={P(20,0,65)};
    internal static readonly Vector3[] SecretApproaches={P(14,0,65)};
    internal static readonly string[] SecretDoors={"The glassmaker's seal"};
    internal const string Chain="The furnace trip chain",Lift="The annealing shutter",
        Span="Glass gallery",Joint="Gallery hanger";
    internal static readonly Vector3[][] Routes={
        // The northern towpath never relies on either the hoist or the gallery.
        new[]{Gate,P(0,0,5),P(17,0,5),P(17,0,17),P(10,0,17),P(10,0,30),
            P(18,0,30),P(18,0,44),P(10,0,44),P(10,0,54),P(0,0,54),Boss},
        new[]{Gate,P(0,0,8),P(0,Gallery,22),P(0,Gallery,30.5f),P(0,Gallery,39),P(0,0,52),Boss},
        // The transverse culvert runs under the suspended span.
        new[]{Gate,P(0,0,5),P(17,0,5),P(17,0,17),P(10,0,17),P(10,0,30),
            P(0,0,30),P(-9,0,30),P(-9,0,40),P(-16,0,40),P(-16,0,53),P(-9,0,53),P(-9,0,63),Boss},
        // The south wing after releasing or directly breaching its shutter.
        new[]{Gate,P(0,0,5),P(-16,0,5),P(-16,0,13),P(-16,0,25),P(-9,0,25),
            P(-9,0,40),P(-16,0,40),P(-16,0,53),P(-9,0,53),P(-9,0,63),Boss}
    };

    internal static bool Protect(float x,float z,float radius=0)=>
        x>=-294-radius && x<=-201+radius && z>=-90-radius && z<=-34+radius;

    // Grade the towpaths under the paving. The same shallow shelf remains
    // traversable if a fight destroys every tile. Flooded corners let the
    // player wade out after falling from a broken span.
    internal static float Bed(float x,float z,float h,float road)
    {
        float n=z+62,s=-205-x;
        float edge=Max(Max(-2-s,s-86),Abs(n)-24);
        if(edge>=6)return h;
        float t=1-SmoothStep(0,1,Clamp01(edge/6));
        float land=Min(Sqrt(n*n+(s-65)*(s-65))-14.15f,
            Min(Max(Abs(n)-18,Abs(s-5)-3.7f),Max(Abs(n-17)-6.2f,Abs(s-65)-4.4f)));
        land=Min(land,Max(Abs(n)-4,Abs(s)-9));
        land=Min(land,Max(Abs(n)-4,Abs(s-54)-3));
        var pt=new Vector2(x,z);
        foreach(var route in Routes)
        for(int i=1;i<route.Length;i++)
        {
            Vector3 a=route[i-1],b=route[i];
            if(a.y>0 || b.y>0)continue;
            var start=new Vector2(a.x,a.z);
            var d=new Vector2(b.x-a.x,b.z-a.z);
            Vector2 nearest=start+d*Clamp01(Vector2.Dot(pt-start,d)/d.sqrMagnitude);
            land=Min(land,(pt-nearest).magnitude-1.6f);
        }
        float wet=SmoothStep(0,1,Clamp01((land+.14f)/1.86f));
        float pool=-1.79f+.113f*(PerlinNoise(x*.18f,z*.18f)-.5f);
        float level=Lerp(-.65f,pool,wet);
        if(s<0)level=Lerp(-.65f,level,Clamp01(road/3));
        return Lerp(h,level,t);
    }

    internal static IEnumerable<string> Populate(Breakables props,Transform parent)
    {
        int count=props.buildings.Count;
        var w=new Works(props,parent);
        w.Foundry();
        yield return "The Lantern Kilns";
        w.GalleryWalk();
        yield return "Suspended glass";
        w.Sluices();
        yield return "Flooded glasshouses";
        w.Crucible();
        Debug.Log($"Lantern Kilns {props.buildings.Count-count} sections");
        yield return "The crucible";
    }
}
