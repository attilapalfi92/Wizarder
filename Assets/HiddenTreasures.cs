using UnityEngine;
using static UnityEngine.Mathf;

// Each site has a permanent save bit within each difficulty. The vessel
// can break. Its floating fragment survives, even when a platform falls.
internal sealed class HiddenTreasures
{
    internal const int Count=22;
    internal const int Mask=(1<<Count)-1;
    internal sealed class Site
    {
        internal int id,province,landmark,kind,xp;
        internal string name,door;
        internal Vector3 point,approach;
        internal Quaternion facing;
        internal Structures.Section vessel;
        internal Transform fragment;
        internal bool Taken(Journey game)=>((game.ascended?game.highFinds:game.finds)&(1<<id))!=0;
        internal int Reward(Journey game)=>game.ascended?xp*2:xp;
    }

    internal readonly Site[] sites=new Site[Count];
    readonly Structures buildings;
    readonly RaycastHit[] cover=new RaycastHit[24];
    internal Site Near{get;private set;}
    internal HiddenTreasures(Breakables props)
    {
        buildings=props.buildings;
        var holder=new GameObject("Hidden treasures").transform;
        Physics.SyncTransforms();
        Vector3 Bank(Vector2 p)=>new(p.x,Marches.Height(p.x,p.y),p.y);
        void Add(int index,int region,int landmark,string name,int xp,string door,Vector3 at,Vector3 from)
        {
            int kind=region==0?1:region-1;
            var v=from-at;v.y=0;
            var bearing=Quaternion.LookRotation(v);
            at.y=Hunt.Surface(at,at.y);
            var site=sites[index]=new Site {
                id=index,name=name,xp=xp,province=region,kind=kind,landmark=landmark,
                door=door,point=at,approach=from,facing=bearing
            };
            // A physical plinth carrying a vessel also supports its weight.
            // If the plinth is lost, the magical fragment lands independently.
            Structures.Section support=null;
            if(Physics.Raycast(at+Vector3.up*.1f,Vector3.down,out var hit,.19f,1<<11))
                props.buildings.Resolve(hit.collider,out support);
            site.vessel=TreasureArt.Case(kind,at,bearing.eulerAngles.y,props,holder);
            support?.above.Add(site.vessel);
            site.fragment=TreasureArt.Prize(kind,holder).transform;
            site.fragment.gameObject.SetActive(false);
        }
        for(int i=0;i<2;i++)
        {
            var p=Bank(Westreach.Secrets[i]);
            var door=props.buildings.Find(Westreach.SecretDoors[i]).obj.transform;
            var q=Bank(Eastreach.Landmarks[i==0?7:10]);
            Add(i,1,i==0?4:8,i==0?"The woodman's thorn":"Chapel thorn",i==0?165:345,
                door.name,p-door.forward*.49f,p+door.forward*3.21f);
            Add(2+i,1,0,i==0?"Ossuary thorn":"Thorn of the high choir",460,
                HangingAbbey.SecretDoors[i],HangingAbbey.Secrets[i],i==0?
                    HangingAbbey.P(0,-10,60):HangingAbbey.P(55,HangingAbbey.Top,106));
            Add(4+i,2,i==0?7:10,i==0?"Ember of the archive":"Glasswind ember",i==0?320:410,
                i==0?"Jade seal":"Mirror seal",q-Vector3.forward*(i==0?5.21f:4.58f),q+Vector3.forward*.5f);
            Add(6+i,2,0,i==0?"Ember of the ebb":"Ember of the flood",520,
                SunkenCrown.SecretDoors[i],SunkenCrown.Secrets[i],
                i==0?SunkenCrown.P(-62,8,85):SunkenCrown.P(43,0,65));
        }
        string[] south={"Star of winter","Cinder star","Star of the wind","Star of the pale choir"};
        int[] ids={4,5,6,9};
        for(int i=0;i<4;i++)Add(8+i,3,ids[i],south[i],445+i*41,
            FarSouth.SecretDoors[i],FarSouth.Secrets[i],FarSouth.SecretApproaches[i]);
        Add(12,3,0,"The pole star",660,Dawnwatch.SecretDoors[0],Dawnwatch.Secrets[0],Dawnwatch.SecretApproaches[0]);
        Add(13,0,0,"Ember of the first fire",172,LanternKilns.SecretDoors[0],
            LanternKilns.Secrets[0],LanternKilns.SecretApproaches[0]);
        Add(14,1,10,"Thorn of the first ash",310,HeartwoodBarrow.SecretDoors[0],
            HeartwoodBarrow.Secrets[0],HeartwoodBarrow.SecretApproaches[0]);
        Add(15,2,11,"Measure of the flood",365,Cistern.SecretDoors[0],
            Cistern.Secrets[0],Cistern.SecretApproaches[0]);
        Add(16,3,12,"Star in the ice",494,BlueFault.Seal,BlueFault.Prize,BlueFault.Approach);
        Add(17,2,3,"Ember of the wheel",275,Eastreach.LiftSeal,Eastreach.LiftPrize,Eastreach.LiftApproach);
        Add(18,3,13,"The mariner’s star",539,HighPass.Door,HighPass.FleetPrize,HighPass.FleetApproach);
        Add(19,3,14,"Star of the kite",417,KiteStair.Seal,KiteStair.Prize,KiteStair.Approach);
        Add(20,0,1,"The last letter",112,Rookery.Seal,Rookery.Prize,Rookery.Approach);
        Add(21,0,1,"The courier’s quill",83,Rookery.RoofDoor,Rookery.Quill,Rookery.RoofApproach);
    }

    // A flying shard of the case may still be passing through the prize
    // on the frame the player presses E. Only fixed cover blocks the reach.
    bool Obstructed(Vector3 start,Vector3 end)
    {
        var d=end-start;
        int n=Physics.RaycastNonAlloc(start,d,cover,d.magnitude,Physics.DefaultRaycastLayers & ~(1<<12),
            QueryTriggerInteraction.Ignore);
        if(n==cover.Length)return true;
        for(int i=0;i<n;i++)
            if(!buildings.IsLoose(cover[i].collider))return true;
        return false;
    }
    internal void Tick(Vector3 player,Journey game)
    {
        Near=null;
        float closest=2.29f*2.29f;
        foreach(var site in sites)
        {
            var shard=site.fragment;
            var distance=(player-site.point).sqrMagnitude;
            bool visible=!game.practice && !site.Taken(game) && distance<84*84;
            if(shard.gameObject.activeSelf!=visible)shard.gameObject.SetActive(visible);
            if(!visible)continue;

            float phase=Time.time*2+site.id;
            var position=site.point;
            if(site.vessel.Broken)position.y=Hunt.Surface(position,position.y);
            float lift=site.vessel.Broken?1.05f:1.336f;
            position.y+=lift+.062f*Sin(phase);
            shard.SetPositionAndRotation(position,site.facing*Quaternion.Euler(4*Cos(phase*.5f),
                24*Sin(phase*.64f),6*Sin(phase)));
            float gap=(position-player-Vector3.up*1.21f).sqrMagnitude;
            // Do not let a key press reach through a closed partition,
            // across storeys or from the other side of the crypt.
            if(gap>=closest || Obstructed(player+Vector3.up*1.43f,position))continue;
            Near=site;closest=gap;
        }
    }
    internal Site Take(Vector3 player,Journey game)
    {
        Tick(player,game);
        var found=Near;
        if(found==null)return null;
        if(game.ascended)game.highFinds|=1<<found.id;
        else game.finds|=1<<found.id;
        found.fragment.gameObject.SetActive(false);
        Near=null;
        return found;
    }

    internal int Tally(Journey game,int province,int landmark,out int total)
    {
        total=0;
        int known=0;
        foreach(var site in sites)
        {
            if(site.province!=province || landmark>=0 && site.landmark!=landmark)continue;
            total++;
            if(site.Taken(game))known++;
        }
        return known;
    }
}

internal sealed partial class ReviewObjects
{
    void DisplayTreasures(Breakables props,Transform parent)
    {
        for(int kind=0;kind<3;kind++)
        {
            var at=new Vector3(-27+kind*9,0,North+168);
            var box=TreasureArt.Case(kind,at,180,props,parent);
            var pendant=TreasureArt.Prize(kind,parent);
            pendant.transform.SetPositionAndRotation(at+Vector3.up*1.33f,Quaternion.Euler(0,180,0));
            var item=new Exhibit{label=TreasureArt.CaseNames[kind],stand=at-Vector3.forward*3.7f,
                aim=at+Vector3.up*.786f};
            item.pieces.Add(box.obj);item.pieces.Add(pendant);
            collection.Add(item);
        }
        ExtraBays=Max(ExtraBays,15);
    }
}
