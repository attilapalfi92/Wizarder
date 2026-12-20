using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class MeshCut
{
    sealed partial class Carver
    {
        // A cut through a window, an arch or an earlier hole may have
        // nested contours. Closing each ring with its own centre fills
        // the empty space and leaves a hidden collision wall.
        struct Joint
        {
            internal Vector3 at;
            internal int head,step,net;
        }
        struct Link
        {
            internal int a,b,prevA,prevB;
            internal bool used;
            internal int Other(int i)=>a==i?b:a;
            internal int Previous(int i)=>a==i?prevA:prevB;
        }
        struct Outline
        {
            internal int first,count,owner;
            internal float signed;
            internal bool fan;
            internal Bounds bounds;
        }
        readonly Dictionary<Vector3Int,int> jointMap=new(512);
        readonly List<Joint> joints=new();
        readonly List<Link> links=new();
        readonly List<int> cluster=new();
        readonly List<Vector3> loop=new(),profile=new();
        readonly List<Outline> shapes=new();
        Vertex fill;
        Vector3 across,vertical;

        void BeginSection()
        {
            jointMap.Clear();joints.Clear();links.Clear();
            shapes.Clear();profile.Clear();
        }
        int JointAt(Vector3 p)
        {
            var key=Vector3Int.RoundToInt(p*5000);
            if(jointMap.TryGetValue(key,out int i))return i;
            i=joints.Count;
            joints.Add(new Joint{at=p,head=-1});
            jointMap.Add(key,i);
            return i;
        }
        void Seam(Vector3 a,Vector3 b)
        {
            int j=JointAt(a),k=JointAt(b);
            if(j==k)return;
            var u=joints[j];var v=joints[k];
            links.Add(new Link{a=j,b=k,prevA=u.head,prevB=v.head});
            u.head=v.head=links.Count-1;
            u.net++;v.net--;
            joints[j]=u;joints[k]=v;
        }
        int Corner(Vector3 p)
        {
            fill.p=p;
            return next.Add(fill);
        }
        float Area(Vector3 a,Vector3 b,Vector3 c)=>
            Vector3.Dot(fill.n,Vector3.Cross(b-a,c-a));
        void Cap(Vector3 a,Vector3 b,Vector3 c)
        {
            float area=Area(a,b,c);
            if(Abs(area)<1e-10f)return;
            if(area<0)(b,c)=(c,b);
            next.Triangle(Corner(a),Corner(b),Corner(c),Face.Inside);
        }
        static bool Redundant(Vector3 a,Vector3 b,Vector3 c)
        {
            var u=b-a;var v=c-b;
            return Vector3.Dot(u,v)>=0 && Vector3.Cross(u,v).sqrMagnitude<1e-10f*(c-a).sqrMagnitude;
        }
        // Two contours can meet at a corner or share an exact edge.
        // Walk directed edges until the first repeated joint, close
        // just that loop and continue with any unfinished prefix.
        int Following(int pin)
        {
            int reverse=-1;
            for(int i=joints[pin].head;i>=0;i=links[i].Previous(pin))
            {
                var edge=links[i];
                if(edge.used)continue;
                if(edge.a==pin)return i;
                reverse=i;
            }
            return reverse;
        }
        void Collect(int index)
        {
            cluster.Clear();
            int pin=links[index].a;
            while(index>=0)
            {
                var node=joints[pin];
                node.step=cluster.Count+1;
                joints[pin]=node;
                cluster.Add(pin);
                var edge=links[index];
                edge.used=true;
                links[index]=edge;
                pin=edge.Other(pin);
                int first=joints[pin].step-1;
                if(first>=0)
                {
                    Loop(first);
                    if(cluster.Count==0)return;
                }
                index=Following(pin);
            }
            // A decorative sheet has an open seam. Join its own ends
            // rather than extending a span to a separate piece.
            cluster.Add(pin);
            Loop(0);
        }
        void Loop(int start)
        {
            loop.Clear();
            for(int i=start;i<cluster.Count;i++)
            {
                int pin=cluster[i];
                var node=joints[pin];
                node.step=0;
                joints[pin]=node;
                var p=node.at;
                while(loop.Count>1 && Redundant(loop[^2],loop[^1],p))loop.RemoveAt(loop.Count-1);
                loop.Add(p);
            }
            cluster.RemoveRange(start,cluster.Count-start);
            while(loop.Count>2 && Redundant(loop[^2],loop[^1],loop[0]))loop.RemoveAt(loop.Count-1);
            while(loop.Count>2 && Redundant(loop[^1],loop[0],loop[1]))loop.RemoveAt(0);
            if(loop.Count<3)return;
            var contour=new Outline{first=profile.Count,count=loop.Count,owner=-1,
                bounds=new Bounds(loop[0],Vector3.zero)};
            float low=0,high=0;
            for(int i=0;i<loop.Count;i++)
            {
                var a=loop[i];var b=loop[(i+1)%loop.Count];
                var section=Area(loop[0],a,b);
                low=Min(section,low);high=Max(section,high);
                contour.bounds.Encapsulate(a);
                contour.signed+=section;
                profile.Add(a);
            }
            // Verify the fan itself. Consecutive nearly coincident vertices
            // can hide a concave turn when checking adjacent edges alone.
            contour.fan=low>=-1e-7f || high<=1e-7f;
            contour.bounds.Expand(.0005f);
            shapes.Add(contour);
        }
        bool Contains(Outline shape,Vector3 p)
        {
            if(!shape.bounds.Contains(p))return false;
            bool inside=false;
            int first=shape.first,last=first+shape.count;
            var a=profile[last-1]-p;
            for(int i=first;i<last;i++)
            {
                var b=profile[i]-p;
                float lo=Vector3.Dot(a,vertical),hi=Vector3.Dot(b,vertical);
                if((lo>0)!=(hi>0) && Vector3.Dot(a+(b-a)*(lo/(lo-hi)),across)>0)inside=!inside;
                a=b;
            }
            return inside;
        }
        // A line across a previous cut can meet a long edge on one
        // side of a joint and two shorter edges on the other. Repair
        // only unmatched endpoints of opposed direction within 3 mm.
        // Shared corners may have multiple unmatched incoming edges.
        readonly List<int> unmatched=new();
        void JoinGaps()
        {
            unmatched.Clear();
            for(int i=0;i<joints.Count;i++)
                if(joints[i].net!=0)unmatched.Add(i);
            for(int k=0;k+1<unmatched.Count;k++)
            {
                int i=unmatched[k];
                var a=joints[i];
                if(a.net==0)continue;
                int other=-1;
                float distance=.003f*.003f;
                bool end=a.net<0;
                for(int m=k+1;m<unmatched.Count;m++)
                {
                    int j=unmatched[m];
                    var b=joints[j];
                    if(b.net==0 || (b.net<0)==end)continue;
                    float d=(a.at-b.at).sqrMagnitude;
                    if(d<distance){distance=d;other=j;}
                }
                if(other<0)continue;
                if(end)Seam(a.at,joints[other].at);
                else Seam(joints[other].at,a.at);
                if(joints[i].net!=0)k--;
            }
        }
        void CloseSection(Vector3 normal,float tag,Color core)
        {
            if(links.Count==0)return;
            JoinGaps();
            fill=new Vertex{n=normal,color=core,tag=new(tag,0)};
            across=Vector3.Cross(normal,Abs(normal.y)<.74f?Vector3.up:Vector3.right).normalized;
            vertical=Vector3.Cross(normal,across);
            for(int i=0;i<links.Count;i++)if(!links[i].used)Collect(i);
            int holes=0;
            // Preserve independent overlapping volumes (trim, masonry,
            // timber). Only a reversed interior contour opens a hole.
            for(int i=0;i<shapes.Count;i++)
            {
                var inner=shapes[i];
                if(inner.signed>=0)continue;
                float limit=float.PositiveInfinity;
                for(int j=0;j<shapes.Count;j++)
                {
                    var candidate=shapes[j];
                    if(candidate.signed<=-inner.signed || candidate.signed>=limit ||
                        (!Contains(candidate,profile[inner.first]) &&
                         !Contains(candidate,profile[inner.first+inner.count/2])))continue;
                    inner.owner=j;
                    limit=candidate.signed;
                }
                if(inner.owner<0)continue;
                holes++;
                shapes[i]=inner;
            }
            for(int i=0;i<shapes.Count;i++)
            {
                var shell=shapes[i];
                if(shell.owner>=0)continue;
                bool perforated=false;
                if(holes!=0)for(int j=0;j<shapes.Count;j++)
                    if(shapes[j].owner==i){perforated=true;break;}
                if(!perforated && shell.fan)
                {
                    int first=shell.first;
                    for(int j=2;j<shell.count;j++)Cap(profile[first],profile[first+j-1],profile[first+j]);
                }
                else SweepOutline(i,perforated);
            }
        }

        struct Edge
        {
            internal Vector3 a,b;
            internal float start,end,x,slope,position;
            internal Vector3 At(float y)=>Vector3.LerpUnclamped(a,b,(y-start)/(end-start));
        }
        readonly List<Edge> sides=new(),active=new();
        readonly List<float> heights=new();
        void AddLoop(Outline shape,Vector3 centre)
        {
            int start=shape.first,end=start+shape.count;
            var p=profile[end-1];
            for(int i=start;i<end;i++)
            {
                var a=p;var b=p=profile[i];
                float lo=Vector3.Dot(a-centre,vertical),hi=Vector3.Dot(b-centre,vertical);
                if(lo==hi)continue;
                if(lo>hi){(lo,hi)=(hi,lo);(a,b)=(b,a);}
                heights.Add(lo);heights.Add(hi);
                sides.Add(new Edge{a=a,b=b,start=lo,end=hi,x=Vector3.Dot(a-centre,across),
                    slope=Vector3.Dot(b-a,across)/(hi-lo)});
            }
        }
        void SweepOutline(int index,bool holes)
        {
            // Between consecutive vertex heights the order of a simple
            // contour's edges cannot change. Adjacent pairs bound solid
            // trapezoids, even for a deep concavity or a through passage.
            sides.Clear();active.Clear();heights.Clear();
            var shell=shapes[index];
            var origin=profile[shell.first];
            AddLoop(shell,origin);
            if(holes)foreach(var inner in shapes)if(inner.owner==index)AddLoop(inner,origin);
            heights.Sort();
            sides.Sort((a,b)=>a.start.CompareTo(b.start));
            int head=0;
            for(int row=1;row<heights.Count;row++)
            {
                float low=heights[row-1],high=heights[row];
                if(high-low<.0000001f)continue;
                float mid=(low+high)*.5f;
                while(head<sides.Count && sides[head].start<=low)active.Add(sides[head++]);
                int size=0;
                for(int k=0;k<active.Count;k++)
                {
                    var line=active[k];
                    if(line.end<=low)continue;
                    line.position=line.x+(mid-line.start)*line.slope;
                    int pos=size++;
                    while(pos>0 && active[pos-1].position>line.position)
                    {
                        active[pos]=active[pos-1];
                        pos--;
                    }
                    active[pos]=line;
                }
                if(size<active.Count)active.RemoveRange(size,active.Count-size);
                for(int k=1;k<size;k+=2)
                {
                    var a=active[k-1];var b=active[k];
                    var p=a.At(low);var q=b.At(low);
                    var r=b.At(high);var s=a.At(high);
                    Cap(p,q,r);Cap(p,r,s);
                }
            }
        }
    }
}
