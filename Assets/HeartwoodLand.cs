using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class HeartwoodBarrow
{
    // Keep the aqueduct to the south and the Stag's Rise road untouched.
    // A feathered shoulder joins the old relief just outside the clearing.
    internal static bool Protect(float x,float z,float radius)=>
        x>=-777-radius && x<=-666+radius && z>=-517-radius && z<=-395+radius;
    internal static float Bed(float x,float z,float h)
    {
        float edge=Max(Abs(x+722)-51,Abs(z+456)-57);
        if(edge>16)return h;
        return Lerp(40,h,SmoothStep(0,1,Clamp01(edge/16)));
    }
    internal static bool Swept(float x,float z)
    {
        if(!Protect(x,z,0))return false;
        var p=new Vector2(x,z);
        if((p-new Vector2(Boss.x,Boss.z)).sqrMagnitude<16*16 ||
            (p-new Vector2(Ash.x,Ash.z)).sqrMagnitude<35 ||
            Abs(x+729)<7 && Abs(z+504)<6)return true;
        // Let fescue return between the graves but leave the actual
        // walking lines clear, including the floor below the ring.
        foreach(var route in Routes)
        for(int j=1;j<route.Length;j++)
        {
            var a=route[j-1];var b=route[j];
            if(a.y>41 && b.y>41)continue;
            var v=new Vector2(b.x-a.x,b.z-a.z);
            var d=p-new Vector2(a.x,a.z);
            if((d-v*Clamp01(Vector2.Dot(d,v)/v.sqrMagnitude)).sqrMagnitude<7.11f)return true;
        }
        return false;
    }

    // The banks have grown over, but the path from the gate to the
    // crown remains visible. Reuse local trees and their distant meshes.
    internal static void Grove(Breakables props,Transform parent,
        List<Westreach.Stand> ash,List<Westreach.Stand> fir)
    {
        var sites=new Vector2[]{
            new(-46,5),new(-31,4),new(-38,11),new(-45,21),new(-20,10),new(-29,35),
            new(-47,54),new(-39,54),new(-48,75),new(-28,77),new(-31,72),
            new(-31,109),new(-37,101),new(-42,94),new(-19,108),
            new(11,26),new(24,8),new(43,23),new(46,30),new(45,57),
            new(48,60),new(46,88),new(36,96),new(39,105),new(17,108)
        };
        for(int i=0;i<sites.Length;i++)
        {
            var p=P(sites[i].x,0,sites[i].y);
            var stand=i%3==0?fir[i%fir.Count]:ash[1+i%(ash.Count-1)];
            stand.Plant(props,parent,p.x,p.z,1.22f+.34f*Cos(i*4.13f),i*137.491f);
        }
    }
}
