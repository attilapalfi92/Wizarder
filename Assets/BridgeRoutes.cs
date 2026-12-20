using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static UnityEngine.TextAnchor;
using static InkUI;

public sealed partial class Courtyard
{
    // A detour starts at the last road fork on one bank and ends at the
    // first fork on the other. All alternatives have identical endpoints.
    // Read damage from the real load-bearing sections. Neither a change
    // of map scale nor inspecting the miniature can repair a real bridge.
    sealed partial class Crossing
    {
        internal readonly Vector2 a,b;
        internal readonly List<Structures.Section> deck=new();
        internal readonly List<(string name,string hint,ApproachRoad road)> choices=new();
        internal int route;
        internal ApproachRoad bypass=>choices[RouteIndex].road;
        internal int Missing
        {
            get
            {
                int lost=0;
                foreach(var part in deck)if(part.Broken)lost++;
                return lost;
            }
        }
        internal string Report
        {
            get
            {
                int n=Missing;
                if(n>0)return kite?"Gallery closed":$"{n} of {deck.Count} spans down";
                foreach(var part in deck)
                    if(part.damage>0 || part.wear>0 || part.filter.sharedMesh!=part.original)
                        return kite?"Gallery damaged":"Damaged deck";
                return kite?"Gallery intact":"Intact";
            }
        }
        internal Crossing(bool west)
        {
            a=west?Westreach.BridgeFrom:Eastreach.BridgeFrom;
            b=west?Westreach.BridgeTo:Eastreach.BridgeTo;
            var trails=west?Westreach.Trails:Eastreach.Trails;
            void Walk(string title,string hint,params (int index,int from,int to)[] legs)
            {
                var nodes=new List<Vector3>();
                foreach(var (index,from,to) in legs)
                {
                    var trail=trails[index];
                    if(nodes.Count==0)nodes.Add(OnPath(trail[from]));
                    else if((nodes[^1]-OnPath(trail[from])).sqrMagnitude>.0001f)
                        throw new System.InvalidOperationException(title+" misses junction "+index);
                    int step=from>to?-1:1;
                    for(int k=from;k!=to;k+=step)nodes.Add(OnPath(trail[k+step]));
                }
                choices.Add((title,hint,new(nodes.ToArray())));
            }
            if(west)
            {
                Walk("Eastern rim","Stay above the ravine and cross the saddle at the bend.",
                    (6,11,13),(11,0,2));
                Walk("Abbey circuit","Follow the ridge past the twin spires and the western watch.",
                    (6,11,15),(9,0,3),(12,0,4),(11,4,2));
            }
            else
            {
                Walk("Low Road","Follow the green arches. Cut through rubble under the canal.",
                    (10,0,3),(12,10,0),(11,4,10));
                Walk("Glasswind rim","Pass the flood keepers on the eastern rim to avoid the ruins.",
                    (10,0,3),(14,0,9),(13,2,0));
                Walk("Salt Gardens","Go inland by the salt springs to avoid the fallen canal.",
                    (9,9,0),(11,0,10));
            }
        }
    }
    Crossing[] crossings;
    bool reverseDetour;
    static readonly Rect PreviousWay=new(657,572,48,33),NextWay=new(1100,572,48,33),
        PinFork=new(658,643,241,47),ReverseWay=new(908,643,241,47);
    static bool BridgeSite(int area,int marker)=>area==3?marker==KiteIndex:marker==1 && (area==1 || area==2);
    Crossing ChartCrossing(int area)
    {
        if(crossings==null)
        {
            crossings=new Crossing[]{null,new(true),new(false),new()};
            foreach(var part in props.buildings.Originals)
            {
                if(part.obj.transform.position.z>=0)continue;
                if(part.obj.name=="Ravine footbridge")crossings[1].deck.Add(part);
                else if(part.obj.name=="Sun canal span")crossings[2].deck.Add(part);
                else if(part.obj.name is KiteStair.Deck or KiteStair.Seat or KiteStair.Flight)
                    crossings[3].deck.Add(part);
            }
        }
        return crossings[area];
    }
    bool ReadingDetour=>!planOpen && !worldPage && BridgeSite(province,chartGuard);
    Crossing SelectedCrossing=>ChartCrossing(province);
    Vector2 Fork(bool start)
    {
        var track=SelectedCrossing.bypass.path;
        if(SelectedCrossing.kite)return start!=reverseDetour?KiteStair.Low[3]:KiteStair.Low[^3];
        var p=start!=reverseDetour?track[0]:track[^1];
        return new(p.x,p.z);
    }
    Vector2 LandmarkPosition(int area,int id)
    {
        if(area==3 || !BridgeSite(area,id))return excursions[area][id].point;
        var c=ChartCrossing(area);
        return (c.a+c.b)*.5f;
    }
    void ViewBridge(int area,bool mark=true)
    {
        if(province!=area)Page(area);
        worldPage=false;drawnRoad=-1;mapHeld=false;
        chartGuard=area==3?KiteIndex:1;
        var c=SelectedCrossing;
        c.route=c.kite && c.Missing==0?1:0;
        if(c.kite && mark)FollowSite(KiteIndex);
        var points=c.bypass.path;
        reverseDetour=(Player-points[^1]).sqrMagnitude<(Player-points[0]).sqrMagnitude;
        FocusOn(c.bypass.middle,c.bypass.extent);
    }
    bool ReadCrossing(Keyboard keys,Vector2 p,bool press,bool confirm)
    {
        if(!ReadingDetour)return false;
        var c=SelectedCrossing;
        if(c.kite)return ReadKiteCrossing(c,keys,p,press,confirm);
        int change=keys.qKey.wasPressedThisFrame || press && PreviousWay.Contains(p)?-1:
            keys.eKey.wasPressedThisFrame || press && NextWay.Contains(p)?1:0;
        if(change!=0)
        {
            c.route=(c.route+c.choices.Count+change)%c.choices.Count;
            FocusOn(c.bypass.middle,c.bypass.extent);
            return true;
        }
        if(keys.bKey.wasPressedThisFrame || press && ReverseWay.Contains(p))
        {
            reverseDetour=!reverseDetour;
            return true;
        }
        if(confirm || press && PinFork.Contains(p))
        {
            var fork=Fork(true);
            if(TrackedAt(fork))Track(0);else Pin(fork);
            return true;
        }
        return false;
    }
    void CrossMark(Vector2 at,bool missing,bool hover)
    {
        var color=missing?Rust:Gold;
        float size=Max(Glyph,16);
        if(hover)ui.Ring(at,size+8,color);
        ui.Disc(at,size+1,Void);
        ui.Ring(at,size,color);
        var h=Vector2.right*(size*.24f);
        var v=Vector2.up*(size*.19f);
        if(missing)
        {
            Line(at-h-v,at+h+v,color,2);
            Line(at-h+v,at+h-v,color,2);
        }
        else
        {
            Line(at-h-v,at+h-v,color,1.6f);
            Line(at-h-v,at-h+v,color,1.6f);
            Line(at+h-v,at+h+v,color,1.6f);
            Line(at-h,at+h,color,1.5f);
        }
    }
    void DrawCrossing()
    {
        var c=SelectedCrossing;
        if(c.kite){DrawKiteCrossing(c);return;}
        var choice=c.choices[c.route];
        string report=excursions[province][1].name+"    ·    "+c.Report;
        ui.Type(652,534,509,report,19,c.Missing>0?Rust:Gold,MiddleCenter,true);
        ui.Button(PreviousWay,"Q   ‹",false,true,Gold,14);
        ui.Button(NextWay,"›   E",false,true,Gold,14);
        string name=choice.name+"    ·    "+choice.road.metres+" m    ·    "+(reverseDetour?"Northbound":"Southbound");
        ui.Type(706,576,392,name,16,Glow,MiddleCenter);
        ui.Type(656,609,496,choice.hint,14,Paper,MiddleCenter);
        bool tracked=TrackedAt(Fork(true));
        ui.Button(PinFork,tracked?"Remove pin":reverseDetour?"Pin southern fork":"Pin northern fork",tracked);
        ui.Button(ReverseWay,"B    Reverse route",false);
    }
    void DrawBridge(int area,Vector2 at,bool hover)
    {
        var c=ChartCrossing(area);
        bool broken=c.Missing>0;
        void Dash(Vector2 a,Vector2 b,int count)
        {
            RoadStroke(a,b,Void,6);
            for(int i=0;i<count;i++)
                RoadStroke(Vector2.Lerp(a,b,(float)i/count),Vector2.Lerp(a,b,(i+.57f)/count),Rust,2.8f);
        }
        if(broken)
        {
            Dash(Plot(c.a),Plot(c.b),5);
            if(c.kite)Dash(Plot(c.b),Plot(KiteStair.High[9]),2);
        }
        if(ReadingDetour && area==province)
        {
            var start=Plot(Fork(true));var end=Plot(Fork(false));
            if(OnSheet(start,10)){ui.Disc(start,16,Void);ui.Ring(start,15,Glow);ui.Disc(start,6,Glow);}
            if(OnSheet(end,10)){Diamond(end,12,Void);Diamond(end,9,Glow);Diamond(end,5,Void);}
        }
        if(OnSheet(at,11))CrossMark(at,broken,hover);
    }
}
