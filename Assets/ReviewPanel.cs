using UnityEngine;
using UnityEngine.InputSystem;
using static InkUI;
using static UnityEngine.TextAnchor;
using static UnityEngine.Mathf;
using static Grimoire;
using static Studies;

public sealed partial class Courtyard
{
    static Rect YardTab(int tab)=>new(439+tab*167,23,158,40);
    static readonly Rect yardLighting=new(945,23,126,40);
    static readonly Rect showHead=new(993,155,164,32),showMotion=new(812,155,166,32);
    static Rect YardSkill(int col,int row)=>new(32+col*286,220+row*51,276,45);
    Rect YardEntry(int local)=>reviewTab==1?new(32+local%4*286,126+local/4*51,277,45):
        new(32+local%3*381,126+local/3*46,371,41);
    static Rect YardStep(int stat,bool up)=>new(32+stat*382+(up?320:0),101,47,49);
    static Rect YardLevel(int index)=>new(89+index*52,159,46,27);
    static Rect YardToggle(int index)=>new(32+index*286,534,276,45);
    static Rect YardNavigation(int index)=>new(32+index*286,651,276,48);
    static Rect YardPages(int index)=>new(445+index*188,593,120,33);
    static int LevelPreset(int index)=>index switch{0=>1,1=>10,2=>25,3=>50,_=>MaxLevel};
    int PageCount=>Max(1,(ResultCount+BatchSize-1)/BatchSize);

    void ReadYard(Vector2 p,bool press,bool right,bool confirm,int x,int y,Keyboard keys)
    {
        if(confirm){SetPanel(Overlay.Field);return;}
        if(keys.f11Key.wasPressedThisFrame){YardAttacks();return;}
        if(press && yardLighting.Contains(p)){YardLight(!yardNight);return;}
        for(int i=0;i<3;i++)
        {
            if(press && YardTab(i).Contains(p)){ForgetSearch();reviewTab=i;return;}
        }
        if(press)
        {
            if(YardNavigation(0).Contains(p)){YardAttacks();return;}
            if(YardNavigation(1).Contains(p)){SetPanel(Overlay.Field);BeginReset();return;}
            if(YardNavigation(2).Contains(p)){LeaveYard();return;}
            if(YardNavigation(3).Contains(p)){SetPanel(Overlay.Field);return;}
        }
        if(reviewTab==0)
        {
            if(press && showMotion.Contains(p)){StudyExhibit(3,0);return;}
            if(press && showHead.Contains(p)){StudyExhibit(0,0);return;}
            for(int i=0;i<5;i++)
                if(press && YardLevel(i).Contains(p)){LevelInYard(LevelPreset(i));return;}
            for(int i=0;i<3;i++)for(int s=-1;s<=1;s+=2)
            {
                if(!press || !YardStep(i,s>0).Contains(p))continue;
                int delta=keys.shiftKey.isPressed?s*5:s;
                if(i==0)LevelInYard(game.level+delta);
                else craft.Adjust(i==1?10*delta:0,i==2?10*delta:0);
                return;
            }
            if(press && YardToggle(1).Contains(p)){YardSpells((1<<Book.Length)-1);return;}
            if(press && YardToggle(2).Contains(p)){YardSpells(0);return;}
            if(press && YardToggle(3).Contains(p)){YardSpells(1<<Spring,Spring);return;}
            if(!press && !right)return;
            void Toggle(int id)
            {
                if(right)
                {
                    YardSpells(1<<id,id);
                    SetPanel(Overlay.Field);
                }
                else YardSpells(game.known^(1<<id),id);
            }
            if(YardToggle(0).Contains(p)){Toggle(Blade);return;}
            for(int col=0;col<4;col++)for(int row=0;row<6;row++)
                if(YardSkill(col,row).Contains(p)){Toggle(Paths[col][row]);return;}
            return;
        }
        int turn=x+y;
        if(press && YardPages(0).Contains(p))turn=-1;
        if(press && YardPages(1).Contains(p))turn=1;
        reviewPage=(reviewPage+PageCount+turn)%PageCount;
        if(!press && !right)return;
        for(int i=0;i<BatchSize;i++)
        {
            int row=reviewPage*BatchSize+i;
            if(row>=ResultCount)break;
            int id=ResultId(row);
            if(!YardEntry(i).Contains(p))continue;
            if(right)StudyExhibit(reviewTab,id);
            else if(Present(reviewTab,id))Visit(reviewTab,id);
            return;
        }
    }
    void DrawYard()
    {
        ui.Sheet(new(0,0,1200,732));
        ui.Type(34,19,405,"Developer yard",31,Paper,MiddleLeft,true);
        for(int i=0;i<3;i++)ui.Button(YardTab(i),i switch{
            0=>"Wizard",1=>"Creatures   "+props.hunt.Count,_=>"Objects   "+exhibits.Count},reviewTab==i);
        ui.Button(yardLighting,yardNight?"Night":"Daylight",yardNight,true,Glow);
        ui.Button(closePage,"Esc");
        Box(30,78,1139,1,A(Copper,.67f));
        if(reviewTab==0)DrawYardWizard();else DrawYardList();
        Box(30,638,1139,1,A(Copper,.59f));
        ui.Button(YardNavigation(0),combat.Sandbox?"F11   Attacks off":"F11   Attacks on",!combat.Sandbox,true,Rust,17);
        ui.Button(YardNavigation(1),"Reset the yard",false,true,Gold,17);
        ui.Button(YardNavigation(2),"Leave developer mode",false,true,Gold,17);
        ui.Button(YardNavigation(3),"Resume",true,true,Glow,17);
    }
    void DrawYardWizard()
    {
        for(int i=0;i<3;i++)
        {
            var r=YardStep(i,false);
            string label=i==0?"Level   "+game.level:i==1?"Power   "+craft.Power+"%":"Cast speed   "+craft.Speed+"%";
            ui.Type(r.x+50,105,267,label,22,Paper,MiddleCenter,true);
            ui.Button(r,"−",false,true,Gold,23);
            ui.Button(YardStep(i,true),"+",false,true,Gold,23);
        }
        for(int i=0;i<5;i++)ui.Button(YardLevel(i),LevelPreset(i).ToString(),game.level==LevelPreset(i),true,Gold,14);
        ui.Type(365,156,419,"Shift changes five levels or stat steps at once.",15,Muted,MiddleCenter);
        ui.Button(showMotion,"Study movement",false,true,Glow,15);
        ui.Button(showHead,"Inspect portrait",false,true,Gold,15);
        void Skill(Rect r,int id)
        {
            bool known=game.Knows(id);
            Color colour=Ink[School[id]];
            bool over=r.Contains(ui.pointer);
            Image(r,Texture2D.whiteTexture,A(known?colour:Ash,over?.19f:known?.08f:.018f));
            Frame(r,A(over?Gold:known?colour:Ash,over?.99f:known?.5f:.27f));
            ui.Icon(new(r.x+25,r.center.y),29,id,known?colour:Ash);
            ui.Type(r.x+49,r.y+9,188,Book[id].name,16,known?Paper:Muted,MiddleLeft);
            var pos=new Vector2(r.xMax-22,r.center.y);
            ui.Ring(pos,17,known?colour:Ash);
            if(known)Diamond(pos,7,colour);
        }
        for(int c=0;c<4;c++)
        {
            ui.Type(34+c*286,188,272,Names[c],17,Ink[c],MiddleCenter,true);
            for(int row=0;row<6;row++)Skill(YardSkill(c,row),Paths[c][row]);
        }
        Skill(YardToggle(0),Blade);
        ui.Button(YardToggle(1),"Enable all",false,true,Glow);
        ui.Button(YardToggle(2),"Disable all",false,true,Gold);
        ui.Button(YardToggle(3),"Springbolt only");
        ui.Type(32,596,1131,"Click a spell to toggle it. Right-click to test it alone. Use G in the field to edit hotkeys.",16,Muted,MiddleCenter);
    }
    void DrawYardList()
    {
        int total=ResultCount;
        DrawDirectorySearch();
        for(int local=0;local<BatchSize;local++)
        {
            int row=reviewPage*BatchSize+local;
            if(row>=total)break;
            int i=ResultId(row);
            var r=YardEntry(local);
            bool active=viewKind==reviewTab && viewIndex==i;
            bool visible=Present(reviewTab,i);
            bool hover=r.Contains(ui.pointer) && visible;
            Color ink=!visible?Ash:active || hover?Gold:Paper;
            Image(r,Texture2D.whiteTexture,A(ink,hover?.14f:active?.075f:.027f));
            Frame(r,A(ink,active || hover?.82f:.21f));
            float textY=r.center.y-13;
            ui.Type(r.x+5,textY,32,(i+1).ToString("00"),14,active?Gold:Muted,MiddleCenter);
            string badge=!visible?reviewTab==1?"Slain":"Broken":reviewTab==1?"Lv "+props.hunt.At(i).Level:"›";
            ui.Type(r.x+41,textY,r.width-(reviewTab==1 || !visible?103:70),ReviewTitle(reviewTab,i),16,ink);
            ui.Type(r.xMax-61,textY,51,badge,14,!visible?Ash:reviewTab==1 && props.hunt.At(i).Elite?Gold:Glow,MiddleRight);
        }
        if(PageCount>1)
        {
            ui.Button(YardPages(0),"‹    Previous");ui.Button(YardPages(1),"Next    ›");
            ui.Type(566,596,66,$"{reviewPage+1} / {PageCount}",15,Gold,MiddleCenter);
        }
        else ui.Type(35,596,1128,reviewTab==1?"Gold levels identify guardians. Each creature has its own roaming position.":
            "A search includes the pieces inside each building. Broken items remain available for close-ups.",15,Gold,MiddleCenter);
    }
    void DrawYardLabel(float w)
    {
        var x=w-392;
        int at=viewIndex<0?AimedExhibit():-1;
        if(viewIndex<0)yardDirectory?.Mark(at);
        string title=at>=0?exhibits.Name(at):viewIndex<0?"The assay court":ReviewTitle(viewKind,viewIndex);
        ui.Type(x,18,364,title,20,Paper,MiddleRight,true,true);
        string line=at>=0?$"{at+1:00} / {exhibits.Count}     ·     Page Up / Down    Browse":
            viewIndex<0?$"{props.hunt.Count} creatures south    ·    {exhibits.Count} objects north":
            Filtering && viewKind==reviewTab && matches.Contains(viewIndex)?
            $"Match {matches.IndexOf(viewIndex)+1} / {ResultCount}     ·     Page Up / Down":
            $"{viewIndex+1} / {ReviewTotal(viewKind)}     ·     Page Up / Down    Browse";
        ui.Type(x,52,364,line,15,Gold,MiddleRight,false,true);
        ui.Type(x,80,364,"Home    Centre      R    Reset      F9    Leave",14,Paper,MiddleRight,false,true);
    }
}
