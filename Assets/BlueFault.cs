using UnityEngine;
using static UnityEngine.Mathf;

// Two forks on either side of the glacier. Keep the floor, openings,
// blue ice and survey on one bearing, with x increasing towards the spine.
internal static partial class BlueFault
{
    internal const float Z=-1678,Floor=122,StarX=-232;
    internal const string Title="The Blue Fault";
    internal static readonly Vector2 West=new(-331,-1701),East=new(-107,-1682);
    internal static readonly Vector2 Mouth=new(-292,-1678);
    internal static readonly Vector2[] Low={
        West,new(-309,-1688),Mouth,new(-273,-1678),new(-256,-1678),new(-245,-1681),
        new(-233,-1682),new(-217,-1681),new(-202,-1678),new(-185,-1677),new(-164,-1678),
        new(-146,-1678),new(-127,-1680),East
    };
    internal static readonly Vector2[] High={
        West,new(-309,-1688),Mouth,new(-283,-1668),new(-278,-1664),new(-268,-1664),
        new(-249,-1664),new(-232,-1664),new(-210,-1664),new(-192,-1664),
        new(-175,-1664),new(-164,-1664),new(-154,-1672),new(-146,-1678),new(-127,-1680),East
    };
    static float Track(Vector2[] line,Vector2 point,float limit)
    {
        float best=limit*limit;
        for(int i=1;i<line.Length;i++)
        {
            Vector2 a=line[i-1],d=line[i]-a;
            float t=Clamp01(Vector2.Dot(point-a,d)/d.sqrMagnitude);
            best=Min(best,(point-a-t*d).sqrMagnitude);
        }
        return Sqrt(best);
    }
    internal static Vector3 Here(float x,float y,float inward)=>new(x,Floor+y,Z+inward);
    static float Rise(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
    static float Hat(float start,float up,float down,float end,float x)=>Rise(start,up,x)*Rise(end,down,x);
    internal static float Inlet(float x)=>x< -292?Lerp(-23,0,InverseLerp(-331,-292,x)):
        x> -146?Lerp(0,-4,InverseLerp(-146,-107,x)):0;
    internal static float Grade(float x)=>x< -292?Lerp(134,Floor,InverseLerp(-331,-292,x)):
        x> -146?Lerp(Floor,127,InverseLerp(-146,-107,x)):Floor;
    internal static float Width(float x)=>6.6f+.52f*Sin(.141f*x)+.69f*Sin(.269f*x+2)+
        3.24f*Hat(-262,-243,-217,-200,x);
    internal static float StarBay(float x)=>Hat(-249,-240,-224,-215,x);
    internal static float RiseAt(float x)=>Hat(-288,-254,-178,-147,x);
    internal static float Shelf(float x)=>Hat(-293,-278,-164,-146,x);
    internal static bool Inside(float x,float z,float pad=0)
    {
        if(x<West.x-pad || x>East.x+pad || Abs(z-Z)>46+pad)return false;
        float v=z-Z-Inlet(x);
        return Abs(v)<pad+12+9*Shelf(x)+9*StarBay(x);
    }

    // Both roads are cut into the terrain. The upper one climbs a
    // natural shelf, keeping a way out when ice falls across the trough.
    // The southern recess holds the reliquary below an overhanging fin.
    internal static float Cut(int x,int z,float h,ref float road)
    {
        float v=z-Z-Inlet(x);
        float upper=Shelf(x);
        float bend=Hat(-305,-272,-159,-138,x);
        float width=Lerp(5.38f,Width(x),bend);
        float eddy=1.16f*Sin(.132f*x+.37f*v)+.49f*Cos(.31f*x-.519f*v);
        float apron=width+StarBay(x)*12.24f+eddy*.76f;
        float north=Lerp(5.28f,17.62f,upper)+.63f*eddy;
        float bank=v<0?-v-apron:v-north;
        float meet=Hat(-331,-320,-119,-107,x);
        float main=Grade(x)+.057f*Sin(.17f*x+v*.29f)+.069f*Cos(.23f*x-.14f*v);
        float rise=RiseAt(x);
        float ledge=rise*(5.83f+.34f*Sin(.22f*x))*Rise(5.67f+.86f*eddy,11.31f+.34f*eddy,v);
        float y=main+ledge;
        // The NE pocket opens onto a hanging valley. Let daylight
        // through a low wall between projecting buttresses here.
        float wall=v>0?Lerp(1,.04f,Hat(-276,-263,-249,-239,x)):1;
        float flank=Rise(-1.12f,8.47f+1.1f*eddy,bank);
        float ridge=Max(h,y+(18+2.43f*eddy)*wall*upper);
        float cut=Lerp(y,ridge,flank);
        cut=Lerp(cut,h,Rise(7.3f,19.2f+2.1f*eddy,bank));
        // Follow both actual lines, including the detour around the armillary.
        // Paint after grading to preserve the surrounding mountain slopes.
        Vector2 p=new(x,z);
        road=Track(High,p,Track(Low,p,road));
        return Lerp(h,cut,meet);
    }
}
