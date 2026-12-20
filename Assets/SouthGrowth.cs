using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Sequence=Westreach.Sequence;

internal static partial class FarSouth
{
    // Keep the crossroads and the building sites open. Reserve the shore
    // separately so emergent plants can extend into shallow water.
    static bool Nearby(float x,float z,Vector2 c,float r)
    {
        x-=c.x;z-=c.y;
        return x*x+z*z<r*r;
    }
    static bool NearLine(Vector2 at,Vector2 a,Vector2 b,float r)
    {
        var delta=b-a;
        return (at-a-delta*Clamp01(Vector2.Dot(at-a,delta)/delta.sqrMagnitude)).sqrMagnitude<r*r;
    }
    static bool Reserve(float x,float z,float r=0,bool shore=false,bool turf=false)
    {
        if(Abs(x)>1008-r || z>-680-r || z< -2024+r || (z> -1352-r && Abs(x)>336-r))return true;
        if(!turf && Marches.RoadDistance(x,z)<6.42f+r)return true;
        if(BlueFault.Inside(x,z,r))return true;
        if(HighPass.ConvoyReserve(x,z,r))return true;
        if(KiteStair.Reserve(x,z,r))return true;
        if(Nearby(x,z,new(123,-1940),18+r))return true;
        if(Abs(x)<166+r && Abs(z+1057)<163+r)
        {
            if(turf || shore)
            {
                Vector2 p=new(x,z);
                if(NearLine(p,Glassmere.Pier,Glassmere.PierEnd,4+r) ||
                   NearLine(p,new(-139,-992),Glassmere.Pier,2.12f+r) ||
                   Nearby(x,z,Glassmere.Island,23+r))return true;
            }
            else if(Nearby(x,z,Glassmere.Pier,28+r) || Nearby(x,z,new(-119,-1005),16+r) ||
                Lake(x,z)<1.25f+r/87)return true;
        }
        for(int i=0;i<Fires.Length;i++)if(Nearby(x,z,Fires[i],(i==7?80:turf?4.5f:27)+r))return true;
        for(int i=0;i<Landmarks.Length;i++)
        {
            var p=Landmarks[i];
            if(Abs(x-p.x)>76+r || Abs(z-p.y)>76+r)continue;
            if(Nearby(x,z,p,(turf?widths[i]-3:i==1?24:18)+r) ||
                NearLine(new(x,z),p,Approaches[i],(turf?1.84f:4.67f)+r))return true;
            // Preserve a view beneath the crossed tusks from the next
            // bend, even when a stand of mature firs fills the valley.
            if(!turf && i==4 && NearLine(new(x,z),p,p+(Approaches[i]-p)*2.06f,5+r))return true;
        }
        return false;
    }
    static bool ExcludeGrass(float x,float z)=>Reserve(x,z,turf:true);

    // Keep clustered formations from planting a trunk through another
    // object. This small spatial index exists only while generating scenery.
    sealed partial class Highlands
    {
        readonly Breakables props;
        readonly Transform parent;
        readonly Dictionary<int,List<Vector3>> planted=new();
        readonly Sequence random=new(172509);
        internal Highlands(Breakables props,Transform parent)
        {
            this.props=props;this.parent=parent;
        }
        static int Bucket(float x,float z)=>FloorToInt((x+1024)/16)+FloorToInt(-z/16)*144;
        bool Claim(float x,float z,float radius)
        {
            int key=Bucket(x,z);
            int reach=CeilToInt((radius+14)/16);
            for(int i=-reach;i<=reach;i++)
            for(int j=-reach;j<=reach;j++)
                if(planted.TryGetValue(key+i+144*j,out var others))foreach(var p in others)
                {
                    float dx=x-p.x,dz=z-p.z,gap=radius+p.y;
                    if(dx*dx+dz*dz<gap*gap)return false;
                }
            if(!planted.TryGetValue(key,out var group))planted[key]=group=new();
            group.Add(new(x,radius,z));
            return true;
        }
        static float Grade(float x,float z)
        {
            float dx=Marches.Height(x+1,z)-Marches.Height(x-1,z);
            float dz=Marches.Height(x,z+1)-Marches.Height(x,z-1);
            return .5f*Sqrt(dx*dx+dz*dz);
        }
    }

    internal static IEnumerable<string> Growth(Breakables props,Transform parent)
    {
        yield return "The high moraine";
        var timer=System.Diagnostics.Stopwatch.StartNew();
        int stone=props.buildings.Count,trees=props.Originals.Count;
        var hills=new Highlands(props,parent);
        hills.RockFields();
        timer.Stop();
        yield return "Black Orchard";
        timer.Start();
        hills.Treeline();
        hills.KiteBluffs();
        timer.Stop();
        int first=parent.childCount;
        yield return "Glassmere shore";
        timer.Start();
        hills.Margin();
        Westreach.Grass(parent,-336,-1352,672,98,ExcludeGrass);
        timer.Stop();
        yield return "The burnt slopes";
        timer.Start();
        Westreach.Grass(parent,-1008,-2024,672,106,ExcludeGrass,burnt:true);
        timer.Stop();
        yield return "Windharp Vale";
        timer.Start();
        Westreach.Grass(parent,-336,-2024,672,104,ExcludeGrass);
        Westreach.Grass(parent,336,-2024,672,94,ExcludeGrass);
        timer.Stop();
        Debug.Log($"South built {props.Originals.Count-trees} trees, {props.buildings.Count-stone} rock sections, "+
            $"{parent.childCount-first} shore and grass tiles in {timer.ElapsedMilliseconds} ms");
    }
}
