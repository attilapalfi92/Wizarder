using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static UnityEngine.TextAnchor;
using static InkUI;

public sealed partial class Courtyard
{
    static readonly Rect land=new(33,102,591,591),travelButton=new(660,642,489,48);
    static readonly Rect huntsButton=new(228,23,220,39);
    static Rect HearthRow(int row)=>new(653,174+31*(row+1),237,30);
    static Rect HuntRow(int i)=>new(905,174+31*i,253,30);
    Rect ChartSite(int i)=>province==3?new(905,174+28.6f*i,253,28):HuntRow(i);
    static Rect ChartTab(int i)=>new(651+128*i,97,122,34);
    static Rect MapTool(int i)=>i switch {
        0=>new(420,111,67,32),1=>new(491,111,53,32),
        2=>new(548,111,32,32),_=>new(584,111,32,32)};
    static readonly string[] provinces={"Orra","Westreach","Eastreach","High South"};
    static readonly string[] tools={"World","Here","−","+"};
    static readonly int[] firstCamp={-1,10,15,20};
    int FirstCamp=>firstCamp[province];
    int StopCamp=>province<3?firstCamp[province+1]:Marches.Hearths.Length;
    static int ProvinceOf(int i)=>i<10?0:i<15?1:i<20?2:3;
    static int ProvinceAt(Vector3 p)=>Marches.InCourtlands(p.x,p.z)?0:
        p.z< -1352?3:p.x< -336?1:p.x>336?2:3;
    Texture2D chart;
    int chartGuard=-1,province;
    bool mapHeld;
    Vector2 grab;
    float chartLeft=-359,chartTop=24,chartExtent=718;
    float Glyph=>Lerp(21,11,InverseLerp(775,mapSpan,chartExtent));
    Vector2 Plot(Vector2 at)=>new(land.x+(at.x-chartLeft)*land.width/chartExtent,
                                  land.y+(chartTop-at.y)*land.height/chartExtent);
    Vector2 Plot(Vector3 at)=>Plot(new Vector2(at.x,at.z));
    bool OnSheet(Vector2 p,float pad=12)=>p.x>=land.x+pad && p.x<=land.xMax-pad &&
        p.y>=land.y+pad && p.y<=land.yMax-pad;
    Vector2 WorldAt(Vector2 at)=>new(chartLeft+(at.x-land.x)*chartExtent/land.width,
                                    chartTop-(at.y-land.y)*chartExtent/land.height);
    bool Location(Vector2 p,out Vector2Int target)
    {
        target=Vector2Int.RoundToInt(WorldAt(p));
        return land.Contains(p) && target.x>=Marches.West && target.x<=Marches.East &&
            target.y>=Marches.South && target.y<=Marches.North;
    }
    void FrameChart(float left,float top,float span)
    {
        chartExtent=Clamp(span,212,mapSpan);
        chartLeft=Clamp(left,mapWest,mapWest+mapSpan-chartExtent);
        chartTop=Clamp(top,mapNorth-mapSpan+chartExtent,mapNorth);
    }
    void FocusOn(Vector2 p,float span)=>FrameChart(p.x-span*.5f,p.y+span*.5f,span);
    void ZoomChart(Vector2 at,float factor)
    {
        float n=Clamp(chartExtent*factor,212,mapSpan);
        var before=WorldAt(at);
        FrameChart(before.x-(at.x-land.x)*n/land.width,before.y+(at.y-land.y)*n/land.height,n);
    }
    void OpenChart()
    {
        mapHeld=false;
        int near=ProvinceAt(Player);
        Page(near);
        if(near!=0)FocusOn(new(Player.x,Player.z),865);
    }
    void Page(int area)
    {
        planOpen=false;
        province=area;chartGuard=-1;
        chartIndex=ProvinceOf(game.camp)==area?game.camp:FirstCamp;
        switch(area)
        {
            case 0:FrameChart(-359,24,718);break;
            case 1:FrameChart(mapWest,26,1408);break;
            case 2:FrameChart(mapWest+mapSpan-1408,26,1408);break;
            default:FocusOn(new(0,-1460),1460);break;
        }
    }
    void SetWaypoint(Vector2 p)
    {
        if(!Location(p,out var dest))return;
        if(game.pin==Journey.Waypoint && (Plot(GoalPoint(goalIndex))-p).sqrMagnitude<13*13)
        {
            Track(0);return;
        }
        Pin(dest);
    }
    void Pin(Vector2 dest,int floor=0)
    {
        game.pinX=RoundToInt(dest.x);game.pinZ=RoundToInt(dest.y);
        game.pinFloor=floor;
        game.pin=Journey.Waypoint;
        FindGoal();SaveSoon();
    }
    string ChartHint()
    {
        if(!Location(ui.pointer,out var dest))return "Wheel to zoom    ·    Drag to pan    ·    Right-click to pin";
        int signal=SignalAt(dest,16);
        if(signal>=0)return SignalHint(signal,true);
        if(province!=0)
            foreach(var site in excursions[province])
                if((Plot(site.point)-ui.pointer).sqrMagnitude<144)return site.name+"    ·    Click to track";
        // Use original patrol centres so a chase cannot change the chart.
        int low=int.MaxValue,high=0;
        var hunt=props.hunt;
        for(int i=hunt.Elites.Length;i<hunt.Count;i++)
        {
            var mob=hunt.At(i);
            var v=new Vector2(mob.home.x-dest.x,mob.home.z-dest.y);
            if(v.sqrMagnitude>55*55)continue;
            low=Min(low,mob.Level);high=Max(high,mob.Level);
        }
        string levels=high==0?"":low==high?"    ·    Lv "+low:$"    ·    Lv {low}–{high}";
        string hint=game.pin==Journey.Waypoint?"RMB move pin    ·    Backspace clear":"RMB pin    ·    Wheel zoom    ·    Drag pan";
        return Marches.Region(dest.x,dest.y)+levels+"    ·    "+hint;
    }

    readonly (string name,Vector2 point)[][] excursions={
        new (string,Vector2)[0],
        new (string,Vector2)[]{
            ("The Hanging Abbey",Westreach.Gate),("Ravine footbridge",Westreach.BridgeFrom),
            ("Antler Gate",Westreach.Landmarks[0]),("Ash circle",Westreach.Landmarks[1]),
            ("Hunting lodge",Westreach.Landmarks[2]),("Dry millwheel",Westreach.Landmarks[3]),
            ("High watercourse",Westreach.Landmarks[4]),("White Stair watch",Westreach.Landmarks[5]),
            ("Frost chapel",Westreach.Landmarks[6]),("Southern beacon",Westreach.Landmarks[8])},
        new (string,Vector2)[]{
            ("The Sunken Crown",Eastreach.Gate),("Sun Canal",Eastreach.BridgeFrom),
            ("Sirocco Window",Eastreach.Landmarks[1]),("Windcatcher",Eastreach.Landmarks[2]),
            ("Caravan market",Eastreach.Landmarks[3]),("Spring arches",Eastreach.Landmarks[4]),
            ("Water calendar",Eastreach.Landmarks[5]),("Canal archive",Eastreach.Landmarks[7]),
            ("Flood keepers",Eastreach.Landmarks[8]),("Intake sluice",Eastreach.Landmarks[9]),
            ("Mirror pavilion",Eastreach.Landmarks[10])},
        new (string,Vector2)[]{
            ("Dawnwatch",new(14,-1949)),("Glassmere belfry",Glassmere.Island),
            ("Sunken pier",Glassmere.Pier),("Cinder overlook",new(-111,-805)),
            ("Ice observatory",new(254,-1059)),("Black Orchard",new(-822,-1596)),
            ("Windharps",new(139,-1500)),("Ivory gate",new(584,-1492)),
            ("Storm lantern",new(-495,-1838)),("Pale Choir",new(473,-1780)),
            ("The Weighhouse",new(-358,-1517)),("Starfall Eyrie",new(-143,-1870))}
    };
    bool AtChartHearth=>chartIndex<0?(Player-new Vector3(0,0,-6.35f)).sqrMagnitude<36:hearths.Near==chartIndex;
    int RightCount=>province==0?Hearthfires.Summit+1:excursions[province].Length;
    bool TrackedAt(Vector2 point)=>game.pin==Journey.Waypoint && game.pinFloor==0 &&
        (new Vector2(game.pinX,game.pinZ)-point).sqrMagnitude<4;
    bool TrackedSite(int i)=>TrackedAt(excursions[province][i].point);
    void FollowSite(int i)=>FollowPoint(excursions[province][i].point);
    void FollowPoint(Vector2 dest)
    {
        if(TrackedAt(dest)){Track(0);return;}
        Pin(dest);
        if(!OnSheet(Plot(dest),32) || chartExtent>1000)FocusOn(dest,691);
    }
    void ChooseCamp(int i,bool look)
    {
        province=ProvinceOf(i);chartIndex=i;chartGuard=-1;
        var pos=CampPosition(i);
        if(look && !OnSheet(Plot(pos),20))FocusOn(pos,Min(833,chartExtent));
    }

    void ChartInput(Mouse mouse,Keyboard keys,Vector2 p,bool press,bool confirm,int y,int x)
    {
        float scroll=mouse.scroll.y.ReadValue();
        if(!mouse.leftButton.isPressed)mapHeld=false;
        if(mapHeld)
        {
            var span=(p-grab)*chartExtent/land.width;
            FrameChart(chartLeft-span.x,chartTop+span.y,chartExtent);
            grab=p;return;
        }
        if(scroll!=0 && land.Contains(p)){ZoomChart(p,scroll>0?.74f:1/.74f);return;}
        if(keys.pageUpKey.wasPressedThisFrame || keys.pageDownKey.wasPressedThisFrame)
        {
            Page((province+(keys.pageUpKey.wasPressedThisFrame?3:1))%4);return;
        }
        int total=RightCount;
        if(x!=0)chartGuard=chartGuard<0?(goalIndex<0 || goalIndex>=total || province!=0?0:goalIndex):-1;
        if(y!=0)
        {
            if(chartGuard>=0)chartGuard=(chartGuard+total+y)%total;
            else
            {
                int count=StopCamp-FirstCamp;
                ChooseCamp(FirstCamp+(chartIndex-FirstCamp+y+count)%count,true);
            }
        }
        if(press)
        {
            for(int i=0;i<4;i++)
            {
                if(ChartTab(i).Contains(p)){Page(i);return;}
                if(!MapTool(i).Contains(p))continue;
                if(i==0)FrameChart(mapWest,mapNorth,mapSpan);
                else if(i==1){OpenChart();FocusOn(new(Player.x,Player.z),541);}
                else ZoomChart(land.center,i==2?1/.74f:.74f);
                return;
            }
            for(int i=FirstCamp;i<StopCamp;i++)
                if(HearthRow(i-FirstCamp-1).Contains(p)){ChooseCamp(i,true);return;}
            for(int i=0;i<total;i++)
                if(ChartSite(i).Contains(p)){chartGuard=i;confirm=true;break;}
            if(land.Contains(p))
            {
                float d=Pow(Glyph*.5f+4,2);
                int nearest=-1,kind=-1;
                void Test(Vector2 q,int id,int type)
                {
                    float metric=(q-p).sqrMagnitude;
                    if(!OnSheet(q,6) || metric>d)return;
                    nearest=id;kind=type;d=metric;
                }
                for(int i=0;i<Marches.Signals.Length;i++)Test(Plot(Marches.Signals[i]),i,0);
                for(int i=-1;i<Marches.Hearths.Length;i++)Test(Plot(CampPosition(i)),i,1);
                for(int i=0;i<=Hearthfires.Summit;i++)Test(Plot(GoalPoint(i)),i,2);
                for(int a=1;a<=3;a++)
                for(int j=0;j<excursions[a].Length;j++)
                    if(ShowSite(a,j))Test(Plot(excursions[a][j].point),j,2+a);
                if(kind<0){mapHeld=true;grab=p;return;}
                if(kind==0){SetWaypoint(Plot(Marches.Signals[nearest]));return;}
                if(kind==1){ChooseCamp(nearest,false);return;}
                if(province!=kind-2){province=kind-2;chartIndex=FirstCamp;}
                chartGuard=nearest;confirm=true;
            }
        }
        if(!confirm && !(press && travelButton.Contains(p)))return;
        if(chartGuard>=0)
        {
            if(province!=0)FollowSite(chartGuard);
            else if(chartGuard==Hearthfires.Summit?!game.Aligned:!game.Victory(chartGuard))
            {
                Track(chartGuard+1);
                var goal=GoalPoint(chartGuard);
                if(!OnSheet(Plot(goal),20))FocusOn(new(goal.x,goal.z),665);
            }
            return;
        }
        if(CanTravel && game.Lit(chartIndex))
        {
            if(AtChartHearth)BeginMeditation(chartIndex);
            else Rest(chartIndex);
        }
    }

    bool ShowSite(int area,int id)=>id==0 || area==province && chartExtent<1690 || chartExtent<820;
    // At world scale a full skull or flame is less than ten pixels wide.
    // Keep each class legible against snow and shadow with solid ink,
    // restoring its full symbol on hover or on the regional sheet.
    void ChartMark(Vector2 point,int symbol,Color ink,bool active,bool guardian=false)
    {
        float size=Glyph;
        if(size<16 && !active)
        {
            ui.Disc(point,size+1,Void);
            if(guardian)
            {
                Diamond(point,size*.72f,ink);
                Diamond(point,size*.28f,Void);
            }
            else
            {
                ui.Disc(point,size*.65f,ink);
                ui.Disc(point,size*.34f,Void);
            }
            return;
        }
        if(active)
        {
            size=Max(size,20);
            ui.Ring(point,size+8,ink);
        }
        ui.Disc(point,size,Void);
        ui.Ring(point,size,ink);
        if(symbol<0)ui.Type(point.x-12,point.y-11,24,"✓",14,Glow,MiddleCenter);
        else ui.Icon(point,size*.84f,symbol,ink);
    }
    void DrawRelief()
    {
        if(chart==null)chart=MakeChart();
        float span=chartExtent/mapSpan;
        GUI.color=Color.white;
        GUI.DrawTextureWithTexCoords(land,chart,new((chartLeft-mapWest)/mapSpan,
            1-(mapNorth-chartTop)/mapSpan-span,span,span),false);
        DrawSites();
        for(int i=1;i<8;i++)
        {
            float d=land.width*i/8;
            Box(land.x+d,land.y,1,land.height,A(Paper,.045f));
            Box(land.x,land.y+d,land.width,1,A(Paper,.045f));
        }
        ui.Icon(new(61,152),38,Insignia.Compass,Gold);
        ui.Type(42,111,38,"N",15,Paper,MiddleCenter,true,true);
        void Label(int x,int z,string text)
        {
            var p=Plot(new Vector2(x,z));
            if(p.x<land.x+58 || p.x>land.xMax-58 || p.y<land.y+39 || p.y>land.yMax-25)return;
            ui.Type(p.x-78,p.y-10,156,text,14,A(Paper,.93f),MiddleCenter,true,true);
        }
        if(chartExtent<991)
        {
            Label(-202,-55,"Lanternglass Fen");Label(207,-53,"Firwood");
            Label(80,-212,"Dark Pass");Label(-221,-296,"Saffron Sea");
            Label(-14,-393,"Sun Court");Label(222,-289,"Saint’s Meadow");
            Label(-37,-477,"Crown Pass");Label(-128,-577,"Starfall");
        }
        else Label(42,-414,"Orra");
        Label(-599,-99,"Hartwood");Label(-775,-433,"Stag’s Rise");
        Label(-633,-838,"White Stair");Label(-758,-1310,"Hanging Abbey");
        Label(671,-220,"Jade Wells");Label(717,-479,"Salt Gardens");
        Label(674,-891,"Glasswind Rift");Label(728,-1312,"Sunken Crown");
        Label(1,-1118,"Glassmere");Label(-637,-1644,"Black Orchard");
        Label(642,-1614,"Ivory Steps");Label(-213,-1420,"Windharp Vale");
        Label(14,-1849,"Dawnwatch");
        for(int i=0;i<Marches.Signals.Length;i++)
        {
            var at=Plot(Marches.Signals[i]);
            if(!OnSheet(at,7))continue;
            int school=game.Signal(i);
            Color ink=school>=0?Studies.Ink[school]:Paper;
            if(school>=0)ui.Halo(at,Glyph*2,A(ink,.63f));
            if((ui.pointer-at).sqrMagnitude<14*14)ui.Ring(at,Glyph+7,ink);
            ui.Disc(at,Glyph,Void);ui.Icon(at,Glyph-1,Insignia.Lantern,ink);
        }
        for(int i=-1;i<Marches.Hearths.Length;i++)
        {
            var at=Plot(CampPosition(i));if(!OnSheet(at,6))continue;
            bool lit=game.Lit(i);
            Color ink=lit?Gold:Muted;
            bool hover=(ui.pointer-at).sqrMagnitude<144 ||
                i>=FirstCamp && i<StopCamp && HearthRow(i-FirstCamp-1).Contains(ui.pointer);
            ChartMark(at,Insignia.Camp,ink,hover || i==chartIndex && chartGuard<0);
        }
        for(int i=0;i<=Hearthfires.Summit;i++)
        {
            var at=Plot(GoalPoint(i));if(!OnSheet(at,6))continue;
            bool lens=i==Hearthfires.Summit,done=lens?game.Aligned:game.Victory(i);
            var ink=done?Glow:!lens && props.hunt.Elites[i].Level>game.level+2?Rust:Gold;
            if(i==goalIndex)ui.Halo(at,2.6f*Glyph,A(Gold,.63f));
            bool active=i==goalIndex || (at-ui.pointer).sqrMagnitude<144 ||
                province==0 && (i==chartGuard || ChartSite(i).Contains(ui.pointer));
            ChartMark(at,done?-1:lens?Insignia.Key:Insignia.Skull,ink,active,true);
        }
        for(int area=1;area<=3;area++)
        for(int i=0;i<excursions[area].Length;i++)
        {
            if(!ShowSite(area,i))continue;
            var at=Plot(excursions[area][i].point);
            if(!OnSheet(at,9))continue;
            if(province==area && (i==chartGuard || ChartSite(i).Contains(ui.pointer)))ui.Ring(at,Glyph+9,Gold);
            if(i==0)
            {
                Diamond(at,Glyph*.89f,Gold);Diamond(at,Glyph*.75f,Void);
                ui.Icon(at,Glyph*.79f,Insignia.Key,Gold);
            }
            else {Diamond(at,8,Void);Diamond(at,5,Paper);}
        }
        if(game.pin==Journey.Waypoint)
        {
            var marker=Plot(GoalPoint(goalIndex));
            if(OnSheet(marker,4))
            {
                ui.Halo(marker,56,A(Gold,.72f));
                Diamond(marker,16,Gold);Diamond(marker,12,Void);Diamond(marker,6,Gold);
                if(marker.y>land.y+30)Line(marker-Vector2.up*10,marker-Vector2.up*30,Gold,2);
                ui.Ring(marker,35,Gold);
            }
        }
        if(game.pin<0)
        {
            var bell=Plot(GoalPoint(goalIndex));
            if(OnSheet(bell,6))
            {
                ui.Halo(bell,62,A(Gold,.72f));ui.Disc(bell,24,Void);
                ui.Icon(bell,25,Grimoire.Bell,Gold);ui.Ring(bell,32,Gold);
                ui.Type(347,663,262,GoalName(goalIndex)+"    ·    "+bells.District(-1-game.pin),15,Gold,MiddleRight,true,true);
            }
        }
        var here=Plot(Player);
        if(OnSheet(here,5))
        {
            Vector2 d0=new(Sin(yaw*Deg2Rad),-Cos(yaw*Deg2Rad));
            var v=Vector2.Perpendicular(d0)*5.5f;
            var tip=here+d0*10;
            ui.Disc(here,15,Void);ui.Halo(here,53,A(Glow,.8f));
            Line(here-v-d0*5,tip,Glow,3);Line(here+v-d0*5,tip,Glow,3);ui.Disc(here,6,Paper);
        }
        int rule=chartExtent>1450?250:chartExtent>500?100:50;
        ui.Type(51,649,180,rule+" m",14,Paper,shadow:true);
        Box(52,673,rule*land.width/chartExtent,2,Paper);
        for(int i=0;i<4;i++)
        {
            Image(MapTool(i),Texture2D.whiteTexture,A(Void,.86f));
            ui.Button(MapTool(i),tools[i],i==0 && chartExtent>=mapSpan);
        }
        Frame(land,Copper);
        ui.Type(33,697,591,ChartHint(),14,Muted,MiddleCenter);
    }

    void DrawChart()
    {
        if(game.finished)
            ui.Button(huntsButton,InBattle?"Leave combat to change":game.ascended?"V    Return to first hunts":"V    Ascended hunts",game.ascended,CanTravel);
        for(int i=0;i<4;i++)ui.Button(ChartTab(i),provinces[i],province==i,true,null,15);
        if(planOpen){DrawPlan();return;}
        DrawRelief();
        if(province>0)
        {
            Image(planButton,Texture2D.whiteTexture,A(Void,.9f));
            ui.Button(planButton,"L    Floor plans");
        }
        ui.Type(659,137,232,"Hearths",20,Paper,MiddleLeft,true);
        ui.Type(911,137,241,province==0?"Guardians":"Landmarks",20,Paper,MiddleLeft,true);
        if(province==0)ui.Type(1078,141,73,Defeated+" / 10",15,Muted,MiddleRight);
        else
        {
            int collected=treasures.Tally(game,province,-1,out int total);
            ui.Type(1050,141,101,$"Relics  {collected} / {total}",15,collected==total?Glow:Muted,MiddleRight);
        }
        Box(653,167,503,1,A(Copper,.55f));
        for(int i=FirstCamp;i<StopCamp;i++)
        {
            var r=HearthRow(i-FirstCamp-1);
            var at=Plot(CampPosition(i));
            bool selected=i==chartIndex && chartGuard<0;
            bool lit=game.Lit(i),hover=r.Contains(ui.pointer) || OnSheet(at) && (ui.pointer-at).sqrMagnitude<144;
            Color tint=lit?Gold:Muted;
            if(selected || hover)Image(r,Texture2D.whiteTexture,A(tint,hover?.16f:.112f));
            ui.Icon(new(r.x+16,r.center.y),21,Insignia.Camp,tint);
            ui.Type(r.x+36,r.y+3,184,Hearthfires.Name(i),15,lit?Paper:Muted);
            if(i==game.camp)Diamond(new(r.xMax-12,r.center.y),6,Gold);
        }
        for(int i=0;i<RightCount;i++)
        {
            var r=ChartSite(i);
            if(province!=0)
            {
                var site=excursions[province][i];
                var marker=Plot(site.point);
                bool over=r.Contains(ui.pointer) || OnSheet(marker) && (ui.pointer-marker).sqrMagnitude<144;
                if(over || chartGuard==i)Image(r,Texture2D.whiteTexture,A(Gold,over?.14f:.09f));
                if(i==0 && game.Victory(Hunt.LegacyBit(province-1)))
                    ui.Type(r.x+2,r.y+3,34,"✓",15,Glow,MiddleCenter);
                else if(i==0)ui.Icon(new(r.x+19,r.center.y),20,Insignia.Key,Gold);
                else Diamond(new(r.x+19,r.center.y),6,Muted);
                ui.Type(r.x+40,r.y+3,r.width-53,site.name,15,i==0?Gold:Paper);
                if(TrackedSite(i))Diamond(new(r.xMax-8,r.center.y),7,Gold);
                continue;
            }
            bool lens=i==Hearthfires.Summit,done=lens?game.Aligned:game.Victory(i);
            int level=lens?0:props.hunt.Elites[i].Level;
            Color tint=done?Glow:level>game.level+2?Rust:Gold;
            var at=Plot(GoalPoint(i));
            bool hover=r.Contains(ui.pointer) || OnSheet(at) && (ui.pointer-at).sqrMagnitude<144;
            if(chartGuard==i || hover)Image(r,Texture2D.whiteTexture,A(tint,hover?.14f:.09f));
            if(i==goalIndex)Diamond(new(r.xMax-9,r.center.y),7,Gold);
            ui.Type(r.x+2,r.y+3,40,done?"✓":lens?"◇":level.ToString(),15,tint,MiddleCenter);
            ui.Type(r.x+43,r.y+3,r.width-56,lens?"The Last Lens":GoalName(i),15,done?Muted:Paper);
        }
        if(province>0)
        {
            int legacy=province-1;
            bool won=game.Victory(Hunt.LegacyBit(legacy));
            var boss=props.hunt.Legacies[legacy];
            string name=won?boss.Title+"  ✓":boss.Title+"  ·  Lv "+boss.Level;
            int y=province==3?455:390;
            ui.Type(657,y,238,name,16,won?Glow:Gold,MiddleLeft,true);
            string clue=province switch{
                1=>"Cross Riven Gorge. The abbey has a passage beneath the nave and a sky bridge above the choir.",
                2=>"Seek the Sunken Crown across the canal. Cross the deck or follow the canyon below.",
                _=>"Follow the last light to Dawnwatch."
            };
            ui.Say(new(657,y+29,230,522-y-29),clue,15,Muted,UpperLeft,false,true);
        }
        Box(653,529,503,1,A(Copper,.39f));
        if(chartGuard>=0 && province!=0)
        {
            var site=excursions[province][chartGuard];
            ui.Type(652,543,509,site.name,21,Gold,MiddleCenter,true);
            int collected=treasures.Tally(game,province,chartGuard,out int total);
            string finds=total>0?$"    ·    Relics  {collected} / {total}":"";
            ui.Type(649,582,515,Marches.Region(site.point.x,site.point.y)+"    ·    "+
                RoundToInt((site.point-new Vector2(Player.x,Player.z)).magnitude)+" m away"+finds,16,Paper,MiddleCenter);
            ui.Button(travelButton,TrackedSite(chartGuard)?"Remove compass pin":"Track on compass",TrackedSite(chartGuard));
        }
        else if(chartGuard>=0)
        {
            ui.Type(652,543,509,GoalName(chartGuard),21,Gold,MiddleCenter,true);
            bool clear=chartGuard==Hearthfires.Summit?game.Aligned:game.Victory(chartGuard);
            string detail=clear?"Completed":chartGuard==Hearthfires.Summit?"Defeat the Keeper and align the Lens":
                "Level "+props.hunt.Elites[chartGuard].Level+"    ·    "+RoundToInt((GoalPoint(chartGuard)-Player).magnitude)+" m away";
            ui.Type(649,582,515,detail,16,Paper,MiddleCenter);
            ui.Button(travelButton,clear?"Select a hearth to travel":game.pin==chartGuard+1?"Return to automatic tracking":"Track on compass",goalIndex==chartGuard,!clear);
        }
        else
        {
            bool lit=game.Lit(chartIndex);
            ui.Type(652,543,509,Hearthfires.Name(chartIndex),21,Gold,MiddleCenter,true);
            string info=lit?AtChartHearth?"Meditate to gain levels, study spells and revive common foes.":
                "Travel restores your health and revives common foes.":$"Find the hearth {RoundToInt((CampPosition(chartIndex)-new Vector2(Player.x,Player.z)).magnitude)} m away and press E to kindle it.";
            ui.Say(new(657,578,504,56),info,16,Muted,MiddleCenter,false,true);
            ui.Button(travelButton,!lit?"Unlit hearth":InBattle?"Leave combat to travel":AtChartHearth?"Meditate here":"Travel to "+Hearthfires.Name(chartIndex),
                CanTravel && lit,CanTravel && lit);
        }
    }
}
