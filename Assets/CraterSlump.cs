using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    internal static int EarthRevision {get;private set;}
    // The support and grass systems need the exact fringe of the change
    // before any heights move. Prepare a cut in one scratch patch, then
    // publish it synchronously once those contact samples are recorded.
    internal sealed class SoilCut
    {
        // Max blast radius 8.75 m, plus 4.8 m excavation at 0.67 m/m.
        // Measure in metres even if part of this patch uses the outer grid.
        const int Half=17,Width=2*Half+1;
        const float Grade=.67f;
        struct Site
        {
            internal float original,ground,limit,target;
            internal bool loaded,changed;
        }
        readonly Site[] patch=new Site[Width*Width];
        readonly List<int> moved=new(384);
        readonly List<(int x,int z,float start,float depth)> struck=new(256);
        static readonly (int x,int z,float rise)[] bank=Bank();
        int left,bottom;
        internal float radius,reach;
        internal bool Empty=>moved.Count==0;
        static (int,int,float)[] Bank()
        {
            var offsets=new List<(int,int,float)>();
            int range=FloorToInt(4.8f/Grade);
            for(int z=-range;z<=range;z++)
            for(int x=-range;x<=range;x++)
            {
                float rise=Grade*Sqrt(x*x+z*z);
                if(rise>0 && rise<4.8f)offsets.Add((x,z,rise));
            }
            offsets.Sort((a,b)=>a.Item3.CompareTo(b.Item3));
            return offsets.ToArray();
        }

        // At a join the odd midpoint is derived from its two neighbours.
        // It cannot be displaced independently on the fine side.
        static bool Vertex(int x,int z)=>x>=West+2 && x<=East-2 && z>=South+2 && z<=North-2 &&
            (((x|z)&1)==0 || Abs(x)<CoreEast && z>CoreSouth);
        int Slot(int x,int z)=>x-left+Width*(z-bottom);
        ref Site ReadSite(int x,int z)
        {
            ref var site=ref patch[Slot(x,z)];
            if(site.loaded)return ref site;
            site.loaded=true;
            site.ground=site.target=Height(x,z);
            if(!originalSoil.TryGetValue(SoilKey(x,z),out float start))start=site.ground;
            site.original=start;
            float limit=x>CoreEast?Eastreach.ExcavationFloor(x,z,start):Glassmere.ExcavationFloor(x,z,start);
            if(InFen(x,z) && start<=Waterline+2)limit=Max(limit,Min(start,Waterline-1.28f));
            site.limit=limit;
            return ref site;
        }
        void Lower(int x,int z,ref Site site,float to)
        {
            if(to>=site.target)return;
            if(!site.changed)
            {
                site.changed=true;
                moved.Add(Slot(x,z));
            }
            site.target=to;
        }

        // An unstruck ledge can sit between two samples at the same
        // altitude. Test the original terrain along this short run so
        // material cannot slump across a cliff, road cutting or rampart.
        bool CrossesLedge(int x,int z,float h,int dx,int dz,float end)
        {
            int count=Max(Abs(dx),Abs(dz));
            if(count<2)return false;
            int oldX=x,oldZ=z;
            for(int k=1;k<=count;k++)
            {
                int u=x+(dx*k+(dx<0?-count:count)/2)/count;
                int v=z+(dz*k+(dz<0?-count:count)/2)/count;
                float next=end;
                if(k<count)
                {
                    if(Vertex(u,v))next=ReadSite(u,v).original;
                    else
                    {
                        // Every missing metre on the coarse side is a
                        // midpoint, including its southwest–northeast edge.
                        int a=u&1,b=v&1;
                        next=(ReadSite(u-a,v-b).original+ReadSite(u+a,v+b).original)*.5f;
                    }
                }
                if(Abs(next-h)>(u!=oldX && v!=oldZ?1.24f:.88f))return true;
                oldX=u;oldZ=v;h=next;
            }
            return false;
        }

        internal SoilCut Survey(Vector3 p,float size,float depth)
        {
            left=FloorToInt(p.x)-Half;
            bottom=FloorToInt(p.z)-Half;
            radius=reach=size;
            moved.Clear();struck.Clear();
            System.Array.Clear(patch,0,patch.Length);
            bool repeated=false;
            for(int z=FloorToInt(p.z-size);z<=CeilToInt(p.z+size);z++)
            for(int x=FloorToInt(p.x-size);x<=CeilToInt(p.x+size);x++)
            {
                if(!Vertex(x,z))continue;
                float dx=x-p.x,dz=z-p.z;
                float r=Sqrt(dx*dx+dz*dz)/size;
                if(r>=1)continue;
                ref var site=ref ReadSite(x,z);
                float wall=Blend(1,.12f,r);
                float groove=.91f+.18f*PerlinNoise(x*.7f,z*.8f);
                float to=Max(site.limit,site.ground-depth*wall*groove);
                if(to>=site.ground)continue;
                Lower(x,z,ref site,to);
                if(site.original-site.ground>.002f)repeated=true;
                struck.Add((x,z,site.original,site.original-to));
            }
            if(!repeated)return this;

            // A single impact keeps the sculpted bowl. When shots stack,
            // let unsupported soil slide into the gap. Bound the gradient
            // of *lost thickness*, so the original hillside is retained.
            // Only this shot's cuts seed cones. Never fill, relay a cut
            // indefinitely, or carry the blast onto a separate cliff face.
            float farthest=size*size;
            foreach(var seed in struck)
            foreach(var offset in bank)
            {
                if(offset.rise>=seed.depth)break;
                int x=seed.x+offset.x,z=seed.z+offset.z;
                if(!Vertex(x,z))continue;
                ref var site=ref ReadSite(x,z);
                float to=Max(site.limit,site.original-(seed.depth-offset.rise));
                if(to>=site.target-.0001f || Abs(site.original-seed.start)>offset.rise+.14f)continue;
                if(CrossesLedge(seed.x,seed.z,seed.start,offset.x,offset.z,site.original))continue;
                Lower(x,z,ref site,to);
                float dx=x-p.x,dz=z-p.z;
                farthest=Max(farthest,dx*dx+dz*dz);
            }
            reach=Sqrt(farthest);
            return this;
        }

        internal void Apply()
        {
            if(Empty)return;
            EarthRevision++;
            int fromX=int.MaxValue,fromZ=int.MaxValue,toX=int.MinValue,toZ=int.MinValue;
            foreach(int index in moved)
            {
                int x=left+index%Width,z=bottom+index/Width;
                ref var site=ref patch[index];
                originalSoil.TryAdd(SoilKey(x,z),site.original);
                GroundSample(x,z,site.target);
                fromX=Min(fromX,x);toX=Max(toX,x);
                fromZ=Min(fromZ,z);toZ=Max(toZ,z);
            }
            JoinCrater(fromX,fromZ,toX,toZ);
        }
    }
}
