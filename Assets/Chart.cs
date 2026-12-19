using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.TextAnchor;
using static InkUI;

public sealed partial class Courtyard
{
    // North is up. Relief comes from the same metre samples used for movement.
    // Keeping some margin above the court leaves room for the player arrow.
    const float chartExtent=718,chartTop=22,chartLeft=-359;
    static readonly Rect land=new(33,102,591,591),travelButton=new(660,642,489,48);
    static readonly Rect huntsButton=new(228,23,220,39);
    static Rect HearthRow(int i)=>new(653,150+34*(i+1),237,32);
    static Rect HuntRow(int i)=>new(905,150+34*i,253,32);
    Texture2D chart;
    int chartGuard=-1;
    static Vector2 Plot(Vector2 at)=>new(land.x+(at.x-chartLeft)*land.width/chartExtent,
                                        land.y+(chartTop-at.y)*land.height/chartExtent);
    static Vector2 Plot(Vector3 at)=>Plot(new Vector2(at.x,at.z));
    static bool Location(Vector2 p,out Vector2Int target)
    {
        int x=RoundToInt(chartLeft+(p.x-land.x)*chartExtent/land.width);
        int z=RoundToInt(chartTop-(p.y-land.y)*chartExtent/land.height);
        target=new Vector2Int(x,z);
        return x>=Marches.West && x<=Marches.East && z>=Marches.South && z<=Marches.North;
    }
    void SetWaypoint(Vector2 p)
    {
        if(!Location(p,out var dest))return;
        if(game.pin==Journey.Waypoint && (Plot(GoalPoint(goalIndex))-p).sqrMagnitude<13*13)
        {
            Track(0);return;
        }
        game.pinX=dest.x;game.pinZ=dest.y;
        game.pin=Journey.Waypoint;
        FindGoal();SaveSoon();
    }
    string ChartHint()
    {
        // Show the local opposition at a point without revealing individual
        // ambushes. Use original patrol centres so travelling hunters cannot
        // turn a harmless road into a high-level area on the map.
        if(!Location(ui.pointer,out var dest))return game.pin==0?
            "Right-click the map to set a pin":"Right-click to set a pin    ·    Backspace clears tracking";
        int signal=SignalAt(dest,16);
        if(signal>=0)return SignalHint(signal,true);
        int low=int.MaxValue,high=0;
        var hunt=props.hunt;
        for(int i=hunt.Elites.Length;i<hunt.Count;i++)
        {
            var mob=hunt.At(i);
            var v=new Vector2(mob.home.x-dest.x,mob.home.z-dest.y);
            if(v.sqrMagnitude>48*48)continue;
            low=Min(low,mob.Level);high=Max(high,mob.Level);
        }
        string levels=high==0?"":low==high?"    ·    Lv "+low:$"    ·    Lv {low}–{high}";
        string hint=game.pin==Journey.Waypoint?"RMB move pin    ·    Backspace clear":"RMB set pin";
        return Marches.Region(dest.x,dest.y)+levels+"    ·    "+hint;
    }

    static Texture2D MakeChart()
    {
        const int n=(int)chartExtent;
        var map=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Orra / relief",wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[n*n];
        var h=new float[n*n];
        float floor=chartTop-chartExtent;
        for(int j=0;j<n;j++)for(int i=0;i<n;i++)h[i+j*n]=Marches.Height(i+chartLeft,j+floor);
        for(int j=0;j<n;j++)
        for(int i=0;i<n;i++)
        {
            int k=i+j*n;
            float x=i+chartLeft,z=j+floor,y=h[k];
            float west=h[j*n+Max(0,i-1)],east=h[j*n+Min(n-1,i+1)];
            float north=h[Min(n-1,j+1)*n+i],south=h[Max(0,j-1)*n+i];
            float slope=(east-west+south-north)*.5f;
            float norm=Sqrt(1+.25f*((east-west)*(east-west)+(north-south)*(north-south)));
            float brightness=Clamp((1+.55f*slope)/norm,.24f,1.44f);
            float grain=PerlinNoise((x+940)*.071f,(z+821)*.071f);
            float variance=(grain-.5f)*32;
            float snow=SmoothStep(0,1,InverseLerp(-424,-618,z+variance));
            float dusk=SmoothStep(0,1,InverseLerp(-218,-288,z+variance));
            float dry=SmoothStep(0,1,InverseLerp(74,-179,x+variance))*dusk;
            float forest=SmoothStep(0,1,InverseLerp(88,191,x+variance));
            float fen=SmoothStep(0,1,InverseLerp(-86,-153,x+variance))*(1-dusk);
            var fields=Color.Lerp(new Color(.284f,.345f,.265f),new(.104f,.259f,.21f),forest);
            fields=Color.Lerp(fields,new(.116f,.269f,.264f),fen);
            fields=Color.Lerp(fields,new(.55f,.363f,.205f),dry);
            fields=Color.Lerp(fields,new(.318f,.391f,.452f),snow);
            var stone=Color.Lerp(new Color(.363f,.32f,.28f),new(.59f,.655f,.67f),snow);
            Color top=Color.Lerp(fields,stone,Clamp01((norm-1)*1.7f));
            top=Color.Lerp(top,new(.79f,.84f,.81f),snow*InverseLerp(92,157,y));
            if(Marches.WaterDepth(x,z)>.015f)top=new(.095f,.361f,.381f);
            if(FloorToInt(y/5)!=FloorToInt(north/5) || FloorToInt(y/5)!=FloorToInt(east/5))brightness*=.77f;
            brightness*=.91f+.21f*grain+(((k*7919 ^ k*113 ^ (k<<3))&63)-31)*.0025f;
            float border=Min(Min(x-Marches.West,Marches.East-x),Min(z-Marches.South,Marches.North-z));
            top=Color.Lerp(Night,top*brightness,SmoothStep(0,1,InverseLerp(0,44,border)));
            top.a=1;
            pixels[k]=top;
        }
        // Burn the road network into a single texture to avoid hundreds of GUI calls.
        foreach(var path in Marches.Trails)
        for(int j=1;j<path.Length;j++)
        {
            Vector2 a=path[j-1],b=path[j],v=b-a;
            for(int z=FloorToInt(Min(a.y,b.y))-3;z<=CeilToInt(Max(a.y,b.y))+3;z++)
            for(int x=FloorToInt(Min(a.x,b.x))-3;x<=CeilToInt(Max(a.x,b.x))+3;x++)
            {
                if(z<floor || z>=chartTop || x<chartLeft || x>=chartLeft+n)continue;
                int k=(int)(x-chartLeft+(z-floor)*n);
                Vector2 d=new Vector2(x,z)-a;
                float distance=(d-v*Clamp01(Vector2.Dot(d,v)/Max(.001f,v.sqrMagnitude))).magnitude;
                if(distance>2.8f)continue;
                Color c=pixels[k];
                pixels[k]=Color.Lerp(c,distance<1.37f?Gold:Void,distance<1.37f?.67f:.28f);
            }
        }
        map.SetPixels32(pixels);map.Apply(true,true);return map;
    }

    void ChartInput(Vector2 p,bool press,bool confirm,int y,int x)
    {
        int total=Hearthfires.Summit+1;
        if(x!=0)chartGuard=chartGuard<0?(goalIndex<0 || goalIndex>=total?0:goalIndex):-1;
        if(y!=0)
        {
            if(chartGuard>=0)chartGuard=(chartGuard+total+y)%total;
            else chartIndex=(chartIndex+1+total+y)%total-1;
        }
        if(press)
        {
            for(int i=0;i<Marches.Signals.Length;i++)
                if((Plot(Marches.Signals[i])-p).sqrMagnitude<14*14)
                {
                    SetWaypoint(Plot(Marches.Signals[i]));return;
                }
            for(int i=-1;i<total-1;i++)
                if(HearthRow(i).Contains(p) || (Plot(CampPosition(i))-p).sqrMagnitude<15*15)
                {
                    chartIndex=i;chartGuard=-1;
                    return;
                }
            for(int i=0;i<total;i++)
                if(HuntRow(i).Contains(p) || (Plot(GoalPoint(i))-p).sqrMagnitude<15*15)
                {
                    chartGuard=i;confirm=true;break;
                }
        }
        if(chartGuard>=0 && (confirm || press && travelButton.Contains(p)))
        {
            if(chartGuard==Hearthfires.Summit?!game.Aligned:!game.Victory(chartGuard))Track(chartGuard+1);
            return;
        }
        if((confirm || press && travelButton.Contains(p)) && CanTravel && game.Lit(chartIndex))Rest(chartIndex);
    }
    void DrawChart()
    {
        if(game.finished)
            ui.Button(huntsButton,InBattle?"Leave combat to change":game.ascended?"V    Return to first hunts":"V    Ascended hunts",game.ascended,CanTravel);
        if(chart==null)chart=MakeChart();
        Image(land,chart,Color.white);Frame(land,Copper);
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
            ui.Type(p.x-68,p.y-10,136,text,14,A(Paper,.9f),MiddleCenter,true,true);
        }
        Label(-202,-55,"Lanternglass Fen");Label(207,-53,"Firwood");
        Label(80,-212,"Dark Pass");Label(-221,-296,"Saffron Sea");
        Label(-14,-393,"Sun Court");Label(222,-289,"Saint’s Meadow");
        Label(-37,-477,"Crown Pass");Label(-128,-577,"Starfall");
        for(int i=0;i<Marches.Signals.Length;i++)
        {
            var at=Plot(Marches.Signals[i]);
            int school=game.Signal(i);
            Color ink=school>=0?Studies.Ink[school]:Paper;
            if(school>=0)ui.Halo(at,43,A(ink,.63f));
            if((ui.pointer-at).sqrMagnitude<14*14)ui.Ring(at,28,ink);
            ui.Disc(at,20,Void);ui.Icon(at,19,Insignia.Lantern,ink);
        }
        ui.Type(659,101,228,"Hearths",21,Paper,MiddleLeft,true);
        ui.Type(912,101,242,"Guardians",21,Paper,MiddleLeft,true);
        ui.Type(1078,104,73,Defeated+" / 10",15,Muted,MiddleRight);
        Box(653,137,503,1,A(Copper,.53f));
        for(int i=-1;i<Marches.Hearths.Length;i++)
        {
            Rect r=HearthRow(i);
            var at=Plot(CampPosition(i));
            bool selected=i==chartIndex && chartGuard<0;
            bool light=game.Lit(i),hover=r.Contains(ui.pointer) || (ui.pointer-at).sqrMagnitude<225;
            Color tint=light?Gold:Muted;
            if(selected || hover)
            {
                Image(r,Texture2D.whiteTexture,A(tint,hover?.15f:.106f));
                ui.Ring(at,33,Gold);
            }
            ui.Icon(new(r.x+16,r.center.y),22,Insignia.Camp,tint);
            ui.Type(r.x+36,r.y+4,190,Hearthfires.Name(i),15,light?Paper:Muted);
            if(i==game.camp)Diamond(new(r.xMax-12,r.center.y),6,Gold);
            ui.Disc(at,21,Void);ui.Ring(at,21,tint);ui.Icon(at,17,Insignia.Camp,tint);
        }
        for(int i=0;i<=Hearthfires.Summit;i++)
        {
            var r=HuntRow(i);
            bool lens=i==Hearthfires.Summit,selected=chartGuard==i,done=lens?game.Aligned:game.Victory(i);
            int level=lens?0:props.hunt.Elites[i].Level;
            Color tint=done?Glow:level>game.level+2?Rust:Gold;
            var at=Plot(GoalPoint(i));
            bool hover=r.Contains(ui.pointer) || (ui.pointer-at).sqrMagnitude<225;
            if(selected || hover)Image(r,Texture2D.whiteTexture,A(tint,hover?.14f:.09f));
            if(i==goalIndex)
            {
                Diamond(new(r.xMax-9,r.center.y),7,Gold);ui.Halo(at,61,A(Gold,.65f));
            }
            if(selected || i==goalIndex || hover)ui.Ring(at,32,tint);
            ui.Type(r.x+2,r.y+4,40,done?"✓":lens?"◇":level.ToString(),15,tint,MiddleCenter);
            ui.Type(r.x+43,r.y+4,r.width-56,lens?"The Last Lens":GoalName(i),15,done?Muted:Paper);
            ui.Disc(at,21,Void);ui.Ring(at,21,tint);
            if(done)ui.Type(at.x-12,at.y-11,24,"✓",14,Glow,MiddleCenter);
            else ui.Icon(at,16,lens?Insignia.Key:Insignia.Skull,tint);
        }
        if(game.pin==Journey.Waypoint)
        {
            var marker=Plot(GoalPoint(goalIndex));
            ui.Halo(marker,68,A(Gold,.72f));
            Diamond(marker,18,Gold);Diamond(marker,14,Void);Diamond(marker,8,Gold);
            Line(marker-Vector2.up*10,marker-Vector2.up*30,Gold,2);
            ui.Ring(marker,37,Gold);
        }
        if(game.pin<0)
        {
            var bell=Plot(GoalPoint(goalIndex));
            ui.Halo(bell,72,A(Gold,.72f));ui.Disc(bell,24,Void);
            ui.Icon(bell,25,Grimoire.Bell,Gold);ui.Ring(bell,32,Gold);
            ui.Type(347,663,262,GoalName(goalIndex)+"    ·    "+bells.District(-1-game.pin),15,Gold,MiddleRight,true,true);
        }
        var here=Plot(Player);
        Vector2 d0=new Vector2(Sin(yaw*Deg2Rad),-Cos(yaw*Deg2Rad));
        var v=Vector2.Perpendicular(d0)*5.5f;
        var tip=here+d0*10;
        ui.Disc(here,15,Void);ui.Halo(here,53,A(Glow,.8f));
        Line(here-v-d0*5,tip,Glow,3);Line(here+v-d0*5,tip,Glow,3);ui.Disc(here,6,Paper);
        ui.Type(51,649,180,"100 m",14,Paper,shadow:true);
        Box(52,673,100*land.width/chartExtent,2,Paper);
        ui.Type(33,697,591,ChartHint(),14,Muted,MiddleCenter);
        ui.Type(652,543,509,chartGuard<0?Hearthfires.Name(chartIndex):GoalName(chartGuard),21,Gold,MiddleCenter,true);
        if(chartGuard>=0)
        {
            bool clear=chartGuard==Hearthfires.Summit?game.Aligned:game.Victory(chartGuard);
            string detail=clear?"Completed":chartGuard==Hearthfires.Summit?"Defeat the Keeper and align the Lens":
                "Level "+props.hunt.Elites[chartGuard].Level+"    ·    "+RoundToInt((GoalPoint(chartGuard)-Player).magnitude)+" m away";
            ui.Type(649,582,515,detail,16,Paper,MiddleCenter);
            ui.Button(travelButton,clear?"Select a hearth to travel":game.pin==chartGuard+1?"Return to automatic tracking":"Track on compass",goalIndex==chartGuard,!clear);
        }
        else
        {
            bool lit=game.Lit(chartIndex);
            ui.Say(new(657,578,504,56),lit?"Select a guardian to track it. Travelling revives common foes and restores your health.":"Find the hearth and press E beside its flame to unlock travel.",16,Muted,MiddleCenter,false,true);
            ui.Button(travelButton,!lit?"Unlit hearth":InBattle?"Leave combat to travel":chartIndex==game.camp?"Rest here":"Travel to "+Hearthfires.Name(chartIndex),
                CanTravel && lit,CanTravel && lit);
        }
    }
}
