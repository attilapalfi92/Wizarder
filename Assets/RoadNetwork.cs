using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // Only surveyed roads are edges. Sharing an XZ location is not
    // sufficient to connect an arch to the valley running under it.
    sealed class RoadNetwork
    {
        sealed class Junction
        {
            internal Vector3 p;
            internal readonly List<Lane> lanes=new(3);
            internal float cost;
            internal Lane next;
            internal bool done;
        }
        sealed class Lane
        {
            internal Junction a,b;
            internal int closedBy,pass;
            internal bool elevated;
            internal float length;
            internal Junction Other(Junction at)=>a==at?b:a;
        }
        readonly List<Junction> junctions=new(660);
        readonly List<Lane> lanes=new(710);
        internal int Count=>junctions.Count;
        internal RoadNetwork()
        {
            // Exact survey knots only. Do not join near misses across
            // the flanks of a mountain or through a dungeon wall.
            var at=new Dictionary<Vector2,Junction>();
            Junction Node(Vector3 p)
            {
                var spot=new Vector2(p.x,p.z);
                if(!at.TryGetValue(spot,out var node))
                {
                    node=new(){p=p};
                    at[spot]=node;junctions.Add(node);
                }
                return node;
            }
            void Join(Vector3 from,Vector3 to,int closedBy=0,bool elevated=false,int pass=0)
            {
                var a=Node(from);var b=Node(to);
                if(a==b)return;
                foreach(var lane in a.lanes)if(lane.Other(a)==b)return;
                int n=elevated?1:Max(1,CeilToInt(Vector3.Distance(from,to)/4));
                float length=0;
                var prev=from;
                for(int i=1;i<=n;i++)
                {
                    var q=Vector3.Lerp(from,to,i/(float)n);
                    if(i<n)q.y=Marches.Height(q.x,q.z);
                    length+=Vector3.Distance(q,prev);prev=q;
                }
                var edge=new Lane{a=a,b=b,closedBy=closedBy,elevated=elevated,length=length,pass=pass};
                a.lanes.Add(edge);b.lanes.Add(edge);lanes.Add(edge);
            }
            void Chain(Vector2[] path,int pass=0)
            {
                for(int k=1;k<path.Length;k++)
                    Join(OnPath(path[k-1]),OnPath(path[k]),pass:pass);
            }
            var home=Marches.Trails;
            foreach(var line in home)Chain(line);
            Join(OnPath(CampPosition(-1)),OnPath(home[0][0]));
            // The downs are surveyed every four metres. Join the nearest
            // samples where the two transverse lanes cross the axial road.
            for(int line=1;line<=2;line++)
            {
                Vector2 a=default,b=default;
                float closest=float.PositiveInfinity;
                foreach(var x in home[0])foreach(var y in home[line])
                {
                    float gap=(x-y).sqrMagnitude;
                    if(gap>=closest)continue;
                    closest=gap;a=x;b=y;
                }
                Join(OnPath(a),OnPath(b));
            }
            Join(OnPath(home[1][22]),OnPath(CampPosition(0)));
            Join(OnPath(home[3][3]),OnPath(CampPosition(2)));
            Join(OnPath(home[4][3]),OnPath(CampPosition(3)));
            for(int i=0;i<Marches.Passes.Length;i++)Chain(Marches.Passes[i],i+1);
            foreach(var line in Westreach.Trails)Chain(line);
            foreach(var line in Eastreach.Trails)
            {
                // Rubble from the canal can also block the Low Road.
                // The eastern rim and Salt Gardens both stay above it.
                bool low=line==Eastreach.Trails[12];
                for(int i=1;i<line.Length;i++)
                    Join(OnPath(line[i-1]),OnPath(line[i]),low && (i==5 || i==6)?2:0);
            }
            foreach(var line in Cistern.Approaches)
                Chain(System.Array.ConvertAll(line,p=>new Vector2(p.x,p.z)));
            foreach(var line in FarSouth.Roads)
                Chain(System.Array.ConvertAll(line,p=>new Vector2(p.x,p.z)));
            Chain(BlueFault.High);Chain(BlueFault.Low);

            for(int i=0;i<16;i++)Join(Westreach.OnBridge(i/16f),Westreach.OnBridge((i+1)/16f),1,true);
            Join(OnPath(Eastreach.BridgeFrom),OnPath(Eastreach.BridgeTo),2,true);
            Chain(KiteStair.Low);
            var high=KiteRoad(true);
            for(int i=4;i<=high.Length-3;i++)Join(high[i-1],high[i],4,i<=9);
        }

        // The travelling wizard can start anywhere along a leg. Project
        // onto a real grade or the precise deck, never through the ravine.
        Lane Nearest(Vector3 feet,int closed,out Vector3 join)
        {
            float best=float.PositiveInfinity;
            var q=new Vector2(feet.x,feet.z);
            Lane result=null;
            join=default;
            foreach(var lane in lanes)
            {
                if((lane.closedBy&closed)!=0)continue;
                var a=lane.a.p;var b=lane.b.p;
                var p=new Vector2(a.x,a.z);
                var delta=new Vector2(b.x-a.x,b.z-a.z);
                float t=Clamp01(Vector2.Dot(q-p,delta)/delta.sqrMagnitude);
                var flat=p+t*delta;
                if((q-flat).sqrMagnitude>=best)continue;
                var point=lane.elevated?Vector3.Lerp(a,b,t):OnPath(flat);
                float d=(feet-point).sqrMagnitude;
                if(d>=best)continue;
                best=d;result=lane;join=point;
            }
            return result;
        }

        // Dijkstra from the far end. Split the first and last legs
        // conceptually at the traveller's two projections. This also
        // covers a return journey to a point between posts.
        internal Itinerary Find(Vector3 from,Vector3 to,int closed)
        {
            var start=Nearest(from,closed,out var first);
            var end=Nearest(to,closed,out var last);
            if(start==null || end==null)return null;
            foreach(var node in junctions)
            {
                node.cost=float.PositiveInfinity;node.next=null;node.done=false;
            }
            end.a.cost=Vector3.Distance(last,end.a.p);
            end.b.cost=Vector3.Distance(last,end.b.p);
            while(!start.a.done || !start.b.done)
            {
                Junction here=null;
                float best=float.PositiveInfinity;
                foreach(var node in junctions)
                    if(!node.done && node.cost<best){here=node;best=node.cost;}
                if(here==null)break;
                here.done=true;
                foreach(var link in here.lanes)
                {
                    if((link.closedBy&closed)!=0)continue;
                    var next=link.Other(here);
                    float cost=best+link.length;
                    if(next.done || next.cost<=cost)continue;
                    next.cost=cost;next.next=link;
                }
            }
            var path=new List<Vector3>{first};
            var elevated=new List<bool>{false};
            int bridges=0,pass=0;
            void Add(Vector3 point,Lane leg)
            {
                if((path[^1]-point).sqrMagnitude<.0025f)return;
                path.Add(point);elevated.Add(leg.elevated);
                if(leg.elevated)bridges|=leg.closedBy;
                if(leg.pass>0 && pass==0)pass=leg.pass;
            }
            if(start!=end)
            {
                var a=start.a;var b=start.b;
                var node=a.cost+Vector3.Distance(first,a.p)<=b.cost+Vector3.Distance(first,b.p)?a:b;
                if(!node.done)return null;
                Add(node.p,start);
                while(node.next!=null)
                {
                    var link=node.next;
                    node=link.Other(node);
                    Add(node.p,link);
                }
            }
            Add(last,end);
            if(path.Count<2)return null;
            return new(new(path.ToArray(),elevated:elevated.ToArray()),closed,bridges,pass);
        }
    }
    sealed class Itinerary
    {
        internal readonly ApproachRoad road;
        internal readonly int closed,bridges,pass;
        internal Vector3 Start=>road.path[0];
        internal Vector3 End=>road.path[^1];
        internal Itinerary(ApproachRoad road,int closed,int bridges,int pass)
        {
            this.road=road;this.closed=closed;this.bridges=bridges;this.pass=pass;
        }
    }
}
