using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    // Keep the original metre grid in Orra. The outer basins use a
    // two-metre lattice with the same diagonal as the physical triangles.
    const int Pitch=2,OuterCount=Span/Pitch+1;
    internal static readonly Vector2[][] Passes={
        new Vector2[]{new(-238,-140),new(-260,-158),new(-291,-163),new(-317,-149),new(-336,-148)},
        new Vector2[]{new(-219,-399),new(-249,-412),new(-272,-390),new(-305,-383),new(-336,-390)},
        new Vector2[]{new(-255,-491),new(-276,-511),new(-298,-519),new(-336,-508)},
        new Vector2[]{new(222,-133),new(255,-153),new(294,-130),new(336,-142)},
        new Vector2[]{new(188,-389),new(217,-378),new(236,-393),new(250,-404),new(275,-387),new(299,-369),new(336,-376)},
        new Vector2[]{new(244,-515),new(265,-541),new(296,-548),new(336,-526)},
        new Vector2[]{new(-12,-610),new(-61,-601),new(-109,-637),new(-156,-680)},
        new Vector2[]{new(4,-562),new(47,-573),new(114,-614),new(126,-651),new(164,-680)}
    };
    static readonly float[] PassHeights={4,14,38,5,16,42,72,80};

    static void OpenPasses(float[] heights,float[] distances)
    {
        // The branch starts at an existing junction. Interpolate along
        // distance travelled to avoid a lip at the old boundary.
        for(int i=0;i<Passes.Length;i++)
        {
            var way=Passes[i];
            int first=Index((int)way[0].x,(int)way[0].y);
            float start=heights[first],length=0;
            for(int j=1;j<way.Length;j++)length+=Vector2.Distance(way[j],way[j-1]);
            float walked=0;
            for(int j=1;j<way.Length;j++)
            {
                var a=way[j-1];var b=way[j];var d=b-a;
                float segment=d.magnitude;
                float inv=1/d.sqrMagnitude;
                for(int z=Max((int)CoreSouth,(int)Min(a.y,b.y)-19);z<=Min(North,Max(a.y,b.y)+19);z++)
                for(int x=Max((int)CoreWest,(int)Min(a.x,b.x)-19);x<=Min(CoreEast,Max(a.x,b.x)+19);x++)
                {
                    float t=Clamp01(((x-a.x)*d.x+(z-a.y)*d.y)*inv);
                    float dx=x-a.x-t*d.x,dz=z-a.y-t*d.y;
                    float r=Sqrt(dx*dx+dz*dz);
                    if(r>19)continue;
                    int id=Index(x,z);
                    float s=walked+segment*t;
                    distances[id]=Min(distances[id],r);
                    float grade=Lerp(start,PassHeights[i],Blend(i==6?23:0,length,s));
                    float weight=Blend(19,5,r)*Blend(0,12,s);
                    heights[id]=Lerp(heights[id],grade+.11f*(PerlinNoise(.17f*x,.19f*z)-.5f),weight);
                }
                walked+=segment;
            }
        }
        // One linear edge on either side of each join. The midpoints on
        // the finer mesh lie on the coarse edge, avoiding T-junction gaps.
        for(int z=(int)CoreSouth+1;z<North;z+=2)
            foreach(int x in new[]{(int)CoreWest,(int)CoreEast})
                heights[Index(x,z)]=(heights[Index(x,z-1)]+heights[Index(x,z+1)])*.5f;
        for(int x=(int)CoreWest+1;x<CoreEast;x+=2)
            heights[Index(x,(int)CoreSouth)]=(heights[Index(x-1,(int)CoreSouth)]+heights[Index(x+1,(int)CoreSouth)])*.5f;
    }

    static int FarIndex(int x,int z)=>(z-(int)South)/Pitch*OuterCount+(x-(int)West)/Pitch;
    static class Frontier
    {
        internal static readonly float[] y=new float[OuterCount*OuterCount],road=new float[OuterCount*OuterCount];
        static Frontier()
        {
            System.Array.Fill(road,32*32);
            var grade=new float[y.Length];
            var weight=new float[y.Length];
            // Rasterise roads only within their verge. At a bend, blend
            // the grades of the two shoulders, retaining the centre line.
            void Paint(Vector2 p,Vector2 q,float h,float k,bool raised)
            {
                var d=q-p;
                if(d.sqrMagnitude<.01f)return;
                float inv=1/d.sqrMagnitude;
                int u=Max((int)West,FloorToInt(Min(p.x,q.x)-32)&~1);
                int v=Max((int)South,FloorToInt(Min(p.y,q.y)-32)&~1);
                int right=Min((int)East,CeilToInt(Max(p.x,q.x)+32));
                int end=Min((int)North,CeilToInt(Max(p.y,q.y)+32));
                for(int z=v;z<=end;z+=Pitch)
                for(int x=u;x<=right;x+=Pitch)
                {
                    float t=Clamp01(((x-p.x)*d.x+(z-p.y)*d.y)*inv);
                    float dx=x-p.x-d.x*t,dz=z-p.y-d.y*t;
                    float dist=dx*dx+dz*dz;
                    if(dist>1024)continue;
                    int id=FarIndex(x,z);
                    road[id]=Min(road[id],dist);
                    if(!raised)continue;
                    float w=1/(1+dist);w*=w;
                    grade[id]+=Lerp(h,k,t)*w;
                    weight[id]+=w;
                }
            }
            foreach(var network in new[]{Westreach.Trails,Eastreach.Trails})
            foreach(var line in network)
                for(int j=1;j<line.Length;j++)Paint(line[j-1],line[j],0,0,false);
            foreach(var way in FarSouth.Roads)
                for(int j=1;j<way.Length;j++)
                {
                    var a=way[j-1];var b=way[j];
                    Paint(new(a.x,a.z),new(b.x,b.z),a.y,b.y,true);
                }
            for(int z=(int)South;z<=North;z+=Pitch)
            for(int x=(int)West;x<=East;x+=Pitch)
            {
                int id=FarIndex(x,z);
                if(InCourtlands(x,z))
                {
                    int source=Index(x,z);
                    y[id]=Relief.y[source];road[id]=Relief.road[source];continue;
                }
                float lane=road[id]=Sqrt(road[id]);
                float h;
                if(z>=CoreSouth && Abs(x)>CoreEast)
                    h=x<0?Westreach.Elevation(x,z,lane):Eastreach.Elevation(x,z,lane);
                else
                {
                    h=FarSouth.Height(x,z,lane);
                    if(z>=-1392 && Abs(x)>CoreEast-40)
                    {
                        float outer=Blend(CoreEast-40,CoreEast+8,Abs(x))*Blend(-1392,-1344,z);
                        float side=x<0?Westreach.Elevation(x,z,lane):Eastreach.Elevation(x,z,lane);
                        h=Lerp(h,side,outer);
                    }
                    if(weight[id]>0)
                    {
                        float mask=Blend(31,6,lane)*Min(1,weight[id]*140000);
                        h=Lerp(h,grade[id]/weight[id]+.15f*(PerlinNoise(.092f*x,.098f*z)-.5f),mask);
                    }
                }
                // The original shoulders gradually give way to the next
                // drainage basin. Connected lanes meet at their shared knot.
                float dx=Max(0,Abs(x)-CoreEast),dz=Max(0,CoreSouth-z);
                float distance=Max(dx,dz);
                if(distance<31)
                {
                    float old=Read(Relief.y,x,z);
                    float t=Blend(0,Lerp(29,9,Blend(12,3,lane)),distance);
                    h=Lerp(old,h,t);
                }
                y[id]=h;
            }
            foreach(var p in FarSouth.Fires)
            {
                int cx=(int)p.x&~1,cz=(int)p.y&~1;
                float baseline=y[FarIndex(cx,cz)];
                for(int z=cz-22;z<=cz+22;z+=Pitch)
                for(int x=cx-22;x<=cx+22;x+=Pitch)
                {
                    int id=FarIndex(x,z);
                    float radius=new Vector2(x-p.x,z-p.y).magnitude;
                    y[id]=Lerp(baseline,y[id],Blend(5.5f,20,radius));
                    road[id]=Min(road[id],radius*.69f);
                }
            }
        }
    }

    static float FarRead(float[] values,float x,float z)
    {
        float u=Clamp((x-West)/Pitch,0,OuterCount-1),v=Clamp((z-South)/Pitch,0,OuterCount-1);
        int ix=Min((int)u,OuterCount-2),iz=Min((int)v,OuterCount-2);
        int i=iz*OuterCount+ix;
        u-=ix;v-=iz;
        return u>=v ? values[i]*(1-u)+values[i+1]*(u-v)+values[i+OuterCount+1]*v :
            values[i]*(1-v)+values[i+OuterCount]*(v-u)+values[i+OuterCount+1]*u;
    }
    internal static IEnumerable<Vector2[]> AllTrails()
    {
        foreach(var group in new[]{Trails,Passes,Westreach.Trails,Eastreach.Trails})
            foreach(var route in group)yield return route;
        foreach(var route in FarSouth.Roads)
        {
            var points=new Vector2[route.Length];
            for(int i=0;i<route.Length;i++)points[i]=new(route[i].x,route[i].z);
            yield return points;
        }
    }
}
