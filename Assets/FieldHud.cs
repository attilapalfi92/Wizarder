using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static UnityEngine.TextAnchor;
using static InkUI;
using static Grimoire;

public sealed partial class Courtyard
{
    InkUI ui;
    Vector2 PageOffset=>new((Width-1200)*.5f,(Height-732)*.5f);
    static readonly string[] directions={"N","NE","E","SE","S","SW","W","NW"};

    partial void DrawInterface(float w,float h)
    {
        ui??=new InkUI();
        var mouse=Mouse.current;
        ui.pointer=mouse==null?new(-100,-100):Point(mouse);
        if(Paused)
        {
            if(panel!=Overlay.Meditation)Box(0,0,w,h,A(Void,.64f));
            GUI.matrix*=Matrix4x4.Translate(PageOffset);
            ui.pointer-=PageOffset;
            if(panel==Overlay.Meditation)DrawMeditation();
            else DrawPanel();
        }
        else if(combat.Dead)DrawDefeat(w,h);
        else
        {
            if(combat.Wince>0)Box(0,0,w,h,new(.62f,.043f,.007f,combat.Wince*.19f));
            if(wheel.Visible)DrawWheel(w,h);
            else DrawAim(w,h);
            DrawWindups(w,h);
            DrawCorners(w,h);
            DrawVitals();
            if(Reviewing)DrawYardLabel(w);
            else if(!game.practice)DrawRoute(w);
            if(!wheel.Visible)DrawMessages(w,h);
            if(!wheel.Visible)DrawBar(w,h);
        }
        GUI.color=Color.white;
    }
    void DrawDefeat(float w,float h)
    {
        Box(0,0,w,h,new(.059f,.007f,.015f,.68f));
        ui.Rule(new(w*.5f,h*.46f-37),400,Gold);
        ui.Type(0,h*.46f-20,w,"Aurel has fallen",43,Paper,MiddleCenter,true);
        string destination=game.practice?"the courtyard":Hearthfires.Name(game.camp);
        ui.Type(0,h*.46f+50,w,"R     Return to "+destination,20,Gold,MiddleCenter);
        if(!game.practice)ui.Type(0,h*.46f+94,w,"You keep your experience, spells and relics.",15,Muted,MiddleCenter);
    }
    void DrawCorners(float w,float h)
    {
        if(Event.current.type!=EventType.Repaint)return;
        void Corner(bool right,bool bottom,float width,float height,float alpha)
        {
            GUI.color=A(Void,alpha);
            var rect=new Rect(right?w-width:0,bottom?h-height:0,width,height);
            GUI.DrawTextureWithTexCoords(rect,ui.pen.shade,new Rect(right?1:0,bottom?1:0,right?-1:1,bottom?-1:1));
        }
        bool message=game.practice || game.Potential>game.level || game.Free>0;
        Corner(false,false,455,message?204:166,.816f);
        Corner(true,false,Reviewing?498:451,157,.79f);
        if(wheel.Visible)return;
        if(game.known!=0)Corner(true,true,390,113,.804f);
        if(!game.practice && game.level==1 && Since(entered)<59)Corner(false,true,445,161,.79f);
    }
    void DrawVitals()
    {
        Vector2 p=new(50,59);
        ui.Disc(p,57,A(Void,.82f));
        ui.Ring(p,57,Gold);ui.Ring(p,62,A(Copper,.68f));
        if(game.practice && !Reviewing)ui.Icon(p,36,Insignia.Compass,Gold);
        else ui.Type(p.x-27,p.y-17,54,game.level.ToString(),24,Paper,MiddleCenter,true);
        ui.Type(91,20,181,Reviewing?"Developer yard":game.practice?combat.Sandbox?"Free casting":"Practice hunt":"Aurel",19,Paper,MiddleLeft,true,true);
        ui.Type(252,24,65,combat.Health+" HP",13,Paper,MiddleRight,false,true);
        Box(91,53,226,10,A(Void,.83f));
        Box(92,54,224*combat.Health*.01f,8,new(.74f,.189f,.12f));
        Box(92,54,224*combat.Health*.01f,2,new(.98f,.47f,.24f));
        Box(91,68,226,5,A(Void,.9f));
        Box(92,69,224*combat.DodgeReady,3,Glow);
        if(game.practice)
        {
            ui.Type(28,92,335,Reviewing?"F12   Tools     F11   Attacks "+(combat.Sandbox?"off":"on"):"F9   Journey     F11   Toggle damage",14,Gold,shadow:true);
            ui.Type(28,114,343,$"Power  {craft.Power}%   − +      Cast  {craft.Speed}%   [  ]",13,Paper,shadow:true);
        }
        else
        {
            float fraction=game.Mastered?1:Clamp01(game.xp/(float)game.ToNext);
            Box(91,79,226,4,A(Void,.83f));Box(92,80,224*fraction,2,Gold);
            string counter=game.Mastered?"Master of the four schools":$"{game.xp} / {game.ToNext} XP";
            ui.Type(91,85,game.Mastered?226:153,counter,13,Paper,shadow:true);
            if(!game.Mastered && Since(xpAt)<3.28f)ui.Type(218,85,98,"+"+gained+" XP",14,Gold,MiddleRight,false,true);
            if(game.Potential>game.level || game.Free>0)
            {
                ui.Icon(new(37,124),19,Insignia.Point,Gold);
                string hint=game.Potential>game.level?"X    Meditate to reach level "+game.Potential:
                    "X    Meditate to spend "+game.Free+(game.Free==1?" point":" points");
                ui.Type(55,111,286,hint,15,Gold,shadow:true);
            }
        }
    }
    float Relative(Vector3 p)=>DeltaAngle(yaw,Atan2(p.x-Player.x,p.z-Player.z)*Rad2Deg);
    void DrawRoute(float w)
    {
        float mid=w*.5f;
        Image(new(mid-243,3,486,62),ui.pen.band,A(Void,.73f));
        Box(mid-148,43,296,1,A(Gold,.53f));
        int centre=RoundToInt(yaw/15);
        for(int i=centre-3;i<=centre+3;i++)
        {
            float dx=DeltaAngle(yaw,i*15)*3.12f;
            if(Abs(dx)>148)continue;
            float alpha=Clamp01((151-Abs(dx))*.047f);
            if(i%3==0)ui.Type(mid+dx-21,14,42,directions[(i/3%8+8)%8],14,A(Paper,alpha),MiddleCenter,true,true);
            Box(mid+dx,38,1,i%3==0?9:5,A(Paper,alpha));
        }
        Diamond(new(mid,43),4.5f,Gold);
        bool guided=GuideToGate(Player,out var lead,out int leftToWalk,out var destination);
        if(goalIndex>=0)
        {
            var pos=guided?lead:GoalPoint(goalIndex);
            float bearing=Relative(pos);
            float dx=Clamp(bearing*3.12f,-155,155);
            var ink=guided?Glow:Gold;
            Vector2 centrePoint=new(mid+dx,43);
            ui.Halo(centrePoint,30,A(ink,.5f));Diamond(centrePoint,7,ink);
            Diamond(centrePoint,3,Void);
            if(guided && Abs(bearing)>49)
            {
                var tip=centrePoint+Vector2.right*(Sign(dx)*14);
                var tail=tip-Vector2.right*(Sign(dx)*5);
                Line(tip,tail+Vector2.up*5,ink,2);
                Line(tip,tail-Vector2.up*5,ink,2);
            }
        }
        float left=w-373;
        string objective=graves.Objective(Player);
        ui.Type(left,22,342,region??Marches.Region(Player.x,Player.z),21,Paper,MiddleRight,true,true);
        string line=guided?destination+"    ·    "+leftToWalk+" m by road":GoalName(goalIndex);
        if(!guided && goalIndex>=0)
        {
            int metres=RoundToInt(Vector3.Distance(GoalPoint(goalIndex),Player));
            string level=goalIndex>=Hearthfires.Summit?"":"Lv "+props.hunt.Elites[goalIndex].Level+"    ";
            line=level+line+"     "+metres+" m";
        }
        if(objective!=null && !game.restored && game.pin==0)line=objective;
        ui.Type(left,55,342,line,15,guided?Glow:Gold,MiddleRight,false,true);
        ui.Type(left,80,342,(game.ascended?"Ascended    ·    ":"")+"M    Map      ·      Tab    Journal",13,Paper,MiddleRight,false,true);
    }
    void DrawAim(float w,float h)
    {
        float x=w*.5f,y=h*.5f;
        bool warm=Since(hitAt)<.146f;
        Color c=warm?Gold:Paper;
        float gap=warm?8:5;
        for(int k=-1;k<=1;k+=2)
        {
            Box(x+k*gap-(k==-1?7:0),y-1,7,2,A(Void,.86f));
            Box(x+k*gap-(k==-1?7:0),y-.7f,7,1.3f,c);
            if(warm)
            {
                Line(new(x+k*4,y+4),new(x+k*9,y+9),Gold,1.6f);
                Line(new(x+k*4,y-4),new(x+k*9,y-9),Gold,1.6f);
            }
        }
        ui.Disc(new(x,y),3.6f,c);
        if(Charging)
        {
            float f=Charge;
            Box(x-55,y+22,110,4,A(Void,.82f));
            Box(x-54,y+23,108*f,2,Studies.Ink[Studies.School[Selected]]);
            if(f>=1 && !Automatic(Selected))
                ui.Type(x-121,y+30,242,steering?"Steering":"Release",14,Gold,MiddleCenter,false,true);
        }
        Hunt.Mob m=null;
        if(Physics.Raycast(Sightline(Player+Vector3.up*1.6f),out var hit,75,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            m=props.hunt.Owner(hit.collider);
        if(m==null && Since(hitAt)<2.7f)m=target;
        if(m==null && combat.Threat!=null)m=combat.Threat;
        if(m!=null)
        {
            float width=m.Elite?360:242;
            float start=x-width*.5f;
            bool danger=m.Gap>=3;
            string title=m.Title??m.data.Title;
            if(!game.practice || Reviewing)title="Lv "+m.Level+"    "+title;
            if(m.Elite)title="◆    "+title+"    ◆";
            Image(new(x-253,58,506,80),ui.pen.band,A(Void,.7f));
            ui.Type(x-232,60,464,title,m.Elite?21:18,danger?Rust:Paper,MiddleCenter,true,true);
            Box(start-1,92,width+2,8,A(Void,.93f));
            Box(start,93,width*Clamp01(m.hp/(float)Max(1,m.MaxHP)),6,danger?Rust:new(.81f,.24f,.149f));
            int school=props.reactions.On(m,out float left,out int mask);
            string health=m.Alive?m.hp+" / "+m.MaxHP+" HP":"Slain";
            if(m.Alive && school>=0)
            {
                Box(start,102,width*left,2,Studies.Ink[school]);
                ui.Icon(new(start-17,96),21,Studies.Paths[school][0],Studies.Ink[school]);
                // Forecast the next strike on this marked foe. The bonus
                // counts distinct schools, including ones used two hits ago.
                int next=Studies.Attunement(Charging || blade.Busy?Selected:
                    castQueue.Count>0?castQueue.Peek():game.selected);
                int match=Reactions.Match(school,next);
                if(match>=0)
                {
                    int depth=Reactions.Depth(mask|1<<next);
                    string bonus=depth==4?"  +105%":depth==3?"  +43%":"";
                    health+="    ·    Next  "+Reactions.Pairs[match].title+bonus;
                    ui.Icon(new(start+width+17,96),21,Studies.Paths[next][0],Studies.Ink[next]);
                }
            }
            ui.Type(x-213,106,426,health,13,Paper,MiddleCenter,false,true);
        }
        if(Since(hitAt)<.81f)
        {
            float q=Since(hitAt)/.81f;
            ui.Type(x+29,y-25-q*35,100,lastDamage.ToString(),20,A(Paper,1-q*q),MiddleLeft,true,true);
        }
        if(Since(comboAt)<2.61f && combo>=0)
        {
            var pair=Reactions.Pairs[combo];
            float lift=Min(12,Since(comboAt)*36);
            Image(new(x-182,157-lift,364,51),ui.pen.band,A(Void,.64f));
            string name=pair.title+(comboDepth>2?"    ×"+comboDepth:"");
            ui.Type(x-122,166-lift,244,name,19,Gold,MiddleCenter,true,true);
            ui.Icon(new(x-111,181-lift),22,Studies.Paths[pair.a][0],Studies.Ink[pair.a]);
            ui.Icon(new(x+111,181-lift),22,Studies.Paths[pair.b][0],Studies.Ink[pair.b]);
        }
        var watcher=props.hunt.Witness;
        if(watcher.Exposure>0)
        {
            Image(new(x-188,h*.53f,376,44),ui.pen.band,A(Void,.88f));
            ui.Type(x-168,h*.53f+6,336,watcher.Seen?"The Witness    /    Break its sight":"The gaze recedes",16,Gold,MiddleCenter);
            Box(x-135,h*.53f+38,270*watcher.Exposure,3,Rust);
        }
    }

    // Project the bearing relative to the view, independently of where
    // the wizard is running. In GUI coordinates the bottom means behind.
    bool Offscreen(Hunt.Mob mob,Camera camera,out Vector2 bearing)
    {
        bearing=default;
        if(!mob.Alive || mob.windup<=0 || !mob.root.gameObject.activeSelf)return false;
        Vector3 p=mob.Center;
        var v=camera.WorldToViewportPoint(p);
        if(v.z>0 && v.x>.025f && v.x<.975f && v.y>.05f && v.y<.95f)return false;
        float a=Relative(p)*Deg2Rad;
        bearing=new Vector2(Sin(a),-Cos(a));
        return true;
    }
    void DrawWindups(float w,float h)
    {
        if(combat.Windups.Count==0)return;
        float x=w*.5f;
        var camera=GetComponent<Camera>();
        var mid=new Vector2(x,h*(wheel.Visible?.477f:.5f));
        foreach(var mob in combat.Windups)
        {
            if(!Offscreen(mob,camera,out var dir))continue;
            Vector2 across=new(-dir.y,dir.x);
            var tip=mid+dir*(wheel.Visible?333:103);
            var basePoint=tip-dir*12;
            Vector2 a=basePoint-across*14,b=basePoint+across*14;
            Color tint=Color.Lerp(Gold,Rust,SmoothStep(0,1,mob.tell));
            ui.Halo(basePoint,75,A(Void,.86f));
            Line(a,tip,Void,6);Line(b,tip,Void,6);
            Line(a,tip,tint,3);Line(b,tip,tint,3);
            var edge=basePoint-dir*5;
            Line(edge-across*14,edge+across*14,Void,4);
            Line(edge-across*(14*mob.tell),edge+across*(14*mob.tell),Paper,2);
        }
        if(combat.Threat is not {Alive:true} enemy || enemy.windup<=0)return;
        float top=wheel.Visible?h-58:h*.655f;
        Image(new(x-228,top,456,45),ui.pen.band,A(Void,.92f));
        ui.Type(x-217,top+4,434,enemy.Title+"    /    "+combat.Warning,16,Gold,MiddleCenter,false,true);
        Box(x-132,top+36,264,2,A(Ash,.56f));
        Box(x-132,top+36,264*enemy.tell,2,Rust);
    }

    void DrawMessages(float w,float h)
    {
        float x=w*.5f;
        void Prompt(float y,string text,Color color,int size=16)
        {
            Image(new(x-340,y-6,680,size+22),ui.pen.band,A(Void,.86f));
            ui.Type(x-323,y,646,text,size,color,MiddleCenter,false,true);
        }
        if(returnHeld>0)
        {
            Prompt(h-176,"Returning to "+Hearthfires.Name(game.camp),Paper);
            Box(x-111,h-146,222*Clamp01(returnHeld/1.2f),2.5f,Gold);
        }
        else if(!game.practice && treasures?.Near is { } find)
            Prompt(h-172,"E    Take "+find.name+"     ·     "+find.Reward(game)+" XP",Gold);
        else if(journal.Prompt!=null)Prompt(h-172,"E    Collect     /     "+journal.Prompt,Gold);
        else if(!game.practice && hearths.Near>=0)
        {
            int spot=hearths.Near;
            string action=spot==Hearthfires.LensStop?game.Aligned?"Revisit":"Align":
                game.Lit(spot)?"Meditate and revive common foes":"Kindle";
            Prompt(h-172,"E    "+action+"    /    "+Hearthfires.Name(spot),Gold);
        }
        else if(!game.practice && bells.Near>=0 && !game.Rung(bells.Near))
        {
            int i=bells.Near;
            var pair=Reactions.Pairs[i];
            Prompt(h-172,"Cast "+Studies.Names[pair.a]+" and "+Studies.Names[pair.b]+
                " on the bell    ·    "+WaysideBells.Rewards[i]+" XP",Gold);
        }
        else if(!game.practice && !InBattle)
        {
            int signal=SignalAt(new Vector2(Player.x,Player.z),13);
            if(signal>=0)Prompt(h-172,SignalHint(signal,false),Gold);
        }
        if(Since(levelAt)<4.65f)
        {
            float top=h*.259f;
            bool eventText=Since(noticeAt)<4.65f;
            Image(new(x-333,top,666,86),ui.pen.band,A(Void,.82f));
            string title="Level "+game.level;
            if(eventText)title+="     ·     "+notice;
            ui.Type(0,top+5,w,title,eventText?22:29,Gold,MiddleCenter,true,true);
            string points=game.Free==1?"1 point available":game.Free+" points available";
            ui.Type(0,top+45,w,game.Free>0?points+"     /     X    Meditate":"G    Grimoire",16,Paper,MiddleCenter,false,true);
        }
        else if(Since(noticeAt)<3.8f)Prompt(h*.284f,notice,Gold);
        else if(SpellClock.Now-flashNotice<2.6f)Prompt(h*.284f,elements.Dim?"Reduced lightning flashes":"Full lightning flashes",Paper);
        else if(!game.practice && Since(regionAt)<3 && Since(entered)>3.5f && !InBattle)
        {
            float a=Min(1,Min(Since(regionAt)*3,(3-Since(regionAt))*2));
            ui.Type(0,h*.225f,w,region,28,A(Paper,a),MiddleCenter,true,true);
            ui.Rule(new(x,h*.225f+44),216,A(Gold,a));
        }
        if(!game.practice && game.level==1 && Since(entered)<59)
        {
            string first=Player.z> -11?"Follow the road south. Click to cast Springbolt.":"Click again during a cast to queue another bolt.";
            ui.Type(26,h-102,368,first,15,Paper,shadow:true);
            ui.Type(26,h-73,337,"WASD    Move      Shift    Sprint      Space    Dodge",14,Gold,shadow:true);
        }
    }
    void LoopMark(Vector2 at,bool active)
    {
        ui.Disc(at,15,Void);
        Diamond(at,8,active?Gold:Muted);
        if(!active)Diamond(at,5,Void);
    }
    void DrawBar(float w,float h)
    {
        float x=w*.5f;
        if(game.known==0)
        {
            Image(new(x-294,h-83,588,69),ui.pen.band,A(Void,.84f));
            ui.Type(x-278,h-63,556,"No spells enabled     /     F12    Developer tools",18,Gold,MiddleCenter,true,true);
            return;
        }
        int active=Charging || blade.Busy?Selected:game.selected;
        var colour=Studies.Ink[Studies.School[active]];
        bool cooling=active==Moths && SpellClock.Now<nextBrood;
        string action=steering?"Release to end":blade.Busy?"Cut "+(blade.Step+1)+" of 4":
            cooling?"Recovering":Charging?(Automatic(active)?"Casting":Charge>=1?"Release":"Charging"):Mode(active);
        string name=Book[active].name;
        if(game.selected!=active)action="Selected    "+Book[game.selected].name;
        Image(new(x-398,h-139,796,153),ui.pen.band,A(Void,.851f));
        if(castQueue.Count==0)ui.Type(x-298,h-123,596,name+"     /     "+action,17,Paper,MiddleCenter,true,true);
        else
        {
            string title=name+"    /    Queued";
            float span=ui.TitleWidth(title,17)+4;
            float left=x-(span+castQueue.Count*40)*.5f;
            ui.Type(left,h-123,span,title,17,Paper,MiddleLeft,true,true);
            float u=left+span+22;
            foreach(int id in castQueue)
            {
                var p=new Vector2(u,h-110);
                ui.Badge(p,28,id,Studies.Ink[Studies.School[id]]);
                u+=40;
            }
        }
        if(Charging)Box(x-112*Charge,h-93,224*Charge,1.6f,colour);
        for(int i=0;i<game.slots.Length;i++)
        {
            int id=game.slots[i];
            bool chosen=id==game.selected;
            Vector2 p=new(x+(i-4.5f)*55,h-59);
            ui.Badge(p,chosen?49:43,id,id<0?Ash:Studies.Ink[Studies.School[id]],chosen,id>=0);
            if(cooling && id==Moths)ui.Disc(p,41,A(Void,.57f));
            if(game.boundCycle && game.InLoop(i))LoopMark(p+new Vector2(17,-17),true);
            ui.Type(p.x-19,h-35,38,Studies.KeyLabel(i),14,chosen?Gold:Paper,MiddleCenter,false,true);
        }
        ui.Type(w-326,h-73,298,"G    Grimoire     ·     Esc    Menu",15,Paper,MiddleRight,false,true);
        string cycle=game.boundCycle?game.loop==0?"Cycle slots":"Combo loop":"Cycle";
        ui.Type(w-339,h-48,311,"RMB    "+cycle+"     ·     Hold for wheel",14,Gold,MiddleRight,false,true);
    }
    void DrawWheel(float w,float h)
    {
        var mid=new Vector2(w*.5f,h*.477f);
        Box(0,0,w,h,A(Void,.46f));
        int hover=wheel.Hover;
        ui.Halo(mid,824,A(Void,.84f));
        ui.Disc(mid,395,A(Night,.55f));ui.Ring(mid,397,A(Gold,.54f));
        ui.Ring(mid,205,A(Copper,.65f));
        if(wheel.Count>10)
        {
            ui.Ring(mid,603,A(Copper,.54f));
            ui.Ring(mid,611,A(Copper,.54f));
        }
        for(int i=0;i<wheel.Count;i++)
        {
            bool outer=i>=10;
            int n=outer?wheel.Count-10:wheel.InnerCount;
            float a=2*PI*(outer?i-10:i)/n;
            var p=mid+new Vector2(Sin(a),-Cos(a))*(outer?SpellWheel.Outer:SpellWheel.Inner);
            int id=wheel.spells[i];
            Color c=Studies.Ink[Studies.School[id]];
            if(n>1)
            {
                float angle=a+PI/n;
                var v=new Vector2(Sin(angle),-Cos(angle));
                Line(mid+v*(outer?200:103),mid+v*(outer?286:185),A(Gold,.22f));
            }
            ui.Badge(p,hover==id?71:55,id,c,hover==id);
            int key=game.SlotOf(id);
            if(key>=0)
            {
                var spot=p+new Vector2(19,19);
                ui.Disc(spot,22,Void);ui.Ring(spot,22,Copper);
                ui.Type(spot.x-11,spot.y-12,22,Studies.KeyLabel(key),14,Gold,MiddleCenter);
            }
            if(game.selected==id)Diamond(p-Vector2.up*34,4,Gold);
        }
        int chosen=hover<0?game.selected:hover;
        Color color=Studies.Ink[Studies.School[chosen]];
        ui.Type(mid.x-93,mid.y-57,186,Studies.Names[Studies.School[chosen]].ToUpperInvariant(),14,color,MiddleCenter);
        ui.Say(new(mid.x-87,mid.y-31,174,58),Book[chosen].name,21,Paper,MiddleCenter,true,true);
        ui.Type(mid.x-92,mid.y+29,184,Mode(chosen),14,Muted,MiddleCenter);
        var point=mid+new Vector2(wheel.Cursor.x,-wheel.Cursor.y);
        if(wheel.Cursor.sqrMagnitude>100)
        {
            var normal=(point-mid).normalized;
            Line(point-normal*17,point,Gold,2);
            ui.Disc(point,10,Void);ui.Disc(point,6,Paper);
        }
        ui.Type(0,h-127,w,hover<0?"Move toward a spell":"Release to select",16,Gold,MiddleCenter,false,true);
    }
}
