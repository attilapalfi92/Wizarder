using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.TextAnchor;
using static InkUI;

public sealed partial class Courtyard
{
    const int KiteIndex=14;
    static Vector3[] KiteRoad(bool upper)
    {
        var path=System.Array.ConvertAll(upper?KiteStair.High:KiteStair.Low,OnPath);
        if(upper)for(int i=4;i<=8;i++)path[i].y=KiteStair.Level;
        return path;
    }

    // This is the only crossing that was already a pinnable treasure
    // site. Keep its centre on the bird. The two extra pins mark the
    // inner turns where the lower trail actually leaves the gallery.
    sealed partial class Crossing
    {
        internal readonly bool kite;
        internal int RouteIndex=>kite && Missing>0?0:route;
        internal Crossing()
        {
            kite=true;
            a=KiteStair.High[4];
            b=KiteStair.High[7];
            choices.Add(("Lakeside trail","Follow turquoise cairns past the feather shutter.",
                new(KiteRoad(false))));
            choices.Add(("High gallery","Pass beneath the golden bird and cross the staircase.",
                new(KiteRoad(true),followTerrain:false)));
        }
    }

    // Keep the saved pin stable across repairs. A missing slab or flight
    // moves its arrival point to the vault on the continuous lower trail.
    Vector3 KiteDestination=>ChartCrossing(3).Missing==0?
        new(KiteStair.Map.x,KiteStair.Level,KiteStair.Map.y):KiteStair.Approach;

    bool GuideKite(Vector3 feet,out Vector3 lead,out int metres)
    {
        var crossing=ChartCrossing(3);
        var low=crossing.choices[0].road;
        var high=crossing.choices[1].road;
        bool landmark=TrackedAt(KiteStair.Map);
        bool intact=crossing.Missing==0;
        bool upper=landmark && intact;
        var road=upper?high:low;
        int target=upper?5:landmark?7:TrackedAt(KiteStair.Low[3])?3:low.path.Length-3;
        int approach=landmark && !intact?Mathf.RoundToInt(Vector3.Distance(low.path[7],KiteStair.Approach)):0;
        if(road.Guide(feet,out lead,out metres,target))
        {
            metres+=approach;
            return true;
        }
        if((road.path[target]-feet).sqrMagnitude<12*12)return false;

        // A wizard caught on the wrong side of a collapse needs to
        // retrace the surviving deck before taking the lower trail.
        // Order the six spans, square landing and four flights along
        // the eastbound walk, including the turn to the south.
        static float Order(Vector3 p)
        {
            var corner=KiteStair.High[7];
            return p.x<corner.x-2.4f?p.x:corner.x+Mathf.Max(0,corner.y-p.z);
        }
        bool west=true,east=true;
        if(!intact)
        {
            float here=Order(feet);
            foreach(var part in crossing.deck)
            {
                if(!part.Broken)continue;
                float lost=Order(part.obj.transform.position);
                if(lost<=here)west=false;
                if(lost>=here)east=false;
            }
        }
        var other=upper?low:high;
        for(int side=0;side<2;side++)
        {
            if(side==0 && !west || side==1 && !east)continue;
            if(!other.Guide(feet,out var toe,out int left,side==0?3:other.path.Length-3))continue;
            left+=road.Between(side==0?3:road.path.Length-3,target)+approach;
            if(metres>0 && metres<=left)continue;
            lead=toe;metres=left;
        }
        return metres>0;
    }

    void FocusKite(Crossing crossing)
    {
        var route=crossing.bypass;
        FocusOn(route.middle,route.extent);
    }

    bool ReadKiteCrossing(Crossing c,Keyboard keys,Vector2 p,bool press,bool confirm)
    {
        bool Hit(Rect r)=>press && r.Contains(p);
        if(keys.qKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame ||
            Hit(PreviousWay) || Hit(NextWay))
        {
            if(c.Missing==0)c.route=1-c.route;
            FocusKite(c);
            return true;
        }
        if(keys.bKey.wasPressedThisFrame || Hit(RouteButton(2)))
        {
            reverseDetour=!reverseDetour;
            return true;
        }
        if(keys.fKey.wasPressedThisFrame || Hit(RouteButton(1)))
        {
            var turn=Fork(false);
            if(TrackedAt(turn))Track(0);
            else
            {
                c.route=0;
                Pin(turn);
                FocusKite(c);
            }
            return true;
        }
        if(confirm || Hit(RouteButton(0)))
        {
            FollowSite(KiteIndex);
            FocusKite(c);
            return true;
        }
        // The usual full-width travel button is replaced by three actions.
        return Hit(travelButton);
    }

    void DrawKiteCrossing(Crossing c)
    {
        bool open=c.Missing==0;
        var choice=c.choices[c.RouteIndex];
        int found=treasures.Tally(game,3,KiteIndex,out int total);
        string title=$"{KiteStair.Title}    ·    {c.Report}    ·    Relic  {found} / {total}";
        ui.Type(652,534,509,title,19,open?Gold:Rust,MiddleCenter,true);
        ui.Button(PreviousWay,"Q   ‹",false,open,Gold,14);
        ui.Button(NextWay,"›   E",false,open,Gold,14);
        string name=choice.name+"    ·    "+choice.road.metres+" m    ·    "+(reverseDetour?"Westbound":"Eastbound");
        ui.Type(706,576,392,name,16,Glow,MiddleCenter);
        ui.Type(656,609,496,choice.hint,14,Paper,MiddleCenter);
        bool centre=TrackedSite(KiteIndex),turn=TrackedAt(Fork(false));
        var place=open?"landmark":"vault";
        ui.Button(RouteButton(0),(centre?"Unpin ":"Pin ")+place,centre,true,Gold,15);
        ui.Button(RouteButton(1),turn?"F    Unpin fork":reverseDetour?"F    Pin west fork":"F    Pin east fork",turn,true,Glow,15);
        ui.Button(RouteButton(2),"B    Reverse",false,true,Gold,15);
    }
}
