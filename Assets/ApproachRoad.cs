using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static InkUI;

public sealed partial class Courtyard
{
    // Store the bends in world metres. The length includes the grade and
    // the final walk from the hearth. Keep the same distance scale on the compass.
    sealed class ApproachRoad
    {
        internal readonly Vector3[] path;
        internal readonly Vector2 middle;
        internal readonly float extent;
        internal readonly int metres;
        readonly float[] mileage;
        readonly bool followTerrain;
        readonly bool[] elevated;
        bool Earth(int leg)=>followTerrain && (elevated==null || !elevated[leg]);
        internal static ApproachRoad ToDungeon(int building,int camp)
        {
            var nodes=new List<Vector3>();
            void Add(Vector3 p)
            {
                if(nodes.Count==0 || (nodes[^1]-p).sqrMagnitude>.0025f)nodes.Add(p);
            }
            void Span(Vector2[] route,int first,int last)
            {
                for(int k=first;;k+=first<last?1:-1)
                {
                    Add(OnPath(route[k]));
                    if(k==last)break;
                }
            }
            Add(OnPath(CampPosition(camp)));
            switch(building)
            {
                case 0:
                    Span(Marches.Trails[1],22,0);
                    Span(Marches.Trails[14],0,4);
                    break;
                case 1:Span(Westreach.Trails[9],1,4);break;
                case 2:Span(Eastreach.Trails[16],2,5);break;
                case 3:
                    foreach(var knot in FarSouth.Roads[22])Add(OnPath(new(knot.x,knot.z)));
                    break;
                default:
                    foreach(var knot in LegacyRoad(building).enter)Add(knot);
                    break;
            }
            return new ApproachRoad(nodes.ToArray());
        }
        internal static ApproachRoad FromHome()
        {
            var roads=Marches.Trails;
            var path=new List<Vector3>{OnPath(CampPosition(-1))};
            for(int j=0;j<=5;j++)path.Add(OnPath(roads[0][j]));
            for(int j=1;j<roads[19].Length;j++)path.Add(OnPath(roads[19][j]));
            return new ApproachRoad(path.ToArray());
        }
        internal ApproachRoad(Vector3[] knots,bool followTerrain=true,bool[] elevated=null)
        {
            this.followTerrain=followTerrain;
            this.elevated=elevated;
            path=knots;
            mileage=new float[knots.Length];
            Vector2 low=new(path[0].x,path[0].z),high=low;
            float length=0;
            for(int i=1;i<path.Length;i++)
            {
                var a=path[i-1];var b=path[i];
                var point=new Vector2(b.x,b.z);
                low=Vector2.Min(low,point);high=Vector2.Max(high,point);
                int samples=Max(1,CeilToInt(Vector3.Distance(a,b)*.5f));
                var prev=a;
                bool earth=Earth(i);
                for(int j=1;j<=samples;j++)
                {
                    var p=Vector3.Lerp(a,b,j/(float)samples);
                    // A surveyed viaduct stays above the gully. Its
                    // bends include both stair landings and the deck.
                    if(earth && j<samples)p.y=Marches.Height(p.x,p.z);
                    length+=Vector3.Distance(prev,p);prev=p;
                }
                mileage[i]=length;
            }
            metres=RoundToInt(length);
            middle=(low+high)*.5f;
            extent=Max(264,121+1.24f*Max(high.x-low.x,(high.y-low.y)/chartRatio));
        }

        internal int Between(int a,int b)=>RoundToInt(Abs(mileage[a]-mileage[b]));

        // Project onto the nearest segment including the grade. A lower
        // switchback must not attract a player on the cliff above it.
        // Aim a few metres beyond the projection so the bearing turns
        // with the traveller instead of flipping when they pass a post.
        internal bool Guide(Vector3 feet,out Vector3 lead,out int metresLeft,int destination=-1)
            =>Bearing(feet,out lead,out metresLeft,out _,destination);
        internal bool Bearing(Vector3 feet,out Vector3 lead,out int metresLeft,out float best,int destination=-1,
            float range=12)
        {
            if(destination<0)destination=path.Length-1;
            lead=path[destination];
            metresLeft=0;
            best=range*range;
            int leg=0;
            float distance=0;
            var here=new Vector2(feet.x,feet.z);
            for(int i=1;i<path.Length;i++)
            {
                var a=path[i-1];var b=path[i];
                var start=new Vector2(a.x,a.z);
                var along=new Vector2(b.x-a.x,b.z-a.z);
                float t=Clamp01(Vector2.Dot(here-start,along)/Max(.001f,along.sqrMagnitude));
                float square=(start+along*t-here).sqrMagnitude;
                if(square>=best)continue;
                var p=Vector3.Lerp(a,b,t);
                float drop=feet.y-(Earth(i)?Marches.Height(p.x,p.z):p.y);
                square+=drop*drop;
                if(square>=best)continue;
                best=square;
                leg=i;
                distance=Lerp(mileage[i-1],mileage[i],t);
            }
            if(leg==0)return false;
            // A pin can be at an intermediate bend. Approach it from
            // either side, handing the last few steps to the exact pin.
            float remaining=Abs(mileage[destination]-distance);
            if(remaining<6)return false;
            float seek=MoveTowards(distance,mileage[destination],Lerp(8.4f,3.2f,InverseLerp(1,10,Sqrt(best))));
            while(leg+1<path.Length && mileage[leg]<seek)leg++;
            while(leg>1 && mileage[leg-1]>seek)leg--;
            lead=Vector3.Lerp(path[leg-1],path[leg],InverseLerp(mileage[leg-1],mileage[leg],seek));
            if(elevated!=null && Earth(leg))lead.y=Marches.Height(lead.x,lead.z);
            // Replace the part of the road up to the lead with the
            // approach to it. Only add distance for a return to the path.
            float join=Max(0,Vector3.Distance(feet,lead)-Abs(seek-distance));
            metresLeft=RoundToInt(remaining+join);
            return true;
        }
    }
    ApproachRoad turf;
    ApproachRoad Turf=>turf??=ApproachRoad.FromHome();
    // Amber Vale is the listed approach. From the home gate a second
    // road reaches the same entrance, joining at the last common bend.
    // Blend across the shoulders where the two readings are equally
    // close. Both centre lines preserve their exact bends and mileage.
    bool GuideRookery(ApproachRoad main,Vector3 feet,out Vector3 lead,out int metres)
    {
        bool valley=main.Bearing(feet,out lead,out metres,out float first);
        bool home=Turf.Bearing(feet,out var via,out int remaining,out float second);
        if(!home && second<=first || !valley && first<=second)
        {
            lead=Rookery.Gate;metres=0;
            return false;
        }
        if(!home)return true;
        if(!valley){lead=via;metres=remaining;return true;}
        float weight=SmoothStep(0,1,InverseLerp(-2.5f,2.5f,Sqrt(first)-Sqrt(second)));
        lead=Vector3.Lerp(lead,via,weight);
        metres=RoundToInt(Lerp(metres,remaining,weight));
        return true;
    }
    bool GuideToGate(Vector3 feet,out Vector3 lead,out int metres,out string title)
    {
        if(game.pin==Journey.Waypoint && game.pinFloor==0)
        {
            if(TrackedAt(KiteStair.Map) || TrackedAt(KiteStair.Low[3]) || TrackedAt(KiteStair.Low[^3]))
            {
                title=PinName();
                return GuideKite(feet,out lead,out metres);
            }
            for(int i=0;i<approaches.Length;i++)
            {
                var place=plans[approaches[i].building];
                if(!TrackedAt(place.Entrance))continue;
                title=place.title;
                if(place.legacy==Hunt.Rook)return GuideRookery(RoadTo(i),feet,out lead,out metres);
                return RoadTo(i).Guide(feet,out lead,out metres);
            }
        }
        lead=default;metres=0;title=null;
        return false;
    }
    readonly ApproachRoad[] roadTo=new ApproachRoad[Hunt.LegacyCount];
    int drawnRoad=-1;
    ApproachRoad RoadTo(int index)=>roadTo[index]??=
        ApproachRoad.ToDungeon(approaches[index].building,approaches[index].camp);
    ApproachRoad ActiveRoad=>ReadingDetour?SelectedCrossing.bypass:drawnRoad<0?null:RoadTo(drawnRoad);

    // InkUI rotates each stroke in page space. A nested GUI group changes
    // that origin again and sends diagonal arrows outside the map. Clip
    // in the same space as the markers, keeping the full stroke inside.
    static bool ClipRoad(Vector2 start,Vector2 end,Rect page,float border,out Vector2 a,out Vector2 b)
    {
        var d=end-start;
        float lo=0,hi=1;
        bool Clip(float a,float span,float min,float max)
        {
            if(Abs(span)<.00001f)return a>=min && a<=max;
            float u=(min-a)/span,v=(max-a)/span;
            lo=Max(lo,Min(u,v));hi=Min(hi,Max(u,v));return hi>=lo;
        }
        bool visible=Clip(start.x,d.x,page.x+border,page.xMax-border) &&
            Clip(start.y,d.y,page.y+border,page.yMax-border);
        a=start+d*lo;b=start+d*hi;
        return visible;
    }
    void RoadStroke(Vector2 start,Vector2 end,Color ink,float width)
    {
        if(!ClipRoad(start,end,land,3,out var a,out var b))return;
        Line(a,b,A(ink,ink.a*.31f),width+1.3f);
        Line(a,b,ink,width-.25f);
    }
    bool CrossesRoad(Rect label)
    {
        var route=ActiveRoad;
        if(route==null)return false;
        for(int i=1;i<route.path.Length;i++)
            if(ClipRoad(Plot(route.path[i-1]),Plot(route.path[i]),label,-5,out _,out _))return true;
        return false;
    }
    void TraceRoad()
    {
        var route=ActiveRoad;
        if(route==null || Event.current.type!=EventType.Repaint)return;
        var road=route.path;
        bool flip=ReadingDetour && reverseDetour;
        for(int ink=0;ink<2;ink++)
        {
            var previous=Plot(flip?road[^1]:road[0]);
            float next=33;
            for(int k=1;k<road.Length;k++)
            {
                var point=Plot(flip?road[road.Length-1-k]:road[k]);
                var delta=point-previous;
                float length=delta.magnitude;
                if(length<.01f){previous=point;continue;}
                var direction=delta/length;
                var side=Vector2.Perpendicular(direction)*3.7f;
                RoadStroke(previous,point,ink==0?A(Void,.87f):Glow,ink==0?5:2.4f);
                while(next<length)
                {
                    var tip=previous+direction*next;
                    var notch=tip-direction*6;
                    RoadStroke(notch-side,tip,ink==0?Void:Glow,ink==0?4:1.9f);
                    RoadStroke(notch+side,tip,ink==0?Void:Glow,ink==0?4:1.9f);
                    next+=42;
                }
                next-=length;previous=point;
            }
        }
    }
}
