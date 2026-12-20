using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.TextAnchor;
using static InkUI;

public sealed partial class Courtyard
{
    // The entrance and the approach hearth have different jobs. Showing
    // a road or reading its plans never overwrites the traveller's pin.
    readonly (int building,int camp,string directions)[] approaches={
        (Hunt.Rook,1,"Follow the envelope signs north from Amber Vale. From home, turn east at the first sign. Both paths reach the west gate."),
        (0,0,"Take the road west from the graves. Follow the chimneys to the towpath along the northern wall."),
        (Hunt.Barrow,11,"Walk south from the lodge, then east through the trees. Turn at the red sign for the Barrow."),
        (Hunt.Measures,16,"Climb southwest through the palms. Turn south at the next sign and pass beneath the bronze scales."),
        (1,14,"Climb southwest along the gorge. Follow the twin spires past the last bend to the nave."),
        (2,19,"Climb southeast to the domed towers. Turn south through the gate and follow either dry channel."),
        (3,24,"Take the southeast trail and turn west at the fork. Follow the switchbacks to the hearth facing the harp.")
    };
    bool worldPage;
    int routeChoice,routeAction;
    static Rect RouteRow(int i)=>new(653,174+i*48,503,47);
    static Rect RouteButton(int i)=>new(656+i*169,643,160,47);
    DungeonSurvey.Building SelectedDungeon=>plans[approaches[routeChoice].building];
    bool RouteHover(DungeonSurvey.Building site)
    {
        for(int i=0;i<approaches.Length;i++)if(plans[approaches[i].building]==site)
            return RouteRow(i).Contains(ui.pointer);
        return false;
    }
    void WholeMap()
    {
        FrameChart(mapWest,mapNorth,mapSpan);
        worldPage=true;mapHeld=false;drawnRoad=-1;
        chartGuard=-1;routeChoice=0;routeAction=0;
        // Reopen on the tracked site. Otherwise suggest the nearest
        // challenge in level, keeping every route open to every wizard.
        int best=int.MaxValue;
        var floor=PinBuilding();
        for(int i=0;i<approaches.Length;i++)
        {
            var site=plans[approaches[i].building];
            if(TrackedAt(site.Entrance) || floor==site){routeChoice=i;break;}
            int difference=props.hunt.Legacies[site.legacy].Level-game.level;
            int weight=Abs(difference)*2+(difference>2?1:0);
            if(game.Victory(Hunt.LegacyBit(site.legacy)))weight+=500;
            if(weight>=best)continue;
            best=weight;routeChoice=i;
        }
    }
    void ReadRoute(int action)
    {
        var way=approaches[routeChoice];
        var site=plans[way.building];
        if(action==0)
        {
            if(TrackedAt(site.Entrance))Track(0);
            else Pin(site.Entrance);
            return;
        }
        // Change the province even when going straight to the floor
        // plan, so the second dungeon's tab and its hearth list agree.
        province=site.province;chartIndex=way.camp;
        chartGuard=-1;viewedPlan=site;
        if(action==2){OpenPlan(target:site);return;}
        worldPage=false;
        drawnRoad=routeChoice;
        var road=RoadTo(drawnRoad);
        FocusOn(road.middle,road.extent);
    }
    bool RouteInput(Vector2 p,bool press,bool confirm,int y,int x)
    {
        if(y!=0)routeChoice=(routeChoice+approaches.Length+y)%approaches.Length;
        if(x!=0)routeAction=(routeAction+3+x)%3;
        if(confirm){ReadRoute(routeAction);return true;}
        if(!press)return x!=0 || y!=0;
        for(int i=0;i<approaches.Length;i++)
            if(RouteRow(i).Contains(p)){routeChoice=i;routeAction=0;return true;}
        for(int i=0;i<3;i++)
            if(RouteButton(i).Contains(p)){ReadRoute(i);return true;}
        return false;
    }
    void DrawRoutes((int kind,int index) hit)
    {
        int won=0;
        ui.Type(659,137,296,"Legacy dungeons",20,Paper,MiddleLeft,true);
        Box(653,167,503,1,A(Copper,.55f));
        for(int i=0;i<approaches.Length;i++)
        {
            var r=RouteRow(i);
            var way=approaches[i];
            var site=plans[way.building];
            var foe=props.hunt.Legacies[site.legacy];
            bool selected=i==routeChoice;
            bool hover=r.Contains(ui.pointer) || hit==(6,way.building);
            bool cleared=game.Victory(Hunt.LegacyBit(site.legacy));
            if(cleared)won++;
            Color ink=cleared?Glow:foe.Level>game.level+2?Rust:Gold;
            if(selected || hover)
            {
                Image(r,Texture2D.whiteTexture,A(Gold,hover?.153f:.104f));
                Box(r.x,r.y+4,2,r.height-8,Gold);
            }
            var centre=new Vector2(r.x+28,r.center.y);
            ui.Ring(centre,36,A(ink,.61f));
            ui.Type(centre.x-21,centre.y-11,42,cleared?"✓":foe.Level.ToString(),16,ink,MiddleCenter,true);
            ui.Type(r.x+58,r.y+1,318,site.title,17,selected?Gold:Paper,MiddleLeft,true);
            ui.Type(r.x+58,r.y+23,330,foe.Title+"    ·    "+provinces[site.province],14,Muted);
            float distance=(site.Entrance-new Vector2(Player.x,Player.z)).magnitude;
            ui.Type(r.xMax-124,r.y+4,107,RoundToInt(distance)+" m",15,Paper,MiddleRight);
            bool pin=TrackedAt(site.Entrance);
            if(pin)Diamond(new(r.xMax-89,r.y+34),7,Gold);
            ui.Type(r.xMax-120,r.y+23,103,pin?"Pinned":site.floors.Length+" floors",14,pin?Gold:Muted,MiddleRight);
        }
        ui.Type(1015,141,138,won+" / "+approaches.Length+" cleared",15,won==approaches.Length?Glow:Muted,MiddleRight);
        Box(653,512,503,1,A(Copper,.39f));
        var chosen=approaches[routeChoice];
        bool lit=game.Lit(chosen.camp);
        ui.Icon(new(675,542),24,Insignia.Camp,lit?Gold:Muted);
        ui.Type(697,529,308,"From "+Hearthfires.Name(chosen.camp),18,Paper,MiddleLeft,true);
        ui.Type(966,531,178,RoadTo(routeChoice).metres+" m    ·    "+(lit?"Lit":"Unlit"),15,lit?Gold:Muted,MiddleRight);
        ui.Say(new(666,567,473,69),chosen.directions,16,Paper,UpperLeft,false,true);
        ui.Button(RouteButton(0),TrackedAt(SelectedDungeon.Entrance)?"Remove pin":"Pin entrance",routeAction==0);
        ui.Button(RouteButton(1),"Show approach",routeAction==1);
        ui.Button(RouteButton(2),"L    Floor plans",routeAction==2);
    }
}
