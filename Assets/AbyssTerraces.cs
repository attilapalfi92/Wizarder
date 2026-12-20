using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Abyss
{
    // Trace from the previous footing rather than the top of the world.
    // A gallery may cross another playable floor several storeys down.
    static bool Step(Vector3 from,ref Vector3 p)
    {
        p.y=Hunt.Support(p,from.y);
        float rise=p.y-from.y;
        return rise<=.64f && rise>=-.95f &&
            !Physics.Linecast(from+Up*.54f,p+Up*.54f,1<<11,QueryTriggerInteraction.Ignore);
    }

    // Both the held preview and the actual fissure follow the very same
    // two branches. A severed inner branch loses its outer vent as well.
    static int Fissure(Vector3 start,Vector3 forward,Vector3[] vents)
    {
        var side=Vector3.Cross(Up,forward);
        vents[0]=start;
        int mask=1;
        for(int i=1;i<vents.Length;i++)
        {
            int source=Max(0,i-2);
            if((mask&(1<<source))==0)continue;
            float branch=(i+1)/2;
            var end=start+side*(branch*(i%2==0?2.65f:-2.65f))+forward*(branch*branch*.96f);
            var step=Flat(end-vents[source]);
            int count=CeilToInt(step.magnitude*2);
            step/=count;
            var p=vents[source];
            for(int k=1;k<=count;k++)
            {
                var next=p+step;
                if(!Step(p,ref next))break;
                p=next;
                if(k==count)
                {
                    mask|=1<<i;
                    vents[i]=p;
                }
            }
        }
        return mask;
    }
    readonly Vector3[] previewVents=new Vector3[5];
    readonly TideLane previewTide=new();

    // Sample one narrow strip at release, before the cast can tear it up.
    // The pressure front, lifted bodies and all 274 glints reuse the strip.
    sealed class TideLane
    {
        const int Rows=53,Side=4,Width=Side*2+1;
        const float Along=.5f,Across=3.46f/Side;
        readonly float[] surface=new float[Rows*Width];
        int last;
        Vector3 origin,dir,axis;
        internal float Length=>last*Along;
        internal void Trace(Vector3 feet,Vector3 forward,bool preview=false)
        {
            origin=feet;dir=forward;axis=Vector3.Cross(Up,forward);
            origin.y=Hunt.Support(feet,feet.y);
            var p=origin;
            int rows=preview?6:Rows;
            for(int i=0;i<rows;i++)
            {
                if(i>0)
                {
                    var next=origin+dir*(i*Along);
                    if(!Step(p,ref next))break;
                    p=next;
                }
                last=i;
                int center=i*Width+Side;
                surface[center]=p.y;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var q=p;
                    bool connected=true;
                    for(int j=1;j<=Side;j++)
                    {
                        var next=p+axis*(j*sign*Across);
                        connected=connected && Step(q,ref next);
                        surface[center+sign*j]=connected?next.y:float.NaN;
                        q=next;
                    }
                }
            }
        }
        float Height(int row,float offset)
        {
            int i=FloorToInt(offset);
            float f=offset-i;
            int a=row*Width+i;
            return f<.0001f?surface[a]:Lerp(surface[a],surface[a+1],f);
        }
        internal bool Point(float depth,float across,out Vector3 p)
        {
            p=origin+dir*depth+axis*across;
            if(depth>Length || depth<0 || Abs(across)>Side*Across)return false;
            float f=depth/Along,x=Clamp(Side+across/Across,0,Width-1);
            int i=FloorToInt(f);
            float a=Height(i,x);
            p.y=i==last || f==i?a:Lerp(a,Height(i+1,x),f-i);
            return !float.IsNaN(p.y);
        }
        internal Vector3 At(float depth)
        {
            Point(Min(depth,Length),0,out var p);
            return p;
        }
        internal bool Reaches(Vector3 centre,float front)
        {
            var diff=centre-origin;
            float depth=Vector3.Dot(dir,diff);
            if(depth>front+.5f || !Point(Min(depth,front),Vector3.Dot(axis,diff),out var p))return false;
            float h=centre.y-p.y;
            return h>=-.44f && h<=5.6f &&
                !Physics.Linecast(p+Up*.39f,centre,1<<11,QueryTriggerInteraction.Ignore);
        }
    }
}
