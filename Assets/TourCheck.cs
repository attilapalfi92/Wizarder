using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Grimoire;
using static Studies;

// Long-form regression. A level-one wizard walks the physical map, hunts
// live enemies, opens the book and spends the points it actually earns.
// Route planning can see the terrain and the patrols. The only way the
// runner changes the game is by sending keyboard and mouse events.
public sealed partial class Courtyard
{
    const int TourScenery=Physics.DefaultRaycastLayers & ~(1<<12);
    static Vector2 Plain(Vector3 p)=>new(p.x,p.z);

    // A one-metre walking grid over a small corridor around the current
    // destination. Replan on contact, after combat or when blocked by debris.
    List<Vector2> TourPath(Vector2 to,float radius,HashSet<Vector2Int> avoid,int margin=29)
    {
        var start=Vector2Int.RoundToInt(Plain(Player));
        int west=Max(-332,FloorToInt(Min(start.x,to.x))-margin),east=Min(332,CeilToInt(Max(start.x,to.x))+margin);
        int south=Max(-675,FloorToInt(Min(start.y,to.y))-margin),north=Min(-4,CeilToInt(Max(start.y,to.y))+margin);
        var open=new SortedSet<(float f,int x,int z)>();
        var costs=new Dictionary<Vector2Int,float>();
        var path=new Dictionary<Vector2Int,Vector2Int>();
        var done=new HashSet<Vector2Int>();
        var blocked=new HashSet<Vector2Int>(avoid);
        var clear=new HashSet<Vector2Int>();
        var best=start;
        float closest=(to-start).sqrMagnitude;
        open.Add((0,start.x,start.y));costs[start]=0;
        while(open.Count>0 && done.Count<34000)
        {
            var top=open.Min;open.Remove(top);
            var current=new Vector2Int(top.x,top.z);
            if(!done.Add(current))continue;
            float d=(to-current).sqrMagnitude;
            if(d<closest){best=current;closest=d;}
            if(closest<=radius*radius)break;
            float y=Marches.Height(current.x,current.y);
            for(int i=-1;i<=1;i++)
            for(int j=-1;j<=1;j++)
            {
                int x=current.x+i,z=current.y+j;
                if(x<west || x>east || z>north || z<south)continue;
                var next=new Vector2Int(x,z);
                if(blocked.Contains(next) || done.Contains(next))continue;
                float h=Marches.Height(x,z),slope=Abs(h-y);
                float stride=i*j==0?1:1.41421f;
                if(slope>stride*.88f)continue;
                float cost=costs[current]+stride*(1+.16f*Min(1,Marches.RoadDistance(x,z)/7))+slope*slope*3.8f;
                if(costs.TryGetValue(next,out var old) && old<=cost)continue;
                if(!clear.Contains(next))
                {
                    if(Physics.CheckCapsule(new(x,h+.568f,z),new(x,h+1.43f,z),.406f,TourScenery,QueryTriggerInteraction.Ignore))
                    {
                        blocked.Add(next);continue;
                    }
                    clear.Add(next);
                }
                costs[next]=cost;path[next]=current;
                open.Add((cost+1.08f*(to-next).magnitude,x,z));
            }
        }
        // A nearby summit may only be accessible along the opposite face.
        // Widen the search before committing to a partial path up a cliff.
        if(closest>radius*radius && margin<90 && (done.Count<34000 || best==start))
            return TourPath(to,radius,avoid,90);
        List<Vector2> way=new();
        while(best!=start)
        {
            way.Add(best);best=path[best];
        }
        way.Reverse();
        return way;
    }

    IEnumerator TourCheck(bool ridge=false,bool kilns=false,int expedition=-1)
    {
        yield return null;
        bool crossing=expedition>=0;
        StartJourney(TestSlot(crossing?"cross"+expedition:kilns?"fen":ridge?"ridge":"tour"),false);
        bool mastery=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-mastery")>=0;
        var hunt=props.hunt;
        using var pilot=new Pilot(this);
        var purchases=new[]{
            Lance,Razor,Orbit,Power,Speed,Power,Speed,Sky,Jet,Rime,Brand,Moths,
            Power,Speed,Power,Speed,Reverse,Fracture,Crush,Hole,Meteor,Power,Speed,Power,Power,Speed,Power,
            Halo,Magma,Crown,Shear,Echo,Thunder,Funnel,Wake,Rain,Bell,Blade};
        if(crossing)purchases=new[]{Lance,Razor,Orbit,Power,Speed,Power,Speed,Power,Speed,Power,Speed,Power,Speed,Sky};
        var recent=new float[hunt.Count];
        int bought=0,deaths=0,turn=0,trials=0;
        float began=Time.time;
        bool ok=true;
        void Report(string text)=>Debug.Log($"Tour at {Time.time-began:F1}s  {text} / {Player:F1}, lv={game.level} xp={game.xp} pts={game.Free} hp={combat.Health} kills={game.slain} guardians={Defeated} bells={game.chimes} hearths={game.kindled} clicks={pilot.Clicks} dodges={pilot.Dodges} deaths={deaths}");
        IEnumerator Study()
        {
            if(!CanTravel || !StableSeat || game.Potential==game.level &&
                (bought>=purchases.Length || game.Free<game.Price(purchases[bought])))yield break;
            yield return pilot.Press(Key.X);
            while(Meditating && !Seated)yield return pilot.Play();
            if(!Seated)yield break;
            yield return pilot.Press(Key.G);
            while(panel==Overlay.Studies && bought<purchases.Length)
            {
                int id=purchases[bought],price=game.Price(id);
                if(game.Free<price)break;
                int budget=game.Free;
                yield return pilot.Point(StudyPoint(id));
                yield return pilot.Press(Key.Enter);
                if(game.Free!=budget-price){ok=false;Report("purchase failed "+Title(id));break;}
                bought++;
                Report("learned "+Title(id));
            }
            if(panel==Overlay.Studies)yield return pilot.Press(Key.Escape);
            if(Seated)yield return pilot.Press(Key.X);
            while(Meditating)yield return pilot.Play();
        }
        IEnumerator Revive()
        {
            if(!combat.Dead)yield break;
            deaths++;Report("fallen");
            if(deaths>=12){ok=false;yield break;}
            yield return pilot.Press(Key.R);
            yield return pilot.Play();
        }
        Hunt.Mob Look(float reach,int focus=-1)
        {
            float best=999;
            Hunt.Mob chosen=null;
            for(int j=0;j<hunt.Count;j++)
            {
                var m=hunt.At(j);
                if(!m.Alive || !m.root.gameObject.activeSelf || recent[j]>Time.time)continue;
                float d=Vector3.Distance(m.Center,Player);
                if(d>reach && (j!=focus || d>30))continue;
                if(m.Gap>(game.ascended?3:2) && d>13 && j!=focus && m.pursuit<=0)continue;
                float priority=d+(m.Elite?5:0)-(m.pursuit>0?6:0)-(m.windup>0?4:0)-(j==focus?4:0);
                if(priority>=best || Physics.Linecast(Player+Vector3.up*1.6f,m.Center,TourScenery,QueryTriggerInteraction.Ignore))continue;
                best=priority;chosen=m;
            }
            return chosen;
        }
        int DodgeNow()
        {
            if(combat.DodgeReady<1)return 0;
            for(int j=0;j<hunt.Count;j++)
            {
                var m=hunt.At(j);
                if(!m.Alive || m.connected || m.attack<=0 || (m.Center-Player).sqrMagnitude>28*28)continue;
                if(m.art.Live)
                {
                    if(m.art.Contains(m.strikePhase,m.strikePhase+.136f,Player))return m.art.Ring?2:1;
                }
                else if(m.strikePhase<.4f && (m.Center-Player).sqrMagnitude<5*5)return 1;
            }
            return 0;
        }
        IEnumerator Duel(Hunt.Mob m)
        {
            float lastHit=Time.time,start=lastHit,pressAt=0;
            int hp=m.hp;
            bool pressed=false;
            var previous=m.Center;
            Vector3 speed=default;
            int side=0;
            while(m.Alive && !combat.Dead && Time.time<start+52)
            {
                if(hp>m.hp)lastHit=Time.time;
                hp=m.hp;
                if(Time.time-lastHit>5.2f)
                {
                    recent[m.Id]=Time.time+9;Report($"blocked by cover aiming at {m.Id} {m.Title} at {m.Center:F1}");
                    break;
                }
                if(Time.time-lastHit>2.12f && side==0)side=21;
                speed=Vector3.Lerp(speed,Vector3.ClampMagnitude((m.Center-previous)/Max(.001f,Time.deltaTime),6),.14f);
                previous=m.Center;
                var target=m.Center+speed*Min(.37f,Vector3.Distance(m.Center,Player)*.019f);
                int evade=DodgeNow();
                bool shoot=evade==0 && !combat.Dodging && !pressed && Time.time>=pressAt && castQueue.Count==0;
                int slot=turn%game.Roots;
                var key=evade>0?Key.Space:shoot?(Key)((int)Key.Digit1+slot):Key.None;
                var motion=evade==2?Key.W:evade==1?(pilot.Dodges%2==0?Key.D:Key.A):side>0?Key.D:Key.None;
                yield return pilot.Play(target,shoot,key,motion);
                if(shoot){turn++;pressAt=Time.time+.163f;}
                pressed=shoot;
                if(side>0)side--;
            }
            if(m.Elite || m.Alive)Report($"{m.Title} remaining={m.hp}/{m.MaxHP} after {Time.time-start:F1}s");
            yield return pilot.Play();
        }
        IEnumerator HuntNearby(float reach,int focus=-1)
        {
            for(int n=0;n<18 && !combat.Dead && ok;n++)
            {
                var m=Look(reach,focus);
                if(m==null)break;
                yield return Duel(m);
                if(!combat.Dead && !kilns && !crossing)yield return Study();
            }
        }
        IEnumerator Reach(Vector2 goal,float stop,int focus=-1,bool optional=false)
        {
            var avoid=new HashSet<Vector2Int>();
            int stuck=0,detours=0;
            var lastDetour=new Vector2(10000,10000);
            for(int n=0;n<230 && ok;n++)
            {
                if(combat.Dead){yield return Revive();continue;}
                if(focus>=0 && !hunt.At(focus).Alive)yield break;
                float d=(Plain(Player)-goal).magnitude;
                if(d<stop)yield break;
                if(!ridge)yield return HuntNearby(n==0?22:18,focus);
                if(combat.Dead || !ok)continue;
                if(focus>=0 && !hunt.At(focus).Alive)yield break;
                if(focus>=0)goal=Plain(hunt.At(focus).Center);
                var route=TourPath(goal,Max(.6f,stop-1),avoid);
                trials++;
                var step=route.Count>0?route[0]:goal;
                if(route.Count==0 && d>stop+1)
                {
                    // When the route pinches down to the width of the
                    // capsule, step away from the cliff toward open ground.
                    var away=(Plain(Player)-goal).normalized;
                    step=Plain(Player)+away*3.2f+Vector2.Perpendicular(away)*(detours%2==0?1.8f:-1.8f);
                    detours++;
                    if(detours>4)break;
                }
                if(route.Count>1)
                {
                    // Take a long stride on straight sections and slow at turns.
                    for(int k=1;k<Min(route.Count,10);k++)
                    {
                        var delta=route[k]-Plain(Player);
                        bool good=true;
                        for(int j=1;j<k;j++)if(Abs(Vector2.Dot(Vector2.Perpendicular(delta.normalized),route[j]-Plain(Player)))>.54f)good=false;
                        if(!good)break;
                        step=route[k];
                    }
                }
                var before=Plain(Player);
                yield return pilot.Run(step,.45f,Max(1.1f,(step-before).magnitude/8+1.03f));
                if((Plain(Player)-before).sqrMagnitude<.1f)
                {
                    avoid.Add(Vector2Int.RoundToInt(before+(step-before).normalized));
                    avoid.Add(Vector2Int.RoundToInt(step));
                    if(++stuck>=3)
                    {
                        if(stuck==3)
                        {
                            Report($"detour towards {goal} at {step}");
                            detours=(Plain(Player)-lastDetour).sqrMagnitude<16?detours+1:1;
                            lastDetour=Plain(Player);
                            if(detours>3)break;
                        }
                        Key side=stuck%2==0?Key.A:Key.D;
                        for(int j=0;j<22;j++)yield return pilot.Play(motion:side,sprint:true);
                    }
                    if(stuck>=9)break;
                }
                else stuck=0;
            }
            if((Plain(Player)-goal).magnitude>=stop)
            {
                Report((optional?"taking another side hunt instead of ":"navigation failed to ")+goal);
                if(!optional)ok=false;
            }
        }
        IEnumerator Camp(int index)
        {
            if(!ok || game.ascended && game.Lit(index))yield break;
            var goal=Marches.Hearths[index];
            yield return Reach(goal,2.15f);
            if(journal.Prompt!=null){yield return pilot.Press(Key.E);yield return pilot.Press(Key.Tab);}
            if(!game.Lit(index))yield return pilot.Press(Key.E);
            ok&=game.Lit(index);
            Report((ok?"kindled ":"missed ")+Hearthfires.Name(index));
            if(ok)yield return Study();
        }
        // Late-game patrols reward exploring the side branches. Look for
        // living, near-level opposition and go there on foot. As with any
        // engaged foe, allow a creature hidden by cover to reposition.
        IEnumerator Train(int level)
        {
            if(game.level>=level)yield break;
            int attempts=0,before=game.slain;
            var bypass=new HashSet<int>();
            while(ok && game.level<level && ++attempts<=165)
            {
                if(combat.Dead){yield return Revive();continue;}
                if(game.Potential>game.level && StableSeat)
                {
                    float timeout=Time.time+5.35f;
                    while(!CanTravel && !combat.Dead && Time.time<timeout)yield return pilot.Play();
                    if(CanTravel){yield return Study();bypass.Clear();continue;}
                }
                Hunt.Mob best=null;
                float cost=float.PositiveInfinity;
                for(int j=hunt.Elites.Length;j<hunt.Count;j++)
                {
                    var m=hunt.At(j);
                    if(!m.Alive || bypass.Contains(j) || m.Gap>4)continue;
                    float range=(Plain(Player)-Plain(m.Center)).magnitude;
                    float difficulty=m.Gap*9+Max(0,game.level-m.Level-1)*5;
                    if(range+difficulty<cost){cost=range+difficulty;best=m;}
                }
                if(best==null)break;
                bypass.Add(best.Id);
                yield return Reach(Plain(best.Center),13,best.Id,true);
                if(best.Alive && !combat.Dead && (best.Center-Player).sqrMagnitude<20*20)yield return Duel(best);
                if(!combat.Dead)yield return Study();
            }
            Report($"side hunts for level {level} gained {game.slain-before} kills");
        }
        IEnumerator Guardian(int index)
        {
            if(!ok || game.Victory(index))yield break;
            var enemy=hunt.Elites[index];
            yield return Train(index==9 && game.ascended?MaxLevel-1:enemy.Level-2);
            Report($"seeking {enemy.Title} lv {enemy.Level}");
            for(int tries=0;tries<3 && ok && enemy.Alive;tries++)
            {
                yield return Reach(Plain(enemy.Center),9,index);
                if(enemy.Alive)yield return Duel(enemy);
            }
            if(combat.Dead)yield return Revive();
            ok&=game.Victory(index);
            Report((ok?"won ":"lost ")+enemy.Title);
            if(ok)
            {
                Capture((game.ascended?"TourAscended":"TourGuardian")+index,tick:false);
                yield return Study();
            }
        }
        IEnumerator Ring(int index)
        {
            if(!ok || game.Rung(index))yield break;
            var p=bells.Centre(index);
            yield return Reach(Plain(p),9);
            yield return HuntNearby(20);
            var pair=Reactions.Pairs[index];
            for(int attempt=0;attempt<4 && !game.Rung(index) && !combat.Dead && ok;attempt++)
            {
                if(attempt>0)
                {
                    var offset=Quaternion.Euler(0,attempt==1?0:180,0)*bells.Target(index).transform.forward*5;
                    yield return Reach(Plain(p+offset),2);
                }
                for(int j=0;j<21;j++)yield return pilot.Play(p);
                yield return pilot.Play(p,true,(Key)((int)Key.Digit1+pair.a));
                yield return pilot.Play(p);
                yield return pilot.Play(p,true,(Key)((int)Key.Digit1+pair.b));
                float until=Time.time+1.21f;
                do{yield return pilot.Play(p);}while(Time.time<until);
            }
            ok&=game.Rung(index);
            Report((ok?"rang ":"missed ")+WaysideBells.Name(index));
            if(ok)yield return Study();
        }
        IEnumerator Walk(Vector3 point,float slack=1.1f)
        {
            if(!ok || combat.Dead){ok=false;yield break;}
            var to=Plain(point);
            // On the galleries a patrol can walk into a turn, or a
            // committed dodge can carry us across the next survey point.
            // Regain the same landing on foot after dealing with the guard.
            bool OnLanding()=>!combat.Dead && (Plain(Player)-to).sqrMagnitude<Pow(slack+.32f,2) &&
                Abs(Player.y-point.y)<1.06f;
            for(int attempt=0;attempt<(crossing?2:1);attempt++)
            {
                float range=Vector2.Distance(to,Plain(Player));
                float beganRun=Time.unscaledTime;
                yield return pilot.Run(to,slack,Max(6,range*.23f+2),crossing);
                var release=Player;
                for(int k=0;k<36 && !walker.isGrounded && !combat.Dead;k++)yield return pilot.Play();
                if(OnLanding())yield break;
                var guard=Look(9);
                Report($"approach {point:F2} from {range:F2} m, released {release:F2}, ground={walker.isGrounded}, elapsed={Time.unscaledTime-beganRun:F2}, nearby {guard?.Title}");
                if(combat.Dead || !crossing || attempt>0 || Abs(point.y-Player.y)>2.1f)break;
                if(guard!=null)yield return HuntNearby(9);
            }
            ok=false;
            Report($"missed {point:F2}");
            Capture("ExpeditionBlocked",tick:false);
        }
        if(crossing)
        {
            bool west=expedition==Hunt.Barrow,rook=expedition==Hunt.Rook;
            var boss=hunt.Legacies[expedition];
            string tag=rook?"Rook":west?"Barrow":"Cistern";
            int startFire=rook?1:west?11:16,finish=rook?3:startFire+1;
            var district=plans[expedition];
            Earn(CostBetween(1,boss.Level));
            yield return pilot.Play();
            yield return Study();
            ok&=game.level==boss.Level && game.Free==0 && game.Roots==4 && game.power==(rook?1:5) &&
                game.speed==(rook?0:west?4:5) && !combat.Sandbox && !Meditating && game.Valid();
            Report("readied for "+boss.Title);
            var startPoint=Marches.Hearths[startFire];
            Travel(startPoint.x,startPoint.y+2,180);
            for(int i=0;i<4;i++)yield return pilot.Play();
            IEnumerator Light(int fire)
            {
                if(journal.Prompt!=null){yield return pilot.Press(Key.E);yield return pilot.Press(Key.Tab);}
                if(!game.Lit(fire))yield return pilot.Press(Key.E);
                ok&=game.camp==fire && game.Lit(fire) && !combat.Dead;
                Report((ok?"lit ":"could not light ")+Hearthfires.Name(fire));
            }
            yield return Light(startFire);
            var road=LegacyRoad(expedition);
            IEnumerator Hike(Vector3[] path,int first,int end,float slack,float radius)
            {
                int step=first>end?-1:1;
                for(int i=first;ok;i+=step)
                {
                    yield return Walk(path[i],slack);
                    if(!ok)yield break;
                    yield return HuntNearby(radius);
                    if(combat.Dead){Report("defeated on the road");ok=false;}
                    if(i==end)yield break;
                }
            }
            yield return Hike(road.enter,0,road.enter.Length-1,1.14f,18);
            if(ok)
            {
                Report("reached "+district.title);
                Capture(tag+"ExpeditionGate",tick:false);
            }
            var entry=district.paths[0];
            var leave=rook?Rookery.EastGate:district.paths[west?4:1];
            yield return Hike(entry,1,entry.Length-2,.79f,14);
            if(ok && boss.Alive)
            {
                yield return Walk(boss.home+(rook?Vector3.left:Vector3.forward)*10,.83f);
                if(ok)yield return Duel(boss);
            }
            int flag=Hunt.LegacyBit(expedition);
            ok&=!boss.Alive && game.Victory(flag) && Defeated==0 &&
                game.slain>1 && pilot.Dodges>0 && props.reactions.Events>0 && !combat.Dead;
            if(ok)
            {
                Report("defeated "+boss.Title);
                Capture(tag+"ExpeditionWon",tick:false);
                yield return Walk(boss.home,1.32f);
            }
            if(rook)yield return Hike(leave,1,leave.Length-1,.81f,15);
            else yield return Hike(leave,leave.Length-2,0,.81f,15);
            if(ok)
            {
                Report("through the opposite gate");
                Capture(tag+"ExpeditionRear",tick:false);
            }
            yield return Hike(road.exit,0,road.exit.Length-1,1.23f,17);
            if(ok)
            {
                yield return pilot.Run(Marches.Hearths[finish],2.05f,7);
                for(int k=0;k<790 && InBattle;k++)yield return pilot.Play();
                yield return Light(finish);
                Hunt.Mob lost=null;
                for(int i=hunt.FirstPost;i<hunt.Count;i++)
                    if(!hunt.At(i).Alive && district.Inside(hunt.At(i).home))lost=hunt.At(i);
                int age=game.level,ready=game.Potential,slain=game.slain;
                yield return pilot.Press(Key.X);
                for(int k=0;k<360 && Meditating && !Seated;k++)yield return pilot.Play();
                var save=files.Read(files.Slot);
                ok&=lost is {Alive:true} && !boss.Alive && game.slain==slain && age==boss.Level &&
                    game.level==ready && game.Valid() && Seated && NearHearth && save!=null &&
                    save.camp==finish && save.Lit(startFire) && save.Victory(flag);
                Report($"meditation, expected level {ready}, guard {lost?.Title}, alive {lost?.Alive}");
                if(ok)Capture(tag+"ExpeditionRest",tick:false);
            }
            Debug.Log($"{tag} expedition check passed={ok}");
            Application.Quit(ok?0:1);
            yield break;
        }
        if(kilns)
        {
            // Start with only enough unspent experience for this region.
            // Use normal controls to settle, make all eight choices and stand.
            Earn(CostBetween(1,9));
            yield return pilot.Play();
            ok&=game.level==1 && game.Free==0 && game.Potential==9;
            yield return Study();
            ok&=game.level==9 && game.Free==0 && game.power==2 && game.speed==2 &&
                game.Roots==4 && game.Knows(Sky) && game.Valid() && !Meditating && !combat.Sandbox;
            Report("prepared a level nine wizard");
            var boss=hunt.Legacies[Hunt.Kiln];
            Hunt.Mob sentry=null;
            for(int i=hunt.FirstPost;i<hunt.Count;i++)
                if((hunt.At(i).home-LanternKilns.Watch[4]).sqrMagnitude<.01f)sentry=hunt.At(i);
            ok&=sentry!=null;
            // Place the expedition two paces north of the existing fen hearth.
            // From here on there are no resets, scripted kills or relocations.
            var camp=Marches.Hearths[2];
            Travel(camp.x,camp.y+2,0);
            for(int i=0;i<4;i++)yield return pilot.Play();
            if(journal.Prompt!=null){yield return pilot.Press(Key.E);yield return pilot.Press(Key.Tab);}
            if(!game.Lit(2))yield return pilot.Press(Key.E);
            ok&=game.camp==2 && game.Lit(2);
            Report("lit the fen hearth");
            var road=Marches.Trails[15];
            for(int i=1;i<road.Length && ok;i++)
            {
                Vector2 node=road[i];
                yield return Walk(new(node.x,Marches.Height(node.x,node.y),node.y));
                yield return HuntNearby(14);
            }
            Report("arrived at the gate");
            if(ok)Capture("FenExpeditionGate",tick:false);
            var crossed=LanternKilns.Routes[1];
            for(int i=1;i<crossed.Length-1 && ok;i++)
            {
                yield return Walk(crossed[i],i==crossed.Length-2?.44f:1.1f);
                if(i<crossed.Length-2)yield return HuntNearby(12);
                if(i==3 && ok)
                {
                    Report("crossed the gallery");
                    Capture("FenExpeditionSpan",tick:false);
                    ok&=!sentry.Alive;
                }
            }
            if(ok && boss.Alive)yield return Duel(boss);
            ok&=!combat.Dead && game.Victory(Hunt.LegacyBit(Hunt.Kiln)) && !boss.Alive &&
                game.slain>1 && Defeated==0 && pilot.Dodges>0 && props.reactions.Events>0;
            Report(ok?"won the crucible":"expedition stopped before victory");
            if(ok)Capture("FenExpeditionWin",tick:false);
            var towpath=LanternKilns.Routes[0];
            for(int i=towpath.Length-2;i>=0 && ok;i--)
            {
                yield return Walk(towpath[i]);
                yield return HuntNearby(11);
            }
            for(int i=road.Length-2;i>0 && ok;i--)
            {
                Vector2 node=road[i];
                yield return Walk(new(node.x,Marches.Height(node.x,node.y),node.y));
            }
            if(ok)
            {
                yield return pilot.Run(camp,2.12f,6);
                for(int k=0;k<700 && InBattle;k++)yield return pilot.Play();
                int before=game.slain;
                yield return pilot.Press(Key.X);
                for(int k=0;k<360 && Meditating && !Seated;k++)yield return pilot.Play();
                ok&=NearHearth && Seated && sentry.Alive && !boss.Alive && game.slain==before && game.Valid() &&
                    files.Read(files.Slot)?.Victory(Hunt.LegacyBit(Hunt.Kiln))==true;
                Report("returned by the towpath and meditated");
            }
            Debug.Log($"Fen expedition check passed={ok}");
            Application.Quit(ok?0:1);
            yield break;
        }
        if(ridge)
        {
            // Reproduce the unmarked sidetrack that caught a level-65
            // runner between two rock spurs. Test the controller with the
            // ordinary colliders and no incoming damage. The actual tour
            // below receives no teleport, protection or extra levels.
            combat.Toggle();
            if(!SafeShoulder(166.1f,-494.4f,180,0,groundOnly:true))
            {
                Debug.LogError("Ridge check could not find ground beside the eastern spur");
                Application.Quit(1);yield break;
            }
            yield return pilot.Play();
            Report("starting below the eastern spur");
            int leg=0;
            foreach(var point in new[]{new Vector2(154,-522),Marches.Glades[4],Marches.Hearths[8]})
            {
                var route=TourPath(point,5,new HashSet<Vector2Int>());
                Vector2 end=route.Count==0?Plain(Player):route[^1];
                Report($"goal={point} route={route.Count} end={end}");
                Capture("EastSpur"+leg++,tick:false);
                yield return Reach(point,6);
                Report("approach to "+point);
                if(!ok)break;
            }
            Debug.Log($"Ridge check passed={ok}");Application.Quit(ok?0:1);
            yield break;
        }
        Report("starting at the gate");
        yield return pilot.Press(Key.E);
        yield return pilot.Press(Key.Tab);
        for(int run=0;run<=(mastery?1:0) && ok;run++)
        {
            if(run==1)
            {
                yield return pilot.Press(Key.Enter);
                float until=Time.time+9;
                while(!CanTravel && Time.time<until)yield return pilot.Play();
                yield return pilot.Press(Key.M);
                yield return pilot.Press(Key.V);
                yield return pilot.Press(Key.Enter);
                yield return null;yield return pilot.Play();
                ok&=game.ascended && !game.Aligned && Defeated==0 && game.camp==-1;
                Report("returning for the ascended hunts");
                if(!ok)break;
            }
            yield return HuntNearby(36);
            yield return Ring(0);
            yield return Camp(0);yield return Guardian(0);
            yield return Camp(1);yield return Guardian(1);
            yield return Ring(3);
            yield return Camp(2);yield return Guardian(2);yield return Ring(2);
            yield return Camp(4);
            yield return Ring(1);yield return Camp(3);yield return Guardian(3);
            yield return Guardian(4);
            yield return Camp(5);yield return Guardian(5);
            yield return Camp(6);yield return Ring(4);yield return Guardian(6);
            yield return Camp(7);yield return Guardian(7);
            yield return Camp(8);yield return Ring(5);yield return Guardian(8);
            yield return Camp(9);yield return Guardian(9);
            if(!ok)break;
            yield return Reach(Hearthfires.Lens,2.6f);
            yield return pilot.Press(Key.E);
            ok&=game.Aligned && panel==Overlay.Victory && game.chimes==63 &&
                game.kindled==1023 && Defeated==10 && game.Valid() && files.Read(files.Slot)?.Aligned==true;
            if(game.ascended)ok&=game.Mastered && game.Free==0 && bought==purchases.Length;
            Report(game.ascended?"second alignment":"first alignment");
        }
        Report($"end of tour after {trials} navigation steps");
        Debug.Log($"Tour check passed={ok}");Application.Quit(ok?0:1);
    }
}
