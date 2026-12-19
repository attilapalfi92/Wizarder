using UnityEngine;
using static UnityEngine.Mathf;

// The bell can also be reached by breaking the portcullis itself. Both
// traversal and line-of-sight follow the surviving bars.
internal sealed class GraveBell
{
    readonly Hunt.Mob keeper;
    readonly Structures.Section west,gate,ember;
    readonly Transform grille;
    readonly GameObject flame;
    readonly Vector3 threshold,altar;
    bool entered;
    float lift;
    internal bool Open=>lift>=1 || gate.Broken;
    internal bool Complete{get;private set;}
    internal Vector3 Door=>threshold;
    internal Vector3 Shrine=>altar;
    internal bool Unlocked=>Complete || !keeper.Alive || !west.obj.activeSelf || gate.Broken;
    static Vector3 Floor(float x,float z)=>new(x,Marches.Height(x,z),z);

    internal GraveBell(Breakables props,Material stone)
    {
        keeper=props.hunt.GraveKeeper;
        west=props.buildings.Find("Tower",Floor(-67,-72)-Vector3.up*.55f);
        threshold=Floor(-60,-84);
        altar=Floor(-60,-89);
        var rock=new Color(.24f,.21f,.19f);
        var iron=new Color(.052f,.048f,.044f);
        var gold=new Color(6.4f,1.91f,.38f);
        var arch=new Masonry();
        var door=new Masonry();
        var shrine=new Masonry();
        foreach(int s in new[]{-1,1})
        {
            float x=s*2.16f;
            arch.Block(new(x,1.51f,0),new(1.11f,6.3f,1.09f),rock,.85f,8);
            for(int j=0;j<6;j++)
                arch.Block(new(x,.22f+j*.85f,0),new(1.24f,.13f,1.24f),rock,.93f,8);
            arch.Block(new(x,5.74f,0),new(1.16f,2.55f,1.16f),rock,.02f,8);
            arch.Block(new(x,4.41f,.53f),new(.27f,.91f,.19f),gold,.77f,6);
            arch.Block(new(s*4.28f,.6f,0),new(3.86f,4.22f,.79f),rock);
            arch.Block(new(s*4.32f,2.68f,0),new(3.68f,.17f,.95f),rock,.95f);
            arch.Block(new(s*4.32f,.38f,0),new(3.68f,.32f,1.12f),rock,.87f);
            for(int j=0;j<4;j++)
            {
                float bx=s*(3.05f+.91f*j);
                arch.Block(new(bx,.98f,.4f),new(.49f,2.49f,.46f),rock,.66f,8);
                arch.Block(new(bx,2.2f,.4f),new(.53f,.13f,.56f),rock,.96f);
                arch.Block(new(bx,2.49f,.4f),new(.46f,.54f,.46f),rock,.01f,8);
                if(j==3)continue;
                arch.Block(new(bx+s*.455f,1.36f,.41f),new(.5f,1.56f,.055f),iron);
                arch.Rib(new(bx,2.14f,.53f),new(bx+s*.455f,2.52f,.53f),.08f,.06f,rock);
                arch.Rib(new(bx+s*.91f,2.14f,.53f),new(bx+s*.455f,2.52f,.53f),.08f,.06f,rock);
                arch.Block(new(bx+s*.455f,1.43f,.49f),new(.064f,.95f,.11f),rock);
                arch.Block(new(bx+s*.455f,1.64f,.49f),new(.34f,.064f,.11f),rock);
            }
            for(int j=0;j<15;j++)
            {
                float t=j/15f,u=(j+1)/15f;
                Vector3 Arc(float v)=>new(x*Cos(v*1.57f),3.04f+3.09f*Sin(v*1.18f),0);
                arch.Rib(Arc(t),Arc(u),.34f,.34f,rock,8);
                arch.Rib(Arc(t)+Vector3.forward*.29f,Arc(u)+Vector3.forward*.29f,.084f,.084f,iron,6);
            }
            for(int j=0;j<10;j++)
                arch.Block(new(s*(2.69f+.37f*j),2.91f,0),new(.18f,1.24f,.18f),iron,.03f);
            shrine.Rib(new(s*.69f,1,0),new(s*.32f,2.56f,0),.14f,.046f,iron,7);
        }
        for(int j=-7;j<=7;j++)
        {
            float x=j*.226f;
            door.Block(new(x,1.42f,0),new(.061f,4.7f,.071f),iron);
            door.Block(new(x,3.96f,0),new(.153f,.59f,.153f),iron,.016f);
        }
        for(int j=0;j<3;j++)door.Block(new(0,.45f+j*1.43f,0),new(3.3f,.103f,.14f),iron);
        for(int i=0;i<5;i++)shrine.Block(new(0,.17f*i,0),new(2.12f-i*.22f,.21f,2.12f-i*.22f),rock,.88f,8);
        shrine.Block(new(0,1.05f,0),new(.71f,.61f,.71f),rock,.76f,8);
        shrine.Block(new(0,1.39f,0),new(.86f,.22f,.86f),iron,1.45f,12);
        Structures.Section Stand(Masonry mesh,string title,Vector3 at,int strength)
        {
            var go=mesh.Build(title,stone);
            go.transform.position=at;
            return props.buildings.Register(go,strength);
        }
        var frame=Stand(arch,"West reliquary",threshold,7);
        var basin=Stand(shrine,"Votive basin",altar,3);
        grille=door.Build("Choir grille",stone).transform;
        gate=props.buildings.Register(grille.gameObject,4,frame);
        var light=new Masonry();
        light.Block(new(0,1.93f,0),new(.44f,.72f,.44f),gold,.054f,8);
        for(int i=0;i<25;i++)
        {
            float t=2*PI*i/25;
            light.Block(new(.81f*Cos(t),2.04f+.81f*Sin(t),0),new(.071f,.118f,.071f),gold,.17f);
        }
        flame=light.Build("The last ember",stone);
        flame.transform.position=altar;
        ember=props.buildings.Register(flame,1,basin,SpellLoad.Material.Glass);
        Reset();
    }

    internal void Reset()
    {
        lift=0;entered=Complete=false;
        grille.position=threshold;flame.SetActive(false);
    }
    internal void RestoreShrine()
    {
        lift=1;Complete=entered=true;
        grille.position=threshold-Vector3.up*5.25f;
        flame.SetActive(false);
    }
    internal void Tick(Vector3 player,Combat combat,float dt)
    {
        if(!entered && Vector3.Distance(player,threshold)<46)
        {
            entered=true;
            combat.audio.Play(WorldAudio.Cue.ChoirBell,threshold,.86f,.81f);
        }
        if(!Unlocked && !(gate.damage>0 && Vector3.Distance(player,altar)<2.54f))return;
        if(gate.Broken || !Unlocked)lift=1;
        if(lift==0)combat.audio.Play(WorldAudio.Cue.StoneBlow,threshold,.93f,.6f);
        lift=MoveTowards(lift,1,dt*.61f);
        grille.position=threshold-Vector3.up*(SmoothStep(0,1,lift)*5.25f);
        if(!Open)return;
        if(!ember.Broken && flame.activeSelf==Complete)flame.SetActive(!Complete);
        if(!Complete && Vector3.Distance(player,altar)<2.54f && !combat.Dead)
        {
            Complete=true;flame.SetActive(false);
            combat.Bless();
            combat.audio.Play(WorldAudio.Cue.ChoirBell,altar,.91f,1.37f);
        }
    }

    internal string Objective(Vector3 player)
    {
        if(Vector3.Distance(player,threshold)>49)return null;
        if(Complete)return "The Silent Choir   /   Shrine restored";
        if(Unlocked)return Open?"Approach the ember   /   "+RoundToInt(Vector3.Distance(player,altar))+" m":"The choir gate is opening";
        return "Defeat "+keeper.Title+", fell the west tower or breach the gate";
    }
}
