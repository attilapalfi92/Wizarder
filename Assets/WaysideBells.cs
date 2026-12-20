using UnityEngine;
using static UnityEngine.Mathf;

// Six optional wayside bells are tuned to the six element pairs. A shot
// must actually reach the metal, or react in clear sight beside it.
internal sealed class WaysideBells
{
    const float Tau=2*PI;
    internal const int Count=6;
    static readonly Vector3 Up=Vector3.up;
    static Vector3 Ring(float angle)=>new(Cos(angle),0,Sin(angle));
    static Vector3 Arch(float a)=>new(Cos(a),Sin(a),0);
    static readonly Color verde=new(.031f,.131f,.108f,.46f),brass=new(.421f,.201f,.047f,.84f),
        gilt=new(.663f,.357f,.098f,.91f),slate=new(.109f,.101f,.083f,.15f);
    internal static readonly int[] Rewards={85,210,175,150,306,436};
    // Order is Reactions.Pairs, also the stable save bit order.
    static readonly Vector2[] plans={
        new(9.922f,-42.729f), new(161.726f,-155.026f), new(-187.573f,-156.811f),
        new(-16.354f,-127.606f), new(-189.227f,-352.679f), new(111.616f,-483.021f)
    };
    internal static string Name(int i)=>Reactions.Pairs[i].title+" bell";
    internal static bool Reserve(float x,float z,float radius)
    {
        var p=new Vector2(x,z);
        foreach(var plan in plans)if((plan-p).sqrMagnitude<radius*radius)return true;
        return false;
    }
    readonly Vector3[] sites=new Vector3[Count];
    readonly Transform[] frames=new Transform[Count],cups=new Transform[Count],tongues=new Transform[Count];
    readonly Collider[] targets=new Collider[Count];
    readonly Structures.Section[] stands=new Structures.Section[Count],bells=new Structures.Section[Count];
    readonly float[] struck=new float[Count];
    readonly SpellMesh echoes;
    readonly WorldAudio audio;
    internal int Near{get;private set;}=-1;
    internal Vector3 Centre(int i)=>sites[i]+Up*1.58f;
    internal string District(int i)=>Marches.Region(sites[i].x,sites[i].z);
    internal Collider Target(int i)=>targets[i];

    // Search once on the intact landscape. Leave the actual roads, hearth
    // approaches and creature homes unobstructed, including on steep grades.
    static Vector3 Site(Vector2 want,Hunt hunt,out float orientation)
    {
        const int scenery=Physics.DefaultRaycastLayers & ~(1<<12);
        float best=float.PositiveInfinity;
        Vector3 result=new(want.x,Marches.Height(want.x,want.y),want.y);
        orientation=0;
        for(int attempt=0;attempt<=284;attempt++)
        {
            float angle=attempt*2.399963f;
            Vector2 q=want+new Vector2(Cos(angle),Sin(angle))*(1.11f*Sqrt(attempt));
            if(Marches.WaterDepth(q.x,q.y)>.075f)continue;
            float y=Marches.Height(q.x,q.y);
            Vector3 pos=new(q.x,y,q.y);
            float dist=99;
            Vector2 face=default;
            foreach(var road in Marches.Trails)
            for(int j=1;j<road.Length;j++)
            {
                var a=road[j-1];var v=road[j]-a;
                var near=a+v*Clamp01(Vector2.Dot(q-a,v)/Max(.001f,v.sqrMagnitude));
                var delta=near-q;
                if(delta.sqrMagnitude>=dist*dist)continue;
                dist=delta.magnitude;face=delta;
            }
            if(dist<5.5f || dist>25)continue;
            float uneven=0;
            for(int j=0;j<8;j++)
            {
                var edge=pos+Ring(j*Tau/8)*1.65f;
                uneven=Max(uneven,Abs(Marches.Height(edge.x,edge.z)-y));
            }
            if(uneven>.43f)continue;
            bool reserved=false;
            foreach(var camp in Marches.Hearths)
                if((camp-q).sqrMagnitude<12*12)reserved=true;
            for(int j=0;j<hunt.Count;j++)
            {
                var enemy=hunt.At(j);
                if((enemy.home-pos).sqrMagnitude<(enemy.Elite?18*18:6*6)){reserved=true;break;}
            }
            if(reserved || Physics.CheckCapsule(pos+Up*2.1f,pos+Up*3.1f,1.78f,scenery,QueryTriggerInteraction.Ignore))continue;
            float penalty=(q-want).sqrMagnitude+uneven*128+Pow(Max(0,dist-11),2);
            if(penalty>=best)continue;
            best=penalty;result=pos;
            orientation=Atan2(face.x,face.y)*Rad2Deg;
            if(attempt==0 || penalty<4)break;
        }
        if(float.IsInfinity(best))Debug.LogWarning("Wayside bell clearance failed near "+want);
        return result;
    }

    static Shape CastBronze()
    {
        var cup=new Shape();
        // Revolved mouth, waist, shoulder and crown, including the inside.
        cup.Band(brass,48,.002f,
            (-.22f,.012f,.012f,0),(-.25f,.254f,.254f,0),(-.43f,.31f,.31f,0),(-.82f,.38f,.38f,0),
            (-1.06f,.54f,.54f,0),(-1.16f,.64f,.64f,0),(-1.16f,.73f,.73f,0),(-1.085f,.719f,.719f,0),
            (-1.01f,.644f,.644f,0),(-.78f,.503f,.503f,0),(-.42f,.414f,.414f,0),
            (-.23f,.403f,.403f,0),(-.16f,.34f,.34f,0),(-.12f,.18f,.18f,0),(-.11f,.002f,.002f,0));
        void Braid(float y,float r,float width,Color metal)=>
            cup.Seam(t=>Ring(t*Tau)*r+Up*y,56,width,metal,6);
        Braid(-1.12f,.726f,.017f,gilt);Braid(-.99f,.641f,.017f,verde);
        Braid(-.81f,.529f,.022f,gilt);Braid(-.76f,.501f,.013f,gilt);
        Braid(-.335f,.418f,.021f,verde);Braid(-.238f,.408f,.015f,gilt);
        cup.Seam(t=>Arch(t*Tau)*.134f-Up*.046f,26,.043f,verde);
        for(int j=0;j<12;j++)
        {
            float angle=Tau*j/12;
            var v=Ring(angle);
            Vector3 High(float delta)=>Ring(angle+delta)*.423f-Up*.376f;
            var point=v*.49f-Up*.674f;
            cup.Curve(High(-.225f),v*.43f-Up*.401f,point,.021f,.008f,gilt);
            cup.Curve(High(.225f),v*.43f-Up*.401f,point,.021f,.008f,gilt);
            cup.Gem(v*.461f-Up*.538f,j%3==0?.088f:.056f,verde);
        }
        return cup;
    }
    static Shape Belfry()
    {
        var frame=new Shape();
        frame.Band(slate,12,.03f,(-.54f,1.68f,.94f,0),(.05f,1.68f,.94f,0),(.12f,1.59f,.84f,0),(.12f,.001f,.001f,0));
        frame.Seam(t=>new Vector3(Cos(t*Tau)*1.4f,.13f,Sin(t*Tau)*.73f),52,.015f,gilt);
        for(int j=0;j<2;j++)
        {
            float sign=j==0?1:-1;
            var foot=new Vector3(sign*1.13f,0,0);
            var head=foot+Up*2.28f;
            frame.Spindle(foot+Up*.1f,foot+Up*.41f,.365f,.271f,verde,10);
            frame.Spindle(foot+Up*.39f,head,.216f,.14f,slate,9);
            for(int k=0;k<6;k++)
            {
                float angle=Tau*k/6;
                frame.Seam(t=>foot+Ring(angle+t*1.33f)*(.217f-.077f*t)+Up*(.41f+t*1.85f),15,.028f,brass);
            }
            frame.Spindle(head-Up*.24f,head,.17f,.29f,gilt,10);
            frame.Spindle(head,head+Up*.92f,.24f,.005f,verde,8);
            frame.Gem(head+Up*.88f,.15f,gilt);
            frame.Curve(head,head+Up*.43f,Up*2.33f,.066f,.031f,verde);
            frame.Curve(head,head+Up*1.16f,Up*3.58f,.19f,.089f,slate,20,9);
            frame.Curve(head,head+Up*1.09f,Up*3.5f,.133f,.039f,gilt,20,7);
            frame.Curve(head,head+Up*.87f,Up*3.24f,.062f,.021f,brass,20,6);
        }
        frame.Spindle(new(-1.18f,2.28f,0),new(1.18f,2.28f,0),.074f,.074f,brass,10);
        frame.Seam(t=>Up*2.811f+Arch(t*Tau)*.397f,40,.031f,gilt);
        for(int j=0;j<8;j++)
        {
            var v=Arch(Tau*j/8);
            frame.Spindle(Up*2.811f+v*.395f,Up*2.811f+v*.213f,.022f,.006f,brass);
        }
        frame.Gem(Up*3.58f,.277f,gilt);
        return frame;
    }


    internal WaysideBells(Transform camera,Hunt hunt,WorldAudio audio,Breakables props)
    {
        this.audio=audio;
        echoes=new SpellMesh("Arc",camera);
        var material=new Material(Resources.Load<Shader>("Bronzework"));
        var clapper=new Shape();
        clapper.Spindle(Up*-.21f,Up*-1.17f,.037f,.026f,verde,8);
        clapper.Ball(Up*-1.17f,new(.106f,.12f,.106f),gilt,16);
        clapper.Gem(Up*-1.3f,.115f,brass);
        Physics.SyncTransforms();
        for(int i=0;i<Count;i++)
        {
            var site=sites[i]=Site(plans[i],hunt,out float direction);
            if(i==0)
            {
                frames[i]=Belfry().Mount(null,site,material,"Wayside belfry");
                cups[i]=CastBronze().Mount(frames[i],Up*2.26f,material,"Resonant bronze");
                tongues[i]=clapper.Mount(frames[i],Up*2.26f,material,"Clapper");
            }
            else
            {
                frames[i]=Object.Instantiate(frames[0]);
                cups[i]=frames[i].GetChild(0);tongues[i]=frames[i].GetChild(1);
            }
            frames[i].SetPositionAndRotation(site,Quaternion.Euler(0,direction,0));
            frames[i].name=Name(i);
        }
        // Register after cloning so each physical bell has its own wear
        // and bearing chain. Leave room to ring an opening two-spell pair.
        for(int i=0;i<Count;i++)
        {
            stands[i]=props.buildings.Register(frames[i].gameObject,6,material:SpellLoad.Material.Stone);
            bells[i]=props.buildings.Register(cups[i].gameObject,4,stands[i],SpellLoad.Material.Iron);
            bells[i].kgPerMetre=79;
            targets[i]=bells[i].collider;
            props.buildings.Register(tongues[i].gameObject,2,bells[i],SpellLoad.Material.Iron).kgPerMetre=8;
        }
        Hide();
    }
    internal void Hide()
    {
        Near=-1;
        for(int j=0;j<Count;j++)
        {
            frames[j].gameObject.SetActive(false);
            struck[j]=-40;
            cups[j].localRotation=tongues[j].localRotation=Quaternion.identity;
        }
        echoes.Flush();
    }

    internal bool RingBell(int i,Vector3 origin)
    {
        var to=Centre(i);
        if((origin-to).sqrMagnitude>3.35f*3.35f || bells[i].Broken || !frames[i].gameObject.activeSelf)return false;
        if(Physics.Linecast(origin,to,out var hit,Physics.DefaultRaycastLayers & ~(1<<12),QueryTriggerInteraction.Ignore) &&
            !hit.transform.IsChildOf(frames[i]))return false;
        float note=.63f*Pow(2,(i switch{0=>0,1=>2,2=>5,3=>7,4=>9,_=>12})/12f);
        struck[i]=Time.time;
        audio.Play(WorldAudio.Cue.ChoirBell,to,.9f,note);
        audio.Play(WorldAudio.Cue.ChoirBell,to,.42f,note*1.498f);
        return true;
    }
    internal void Tick(Vector3 player,Journey game)
    {
        Near=-1;
        float t=Time.time;
        for(int i=0;i<Count;i++)
        {
            var p=sites[i];
            float dist=(player-p).sqrMagnitude;
            var frame=frames[i];
            if(stands[i].Broken)continue;
            if(frame.gameObject.activeSelf!=(dist<90*90))frame.gameObject.SetActive(dist<90*90);
            if(!frame.gameObject.activeSelf || bells[i].Broken)continue;
            if(dist<15*15)Near=i;
            float age=t-struck[i];
            float swing=Exp(-age*1.13f);
            cups[i].localRotation=Quaternion.Euler(20*Sin(6.1f*age)*swing,0,0);
            tongues[i].localRotation=Quaternion.Euler(31*Sin(6.1f*age-.67f)*swing,0,0);
            bool solved=game.Rung(i);
            var pair=Reactions.Pairs[i];
            for(int j=0;j<2;j++)
            {
                Color tone=solved?new(1.44f,.862f,.294f):Reactions.Light(j==0?pair.a:pair.b);
                var at=p+Up*3.16f+frame.right*(j==0?-1.13f:1.13f);
                float intensity=.61f+.19f*Sin(t*2.8f+i+j*2);
                echoes.Glow(at,1.43f,tone*(intensity*.35f));
                echoes.Glow(at,.35f,tone*intensity);
                for(int k=0;k<12;k++)
                {
                    float f=Repeat(t*.35f+.618f*k,1);
                    var q=at+Ring(t+k*2.4f)*(.13f+f*.24f)+Up*(f*1.28f-.17f);
                    echoes.Line(q,q+Up*.091f,.022f,tone*(Sin(PI*f)*intensity),.02f);
                }
            }
            if(solved)
            {
                var at=p+Up*2.811f;
                echoes.Glow(at,.71f,new(1.3f,.68f,.21f));
                echoes.Line(at,p+Up*(5+Min(6,12*swing)),.23f,new(.57f,.29f,.054f));
            }
            if(age<2.7f)
            {
                for(int n=0;n<3;n++)
                {
                    float f=Clamp01((age-n*.21f)/2);
                    if(f<=0 || f>=1)continue;
                    var a=Reactions.Light(n==0?pair.a:pair.b);
                    var c=Color.Lerp(a,new(1.46f,.91f,.31f),n*.37f)*((1-f)*(1-f));
                    Vector3 previous=default;
                    for(int k=0;k<=72;k++)
                    {
                        float angle=k*Tau/72;
                        var q=Centre(i)+Ring(angle)*(f*9+.45f)+Up*(.8f*f+.32f*Sin(angle*6+f*7));
                        if(k>0)echoes.Line(previous,q,.106f,c);
                        previous=q;
                    }
                }
            }
        }
        echoes.Flush();
    }
}
