using UnityEngine;
using static UnityEngine.Mathf;
using static CreatureArt;
using static CreatureArt.Species;

// The proving ground and the journey share the rigs, the moving gaze and
// the gate keeper. Their populations are separate so switching modes is
// reversible without rebinding the shrine, the Journal or the Archive.
internal sealed partial class Hunt
{
    const float ActiveRange=103;
    internal const float SupportRange=28;
    Mob[] champions;
    // Capture the original kit once, before shields can be lost or a
    // practice session can change the Sexton's title.
    internal readonly System.Collections.Generic.List<(Species kind,Renderer kit,string title,int level,bool elite)> Variants=new();
    readonly Collider[] neighbours=new Collider[16];
    // Only creatures in pursuit use this short local query. Split around
    // a packmate, giving a larger guardian more room, and never redirect a
    // committed charge or a spell impulse.
    internal Vector3 Separate(Mob m,Vector3 forward)
    {
        var p=m.root.position;
        int count=Physics.OverlapSphereNonAlloc(m.Center,2.58f,neighbours,1<<12,
            QueryTriggerInteraction.Collide);
        var travel=forward;
        for(int i=0;i<count;i++)
        {
            var other=Owner(neighbours[i]);
            if(other==null || m==other || other.hitbox!=neighbours[i] || !other.Alive || other.flight!=null)continue;
            var delta=p-other.root.position;
            delta.y=0;
            float spacing=.39f+m.data.Size*m.data.Radius+other.data.Size*other.data.Radius;
            if(delta.sqrMagnitude>=spacing*spacing)continue;
            float distance=delta.magnitude;
            var away=distance>.01f?delta/distance:Vector3.Cross(Vector3.up,forward)*(m.Id<other.Id?1:-1);
            travel+=away*((1-distance/spacing)*(other.Elite?2.87f:m.Elite?1.24f:2.18f));
        }
        return travel.normalized;
    }
    internal static float AlertDistance(Mob m)=>m.Legacy==Rook?12.9f:m.species==Warden?27:m.Elite?20:
        9.75f+.52f*Min(10,m.Level)+Min(4,m.Gap);

    // A player directly behind a pillar attracts the pursuer back across
    // its centre on every step. Follow the same edge around the corner.
    // Walk straight at the target again as soon as the path is clear.
    static Vector3 Around(Mob m,RaycastHit wall,Vector3 forward,Vector3 center,
        float radius,int mask,float dt,ref float speed)
    {
        var tangent=Vector3.Cross(wall.normal,Vector3.up).normalized;
        if(m.skirt<=0 || m.obstacle!=wall.collider)
        {
            m.obstacle=wall.collider;
            float dot=Vector3.Dot(tangent,forward);
            m.skirtSide=Abs(dot)<.01f?((m.Id&1)==0?1:-1):Sign(dot);
        }
        m.skirt=.34f;
        tangent*=m.skirtSide;
        // The detour may lead into another wall. Only spend the free part
        // of this step, or reverse if the opposite side is already clear.
        float step=speed*dt+.04f;
        if(!Physics.SphereCast(center,radius,tangent,out var side,step,mask,QueryTriggerInteraction.Ignore))return tangent;
        if(side.distance<.07f &&
           !Physics.SphereCast(center,radius,-tangent,out _,Max(.4f,step),mask,QueryTriggerInteraction.Ignore))
        {
            m.skirtSide=-m.skirtSide;
            return -tangent;
        }
        speed=Min(speed,Max(0,side.distance-.04f)/Max(.00001f,dt));
        return tangent;
    }
    static int Vitality(Mob m)
    {
        float health=m.data.Health*(1+.044f*(m.Level-1));
        if(!m.Elite)return RoundToInt(health);
        // A guardian built on a light creature (Glassjaw in particular)
        // still needs enough time to answer a late-game meteor or combo.
        // A wizard can weave roughly four impacts per second at Starfall.
        // Allow the Keeper to finish its stars, meridian and tide even
        // against a well timed four-school rotation.
        int tier=m.Ascended?m.BaseLevel:m.Level;
        float minimum=400+46*tier+1.88f*tier*tier;
        if(m.species==Warden && m.Legacy<0)minimum*=1.72f;
        // The dungeon guardians alternate their own motif with an
        // ordinary attack. Budget for a full return of the motif below
        // half health during a four-root combo at the local level.
        else if(m.Legacy>=0)minimum*=m.Legacy switch {Kiln=>3.58f,Barrow=>2.78f,Measures=>2.81f,Rook=>1,_=>1.8f};
        if(m.Ascended)minimum+=1850+64*tier;
        return RoundToInt(Max(minimum,health*(1.7f+.022f*m.Level)));
    }
    // A specific, unwounded companion can answer a hit once per encounter.
    // Check sight at the alarm, again before the tell, and at impact.
    // This is a single response, not a way to pull the entire hillside.
    static void Assist(Mob m,Vector3 player,float distanceSq)
    {
        var other=m.distress;
        m.distress=null;
        const int cover=Physics.DefaultRaycastLayers & ~(1<<12);
        if(m.assisted || m.retreat || m.hp!=m.MaxHP || m.attack>0 || m.windup>0 ||
           m.cooldown>0 || player.z>=-11 || distanceSq>SupportRange*SupportRange ||
           (m.Center-other.Center).sqrMagnitude>16*16 ||
           Physics.Linecast(m.Center,other.Center,cover,QueryTriggerInteraction.Ignore) ||
           Physics.Linecast(m.Center,player+Vector3.up,cover,QueryTriggerInteraction.Ignore))return;
        m.assisted=true;
        m.assist=m.answer=Mob.CallTime;
    }
    // Never leash in the middle of a committed attack. Returning to its
    // territory gives the animal time to heal. A distant Halo can hit out
    // to the edge of the active area. Let a wounded guardian close to its
    // normal casting range before turning back, without extending its shot.
    internal static bool Engage(Mob m,Vector3 player,Vector3 p,float distanceSq,float dt)
    {
        m.pursuit=Max(0,m.pursuit-dt);
        float territory=(new Vector2(p.x-m.home.x,p.z-m.home.z)).sqrMagnitude;
        bool committed=m.attack>0 || m.windup>0;
        float leash=m.Elite && m.pursuit>0?ActiveRange-(m.species==Warden?18:36):52;
        if(!committed && territory>leash*leash)m.retreat=true;
        else if(m.retreat && territory<6*6)m.retreat=false;
        if(m.distress!=null)Assist(m,player,distanceSq);
        float radius=AlertDistance(m);
        bool alert=player.z< -11 && distanceSq<=ActiveRange*ActiveRange && !m.retreat &&
            (committed || m.pursuit>0 || distanceSq<radius*radius ||
             m.assist>0 && distanceSq<=SupportRange*SupportRange);
        if(alert && !committed && m.layered)
        {
            // A sentry should not pull an encounter from another storey or
            // track an approaching player through a closed stone door.
            float rise=Abs(player.y-m.footing);
            if(rise>Max(2.7f,.49f*Sqrt(distanceSq)) || m.pursuit<=0 &&
               Physics.Linecast(m.Center,player+Vector3.up,1<<11,QueryTriggerInteraction.Ignore))
                alert=false;
        }
        if(!alert && m.hp<m.MaxHP && (m.retreat || Time.time-m.lastHit>7))
        {
            m.mend+=dt*m.MaxHP*.095f;
            int heal=FloorToInt(m.mend);
            m.mend-=heal;
            m.hp=Min(m.MaxHP,m.hp+heal);
        }
        return alert;
    }
    internal void SetCampaign(bool enabled,int level,bool ascended=false)
    {
        if(Reviewing)SetReview(false);
        PlayerLevel=Max(1,level);
        Ascended=enabled && ascended;
        if(campaign!=enabled)
        {
            foreach(var m in pack)m.root.gameObject.SetActive(false);
            pack=enabled?wilds:court;
            campaign=enabled;
            // Bind the shared guardians before taking the Archive snapshot.
            GraveKeeper.Elite=Witness.Host.Elite=enabled;
            GraveKeeper.Level=enabled?5:1;
            GraveKeeper.Title=enabled?"The Sexton":GraveKeeper.data.Title;
            Witness.Host.Level=enabled?16:1;
            if(enabled && wilds.Count==0)
            {
                Populate();
                foreach(var m in wilds)m.BaseLevel=m.Level;
            }
            Elites=enabled?champions:System.Array.Empty<Mob>();
            if(GraveKeeper.regalia)GraveKeeper.regalia.enabled=enabled;
        }
        if(enabled)foreach(var m in wilds)m.Level=m.BaseLevel+(Ascended?37:0);
        Reset();
    }

    // The first ten stable save IDs also establish the order on the map.
    // Keep each band in authored order and append new encounters at the end.
    void Populate()
    {
        Mob Named(Species kind,float x,float z,int level,string title=null)
        {
            var m=Spawn(kind,x,z);
            m.Level=level;m.Title=title??m.data.Title;m.Elite=true;
            if(kind is Mire or Forester or Jackal or Ram)
            {
                var data=m.data;
                float size=data.Size*(level>=32?1.42f:1.24f);
                m.data=new Definition(data.Title,data.Health,data.Pace,size,data.Height,data.Radius,data.Surface);
                m.root.localScale=Vector3.one*size;
            }
            return m;
        }
        wilds.Add(GraveKeeper);
        Named(Maw,37,-111,8);
        Named(Mire,-223,-118,12,"Mother of Reeds");
        Named(Forester,213,-112,13,"The Hollow Forester");
        wilds.Add(Witness.Host);
        Named(Augur,-1.7f,-292,21);
        Named(Jackal,-214,-368,25,"Glassjaw");
        Named(Ram,194,-359,26,"The White Crown");
        Named(Ram,114,-515,32,"Old Avalanche");
        Named(Warden,-12,-610,38);
        champions=wilds.ToArray();
        foreach(var m in champions)m.regalia=Regalia(m);

        Renderer buckler=null,lantern=null;
        void Band(int level,float x,float z,params Species[] group)
        {
            int first=wilds.Count;
            Mob sentry=null;
            for(int i=0;i<group.Length;i++)
            {
                float a=i*2.4f+.73f*level;
                float radius=i==0?0:7.25f;
                var m=Spawn(group[i],x+radius*Cos(a),z+radius*Sin(a));
                m.Level=level;
                // Even from outside the post house a patrol can hear
                // someone on the gallery. Check the actual floor and
                // sightline before it decides to pursue them.
                m.layered=Rookery.Reserve(m.home.x,m.home.z,18);
                if(level>=8 && m.species is Mire or Forester or Jackal or Ram)sentry??=m;
                if(level<3)continue;
                if(m.species==Pilgrim && m.Id%2==1)
                {
                    m.Title="Pilgrim guard";
                    m.regalia=Equipment(m,buckler);
                    buckler??=m.regalia;
                }
                if(m.species==Husk && m.Id%2==0)
                {
                    m.Title="Lantern husk";
                    m.regalia=Equipment(m,lantern);
                    lantern??=m.regalia;
                }
            }
            // Group identity is fixed by the authored encounter, even if
            // two nearby patrols cross or a companion wanders behind cover.
            if(sentry!=null)
                for(int i=first;i<wilds.Count;i++)if(wilds[i]!=sentry)wilds[i].sentry=sentry;
        }

        // Enough single opponents on the road to learn a second school
        // before the first pair. No monster walks into the starting court.
        Band(1,-.75f,-24,Pilgrim);
        Band(1,-.7f,-37,Husk);
        Band(1,-16,-39,Pilgrim);
        Band(1,25,-34,Pilgrim);
        Band(2,-31,-36,Husk,Pilgrim);
        Band(2,0,-54,Pilgrim,Husk);
        Band(2,18,-52,Husk,Pilgrim);
        Band(2,-22,-52,Pilgrim);
        Band(3,-43,-53,Pilgrim,Husk);
        Band(3,37,-55,Pilgrim,Husk);
        Band(3,3,-74,Husk,Pilgrim);
        Band(3,-68,-37,Husk,Pilgrim);
        Band(4,-83,-57,Pilgrim,Weaver);
        Band(4,-48,-97,Weaver,Husk);
        Band(4,76,-48,Hart,Pilgrim);
        Band(4,29,-77,Hart);
        Band(5,3,-98,Pilgrim,Weaver);
        Band(5,-24,-105,Weaver,Pilgrim);
        Band(5,84,-88,Tusk,Pilgrim);
        Band(6,-77,-111,Weaver,Mourner);
        Band(6,72,-119,Hart,Tusk);
        Band(6,-5,-126,Weaver,Pilgrim);
        Band(7,-36,-128,Mourner,Husk);
        Band(7,102,-69,Hart,Weaver);
        Band(7,-99,-84,Weaver,Husk,Pilgrim);

        // Fen causeways and sunlit fir woods flank the aqueduct.
        Band(8,-127,-72,Husk,Mire);
        Band(8,-135,-109,Mire,Weaver);
        Band(8,125,-88,Hart,Tusk);
        Band(8,112,-127,Forester,Pilgrim);
        Band(9,-149,-76,Mire,Husk,Weaver);
        Band(9,-168,-127,Husk,Mire);
        Band(9,155,-118,Forester,Tusk);
        Band(9,146,-47,Hart,Forester);
        Band(10,-194,-95,Mire,Weaver);
        Band(10,-182,-161,Weaver,Husk,Mire);
        Band(10,198,-91,Tusk,Forester);
        Band(10,175,-152,Hart,Tusk);
        Band(9,-9,-142,Mourner,Weaver);
        Band(11,-264,-126,Mire,Weaver);
        Band(11,247,-89,Forester,Hart);
        Band(11,246,-135,Drake,Forester);
        Band(12,-232,-166,Weaver,Mire);
        Band(12,-114,-166,Mourner,Husk);
        Band(12,209,-177,Forester,Tusk,Drake);
        Band(12,107,-166,Hart,Forester);
        Band(12,-49,-161,Mourner,Weaver);
        Band(12,15,-171,Drake,Tusk);
        Band(13,-86,-192,Mire,Weaver);
        Band(13,64,-172,Drake,Forester);
        Band(14,-38,-207,Mourner,Weaver);
        Band(14,44,-216,Colossus,Pilgrim);
        Band(15,-181,-214,Drake,Mourner);
        Band(15,97,-227,Drake);
        Band(15,202,-211,Hart,Tusk);

        // The eclipse road, the dried sea to the west and the higher
        // eastern path are passable in any order.
        Band(16,-21,-229,Scourge,Pilgrim);
        Band(16,28,-238,Jackal,Scourge);
        Band(17,-58,-256,Jackal,Pilgrim);
        Band(17,54,-259,Scourge,Jackal);
        Band(17,4,-273,Jackal);
        Band(18,-209,-266,Jackal);
        Band(18,-92,-278,Mourner);
        Band(18,213,-263,Drake);
        Band(18,93,-274,Colossus);
        Band(18,-30,-302,Jackal,Scourge);
        Band(19,48,-296,Scourge,Drake);
        Band(19,130,-277,Tusk,Ram);
        Band(19,-136,-290,Jackal,Jackal,Scourge);
        Band(20,10,-326,Jackal,Mourner);
        Band(20,-86,-325,Scourge,Jackal);
        Band(20,94,-323,Ram,Drake);
        Band(21,-128,-335,Jackal,Scourge);
        Band(21,123,-359,Ram,Colossus);
        Band(21,-179,-300,Scourge,Mourner);
        Band(21,193,-299,Ram,Drake);
        Band(22,-17,-350,Jackal,Colossus);
        Band(22,34,-349,Ram,Drake);
        Band(23,-236,-316,Jackal,Scourge);
        Band(23,239,-322,Ram,Drake);
        Band(24,-259,-365,Scourge,Jackal);
        Band(24,231,-375,Ram,Colossus);
        Band(24,-204,-401,Jackal,Scourge);
        Band(24,179,-393,Drake,Ram);
        Band(25,-97,-394,Colossus,Jackal);
        Band(25,7,-396,Colossus,Ram);
        Band(25,89,-397,Ram,Drake);

        // The pass, the western climb and the summit approach.
        Band(26,-216,-425,Scourge,Jackal);
        Band(26,-156,-450,Drake,Ram);
        Band(26,185,-422,Ram,Drake);
        Band(27,139,-434,Ram,Colossus);
        Band(27,35,-428,Ram,Drake);
        Band(27,-59,-433,Colossus,Drake);
        Band(28,-115,-466,Ram,Colossus);
        Band(28,-24,-471,Drake,Colossus);
        Band(28,53,-470,Ram,Drake);
        Band(29,171,-466,Drake,Ram);
        Band(29,-159,-512,Colossus,Drake);
        Band(30,-68,-502,Ram,Drake);
        Band(30,8,-501,Colossus,Drake);
        Band(30,57,-500,Ram,Ram);
        Band(31,157,-526,Ram,Drake);
        Band(31,-103,-547,Colossus,Ram);
        Band(32,-28,-540,Drake,Ram);
        Band(33,53,-548,Colossus,Drake);
        Band(34,105,-575,Ram,Drake);
        Band(34,-85,-594,Drake,Ram);
        Band(35,40,-599,Ram,Colossus);
        Band(36,-57,-636,Drake,Colossus);
        // Optional climbs to the two ridge signals.
        Band(30,222,-493,Colossus,Drake);
        Band(29,-238,-461,Ram,Colossus);
        int seen=0;
        foreach(var m in wilds)
        {
            int bit=1<<(int)m.species;
            if(!m.regalia)continue;
            m.regalia.gameObject.layer=m.root.gameObject.layer;
            if(!m.Elite && (seen&bit)!=0)continue;
            Variants.Add((m.species,m.regalia,m.Title,m.Level,m.Elite));
            if(!m.Elite)seen|=bit;
        }
        PlacePatrols();
        SummonLegacy();
        PopulateFrontier();
    }

    // A surviving lantern bearer calls once. Its dead neighbours stay
    // down, and stone walls keep a second group out of the fight.
    void Muster(Mob bearer)
    {
        bearer.called=true;
        bearer.call=Mob.CallTime;
        bearer.cooldown=Max(bearer.cooldown,.83f);
        fieldAudio?.Play(WorldAudio.Cue.Lament,bearer.Center,.47f,.71f);
        const int cover=Physics.DefaultRaycastLayers & ~(1<<12);
        foreach(var m in pack)
        {
            if(m==bearer || !m.Alive || m.Elite || m.species is not (Pilgrim or Husk) ||
                (m.Center-bearer.Center).sqrMagnitude>18*18 ||
                Physics.Linecast(m.Center,bearer.Center,cover,QueryTriggerInteraction.Ignore))continue;
            m.pursuit=Max(m.pursuit,9.1f);
            m.answer=Mob.CallTime;
        }
    }

    // All authored encounter centres are stable. Settle their companions
    // into gaps between generated trees, grave slabs and loose field props.
    // Probe the intact landscape only once, before the first campaign.
    void PlacePatrols()
    {
        Physics.SyncTransforms();
        const int terrain=Physics.DefaultRaycastLayers & ~(1<<12);
        for(int id=champions.Length;id<wilds.Count;id++)
        {
            var m=wilds[id];
            var origin=m.home;
            float radius=Clamp(m.data.Radius*m.data.Size,.31f,.74f);
            for(int n=0;n<65;n++)
            {
                float a=2.4f*n+.88f*id;
                Vector3 at=origin+new Vector3(Cos(a),0,Sin(a))*(1.64f*Sqrt(n));
                bool NearCamp()
                {
                    foreach(var camp in Marches.Hearths)
                        if((camp-new Vector2(at.x,at.z)).sqrMagnitude<20*20)return true;
                    return false;
                }
                if(NearCamp() || at.z> -16)continue;
                var feet=Floor(m,at);
                float h=Marches.Height(at.x,at.z);
                if(m.flight==null && (Abs(Marches.Height(at.x+1,at.z)-h)>.66f ||
                    Abs(Marches.Height(at.x-1,at.z)-h)>.66f ||
                    Abs(Marches.Height(at.x,at.z+1)-h)>.66f ||
                    Abs(Marches.Height(at.x,at.z-1)-h)>.66f))continue;
                var low=feet+Vector3.up*(radius+.2f);
                var high=feet+Vector3.up*Max(radius+.2f,m.data.Height*m.data.Size-radius);
                if(Physics.CheckCapsule(low,high,radius,terrain,QueryTriggerInteraction.Ignore))continue;
                bool crowd=false;
                for(int j=0;j<id;j++)
                    if((wilds[j].home-at).sqrMagnitude<4*4){crowd=true;break;}
                if(crowd)continue;
                m.home=at;
                break;
            }
        }
    }
}
