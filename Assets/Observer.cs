using UnityEngine;
using static UnityEngine.Mathf;
using static CreatureArt;

// The second watch wears the instrument that was supposed to find them.
// Two pierced ribs unfold above the temples, with six eyes on the inner
// arc, twelve on the outer arc and a single lens over the brow.
internal sealed class Observer
{
    static readonly Color ivory=new(.49f,.31f,.184f,.43f),sinew=new(.19f,.061f,.036f,.71f),
        brass=new(.29f,.137f,.04f,.91f),clot=new(.053f,.013f,.012f,.78f);
    Mesh bones,eyes;
    Material cornea;
    readonly Renderer lids;
    readonly MaterialPropertyBlock state=new();
    readonly Transform crown;
    readonly Hunt.Mob host;
    float closed,lastAperture=-1,lastExposure=-1;
    internal Vector3 Focus=>crown.TransformPoint(0,.134f,.265f);
    internal float Exposure {get;private set;}
    internal bool Seen {get;private set;}
    internal Hunt.Mob Host=>host;

    internal Observer(Hunt.Mob m,Observer original=null)
    {
        host=m;
        // Let the Archive borrow the field model. End their lifetime with
        // this court, even when entering Play Mode without a domain reload.
        if(original==null)
        {
            m.data=new Definition("The Witness",164,.82f,1,2.11f,.41f,"quatrefoil_jacquard_fabric");
            Carve();
        }
        else
        {
            m.data=original.host.data;
            eyes=original.eyes;bones=original.bones;cornea=original.cornea;
        }
        var head=m.root.Find("Head");
        crown=new GameObject("Sighting ribs").transform;
        crown.SetParent(head,false);
        crown.gameObject.layer=m.root.gameObject.layer;
        crown.gameObject.AddComponent<MeshFilter>().sharedMesh=bones;
        crown.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m.render[0].sharedMaterial;
        var lens=new GameObject("Nineteen corneas");
        lens.transform.SetParent(crown,false);
        lens.AddComponent<MeshFilter>().sharedMesh=eyes;
        lids=lens.AddComponent<MeshRenderer>();
        lids.sharedMaterial=cornea;
        lids.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        if(original==null)
        {
            m.mouth=crown.gameObject.AddComponent<SphereCollider>();
            m.mouth.center=new(0,.225f,.11f);
            m.mouth.radius=.378f;
        }
        Reset();
    }

    internal void Reset()
    {
        Exposure=closed=0;Seen=false;
        SetEyes(.52f);
    }

    void SetEyes(float aperture)
    {
        if(lastAperture==aperture && lastExposure==Exposure)return;
        lastAperture=aperture;lastExposure=Exposure;
        state.SetFloat("_Open",aperture);
        state.SetFloat("_Watch",Exposure);
        lids.SetPropertyBlock(state);
    }
    internal void Preview(float amount)=>SetEyes(.68f+.32f*amount);

    internal void Tick(Vector3 player,Combat combat,float dt)
    {
        if(!host.Alive || combat.Sandbox || combat.Dead || !host.root.gameObject.activeSelf)
        {
            if(Exposure>0 || closed>0 || Seen || lastAperture!=.52f)Reset();
            return;
        }
        closed=Max(0,closed-dt);
        var target=player+Vector3.up*1.48f;
        var d=target-Focus;
        const int walls=Physics.DefaultRaycastLayers & ~(1<<12);
        bool sees=closed<=0 && host.stun<=0 && combat.Vulnerable && d.sqrMagnitude<16*16 &&
            Vector3.Dot(host.root.forward,d.normalized)>.41f &&
            !Physics.Linecast(Focus,target,walls,QueryTriggerInteraction.Ignore);
        if(sees && !Seen && Exposure<.08f)combat.audio.Play(WorldAudio.Cue.Lament,Focus,.72f,.63f);
        Seen=sees;
        Exposure=MoveTowards(Exposure,sees?1:0,dt*(sees?.24f:.51f));
        if(Exposure>=1)
        {
            combat.Overwhelm(player);
            Exposure=0;closed=3.2f;Seen=false;
        }
        SetEyes(host.stun>0 || closed>0?0:sees?1:.42f);
    }

    void Carve()
    {
        var frame=new Shape();
        var lenses=new Shape();
        static Vector3 Arc(float angle,float radius)
        {
            float x=Sin(angle), y=Cos(angle);
            radius*=1+.037f*Cos(5*angle)+.017f*Sin(17*angle);
            return new Vector3(x*radius,.038f+y*radius*.97f,
                .147f+.054f*Sin(angle*3)+.095f*y-.085f*radius);
        }
        void Eye(Vector3 at,float r,float tilt,int index)
        {
            var rot=Quaternion.Euler(9+7*Cos(index),-12*at.x,tilt);
            Vector3 Point(float x,float y,float z)=>at+rot*new Vector3(x,y,z)*r;
            frame.Ball(at,new Vector3(1.22f,.94f,.86f)*r,clot,18,rot);
            // Convex glass behind an asymmetric pair of carved lids. The
            // shader closes each opening separately without moving its iris.
            lenses.Surface(26,12,false,(u,v)=>{
                float x=u*2-1,y=(v*2-1)*.76f*Sqrt(Max(0,1-x*x));
                return Point(x,y,.57f+.52f*Sqrt(Max(0,1-x*x-y*y)));
            },Color.white,null,true,(u,v)=>new Color(u,v,index*.051f,1));
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 Lid(float t,float expand)
                {
                    float a=t*PI,x=Cos(a),y=s*Sin(a);
                    y*=1+.052f*Sin(5*a+index);
                    return Point((1+expand)*x,y*(.76f+expand),.61f+.31f*Abs(y)-expand);
                }
                frame.Seam(t=>Lid(t,0),21,r*.114f,sinew,7);
                frame.Seam(t=>Lid(t,.174f),21,r*.099f,ivory,6);
                for(int j=0;j<5;j++)
                {
                    float t=(j+.5f)/5;
                    var a=Lid(t,.16f);
                    var b=Point(.75f-j*.31f,s*(1.38f+.44f*Sin(5*j+index)),.55f);
                    frame.Curve(a,.5f*(a+b)+Vector3.forward*(r*.42f),b,r*.058f,.0006f,brass,6,4);
                }
            }
        }
        Eye(new(.007f,.108f,.243f),.102f,-6,0);
        for(int row=0;row<2;row++)
        {
            int count=row==0?6:12;
            float span=row==0?1.34f:1.94f,radius=row==0?.35f:.545f;
            for(int wire=0;wire<3;wire++)
            {
                float rr=radius+.032f*(wire-1);
                frame.Seam(t=>Arc((2*t-1)*span,rr)+Vector3.back*.035f,72,wire==1?.03f:.011f,wire==1?sinew:brass,7);
            }
            for(int j=0;j<count;j++)
            {
                float a=(2*(j+.5f)/count-1)*span;
                var socket=Arc(a,radius);
                var basePoint=Arc(a*.71f,.178f)-Vector3.forward*.096f;
                var joint=Arc(a+.15f,radius*.78f)-Vector3.forward*.079f;
                frame.Curve(basePoint,joint,socket,.034f,.028f,sinew,13,8);
                frame.Curve(basePoint,joint+Vector3.up*.041f,socket,.012f,.008f,ivory,13);
                // The original brass instrument can still be seen under the
                // nerve bundles. Several threads have torn loose below it.
                for(int k=0;k<5;k++)
                {
                    float phase=13.7f*k+a*7.8f;
                    var end=socket+new Vector3(.048f*Sin(phase),.041f*Cos(phase),.017f);
                    var bend=joint+new Vector3(.075f*Sin(phase),.113f*Cos(phase),.05f*Sin(phase*2));
                    frame.Curve(basePoint,bend,end,.009f,.004f,k%2==0?clot:sinew,9,5);
                    if(k>1 && Abs(a)>.65f)
                    {
                        var drop=new Vector3(.068f*Sin(phase),-.15f-.31f*Abs(Cos(phase)),.06f);
                        frame.Curve(end,end+.48f*drop+Vector3.forward*.067f,end+drop,
                            .004f,.0004f,k==2?sinew:clot,10,4,.024f);
                    }
                }
                float bias=.09f+.19f*(.5f+.5f*Cos(17*j+row));
                var spur=Arc(a+.071f,radius+bias);
                frame.Curve(socket,Arc(a-.035f,radius+.084f),spur,.025f,.0008f,ivory,13);
                frame.Curve(socket,Arc(a-.08f,radius+.08f),spur-Vector3.up*.042f,.013f,.001f,sinew,10);
                if(row>0 && Abs(a)>1)
                {
                    for(int k=0;k<4;k++)
                    {
                        var down=socket+new Vector3(.11f*Sign(a),-.32f-.083f*k,.031f*Sin(k*4));
                        frame.Curve(socket,socket+new Vector3(.23f*Sign(a),-.093f,.075f),down,.012f,.0009f,
                            k==1?ivory:clot,16,5,.045f);
                    }
                }
                Eye(socket,.053f+.013f*Cos(75*j+row),-a*Rad2Deg*.69f+11*Sin(j*3),1+j+row*6);
            }
        }
        frame.ShadeFolds();
        bones=frame.Bake("Meridian of bone");
        eyes=lenses.Bake("Apertures");
        cornea=new Material(Resources.Load<Shader>("Cornea"));
    }
}
