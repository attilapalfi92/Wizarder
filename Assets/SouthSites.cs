using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class FarSouth
{
    internal static readonly Vector2[] Landmarks={
        new(-111,-805),new(254,-1059),new(-822,-1596),new(139,-1500),new(584,-1492),
        new(-495,-1838),new(473,-1780),new(-358,-1517),new(-143,-1870)
    };
    internal static readonly string[] SiteNames={
        "Cinder overlook","Ice observatory","Black Orchard","Windharps","Ivory gate",
        "Storm lantern","Pale Choir","The Weighhouse","Starfall Eyrie"
    };
    internal static readonly Vector2[] Approaches={
        new(-119,-824),new(264,-1067),new(-845,-1650),new(145,-1538),new(560,-1505),
        new(-488,-1853),new(446,-1822),new(-358,-1500),new(-127,-1829)
    };
    static readonly float[] ledges={65.6f,71.7f,121,72,75,164.7f,161,87,202};
    static readonly float[] shoulders={64.4f,71.7f,115.7f,66.7f,73,164.3f,155.7f,86.3f,196.7f};
    static readonly float[] widths={13,14,14,15,15,12,15,12,13};
    static readonly float[] skyline={29,35,26,37,42,46,36,25,49};
    internal static readonly Vector2[][] Circuits=MakeCircuits();

    internal static float Facing(int id)
    {
        var d=Approaches[id]-Landmarks[id];
        return Atan2(d.x,d.y)*Rad2Deg;
    }
    internal static Vector3 SitePoint(int id,float x=0,float y=0,float z=0)
    {
        return new Vector3(Landmarks[id].x,ledges[id],Landmarks[id].y)+
            Quaternion.Euler(0,Facing(id),0)*new Vector3(x,y,z);
    }
    internal static readonly string[] SecretDoors={"Winter lens","Charcoal shutter","Wind lock","Choir partition"};
    internal static readonly Vector3[] Secrets={
        SitePoint(1,0,0,-8.6f),SitePoint(2,0,0,-8),SitePoint(3,0,0,-9),SitePoint(6,0,0,-10)
    };
    internal static readonly Vector3[] SecretApproaches={
        SitePoint(1,0,0,-3.6f),SitePoint(2,0,0,-3),SitePoint(3,0,0,-4),SitePoint(6,0,0,-5)
    };
    // Grade a short spur to each threshold. Only the uphill side is
    // terraced. Keep the through road unmodified, including its corners.
    internal static float Ledges(int x,int z,float h,float road)
    {
        if(road<1.6f || z> -762 || z< -1950 || z> -1385 && Abs(x)>319)return h;
        for(int i=0;i<Landmarks.Length;i++)
        {
            Vector2 p=Landmarks[i];
            if(Abs(x-p.x)>87 || Abs(z-p.y)>87)continue;
            Vector2 d=new(x-p.x,z-p.y);
            if(d.sqrMagnitude>75*75)continue;
            float radius=widths[i],height=ledges[i];
            // Cut a long, uneven shoulder out of the high ridges. Snow
            // catches in the smaller folds and on the exposed ledges.
            float rise=Blend(6,52,Abs(h-height));
            float fault=PerlinNoise(.035f*x+87,.032f*z+83)-.5f;
            float reach=radius+24+rise*(25+fault*17);
            float dist=d.magnitude;
            // Keep the built footprint and its short ramp level, but give
            // the ends of the shelf room to meet the grade of the main road.
            float apron=Blend(radius+.5f,radius+7,dist);
            float level=Blend(reach,radius,dist)*Blend(1.7f+2*apron,5.4f+5.3f*apron,road);
            h=Lerp(h,height,level);
            if(level>.01f && level<.99f && rise>0)
            {
                float rib=PerlinNoise(.119f*x+76,.076f*z+21)-.5f;
                float seam=Sin(h*.23f+.082f*x-.056f*z+fault*3);
                h+=rise*Blend(7,18,road)*4*level*(1-level)*(17*rib+2.7f*seam);
            }
            Vector2 approach=Approaches[i]-p;
            float distance=approach.magnitude;
            float t=Clamp01(Vector2.Dot(d,approach)/approach.sqrMagnitude);
            float lateral=(d-approach*t).magnitude;
            float path=Blend(12.5f,3.7f,lateral)*Blend(1.6f,4.6f,road);
            float grade=Blend(2.84f,Max(5.9f,distance-radius),(1-t)*distance);
            h=Lerp(h,Lerp(shoulders[i],height,grade),path);
        }
        return h;
    }

    internal static Vector3 Vista(int index)=>SitePoint(index,0,skyline[index]*.48f);
    internal static Vector3 Sight(int index)
    {
        var target=Vista(index);
        float distance=Max(30,skyline[index]*1.15f);
        float best=float.MaxValue;
        Vector3 eye=default;
        foreach(float turn in new[]{.32f,-.37f,.12f,.6f,-.58f,0,.91f,-1.05f,1.31f,-1.42f})
        {
            var test=SitePoint(index,Sin(turn)*distance,skyline[index]*.39f,Cos(turn)*distance);
            for(int step=2;step<=20;step++)
            {
                float t=step*.05f;
                var p=Vector3.Lerp(target,test,t);
                test.y=Max(test.y,target.y+(Marches.Height(p.x,p.z)+3-target.y)/t);
            }
            float score=test.y+4*Abs(Abs(turn)-(index==4?0:.32f));
            if(score<best){best=score;eye=test;}
        }
        return eye;
    }
    internal static IEnumerable<string> Spires(Breakables props,Transform parent)
    {
        int start=props.buildings.Count;
        var works=new Highworks(props,parent);
        var watch=new System.Diagnostics.Stopwatch();
        for(int i=0;i<Landmarks.Length;i++)
        {
            if(i%3==0)yield return SiteNames[i];
            watch.Start();
            works.Build(i);
            watch.Stop();
        }
        yield return BlueFault.Title;
        watch.Start();
        BlueFault.Build(props,parent);
        watch.Stop();
        yield return HighPass.Haven;
        watch.Start();
        var pass=new HighPass(props,parent);
        pass.Refuge();
        pass.Convoy();
        watch.Stop();
        yield return KiteStair.Title;
        watch.Start();
        KiteStair.Populate(props,parent);
        watch.Stop();
        Debug.Log($"Southern landmarks built {props.buildings.Count-start} sections in {watch.ElapsedMilliseconds} ms");
    }
}
