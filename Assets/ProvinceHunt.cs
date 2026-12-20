using UnityEngine;
using static UnityEngine.Mathf;
using static CreatureArt;
using static CreatureArt.Species;

// The approaches are measured along the same curves as the actual passes.
// An encounter stays in its region as the wizard levels. A camp, landmark,
// crossroads or previously manned pass can displace an intended patrol.
internal sealed partial class Hunt
{
    internal int FirstOuter{get;private set;}
    internal int FirstPost{get;private set;}
    readonly Renderer[] patrolSamples=new Renderer[PatrolNames.Length];

    void Livery(Mob m,int id)
    {
        m.outfit=id;
        m.Title=PatrolNames[id];
        m.regalia=PatrolRegalia(m,id,patrolSamples[id]);
        if(patrolSamples[id])return;
        patrolSamples[id]=m.regalia;
        Variants.Add((m.species,m.regalia,m.Title,m.Level,false));
    }

    static int RoadLevel(int district,Vector2 p)
    {
        float south=-p.y;
        float offset=Clamp01((Abs(p.x)-336)/650);
        float grade=district==2?
            south<1352?Lerp(29,31,InverseLerp(680,1352,south)):
            Lerp(31,37,InverseLerp(1352,1870,south)):
            Lerp(district==0?6:8,district==0?29:31,InverseLerp(144,1070,south))+
                (3.1f*offset+4.5f*InverseLerp(198,452,south))*(1-InverseLerp(452,786,south));
        return Clamp(RoundToInt(grade),6,37);
    }

    static Species Local(int district,Vector2 p,int n)
    {
        int slot=n%7;
        if(district==0)
        {
            if(p.y> -370)return slot switch {0 or 2=>Hart,1=>Husk,3=>Tusk,4=>Pilgrim,5=>Forester,_=>Weaver};
            if(p.y> -711)return slot switch {0=>Mourner,1 or 4=>Forester,2=>Hart,3 or 6=>Tusk,_=>Mire};
            return slot switch {0 or 5=>Mourner,1=>Forester,2=>Ram,3=>Drake,4=>Colossus,_=>Husk};
        }
        if(district==1)
        {
            if(p.y> -415)return slot switch {0 or 4=>Jackal,1=>Husk,2 or 5=>Scourge,3=>Pilgrim,_=>Weaver};
            if(p.y> -920)return slot switch {0 or 4=>Jackal,1 or 5=>Scourge,2=>Mire,3=>Mourner,_=>Tusk};
            return slot switch {0 or 4=>Jackal,1=>Scourge,2=>Weaver,3 or 6=>Colossus,_=>Drake};
        }
        if(p.y> -1314 && Abs(p.x)<237)return slot switch {0 or 4=>Mire,1=>Hart,2=>Mourner,3=>Forester,5=>Ram,_=>Drake};
        if(p.x< -356 && p.y> -1650)return slot switch {0 or 4=>Forester,1=>Husk,2=>Mourner,3=>Tusk,5=>Hart,_=>Drake};
        if(p.x>339 && p.y> -1650)return slot switch {0 or 4=>Jackal,1=>Scourge,2=>Weaver,3=>Colossus,5=>Mire,_=>Mourner};
        return slot switch {0 or 4=>Ram,1 or 5=>Drake,2=>Colossus,3=>Mourner,_=>Forester};
    }

    bool Vacant(Vector3 p,float separation)
    {
        var at=new Vector2(p.x,p.z);
        foreach(var camp in Marches.Hearths)
            if((at-camp).sqrMagnitude<23*23)return false;
        for(int i=0;i<wilds.Count;i++)
        {
            var home=wilds[i].home;
            float dx=home.x-p.x,dz=home.z-p.z;
            if(dx*dx+dz*dz<separation*separation && (i<FirstOuter || Abs(home.y-p.y)<4))return false;
        }
        return true;
    }
    bool RoadPost(Vector2 point,Species kind,int level,int district,int pattern,float spacing,out Mob sentry)
    {
        sentry=null;
        const int scenery=Physics.DefaultRaycastLayers & ~(1<<12);
        var data=Catalog[(int)kind];
        float radius=Clamp(data.Radius*data.Size,.31f,.74f);
        float lift=kind==Drake?1.96f:kind==Mourner?.34f:0;
        for(int i=0;i<37;i++)
        {
            float angle=2.39996f*i+pattern;
            float x=point.x+1.21f*Sqrt(i)*Sin(angle),z=point.y+1.21f*Sqrt(i)*Cos(angle);
            float h=Marches.Height(x,z);
            var p=new Vector3(x,h,z);
            if(!Vacant(p,spacing))continue;
            if(Abs(Marches.Height(x+.99f,z)-h)>.57f || Abs(Marches.Height(x-.99f,z)-h)>.57f ||
                Abs(Marches.Height(x,z+1)-h)>.57f || Abs(Marches.Height(x,z-1)-h)>.57f)continue;
            float top=Max(radius+.18f,data.Height*data.Size-radius);
            if(Physics.CheckCapsule(p+Vector3.up*(lift+radius+.18f),p+Vector3.up*(lift+top),
                radius+.025f,scenery,QueryTriggerInteraction.Ignore))continue;
            var m=sentry=Spawn(kind,x,z);
            m.Level=level;
            m.home=p;
            m.layered=kind!=Drake;
            int variant=kind switch {
                Jackal when district==1=>0,Scourge when district==1=>1,
                Hart when district==0=>2,Mourner when district==0=>3,_=>-1
            };
            if(variant>=0)Livery(m,variant);
            return true;
        }
        return false;
    }

    void PopulateFrontier()
    {
        FirstOuter=wilds.Count;
        // Keep the four travelling orders in stable archive order.
        RoadPost(new(477,-169),Jackal,9,1,0,12,out _);
        RoadPost(new(588,-162),Scourge,10,1,1,12,out _);
        RoadPost(new(-475,-168),Hart,7,0,2,12,out _);
        RoadPost(new(-437,-408),Mourner,15,0,3,12,out _);
        int group=0;
        void Road(Vector2[] path,int district)
        {
            float until=26+8*(group%4);
            for(int j=1;j<path.Length;j++)
            {
                var a=path[j-1];var diff=path[j]-a;
                float length=diff.magnitude;
                if(length<.01f)continue;
                var axis=diff/length;
                var right=new Vector2(axis.y,-axis.x);
                while(until<length)
                {
                    int k=group++;
                    Vector2 point=a+until*axis+right*(2.7f*Sin(k*7.108f));
                    int level=RoadLevel(district,point);
                    Species kind=Local(district,point,11*k+district);
                    until+=(district==2?99:75)+21*Sin(9.07f*k)-11*Cos(2.13f*k);
                    if(!RoadPost(point,kind,level,district,k,21,out var first))continue;
                    if(level<8 || k%5<2 || kind==Drake && k%2==0)continue;
                    Species other=Local(district,point,5*k+3);
                    if(other is Drake or Colossus && kind is Drake or Colossus)other=Mourner;
                    if(!RoadPost(point+axis*6.8f-right*3.2f,other,level,district,k+2,5.25f,out var second))continue;
                    if(first.species is Jackal or Ram or Forester or Mire)second.sentry=first;
                    else if(second.species is Jackal or Ram or Forester or Mire)first.sentry=second;
                    if(k%10==4 && level>=18)
                        RoadPost(point-axis*6.4f+right*1.6f,district==1?Scourge:Husk,level-1,district,k+3,5.25f,out _);
                }
                until-=length;
            }
        }
        foreach(var trail in Westreach.Trails)Road(trail,0);
        foreach(var trail in Eastreach.Trails)Road(trail,1);
        foreach(var trail in FarSouth.Roads)Road(System.Array.ConvertAll(trail,p=>new Vector2(p.x,p.z)),2);

        // The regular interval falls inside the Last Canal hearth clearing.
        // Keep one lone cairn keeper in sight up the climb, well before
        // the jackals at the bend. Leave the existing road order intact.
        var ascent=Eastreach.Trails[16];
        var lookout=Vector2.Lerp(ascent[2],ascent[3],.87f);
        RoadPost(lookout,Colossus,RoadLevel(1,lookout),1,0,21,out _);

        // From the east, the icefall offers a choice. The ram can
        // charge down the lower span. The drake commands the open ledge.
        RoadPost(new(-189,-1676),Ram,35,2,1,12,out _);
        RoadPost(new(-244,-1664),Drake,35,2,2,12,out _);
        RoadPost(new(-233,-1686),Colossus,36,2,3,12,out _);
        RoadPost(new(-270,-1679),Mourner,35,2,4,12,out _);
        RoadPost(new(-194,-1189),Drake,31,2,4,11,out _);
        RoadPost(new(840,-1818),Mourner,36,2,2,7,out _);
        RoadPost(new(809,-1818),Ram,35,2,3,8,out _);
        RoadPost(new(868,-1795),Colossus,36,2,4,9,out _);

        FirstPost=wilds.Count;
        void Post(Vector3 p,Species species,int level,int kit=-1)
        {
            var m=Spawn(species,p.x,p.z);
            m.home=p;
            m.layered=true;
            m.Level=level;
            if(kit>=0)Livery(m,kit);
        }
        // The ruined church has a thin screen of dead pilgrims up front.
        // Weavers dwell below it. Penitents defend the broken galleries.
        Species[] abbey={Pilgrim,Husk,Mourner,Pilgrim,Forester,Husk,Pilgrim,Mourner,Weaver,Husk,
            Weaver,Pilgrim,Weaver,Forester,Mourner,Mourner,Husk,Pilgrim,Mourner};
        for(int i=0;i<abbey.Length;i++)Post(HangingAbbey.Watch[i],abbey[i],i<5?27:i<10?29:30,abbey[i]==Mourner?3:-1);
        Species[] palace={Jackal,Scourge,Pilgrim,Husk,Jackal,Mourner,Mire,Scourge,Pilgrim,Mourner,
            Jackal,Scourge,Pilgrim,Mire,Jackal,Husk};
        for(int i=0;i<palace.Length;i++)Post(SunkenCrown.Watch[i],palace[i],i<4?29:i<11?30:32,
            palace[i]==Jackal?0:palace[i]==Scourge?1:-1);
        Post(Westreach.OnBridge(.5f),Mourner,26,3);
        Post(new(768,72,-762),Jackal,25,0);
        for(int i=0;i<Dawnwatch.Watch.Length;i++)
            Post(Dawnwatch.Watch[i],i<2?Ram:Mourner,36);
        Species[] furnace={Pilgrim,Husk,Weaver,Husk,Pilgrim,Mourner};
        for(int i=0;i<LanternKilns.Watch.Length;i++)
            Post(LanternKilns.Watch[i],furnace[i],i<2?7:8);
        Species[] grove={Husk,Hart,Weaver,Tusk,Forester,Mourner,Hart,Pilgrim};
        for(int i=0;i<HeartwoodBarrow.Watch.Length;i++)
            Post(HeartwoodBarrow.Watch[i],grove[i],i<2?16:i<5?17:18,grove[i]==Hart?2:grove[i]==Mourner?3:-1);
        Species[] stepwell={Scourge,Jackal,Pilgrim,Mire,Husk,Scourge,Mourner};
        for(int i=0;i<Cistern.Watch.Length;i++)
            Post(Cistern.Watch[i],stepwell[i],i<2?20:i<4?21:22,stepwell[i]==Scourge?1:stepwell[i]==Jackal?0:-1);
        Post(Eastreach.LiftWatch,Scourge,18,1);
        Post(KiteStair.Watch[0],Mourner,31);
        Post(KiteStair.Watch[1],Ram,30);
        Species[] posthouse={Pilgrim,Husk,Pilgrim,Weaver,Pilgrim,Husk};
        for(int i=0;i<Rookery.Watch.Length;i++)
            Post(Rookery.Watch[i],posthouse[i],i<2?3:4);
        Debug.Log($"Outer provinces / {FirstPost-FirstOuter} road sentries / {wilds.Count-FirstPost} fixed posts / {wilds.Count} total");
    }
}
