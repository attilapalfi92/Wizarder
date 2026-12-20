using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static UnityEngine.TextAnchor;
using static InkUI;
using static Grimoire;
using static Studies;

public sealed partial class Courtyard
{
    static readonly Rect closePage=new(1082,23,88,39),pairTab=new(621,23,152,39),
        studiesTab=new(466,23,145,39),mapTab=new(784,23,106,39);
    static readonly Rect learnAction=new(892,492,267,51),refundAction=new(892,564,267,37);
    static readonly Rect yesAction=new(400,430,192,46),noAction=new(608,430,192,46);
    static Rect StudySlot(int i)=>new(29+60*i,648,55,60);
    static readonly Rect cycleToggle=new(649,684,272,31);
    static readonly Rect steeringOption=new(45,548,531,43),lightningOption=new(613,548,531,43);
    static Rect MenuItem(int i)=>new(402,159+i*50,396,43);
    static Rect SaveCard(int i)=>new(55+i*373,189,343,319);
    static Rect AttributeRect(int i)=>new(32+i*271,544,262,72);
    static int AttributeAt(int i)=>i switch{0=>Power,1=>Speed,_=>Blade};
    static Vector2 Node(int school,int j)
    {
        int row=j switch{0=>0,1 or 2=>1,3 or 4=>2,_=>3};
        float branch=j is 0 or 5?0:j%2==1?-52:52;
        return new(161+school*202+branch-25,157+row*104);
    }
    static Rect HitNode(int school,int j)
    {
        var p=Node(school,j);
        return new(p.x-49,p.y-30,98,91);
    }
    int NodeAt(Vector2 p)
    {
        for(int i=0;i<3;i++)if(AttributeRect(i).Contains(p))return AttributeAt(i);
        for(int i=0;i<4;i++)
            for(int j=0;j<6;j++)if(HitNode(i,j).Contains(p))return Paths[i][j];
        return -1;
    }
    static Vector2 StudyPoint(int id)
    {
        for(int i=0;i<3;i++)if(AttributeAt(i)==id)return AttributeRect(i).center;
        for(int i=0;i<4;i++)for(int j=0;j<6;j++)if(Paths[i][j]==id)return Node(i,j);
        return default;
    }
    void StepStudy(Vector2 dir)
    {
        var start=StudyPoint(focusStudy);
        float best=float.PositiveInfinity;
        int next=focusStudy;
        for(int i=0;i<Book.Length+2;i++)
        {
            int id=i<Book.Length?i:i==Book.Length?Power:Speed;
            var v=StudyPoint(id)-start;
            float along=Vector2.Dot(v,dir);
            if(along<.1f)continue;
            float across=Abs(Vector2.Dot(v,Vector2.Perpendicular(dir)));
            if(across>along*1.3f)continue;
            float score=along+across*1.62f;
            if(score>=best)continue;
            best=score;next=id;
        }
        focusStudy=next;
    }
    void BindSlot(int slot,bool mark)
    {
        if(mark?!game.MarkSlot(slot):!game.Bind(focusStudy,slot))return;
        SaveSoon();
        combat.audio.Play(WorldAudio.Cue.StaffTap,Player,.46f,1.26f);
    }
    void MenuAction(int id)
    {
        if(combat.Dead && id is 1 or 2)return;
        switch(id)
        {
            case 0:SetPanel(Overlay.Field);break;
            case 1:SetPanel(Overlay.Studies);break;
            case 2:if(Reviewing)YardAttacks();else if(game.practice)combat.Toggle();else SetPanel(Overlay.Chart);break;
            case 3:SetPanel(Overlay.Help);break;
            case 4:if(!game.practice)SetPanel(Overlay.Saves);break;
            case 5:ChangeMode();break;
            case 6:if(!combat.Dead)EnterYard();break;
            case 7:
                SaveNow();
                if(Application.isEditor)SetPanel(Overlay.Field);
                else Application.Quit();
                break;
        }
    }
    float doubleClick=-1;
    partial void ReadPanel(Keyboard keys,Mouse mouse)
    {
        var p=Point(mouse)-PageOffset;
        bool press=mouse.leftButton.wasPressedThisFrame;
        bool right=mouse.rightButton.wasPressedThisFrame;
        bool confirm=keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame;
        if(panel==Overlay.Review && DirectoryInput(keys,p,press,right,confirm))return;
        bool back=keys.escapeKey.wasPressedThisFrame || press && closePage.Contains(p);
        bool g=keys.gKey.wasPressedThisFrame,c=keys.cKey.wasPressedThisFrame,m=keys.mKey.wasPressedThisFrame;
        int x=(keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame?1:0)-
              (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame?1:0);
        int y=(keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame?1:0)-
              (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame?1:0);
        if(mouse.scroll.y.ReadValue()!=0)y=mouse.scroll.y.ReadValue()>0?-1:1;
        if(panel==Overlay.Meditation)
        {
            ReadMeditation(keys,p,press,confirm,keys.escapeKey.wasPressedThisFrame);return;
        }
        if(!game.practice && keys.xKey.wasPressedThisFrame && panel is Overlay.Studies or Overlay.Pairs or Overlay.Chart)
        {
            if(Seated)SetPanel(Overlay.Meditation);
            else BeginMeditation();
            return;
        }
        if(back)
        {
            if(panel==Overlay.Chart && planOpen){planOpen=false;return;}
            SetPanel(panel switch {
                Overlay.Saves or Overlay.Help=>Overlay.Menu,Overlay.Refund=>Overlay.Studies,
                Overlay.Hunts=>Overlay.Chart,_=>Overlay.Field});
            return;
        }
        if(keys.f12Key.wasPressedThisFrame && !combat.Dead && !Meditating)
        {
            if(panel==Overlay.Review)SetPanel(Overlay.Field);
            else EnterYard();
            return;
        }
        if(panel==Overlay.Review){ReadYard(p,press,right,confirm,x,y,keys);return;}
        if(panel is Overlay.Studies or Overlay.Pairs or Overlay.Chart)
        {
            if(g || press && studiesTab.Contains(p)){SetPanel(g && panel==Overlay.Studies?Overlay.Field:Overlay.Studies);return;}
            if(c || press && pairTab.Contains(p)){SetPanel(c && panel==Overlay.Pairs?Overlay.Studies:Overlay.Pairs);return;}
            if(Seated && press && mapTab.Contains(p)){SetPanel(Overlay.Meditation);return;}
            if(!game.practice && !Meditating && (m || press && mapTab.Contains(p))){SetPanel(m && panel==Overlay.Chart?Overlay.Field:Overlay.Chart);return;}
        }
        switch(panel)
        {
            case Overlay.Menu:
                menuFocus=(menuFocus+y+8)%8;
                for(int i=0;i<8;i++)if(press && MenuItem(i).Contains(p)){MenuAction(i);return;}
                if(confirm)MenuAction(menuFocus);
                break;
            case Overlay.Saves:
                slotFocus=(slotFocus+x+y+previews.Length)%previews.Length;
                for(int i=0;i<previews.Length;i++)if(press && SaveCard(i).Contains(p)){LoadSlot(i);return;}
                if(confirm)LoadSlot(slotFocus);
                break;
            case Overlay.Studies:
                if(keys.vKey.wasPressedThisFrame || press && cycleToggle.Contains(p))
                {
                    game.boundCycle=!game.boundCycle;SaveSoon();return;
                }
                if(x!=0 || y!=0)StepStudy(y==0?new Vector2(x,0):new Vector2(0,y));
                if(press)
                {
                    int id=NodeAt(p);
                    if(id>=0)
                    {
                        if(focusStudy==id && Time.unscaledTime-doubleClick<.31f)
                        {
                            doubleClick=-1;BuyOrEquip();return;
                        }
                        focusStudy=id;doubleClick=Time.unscaledTime;return;
                    }
                    if(refundAction.Contains(p) && !game.practice && !Seated)
                    {
                        BeginMeditation();return;
                    }
                    if(refundAction.Contains(p) && Seated && NearHearth && !InBattle && !game.practice)
                    {
                        SetPanel(Overlay.Refund);return;
                    }
                }
                if(confirm || press && learnAction.Contains(p)){BuyOrEquip();return;}
                int slot=Digit(keys);
                bool mark=keys.shiftKey.isPressed;
                if(slot>=0){BindSlot(slot,mark);return;}
                for(int i=0;i<10;i++)
                    if(StudySlot(i).Contains(p))
                    {
                        if(press)BindSlot(i,mark);
                        if(right){game.Unbind(i);SaveSoon();}
                    }
                break;
            case Overlay.Pairs:
                if(right || game.practice && confirm){SetPanel(Overlay.Studies);break;}
                if(game.practice)break;
                if(x!=0)pairFocus^=1;
                pairFocus=(pairFocus+2*y+WaysideBells.Count)%WaysideBells.Count;
                if(press)
                    for(int i=0;i<WaysideBells.Count;i++)
                        if(PairCard(i).Contains(p)){pairFocus=i;confirm=true;break;}
                if(confirm && !game.Rung(pairFocus))Track(-1-pairFocus);
                break;
            case Overlay.Chart:
                if(game.finished && CanTravel && (keys.vKey.wasPressedThisFrame || press && huntsButton.Contains(p)))
                {
                    SetPanel(Overlay.Hunts);return;
                }
                if(PlanInput(keys,p,press,right,y,confirm))return;
                if(right && land.Contains(p))SetWaypoint(p);
                else if(keys.backspaceKey.wasPressedThisFrame && game.pin!=0)Track(0);
                else ChartInput(mouse,keys,p,press,confirm,y,x);
                break;
            case Overlay.Hunts:
                if(confirm || press && yesAction.Contains(p))ChangeHunts();
                else if(right || press && noAction.Contains(p))SetPanel(Overlay.Chart);
                break;
            case Overlay.Refund:
                if(confirm || press && yesAction.Contains(p))Refund();
                if(right || press && noAction.Contains(p))SetPanel(Overlay.Studies);
                break;
            case Overlay.Help:
                if(keys.tKey.wasPressedThisFrame || press && steeringOption.Contains(p))Steering();
                else if(keys.f10Key.wasPressedThisFrame || press && lightningOption.Contains(p))Lightning();
                else if(confirm || right)SetPanel(Overlay.Menu);
                break;
            case Overlay.Victory:
                if(confirm || press || right)SetPanel(Overlay.Field);
                break;
        }
    }
    void DrawPanel()
    {
        if(panel is Overlay.Studies or Overlay.Chart or Overlay.Pairs)
        {
            ui.Sheet(new(0,0,1200,732));
            ui.Type(34,19,415,panel==Overlay.Chart?"The Marches":panel==Overlay.Pairs?"Elemental reactions":"The Grimoire",31,Paper,MiddleLeft,true);
            ui.Button(studiesTab,"G    Studies",panel==Overlay.Studies);
            ui.Button(pairTab,"C    Reactions",panel==Overlay.Pairs);
            if(!game.practice)ui.Button(mapTab,Seated?"X    Back":"M    Map",panel==Overlay.Chart);
            ui.Type(897,27,169,Reviewing?"Developer yard":game.practice?"Proving ground":$"Lv {game.level}   ·   {game.Free} "+(game.Free==1?"point":"points"),16,Gold,MiddleCenter);
            ui.Button(closePage,"Esc");
            Box(29,78,1141,1,A(Copper,.67f));
            if(panel==Overlay.Studies)DrawStudies();
            else if(panel==Overlay.Pairs)DrawPairs();
            else DrawChart();
        }
        else if(panel==Overlay.Review)DrawYard();
        else if(panel==Overlay.Menu)DrawMenu();
        else if(panel==Overlay.Saves)DrawSlots();
        else if(panel==Overlay.Help)DrawHelp();
        else if(panel==Overlay.Refund)
        {
            ui.Sheet(new(264,202,672,328));
            ui.Type(264,255,672,"Return all skill points?",30,Gold,MiddleCenter,true);
            ui.Say(new(336,325,528,76),"Your level and progress stay intact. You will have Springbolt, one binding and all "+(game.level-1)+" points to spend again.",18,Paper,MiddleCenter,false,true);
            ui.Button(yesAction,"Return points",true);ui.Button(noAction,"Cancel");
        }
        else if(panel==Overlay.Hunts)
        {
            ui.Sheet(new(221,166,758,382));
            ui.Type(228,211,744,game.ascended?"Return to the first hunts?":"Enter the ascended hunts?",30,Gold,MiddleCenter,true);
            string range=game.ascended?"Return to the original enemies and guardians, levels 1–38.":
                "Face stronger enemies and all ten guardians again, levels 38–75.";
            ui.Say(new(263,279,674,33),range,18,Paper);
            ui.Say(new(273,319,654,74),"Your spells, levels, relics and lit hearths carry over. Each hunt keeps its own guardian victories and return point.",17,Muted,MiddleCenter,false,true);
            ui.Button(yesAction,game.ascended?"Return":"Ascend",true);ui.Button(noAction,"Cancel");
            ui.Type(240,490,720,"Arrive at "+Hearthfires.Name(game.otherHearth-1)+"    ·    Switch back with M, then V",15,Gold,MiddleCenter);
        }
        else if(panel==Overlay.Victory)DrawVictory();
    }
    void DrawMenu()
    {
        ui.Sheet(new(362,29,476,674));
        ui.Icon(new(600,83),48,Insignia.Key,Gold);
        ui.Type(364,112,472,"W I Z A R D E R",27,Paper,MiddleCenter,true);
        for(int i=0;i<8;i++)
        {
            string title=i switch {
                0=>"Resume",1=>"Grimoire",2=>Reviewing?combat.Sandbox?"Enable attacks":"Disable attacks":game.practice?(combat.Sandbox?"Enable damage":"Free casting"):"Map of the Marches",
                3=>"Controls and field guide",4=>"Saved journeys",5=>Reviewing?"Leave developer yard":game.practice?"Return to journey":"Enter proving ground",
                6=>Reviewing?"F12    Developer tools":"F12    Developer yard",
                _=>game.practice?"Leave game":"Save and quit"};
            ui.Button(MenuItem(i),title,i==menuFocus,!(i==4 && game.practice || combat.Dead && i is 1 or 2 or 6),Gold,17);
        }
        ui.Rule(new(600,569),316,Copper);
        string save=Reviewing?"Developer changes stay in this yard.":game.practice?"All spells available. Progress is paused.":"Journey "+(files.Slot+1)+"     ·     Lv "+game.level+"     ·     "+game.slain+" slain";
        ui.Type(378,590,444,save,16,Paper,MiddleCenter);
        ui.Say(new(394,621,412,59),files.Problem??(Reviewing?"F9    Leave the yard":game.practice?"F9    Back to the campaign":"Autosave active    /    Return at "+Hearthfires.Name(game.camp)),15,files.Problem!=null?Rust:Muted,MiddleCenter,false,true);
    }
    void DrawSlots()
    {
        ui.Sheet(new(0,0,1200,732));ui.Button(closePage,"Esc");
        ui.Type(0,67,1200,"Saved journeys",34,Paper,MiddleCenter,true);
        ui.Type(0,119,1200,"Each wizard returns at the last hearth they kindled.",17,Muted,MiddleCenter);
        for(int i=0;i<previews.Length;i++)
        {
            var r=SaveCard(i);
            var data=previews[i];
            bool active=i==files.Slot;
            bool available=data!=null || !files.Exists(i);
            ui.Button(r,"",slotFocus==i,available);
            ui.Type(r.x,r.y+29,r.width,$"J O U R N E Y    {i+1}",16,Gold,MiddleCenter);
            ui.Badge(new(r.center.x,r.y+108),76,Insignia.Key,data==null?Ash:Glow,active);
            ui.Type(r.x,r.y+162,r.width,data==null?(available?"New wizard":"Unavailable"):"Level "+data.level,26,Paper,MiddleCenter,true);
            ui.Type(r.x,r.y+210,r.width,data==null?(available?"Start with Springbolt":"Save left untouched"):
                (data.ascended?"Ascended   ·   ":"")+Hearthfires.Name(data.camp),17,Muted,MiddleCenter);
            ui.Type(r.x,r.y+263,r.width,active?"Current journey":!available?"Check save file":data==null?"Begin":"Resume",16,Gold,MiddleCenter);
        }
        ui.Type(0,568,1200,"Select a slot with the mouse or use the arrow keys and Enter.",16,Paper,MiddleCenter);
        ui.Type(0,604,1200,"Meditation revives common foes. Your guardian victories, relics, spell bindings and studies are saved.",16,Muted,MiddleCenter);
    }
    static string ShortTitle(int id)=>id switch {
        Rime=>"Rime Swarm", Sky=>"Forked Sky", Halo=>"Cinder Halo",
        Wake=>"Winter’s\nWake", Brand=>"Furnace\nBrand", Reverse=>"Tidal\nReversal",
        Magma=>"Magma\nChoir", Echo=>"Cathedral\nEcho", Moths=>"Ashen\nPilgrims",
        Fracture=>"Reality\nFracture", Crush=>"Gravity\nCrush", _=>Title(id)
    };
    void DrawStudies()
    {
        int hover=NodeAt(ui.pointer),free=game.Free;
        for(int school=0;school<4;school++)
        {
            Color ink=Ink[school];
            int[] path=Paths[school];
            float x=Node(school,0).x;
            if(school>0)Box(x-101,95,1,423,A(Copper,.18f));
            ui.Type(x-89,88,178,Names[school],21,ink,MiddleCenter,true);
            for(int arm=0;arm<2;arm++)
            {
                int a=1+arm,b=3+arm;
                void Wire(int from,int to)
                {
                    var f=Node(school,from);var t=Node(school,to);
                    var tint=game.Knows(path[from])?ink:Ash;
                    float strength=game.Knows(path[to])?.82f:game.Knows(path[from])?.48f:.21f;
                    var c=A(tint,strength);
                    // Follow the outside edges to leave room for the spell captions.
                    float sign=arm==0?-1:1;
                    if(from==0)
                    {
                        var turn=new Vector2(t.x,f.y+16);
                        Line(f,turn,c,1.4f);Line(turn,t,c,1.4f);
                        Diamond(turn,4.5f,c);
                    }
                    else
                    {
                        float u=f.x+sign*43;
                        var v1=new Vector2(u,f.y+18);var v2=new Vector2(u,t.y-19);
                        Line(f,v1,c,1.3f);Line(v1,v2,c,1.3f);Line(v2,t,c,1.3f);
                        Diamond(new(u,(f.y+t.y)*.5f),4.2f,c);
                    }
                }
                Wire(0,a);Wire(a,b);Wire(b,5);
            }
            for(int j=0;j<path.Length;j++)
            {
                int id=path[j];
                Vector2 pos=Node(school,j);
                bool known=game.Knows(id),available=game.Available(id),focus=focusStudy==id;
                bool wide=j==0 || j==5;
                if(hover==id)ui.Halo(pos,82,A(ink,.32f));
                ui.Badge(pos,wide?52:46,id,ink,focus,known || available);
                string label=ShortTitle(id);
                float width=wide?182:100;
                ui.Say(new(pos.x-width*.5f,pos.y+27,width,36),label,14,focus?Gold:known?Paper:available?ink:Muted,UpperCenter);
                int key=game.SlotOf(id);
                if(!known || key>=0)
                {
                    var badge=pos+new Vector2(21,-17);
                    if(known)
                    {
                        var cap=Around(badge,17);
                        Image(cap,Texture2D.whiteTexture,Void);Frame(cap,A(ink,.55f));
                        ui.Type(badge.x-10,badge.y-11,20,KeyLabel(key),13,ink,MiddleCenter);
                    }
                    else if(!available)
                    {
                        ui.Disc(badge,20,Void);ui.Ring(badge,20,A(Ash,.73f));
                        ui.Icon(badge,14,Insignia.Lock,Muted);
                    }
                    else
                    {
                        Diamond(badge,17,A(Gold,free>=Cost[id]?1:.66f));
                        Diamond(badge,14,Void);
                        ui.Type(badge.x-10,badge.y-11,20,Cost[id].ToString(),13,free>=Cost[id]?Gold:Muted,MiddleCenter);
                    }
                }
            }
        }
        for(int i=0;i<3;i++)
        {
            var r=AttributeRect(i);int id=AttributeAt(i);
            bool focus=focusStudy==id;
            var ink=i==2?Ink[Staff]:i==0?Rust:Glow;
            int icon=i==2?Blade:i==0?Insignia.Might:Insignia.Swift;
            ui.Button(r,"",focus,true,ink);
            ui.Badge(new(r.x+38,r.y+36),46,icon,ink,focus,game.Knows(id) || game.Available(id));
            ui.Type(r.x+79,r.y+9,178,Title(id),18,Paper,MiddleLeft,true);
            string detail=i switch {
                0=>craft.Power+"%   ·   "+(game.practice?"−   /   +":$"Rank {game.power} of {PowerCosts.Length}"),
                1=>craft.Speed+"%   ·   "+(game.practice?"[   /   ]":$"Rank {game.speed} of {SpeedCosts.Length}"),
                _=>game.Knows(Blade)?"Q     ·     Staff art":"Two schools required"};
            ui.Type(r.x+79,r.y+37,176,detail,14,ink);
        }
        Box(868,95,1,521,A(Copper,.53f));
        DrawStudyDetail();
        Box(29,632,1141,1,A(Copper,.58f));
        for(int i=0;i<10;i++)
        {
            int id=game.slots[i];var r=StudySlot(i);
            Color ink=id<0?Ash:Ink[School[id]];
            if(r.Contains(ui.pointer))Image(r,Texture2D.whiteTexture,A(Gold,.12f));
            ui.Badge(new(r.center.x,r.y+19),40,id,ink,id==focusStudy,id>=0);
            if(game.InLoop(i))LoopMark(new(r.center.x+16,r.y+4),game.boundCycle);
            ui.Type(r.x,r.y+40,r.width,KeyLabel(i),14,id==focusStudy?Gold:Paper,MiddleCenter);
        }
        ui.Type(654,636,514,"Select a spell, then press 1–0 or click a slot. Enter equips.",15,Paper);
        ui.Type(654,659,514,"Shift + 1–0 adds or removes a slot from your right-click loop.",15,Muted);
        string cycle=game.loop==0?"assigned spells":"marked slots";
        ui.Button(cycleToggle,"V    Cycle "+(game.boundCycle?cycle:"all spells"),game.boundCycle,true,Gold,15);
        ui.Type(934,687,237,"Right-click a slot to clear it.",15,Muted);
    }
    void DrawStudyDetail()
    {
        int id=focusStudy;
        bool stat=id==Power || id==Speed,known=game.Knows(id);
        bool available=game.Available(id),canBuy=available && game.Free>=game.Price(id) && !game.practice && Seated;
        bool canStudy=!game.practice && !known && available && !Seated && CanTravel;
        int price=game.Price(id),slot=game.SlotOf(id);
        Color ink=stat?id==Power?Rust:Glow:Ink[School[id]];
        string school=stat?"All schools":Names[School[id]];
        ui.Type(892,97,267,school.ToUpperInvariant(),14,ink,MiddleCenter);
        ui.Badge(new(1026,168),73,stat?id==Power?Insignia.Might:Insignia.Swift:id,ink,true);
        ui.Say(new(879,211,291,42),Title(id),23,Paper,MiddleCenter,true,true);
        string timing=stat?"Passive upgrade":Mode(id);
        if(!stat && Book[id].seconds>0)timing+="    ·    "+(Book[id].seconds/craft.Rate).ToString("0.00")+" s";
        else if(id==Moths)timing+="    ·    "+(BroodDelay/craft.Rate).ToString("0.00")+" s recovery";
        ui.Type(886,252,278,timing,16,ink,MiddleCenter);
        string desc=stat?id==Power?"Increase the damage of every spell and elemental reaction.":"Shorten the time to cast every spell. Quicker gestures let you chain hits faster.":Book[id].action;
        if(id==Blade)desc+=" Strikes carry gravity.";
        ui.Say(new(893,284,266,82),desc,16,Paper,UpperLeft,false,true);
        if(!stat)ui.Type(879,368,291,SpellDamage.Preview(id,craft.Strength),15,ink,MiddleCenter);
        ui.Rule(new(1025,397),252,Copper);
        string info=known?slot>=0?"Bound to "+KeyLabel(slot)+"     ·     Select a slot to swap":"Available on the spell wheel":
            Reviewing?stat?"Adjust this rank in the yard.":"Enable this spell in the developer panel.":
            !available?game.Prerequisites(id):game.practice?"Tune this in the proving ground":
            "Cost    "+price+(price==1?" point":" points");
        if(!known && !available && !stat && !Reviewing)
            info+="\n"+price+(price==1?" point":" points")+"    ·    "+game.PathCost(id)+" with prerequisites";
        if(stat && available && !game.practice)
            info=(id==Power?$"{craft.Power}%  →  {PowerValue(game.power+1)}%":$"{craft.Speed}%  →  {SpeedValue(game.speed+1)}%")+"     ·     "+info;
        ui.Say(new(890,407,272,75),info,16,known || canBuy?Gold:Muted,MiddleCenter,false,true);
        string verb=known?id==game.selected?"Equipped    ·    Return":"Equip":Reviewing&&!stat?"F12    Developer yard":!available?stat?"At maximum":"Locked":
            game.practice?id==Power?"Adjust with − and +":"Adjust with [ and ]":!Seated?InBattle?"Leave combat to study":"Meditate to study":canBuy?stat?"Raise rank":"Learn spell":
            "Need "+(price-game.Free)+(price-game.Free==1?" more point":" more points");
        ui.Button(learnAction,verb,canBuy || known || canStudy,canBuy || known || canStudy,ink,18);
        if(!game.practice)
        {
            bool safe=NearHearth && !InBattle;
            if(!Seated)ui.Button(refundAction,InBattle?"Leave combat to meditate":"X    Meditate",false,CanTravel);
            else ui.Button(refundAction,safe?"Return all points":"Reset at a hearth",false,safe);
        }
        else ui.Type(886,567,278,Reviewing?"F12    Change active spells":"All spells learned",15,Gold,MiddleCenter);
    }
    static Rect PairCard(int i)=>new(34+i%2*574,145+i/2*141,557,129);
    void DrawPairs()
    {
        ui.Type(41,94,1111,"Hit the same foe or area with a different school within 4.2 seconds. Either order works.",19,Paper,MiddleCenter);
        int seen=0,rung=0;
        for(int i=0;i<Reactions.Pairs.Length;i++)
        {
            var pair=Reactions.Pairs[i];
            var r=PairCard(i);
            float x=r.x,y=r.y;
            bool found=(game.reactions&(1<<i))!=0;
            if(found)seen++;
            bool done=game.Rung(i),pinned=game.pin==-i-1;
            if(done)rung++;
            bool hover=!game.practice && !done && r.Contains(ui.pointer);
            bool focus=!game.practice && i==pairFocus;
            Color tint=pinned || focus || hover?Gold:found?Glow:Copper;
            Image(r,Texture2D.whiteTexture,A(tint,hover?.14f:pinned?.1f:found?.061f:.024f));
            Frame(r,A(tint,focus || pinned?.92f:found?.59f:.36f));
            if(focus)Diamond(new(r.x,r.center.y),6,tint);
            ui.Badge(new(x+41,y+42),49,Paths[pair.a][0],Ink[pair.a]);
            ui.Badge(new(x+82,y+84),49,Paths[pair.b][0],Ink[pair.b]);
            ui.Type(x+126,y+4,236,pair.title,22,Paper,MiddleLeft,true);
            ui.Type(x+334,y+9,202,found?"Discovered":"Untried",14,found?Glow:Muted,MiddleRight);
            ui.Type(x+126,y+33,159,Names[pair.a]+"    +    "+Names[pair.b],15,Gold);
            ui.Type(x+284,y+33,252,pair.Preview(craft.Strength),15,Gold,MiddleRight);
            ui.Say(new(x+126,y+58,419,42),pair.description,15,Paper,UpperLeft,false,true);
            if(game.practice)continue;
            var ink=done?Glow:pinned?Gold:Muted;
            ui.Icon(new(x+135,y+111),21,Grimoire.Bell,ink);
            string bell=done?"Awakened":pinned?"Tracking":"Track bell";
            string reward=done?"":"    ·    "+WaysideBells.Rewards[i]+" XP";
            ui.Type(x+153,y+99,391,bell+"    ·    "+bells.District(i)+reward,14,ink);
        }
        ui.Rule(new(600,584),1058,Copper);
        ui.Type(48,596,1104,$"{seen} / 6 discovered     ·     A third school adds 43% to the reaction. A fourth adds 105% and resets the chain.",17,Gold,MiddleCenter);
        ui.Say(new(64,631,1072,37),"Bind Springbolt, Ember Lance, Razorwind and Orbit in order. Alternate right and left clicks to chain all four.",16,Muted);
        string help=game.practice?"Standing water in the fen can supply the first water mark.":
            $"{rung} / 6 bells awakened     ·     Click a card to track its bell. Cast both schools on the bell to earn XP.";
        ui.Say(new(64,670,1072,34),help,16,Paper);
    }
    void DrawHelp()
    {
        ui.Sheet(new(0,0,1200,732));
        ui.Type(42,24,905,"Controls and field guide",31,Paper,MiddleLeft,true);
        ui.Button(closePage,"Esc");Box(36,83,1128,1,Copper);
        void Row(int column,int row,string key,string description)
        {
            float x=45+column*568,y=108+row*43;
            ui.Type(x,y,171,key,16,Gold);
            ui.Type(x+171,y,373,description,16,Paper);
            Box(x,y+34,531,1,A(Copper,.21f));
        }
        Row(0,0,"W A S D    /    Mouse","Move and aim");
        Row(0,1,"Left Shift","Sprint while moving");
        Row(0,2,"Space","Dodge in your direction of travel");
        Row(0,3,"Left click","Cast a quick spell or queue the next");
        Row(0,4,"Hold left, release","Charge a heavy spell and unleash it");
        Row(0,5,"Right click","Select the next spell in order");
        Row(0,6,"Hold right, aim","Release to select on the spell wheel");
        Row(0,7,"Scroll","Cycle forward or back");
        Row(0,8,"1 – 0    /    Q","Select a binding or the learned blade");
        Row(0,9,"E","Collect, kindle, meditate or align the Lens");
        Row(1,0,"X    /    G","Meditate to level up. Study or bind spells.");
        Row(1,1,"G    then    C","Learn reactions and track wayside bells");
        Row(1,2,"M    /    L","Open map or floor plans. Right-click to pin.");
        Row(1,3,"Tab    /    F8","Read your journal or visit the bestiary");
        Row(1,4,"Hold R","Recall to camp and restore the landscape");
        Row(1,5,"R    after death","Return with experience and skills intact");
        Row(1,6,"Esc","Pause, switch journeys or save and quit");
        Row(1,7,"F1    F2    F3","Render at 67%, 83% or full resolution");
        Row(1,8,"F9    /    F11","Enter practice or toggle attacks in the yard");
        Row(1,9,"F12","Developer yard, creatures and spell tools");
        ui.Button(steeringOption,game.followView?"T    Moving follows the camera":"T    Hold a direction to look around",game.followView,true,Gold,16);
        ui.Button(lightningOption,elements.Dim?"F10    Reduced lightning flashes":"F10    Full lightning flashes",elements.Dim,true,Gold,16);
        ui.Type(44,600,1110,"The road to Starfall",21,Gold,MiddleCenter,true);
        ui.Say(new(81,633,1038,75),"Hunt the walking dead on the south road. Press X outside combat to meditate. Health returns, common foes revive and stored XP becomes levels. Spend one point per level in G while seated. Use M to track guardians, find dungeons and travel to lit hearths.",16,Paper,MiddleCenter,false,true);
    }
    int Defeated
    {
        get
        {
            int n=0;
            for(int i=0;i<props.hunt.Elites.Length;i++)if(game.Victory(i))n++;
            return n;
        }
    }
    void DrawVictory()
    {
        ui.Sheet(new(198,94,804,544));
        ui.Halo(new(600,196),313,A(Glow,.2f));
        ui.Badge(new(600,196),95,Insignia.Key,Gold,true);
        ui.Type(200,264,800,game.ascended?"The second sky opens":"The Last Lens is aligned",39,Paper,MiddleCenter,true);
        ui.Rule(new(600,339),441,Copper);
        int legacies=0;
        for(int i=0;i<Hunt.LegacyCount;i++)if(game.Victory(Hunt.LegacyBit(i)))legacies++;
        ui.Type(211,367,778,$"Level {game.level}    ·    {game.slain} slain    ·    {Defeated} / 10 guardians    ·    {legacies} / {Hunt.LegacyCount} legacies",20,Gold,MiddleCenter);
        string progress=Defeated<10?"You can still seek the remaining guardians.":
            legacies<Hunt.LegacyCount?"Find legacy dungeons on the map. Open M and press L for floor plans.":$"All {Hearthfires.Summit+Hunt.LegacyCount} guardians have fallen.";
        ui.Say(new(244,426,712,37),progress,18,Paper);
        ui.Say(new(244,473,712,39),game.ascended?"M, then V returns you to the first hunts.":
            "Open M and press V to try the ascended hunts, levels 38–75.",17,Glow);
        ui.Button(new(451,542,298,48),"Continue exploring",true);
    }
}
