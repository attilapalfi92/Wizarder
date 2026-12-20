using UnityEngine;
using static InkUI;
using static UnityEngine.TextAnchor;
using static UnityEngine.Mathf;
using static Studies;

internal sealed partial class MotionStudy
{
    static readonly string[] tabs={"Movement","Dodge","Cast"};
    static readonly string[] movement={"Walk","Sprint","Backpedal","Strafe left","Strafe right","Turn at speed",
        "Stop and start","Meditation"};
    static readonly string[] evade={"Forward","Forward right","Right","Back right","Back","Back left","Left","Forward left"};
    static readonly string[] views={"Front","Right","Back","Left"};
    static readonly string[] tempo={"¼×","½×","1×"};
    internal static readonly Rect Exit=new(26,662,302,44),Run=new(26,592,302,41),View=new(360,0,840,584),
        Track=new(403,619,752,28),Loop=new(402,658,102,45),Play=new(586,658,102,45),
        Face=new(1066,16,127,38),Centre=new(954,16,102,38);
    internal static Rect CameraAt(int i)=>new(605+i*86,16,79,38);
    internal static Rect Category(int i)=>new(26+i*103,99,96,41);
    internal static Rect Choice(int i)=>new(27,164+i*52,300,46);
    internal static Rect Art(int column,int row)=>new(27+column*76,187+row*50,72,47);
    internal static readonly Rect Blade=new(27,491,300,41);
    internal static Rect Rate(int i)=>new(941+i*73,658,66,45);
    internal static Rect Stepper(int i)=>new(i==0?514:698,658,62,45);
    string Title=>tab==Casting?Grimoire.Book[spell].name:tab==Moving?movement[move]:"Dodge · "+evade[direction];
    void Begin()
    {
        playing=true;Restart();
    }
    bool Press(Vector2 p)
    {
        for(int i=0;i<3;i++)
        {
            if(Category(i).Contains(p)){tab=i;Begin();return true;}
            if(Rate(i).Contains(p)){rate=i;return true;}
        }
        if(tab!=Moving && Run.Contains(p)){running=!running;Begin();return true;}
        if(tab==Casting)
        {
            if(Blade.Contains(p)){spell=Grimoire.Blade;Begin();return true;}
            for(int c=0;c<4;c++)for(int j=0;j<6;j++)
            {
                if(!Art(c,j).Contains(p))continue;
                spell=Paths[c][j];Begin();return true;
            }
        }
        else for(int i=0;i<8;i++)if(Choice(i).Contains(p))
        {
            if(tab==Moving)move=i;else direction=i;
            Begin();return true;
        }
        if(Play.Contains(p)){playing=!playing;return true;}
        if(Loop.Contains(p)){Begin();return true;}
        if(Stepper(0).Contains(p)){Seek(Frame-1);return true;}
        if(Stepper(1).Contains(p)){Seek(Frame+1);return true;}
        if(Face.Contains(p)){face=!face;Recenter();return true;}
        if(Centre.Contains(p)){Recenter();return true;}
        for(int i=0;i<4;i++)if(CameraAt(i).Contains(p))
        {
            angle=90*i;tilt=face?0:6;return true;
        }
        return false;
    }

    internal void Draw(InkUI ui)
    {
        ui.pointer=pointer;
        ui.Sheet(new(0,0,354,732));
        ui.Type(27,18,300,"D E V E L O P E R   Y A R D",13,Gold);
        ui.Type(26,42,300,"Motion study",29,Paper,MiddleLeft,true);
        for(int i=0;i<3;i++)ui.Button(Category(i),tabs[i],i==tab,true,i==tab?Glow:Gold,15);
        if(tab==Casting)DrawArts(ui);
        else
        {
            for(int i=0;i<8;i++)
            {
                var r=Choice(i);
                bool active=i==Selected,hover=r.Contains(pointer);
                var tint=active?Glow:Gold;
                Box(r.x,r.y,r.width,r.height,A(tint,hover?.228f:active?.162f:.042f));
                InkUI.Frame(r,A(tint,hover || active?.86f:.27f));
                if(tab==Evading)
                {
                    var q=r.center-Vector2.right*115;
                    var tip=new Vector2(Sin(i*PI/4),-Cos(i*PI/4));
                    var arm=new Vector2(tip.y,-tip.x)*4.71f;
                    ui.Ring(q,34,A(tint,.31f));
                    Line(q-tip*9,q+tip*10,tint,2);
                    Line(q+tip*3+arm,q+tip*10,tint,2);
                    Line(q+tip*3-arm,q+tip*10,tint,2);
                }
                else ui.Type(r.x+12,r.center.y-12,44,"0"+(i+1),15,active?Glow:Copper,MiddleCenter,true);
                ui.Type(r.x+66,r.center.y-14,218,tab==Moving?movement[i]:evade[i],18,active?Paper:Muted,MiddleLeft,true);
                if(active)Diamond(new(r.xMax-19,r.center.y),5.17f,Glow);
            }
        }
        if(tab==Moving)
        {
            ui.Rule(new(177,599),272,A(Copper,.67f));
            ui.Type(26,610,302,"Arrow keys step one frame at a time.",15,Muted,MiddleCenter);
        }
        else
        {
            string title=tab==Evading?"Dodge from a sprint":"Cast while sprinting";
            ui.Button(Run,title+(running?"    •    On":"    •    Off"),running,true,Glow,16);
        }
        ui.Button(Exit,"Esc     Return to the yard",false,true,Gold,17);
        // Camera bearings describe the wizard's own left and right.
        for(int i=0;i<4;i++)ui.Button(CameraAt(i),views[i],Abs(DeltaAngle(angle,i*90))<.11f,true,Gold,15);
        ui.Button(Centre,"Recenter",false,true,Gold,15);
        ui.Button(Face,face?"Full figure":"Portrait",face,true,Glow,15);
        ui.Type(381,21,211,"A U R E L",16,Muted,MiddleLeft,true,true);
        ui.Sheet(new(379,572,821,160));
        ui.Type(400,585,484,Title,22,Paper,MiddleLeft,true);
        ui.Type(892,588,263,$"Frame  {Frame} / {Frames}      {Frame*Dt:F2} s",16,Muted,MiddleRight);
        float y=Track.center.y;
        Box(Track.x,y-2,Track.width,4,A(Copper,.51f));
        for(int i=0;i<=Frames;i+=15)
            Box(Track.x+i*Track.width/Frames,y-4,1,i%60==0?11:7,A(Muted,.51f));
        float passed=Frame*Track.width/Frames;
        Box(Track.x,y-2,passed,4,Glow);
        Diamond(new(Track.x+passed,y),Track.Contains(pointer)?10:8,Gold);
        ui.Button(Loop,"Replay",false,true,Gold,16);
        ui.Button(Stepper(0),"−1",false,Frame>0,Gold,17);
        ui.Button(Play,playing?"Pause":"Play",true,true,Glow,16);
        ui.Button(Stepper(1),"+1",false,Frame<Frames,Gold,17);
        ui.Type(790,667,133,"Play speed",15,Muted,MiddleRight);
        for(int i=0;i<3;i++)ui.Button(Rate(i),tempo[i],rate==i,true,Gold,17);
        ui.Type(379,738,821,"Drag to orbit     ·     Right drag to pan     ·     Scroll to zoom     ·     Space to pause or play",
            15,Muted,MiddleCenter,false,true);
    }
    void DrawArts(InkUI ui)
    {
        int hover=-1;
        for(int c=0;c<4;c++)
        {
            ui.Type(27+76*c,156,72,Names[c],15,Ink[c],MiddleCenter,true);
            for(int j=0;j<6;j++)
            {
                var r=Art(c,j);
                int id=Paths[c][j];
                if(r.Contains(pointer))hover=id;
                bool active=id==spell;
                if(active || hover==id)Box(r.x,r.y,r.width,r.height,A(Ink[c],active?.123f:.079f));
                ui.Badge(r.center,38,id,Ink[c],active);
            }
        }
        if(Blade.Contains(pointer))hover=Grimoire.Blade;
        ui.Button(Blade,Grimoire.Book[Grimoire.Blade].name,spell==Grimoire.Blade,true,Gold,16);
        int choice=hover<0?spell:hover;
        ui.Type(26,543,302,Grimoire.Book[choice].name,18,Ink[School[choice]],MiddleCenter,true);
    }
}
