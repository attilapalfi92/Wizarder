using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static UnityEngine.TextAnchor;
using static InkUI;

public sealed partial class Courtyard
{
    static readonly Rect planButton=new(480,97,144,34);
    static readonly Rect planExit=new(654,633,241,47),planGate=new(909,633,245,47);
    static Rect Storey(int i)=>new(658,206+47*i,493,40);
    static DungeonSurvey.Building[] LoadPlans()
    {
        var list=new DungeonSurvey.Building[Hunt.LegacyCount];
        for(int i=0;i<list.Length;i++)list[i]=DungeonSurvey.For(i);
        return list;
    }
    readonly DungeonSurvey.Building[] plans=LoadPlans();
    readonly List<(Vector3 at,int to,bool open)> stairwells=new();
    DungeonSurvey survey;
    readonly DungeonSurvey[] outlines=new DungeonSurvey[Hunt.LegacyCount];
    readonly int[] surveyed=System.Array.ConvertAll(new int[Hunt.LegacyCount],_=>-1);
    bool planOpen;
    DungeonSurvey.Building viewedPlan;

    void DrawSites()
    {
        if(Event.current.type!=EventType.Repaint)return;
        for(int area=0;area<plans.Length;area++)
        {
            var site=plans[area];
            var mid=Plot(site.centre);
            float w=site.span*land.width/chartExtent;
            var rect=new Rect(mid.x-w*.5f,mid.y-w*.5f,w,w);
            if(!land.Overlaps(rect))continue;
            if(surveyed[area]!=props.buildings.Revision)
            {
                outlines[area]??=new DungeonSurvey(true);
                outlines[area].Draw(site,site.ground,props.buildings);
                surveyed[area]=props.buildings.Revision;
            }
            var portion=Rect.MinMaxRect(Max(rect.x,land.x),Max(rect.y,land.y),
                Min(rect.xMax,land.xMax),Min(rect.yMax,land.yMax));
            var uv=new Rect((portion.x-rect.x)/w,(rect.yMax-portion.yMax)/w,
                portion.width/w,portion.height/w);
            GUI.DrawTextureWithTexCoords(portion,outlines[area].chart,uv,true);
        }
    }
    DungeonSurvey.Building PinBuilding()
    {
        if(game.pin!=Journey.Waypoint || game.pinFloor<=0)return null;
        var point=new Vector3(game.pinX,0,game.pinZ);
        for(int i=0;i<plans.Length;i++)
            if(game.pinFloor<=plans[i].floors.Length && plans[i].Inside(point))return plans[i];
        return null;
    }
    bool ReachedFloor()
    {
        var building=PinBuilding();
        return building==null || building.Floor(Player.y)+1==game.pinFloor && PinStanding(building);
    }
    int HereDeck(DungeonSurvey.Building site)=>site.Inside(Player)?site.Floor(Player.y):-1;
    // Only solid architecture and the excavated crypt floor can carry
    // a stair route. Loose debris and a surviving lip are insufficient.
    static bool PassageIntact(Vector3 a,Vector3 b)
    {
        const float allowance=.82f;
        for(int i=1;i<=7;i++)
        {
            Vector3 at=Vector3.Lerp(a,b,i/8f);
            if(Abs(Marches.Height(at.x,at.z)-at.y)<allowance)continue;
            if(!Physics.Raycast(at+Vector3.up*allowance,Vector3.down,allowance*2,
                1<<11,QueryTriggerInteraction.Ignore))return false;
        }
        return true;
    }
    // Each district may have several entrances. Use the same landmark
    // numbers as the map and relic ledger. No index depends on level order.
    DungeonSurvey.Building LandmarkPlan(int area,int marker)
    {
        foreach(var s in plans)if(s.province==area && s.landmark==marker)return s;
        return null;
    }
    DungeonSurvey.Building CurrentPlan()
    {
        if(planOpen)return survey.site;
        if(province>0 && chartGuard>=0 && LandmarkPlan(province,chartGuard) is { } chosen)return chosen;
        if(viewedPlan!=null && viewedPlan.province==province)return viewedPlan;
        if(PinBuilding() is { } pinned && pinned.province==province)return pinned;
        foreach(var s in plans)
            if(s.province==province && TrackedAt(s.Entrance))return s;
        var here=new Vector2(Player.x,Player.z);
        var nearest=plans[province];
        foreach(var s in plans)
        {
            if(s.province!=province)continue;
            if(s.Inside(Player))return s;
            if((s.Entrance-here).sqrMagnitude<(nearest.Entrance-here).sqrMagnitude)nearest=s;
        }
        return nearest;
    }
    int PlanCount()
    {
        int n=0;
        foreach(var s in plans)if(s.province==province)n++;
        return n;
    }
    static Rect PlanTab(int n,int count)
    {
        float span=501f/count;
        return new(658+n*span,147,span-8,41);
    }
    void OpenPlan(int level=-1,DungeonSurvey.Building target=null)
    {
        var site=target??CurrentPlan();
        if(level<0)level=HereDeck(site);
        if(level<0)level=site.Arrival;
        planOpen=true;mapHeld=false;
        viewedPlan=site;
        if(worldPage)for(int i=0;i<approaches.Length;i++)
            if(plans[approaches[i].building]==site)routeChoice=i;
        if(province>0 && chartGuard>=0 && LandmarkPlan(province,chartGuard)!=null)
            chartGuard=site.landmark;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        survey??=new DungeonSurvey();
        survey.Draw(site,level,props.buildings);
        stairwells.Clear();
        SurveyStairs(site);
        foreach(var step in flights)
        {
            if(step.from!=level)continue;
            bool known=false;
            foreach(var entry in stairwells)
                if(entry.to==step.to && (entry.at-step.a).sqrMagnitude<10){known=true;break;}
            if(!known)stairwells.Add((step.a,step.to,step.open));
        }
        if(testing)Debug.Log($"Plan {site.title} floor {level}, {stairwells.Count} stairs, {survey.sections} parts, {survey.triangles} triangles, {timer.ElapsedMilliseconds} ms");
    }
    Vector2 OnPlan(Vector3 p)
    {
        var uv=survey.site.UV(p);
        return new(land.x+land.width*uv.x,land.yMax-land.height*uv.y);
    }
    Vector2 PlanUV(Vector2 p)=>new((p.x-land.x)/land.width,(land.yMax-p.y)/land.height);
    int StairAt(Vector2 p)
    {
        int nearest=-1;
        float limit=16*16;
        for(int i=0;i<stairwells.Count;i++)
        {
            float d=(p-OnPlan(stairwells[i].at)).sqrMagnitude;
            if(d<limit){nearest=i;limit=d;}
        }
        return nearest;
    }
    bool PlanInput(Keyboard keys,Vector2 p,bool press,bool right,int change,bool confirm)
    {
        if(!planOpen && (keys.nKey.wasPressedThisFrame || worldPage && press && planButton.Contains(p)))
        {
            hidePlaceNames=!hidePlaceNames;
            return true;
        }
        if(keys.lKey.wasPressedThisFrame || press && (planOpen?planExit:planButton).Contains(p))
        {
            if(planOpen)planOpen=false;
            else if(worldPage)ReadRoute(2);
            else OpenPlan();
            return true;
        }
        if(!planOpen)return false;
        var site=survey.site;
        if(keys.backspaceKey.wasPressedThisFrame){if(game.pin!=0)Track(0);return true;}
        if(keys.pageUpKey.wasPressedThisFrame || keys.pageDownKey.wasPressedThisFrame)
        {
            Page((province+(keys.pageUpKey.wasPressedThisFrame?3:1))%4);return true;
        }
        int count=PlanCount();
        if(count>1 && (press || keys.qKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame))
        {
            int tab=0,index=0;
            foreach(var s in plans)if(s.province==province)
            {
                if(s==site)index=tab;
                if(press && PlanTab(tab,count).Contains(p)){OpenPlan(target:s);return true;}
                tab++;
            }
            if(!press)
            {
                int to=(index+count+(keys.eKey.wasPressedThisFrame?1:-1))%count;
                foreach(var s in plans)if(s.province==province && to--==0){OpenPlan(target:s);break;}
                return true;
            }
        }
        if(change!=0)
        {
            int next=Clamp(survey.deck-change,0,site.floors.Length-1);
            if(next!=survey.deck)OpenPlan(next);
            return true;
        }
        if(right && land.Contains(p))
        {
            if(PinBuilding()==site && game.pinFloor==survey.deck+1 &&
                (p-OnPlan(GoalPoint(goalIndex))).sqrMagnitude<16*16)Track(0);
            else if(survey.PinSpot(PlanUV(p),out var dest))Pin(dest,survey.deck+1);
            return true;
        }
        if(press)
        {
            for(int i=0;i<4;i++)if(ChartTab(i).Contains(p)){Page(i);return true;}
            for(int i=0;i<site.floors.Length;i++)
                if(Storey(site.floors.Length-1-i).Contains(p)){OpenPlan(i);return true;}
            int index=StairAt(p);
            if(index>=0 && stairwells[index].open){OpenPlan(stairwells[index].to);return true;}
        }
        if(confirm || press && planGate.Contains(p))
        {
            FollowPoint(site.Entrance);planOpen=false;worldPage=false;
            chartGuard=province!=0 && TrackedSite(site.landmark)?site.landmark:-1;
        }
        return true;
    }

    void StairIcon(Vector2 centre,bool up,bool open=true,bool highlight=false)
    {
        var c=open?up?Gold:Glow:Rust;
        ui.Disc(centre,25,Void);
        ui.Ring(centre,25,c);
        if(highlight)ui.Ring(centre,31,Paper);
        if(!open)
        {
            Line(centre-new Vector2(4,4),centre+new Vector2(4,4),c,2);
            Line(centre-new Vector2(4,-4),centre+new Vector2(4,-4),c,2);
            return;
        }
        float dir=up?-1:1;
        var tip=centre+new Vector2(0,dir*7);
        Line(centre+new Vector2(-5,dir*2),tip,c,2);
        Line(centre+new Vector2(5,dir*2),tip,c,2);
        for(int i=0;i<3;i++)Box(centre.x-3-i,centre.y-dir*(i*2+1),6+i*2,1,c);
    }

    // A forced shutter lifts an intact seal up beside the south jamb.
    // It can still drop the bridge there. A pair of severed cables can
    // also lower the bridge independently, leaving the postern locked.
    static bool ShowPostSeal(RookLift lift)=>lift && !lift.InMotion && !lift.Seal.Broken &&
        (!lift.LowerOpen || !lift.UpperOpen && !lift.UpperBroken);

    string PostRoadClue(int deck,string clue)
    {
        var lift=Rookery.Drawbridge;
        if(!lift)return clue;
        if(lift.InMotion)return "Close the map to let the counterweights settle. Reopen it to check the crossing.";
        if(deck==0)
        {
            if(ShowPostSeal(lift))
            {
                var at=OnPlan(Rookery.SealPoint);
                Box(at.x-11,at.y-8,22,16,Void);
                Box(at.x-9,at.y-6,18,12,Paper);
                Line(at+new Vector2(-9,-6),at,Void,1.7f);
                Line(at+new Vector2(9,-6),at,Void,1.7f);
                ui.Disc(at,7,Rust);
                if(lift.LowerOpen)return "The postern is open. Aim high at the wax seal on the south jamb to lower the gallery bridge.";
            }
            if(lift.LowerOpen)return "The postern is open. Follow the southern passage to the court or take the aisle to the north.";
            return "Strike the wax seal on the southern postern or take the north aisle to the Postmaster.";
        }
        if(lift.UpperBroken)
        {
            StairIcon(OnPlan(Rookery.HighPoint),false,false);
            return "The southern bridge has fallen. Descend to Dead letters and follow the northern aisle.";
        }
        if(lift.UpperOpen)
        {
            if(survey.CarrierWalk)return survey.Wicket?
                "Cross the bridge. Break the gilt wicket in the north rail to reach the roof, or take the steps down to the court.":
                "The wicket is open. Cross the timber walk to the roof or descend to the Postmaster’s court.";
            return "Cross the lowered bridge in the south and descend to the court. The east ramp leads to Firwood.";
        }
        if(lift.LowerOpen)return "The bridge is raised. From the lower passage, strike the wax seal high on the south jamb.";
        return clue;
    }

    void PostGateLabel(Vector3 gate,string text,bool west)
    {
        var p=OnPlan(gate);
        float y=OnPlan(Rookery.P(83,-13)).y;
        float x=west?land.x+10:land.xMax-115;
        ui.Type(x,y-32,105,text,15,Paper,MiddleCenter,true,true);
        Box(x+4,y-5,97,1,A(Copper,.75f));
        Diamond(new(p.x,y-5),6,Gold);
        Line(new(p.x,y+1),new(p.x,y+22),A(Gold,.72f),1.4f);
    }

    void DrawPlan()
    {
        var site=survey.site;
        int deck=survey.deck,here=HereDeck(site),legacy=site.legacy;
        bool pinned=PinBuilding()==site;
        bool lost=pinned && game.pinFloor-1==deck && !survey.Clear(site.UV(GoalPoint(goalIndex)));
        Image(land,survey.chart,Color.white);
        ui.Icon(new(61,152),35,Insignia.Compass,Gold);
        ui.Type(42,111,38,"N",14,Paper,MiddleCenter,true,true);
        int rule=site.span>150?25:10;
        ui.Type(51,648,104,rule+" m",14,Paper,shadow:true);
        Box(52,673,rule*land.width/site.span,2,Paper);
        int hover=StairAt(ui.pointer);
        var clue=site.floors[deck].clue;
        if(legacy==Hunt.Rook)clue=PostRoadClue(deck,clue);
        if(deck==site.ground)
        {
            var guardian=props.hunt.Legacies[legacy];
            bool won=game.Victory(Hunt.LegacyBit(legacy));
            var at=OnPlan(guardian.home);
            ui.Badge(at,29,won?Insignia.Key:Insignia.Skull,won?Glow:Rust);
        }
        if(deck==site.Arrival)
        {
            var entry=OnPlan(site.paths[0][0]);
            if(legacy==Hunt.Rook)
            {
                PostGateLabel(Rookery.Gate,"Entrance",true);
                PostGateLabel(Rookery.EastGate[^1],"To Firwood",false);
            }
            else ui.Type(Clamp(entry.x-66,land.x,land.xMax-132),entry.y-30,132,"Entrance",15,Paper,MiddleCenter,true,true);
            Diamond(entry,10,Gold);Diamond(entry,5,Void);
        }
        for(int i=0;i<stairwells.Count;i++)
        {
            var stair=stairwells[i];
            StairIcon(OnPlan(stair.at),stair.to>deck,stair.open,hover==i);
        }
        if(pinned && game.pinFloor-1==deck)
        {
            var p=OnPlan(GoalPoint(goalIndex));
            if(lost)StairIcon(p,false,false,true);
            else {ui.Disc(p,18,Void);Diamond(p,12,Gold);Diamond(p,6,Void);ui.Ring(p,28,Gold);}
        }
        if(here==deck)
        {
            var p=OnPlan(Player);
            Vector2 facing=new(Sin(yaw*Deg2Rad),-Cos(yaw*Deg2Rad));
            var v=Vector2.Perpendicular(facing)*7;
            ui.Halo(p,59,A(Glow,.81f));ui.Disc(p,20,Void);
            Line(p-v-facing*6,p+facing*11,Glow,3);
            Line(p+v-facing*6,p+facing*11,Glow,3);
            ui.Disc(p,6,Paper);
        }
        Frame(land,Copper);
        string hint=hover<0?"Click stairs to change floor    ·    Right-click to pin    ·    Wheel to browse":
            !stairwells[hover].open?"The landing has fallen":(stairwells[hover].to>deck?"Up to ":"Down to ")+site.floors[stairwells[hover].to].room;
        if(lost)hint="The floor under your pin has fallen. Right-click elsewhere to move it.";
        ui.Type(33,697,591,hint,14,lost?Rust:Muted,MiddleCenter);
        int count=PlanCount();
        if(count==1)
        {
            ui.Type(654,147,496,site.title,26,Gold,MiddleCenter,true);
            ui.Rule(new(904,190),410,Copper);
        }
        else
        {
            int tab=0;
            foreach(var s in plans)if(s.province==province)
            {
                var r=PlanTab(tab++,count);
                ui.Button(r,s.title,s==site,true,null,17);
            }
        }
        for(int i=0;i<site.floors.Length;i++)
        {
            var r=Storey(site.floors.Length-1-i);
            var f=site.floors[i];
            bool active=deck==i,over=r.Contains(ui.pointer);
            var c=active?Gold:Muted;
            Image(r,Texture2D.whiteTexture,A(c,over?.19f:active?.125f:.038f));
            Frame(r,A(c,over?.84f:active?.64f:.23f));
            string height=f.y==0?"0 m":(f.y>0?"+":"")+f.y.ToString("0.#")+" m";
            ui.Type(r.x+16,r.y+7,73,height,15,active?c:Muted);
            ui.Type(r.x+104,r.y+5,273,f.room,18,active?Paper:c,MiddleLeft,true);
            if(here==i)ui.Type(r.xMax-105,r.y+7,80,"You",15,Glow,MiddleRight);
            if(pinned && game.pinFloor==i+1)Diamond(new(r.xMax-12,r.center.y),7,lost?Rust:Gold);
        }
        ui.Say(new(661,398,488,73),clue,16,Paper,MiddleLeft,false,true);
        Box(657,483,491,1,A(Copper,.48f));
        StairIcon(new(673,508),true);ui.Type(694,496,76,"Climb",15,Paper);
        StairIcon(new(803,508),false);ui.Type(824,496,93,"Descend",15,Paper);
        StairIcon(new(960,508),false,false);ui.Type(981,496,166,"Fallen landing",15,Paper);
        Box(663,544,20,12,new(.44f,.56f,.56f));ui.Type(694,537,80,"Floor",15,Paper);
        Box(793,544,20,12,Gold);ui.Type(824,537,110,"Masonry",15,Paper);
        Box(950,544,20,12,new(.07f,.12f,.15f));Frame(new(950,544,20,12),Ash);
        ui.Type(981,537,168,"Other heights",15,Paper);
        int found=treasures.Tally(game,province,site.landmark,out int total);
        var foe=props.hunt.Legacies[legacy];
        string status=game.Victory(Hunt.LegacyBit(legacy))?"Defeated":foe.Title+"   ·   Lv "+foe.Level;
        ui.Type(653,583,499,status+"     ·     Relics   "+found+" / "+total,17,Glow,MiddleCenter);
        ui.Button(planExit,"L    Back to map");
        bool entrance=TrackedAt(site.Entrance);
        ui.Button(planGate,entrance?"Clear entrance pin":"Pin entrance",entrance);
    }
}
