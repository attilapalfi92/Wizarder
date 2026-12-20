using System.Collections.Generic;
using UnityEngine;
using static CreatureArt;
using static CreatureArt.Species;
using static UnityEngine.Mathf;

// The developer yard borrows the campaign's meshes and authored levels.
// Each visitor has independent rig, collision, equipment and combat state.
internal sealed partial class Hunt
{
    readonly List<Mob> review=new();
    internal bool Reviewing=>pack==review;
    internal int ReviewCount=>review.Count;
    internal string ReviewName(int i)=>review[i].Title;
    bool reviewAttacks;
    internal bool ReviewAttacks
    {
        get=>reviewAttacks;
        set
        {
            if(!Reviewing || reviewAttacks==value)return;
            reviewAttacks=value;
            // Switching off cancels a committed lunge and the gaze
            // immediately. A later switch starts with fresh warnings.
            foreach(var m in review)
            {
                m.attack=m.windup=m.tell=m.strikePhase=m.previousStrike=0;
                m.finalStrike=m.connected=m.retreat=false;
                m.rushPortion=m.pursuit=m.cooldown=m.assist=m.answer=m.call=0;
                m.art=default;
            }
            Witness.Reset();
            signals?.Flush();
        }
    }

    internal void SetReview(bool enabled)
    {
        if(enabled==Reviewing)return;
        // A direct launch into the yard or proving ground may precede
        // any journey. Create the field equipment library exactly once.
        if(enabled && wilds.Count==0)SetCampaign(true,PlayerLevel);
        if(campaign)SetCampaign(false,PlayerLevel);
        foreach(var m in pack)m.root.gameObject.SetActive(false);
        pack=enabled?review:court;
        reviewAttacks=false;
        if(enabled && review.Count==0)GatherReview();
        Witness=pack[(int)Species.Witness].watcher;
        Reset();
    }

    void GatherReview()
    {
        void Add(Mob source,string title)
        {
            int level=source.BaseLevel;
            var kind=source.species;
            bool kit=source.regalia;
            // Keep the small undead by the entrance and leave
            // the drake enough clear space to bank at the far corner.
            (int x,int row)=kind switch
            {
                Hart when source.Legacy==Barrow=>(-10,4),
                Warden when source.Legacy==Measures=>(10,4),
                Pilgrim when source.Legacy==Rook=>(20,4),
                Hart=>(kit?-25:-35,0),Weaver=>(-15,0),Husk=>(kit?25:-5,0),
                Pilgrim=>(kit?15:5,0),Tusk=>(35,0),
                Mourner when source.Legacy==Kiln=>(0,4),
                Mourner when kit=>(5,3),Mourner=>(-35,1),Scourge=>(kit?-15:-25,1),
                Mire when !kit=>(-5,1),Forester when !kit=>(5,1),Jackal when !kit=>(15,1),
                Ram when !kit=>(25,1),Colossus when !kit=>(35,1),
                Maw=>(-35,2),Mire=>(-25,2),Forester=>(source.Legacy==0?-5:-15,2),
                Jackal=>(source.outfit==0?5:15,2),Colossus=>(25,2),Warden=>(35,2),
                Drake=>(-35,3),Augur=>(source.Legacy==1?-15:-25,3),Species.Witness=>(-5,3),
                Ram=>(source.Legacy==2?35:level>=32?25:15,3),
                _=>throw new System.InvalidOperationException("Missing yard station for "+kind)
            };
            var m=Spawn(kind,x,3489-row*10);
            m.layered=kind!=Drake;
            m.Title=title;
            m.BaseLevel=m.Level=level;
            m.Legacy=source.Legacy;
            m.outfit=source.outfit;
            // The shared Sexton and Witness shed their campaign role when
            // SetCampaign(false) hands the court back to the developer.
            m.Elite=source.Legacy>=0 || System.Array.IndexOf(champions,source)>=0;
            m.data=source.data;
            m.root.localScale=Vector3.one*m.data.Size;
            if(!kit)return;
            var original=source.regalia;
            m.regalia=source.Legacy<0 && kind is Pilgrim or Husk?Equipment(m,original):
                Object.Instantiate(original,m.root.Find(original.transform.parent.name),false);
            if(source.Legacy==Rook)FitQuill(m,source.quill);
            m.regalia.enabled=true;
            m.regalia.gameObject.layer=m.root.gameObject.layer;
            m.regalia.SetPropertyBlock(null);
        }
        // Keep the base IDs stable for both the yard menu and the Witness.
        for(int i=0;i<Catalog.Length;i++)
        {
            var source=wilds.Find(m=>(int)m.species==i && !m.regalia);
            Add(source,Catalog[i].Title);
        }
        foreach(var variant in Variants)
            Add(wilds.Find(m=>m.regalia==variant.kit),variant.title);
    }

    // Called after entering or rebuilding the yard. A lost shield, a
    // campaign-backed hitbox or an unregistered mouth fails the check.
    internal bool ReviewValid()
    {
        if(!Reviewing || Count!=Catalog.Length+Variants.Count)return false;
        int elites=0,kits=0,extraTargets=0;
        var titles=new HashSet<string>();
        var stations=new HashSet<Vector3>();
        var hitboxes=new HashSet<Collider>();
        bool ok=Witness.Host==review[(int)Species.Witness] && Kills==0 &&
            Variants.Count==8+LegacyCount+PatrolNames.Length && champions.Length==10;
        for(int i=0;i<Count;i++)
        {
            var m=review[i];
            bool valid=m.Id==i && m.Alive && m.hp==Vitality(m) && m.Level==m.BaseLevel &&
                !wilds.Contains(m) && !court.Contains(m) && titles.Add(m.Title) &&
                stations.Add(m.home) && Abs(m.home.x)<=36 && m.home.z>=3449 && m.home.z<=3489 &&
                m.hitbox && m.hitbox.enabled && hitboxes.Add(m.hitbox) && Owner(m.hitbox)==m;
            if(m.species is Species.Witness or Scourge)
            {
                valid&=m.mouth && m.mouth.enabled && hitboxes.Add(m.mouth) && Owner(m.mouth)==m;
                extraTargets++;
            }
            if(m.Elite)elites++;
            if(m.Legacy==Rook)
                valid&=!m.Shield && m.cleaver && m.cleaver!=Legacies[Rook].cleaver && m.cleaver.IsChildOf(m.root) &&
                    m.quill && m.quill.enabled && m.quill.transform.parent.name=="Wrist" &&
                    m.quill!=Legacies[Rook].quill && m.quill.GetComponent<MeshFilter>().sharedMesh==
                    Legacies[Rook].quill.GetComponent<MeshFilter>().sharedMesh;
            if(i<Catalog.Length)
                valid&=(int)m.species==i && m.Title==Catalog[i].Title && !m.regalia;
            else
            {
                var item=Variants[i-Catalog.Length];
                valid&=m.species==item.kind && m.Title==item.title && m.Level==item.level &&
                    m.Elite==item.elite && m.regalia && m.regalia.enabled && m.regalia!=item.kit &&
                    m.regalia.GetComponent<MeshFilter>().sharedMesh==item.kit.GetComponent<MeshFilter>().sharedMesh;
                kits++;
            }
            if(!valid)Debug.Log($"Review mismatch at {i} / {m.Title} / {m.home}");
            ok&=valid;
        }
        ok&=elites==champions.Length+LegacyCount && extraTargets==3 && hitboxes.Count==Count+extraTargets;
        Debug.Log($"Review roster {ok} / {titles.Count} names / {stations.Count} stations / {elites} guardians / {kits} variants / {hitboxes.Count} hitboxes");
        return ok;
    }

    bool ReviewAlert(Mob m,Vector3 p,float distanceSq,float dt)
    {
        if(!reviewAttacks)return false;
        m.pursuit=Max(0,m.pursuit-dt);
        if(m.windup>0 || m.attack>0)return true;
        float territory=(p-m.home).sqrMagnitude;
        if(territory>15*15)m.retreat=true;
        else if(territory<4*4)m.retreat=false;
        // An observer can approach a single exhibit, or cast from farther
        // away to test that creature's ranged reply.
        float range=m.pursuit>0?24:m.Elite || m.flight!=null?9.25f:6.7f;
        return !m.retreat && distanceSq<range*range;
    }

    static Vector3 ReviewPath(Mob m,float dt)
    {
        if(m.stun<=0)m.angle+=dt*m.data.Pace*.33f*(m.ice>0?.38f:1);
        float a=m.angle;
        return m.home+new Vector3(2.24f*Sin(a),0,1.13f*Sin(2*a));
    }

    internal static void Constrain(Mob m,ref Vector3 p)
    {
        if(m.Reviewing)
        {
            p.x=Clamp(p.x,-43,43);
            p.z=Clamp(p.z,3447,3500);
            return;
        }
        p.x=Clamp(p.x,Marches.West+4,Marches.East-4);
        p.z=Clamp(p.z,Marches.South+4,Marches.North-4);
    }
}
