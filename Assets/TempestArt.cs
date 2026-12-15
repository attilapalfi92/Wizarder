using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class TempestArt
{
    const float Tau=2*PI;
    static readonly Color Sea=new(.052f,.71f,1.08f), Foam=new(.71f,1.31f,1.59f),
        Jade=new(.28f,.96f,.61f), Silver=new(.94f,1.36f,1.2f), Fog=new(.36f,.55f,.63f),
        Frost=new(.21f,.72f,1.68f), Brass=new(1.43f,.71f,.21f), Ivory=new(1.38f,1.25f,.77f);
    readonly Transform eye;
    readonly SpellMesh light,ice;
    readonly TempestSurface skin=new();
    readonly Material cloud;
    readonly Transform funnel;
    public TempestArt(Transform eye)
    {
        this.eye=eye;
        light=new SpellMesh("Arc",eye);
        ice=new SpellMesh("Rime",eye);
        var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name="Stormspire";
        var col=box.GetComponent<Collider>();col.enabled=false;
        Object.Destroy(col);
        var renderer=box.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.sharedMaterial=cloud=new Material(Resources.Load<Shader>("TempestSpire"));
        funnel=box.transform;
        box.SetActive(false);
    }
    public void Flush(){light.Flush();ice.Flush();skin.Flush();}
    public void HideSpire(){if(funnel)funnel.gameObject.SetActive(false);}
    public static Color Tint(int kind)=>kind switch {0=>Sea,1=>Jade,2=>Fog,3=>Frost,_=>Brass};

    // A stable salt per particle, including on frames reconstructed after a hitch.
    static float Salt(int i)
    {
        uint n=(uint)i*0x9e3779b9;
        n=(n^(n>>16))*0x7feb352du;
        n=(n^(n>>15))*0x846ca68bu;
        return ((n^(n>>16))&65535)/65535f;
    }
    static Vector3 Jitter(int k)=>new(Salt(k)-.5f,Salt(k+11)-.5f,Salt(k+19)-.5f);
    static Vector3 Right(Vector3 dir)=>Vector3.Cross(Abs(dir.y)>.96f?Vector3.forward:Vector3.up,dir).normalized;
    static Vector3 Wheel(Vector3 x,Vector3 y,float a)=>x*Cos(a)+y*Sin(a);
    static float Peak(float q)=>Exp(-q*q);

    void Star(Vector3 p,float radius,Color c)
    {
        light.Glow(p,radius,c);
        light.Glow(p,radius*.041f,c,24);
        light.Glow(p,radius*.61f,c*.61f,.071f);
    }

    public void Gather(int kind,float q,Vector3 p,Vector3 z,float t)
    {
        float size=Min(1,Vector3.Distance(eye.position,p)*.46f)*q;
        if(size<=.008f)return;
        var x=Right(z);var y=Vector3.Cross(z,x);
        var hue=Tint(kind);
        light.Glow(p,size*.62f,hue*.79f);
        if(q>=1)Star(p-z*.11f,size*(.37f+.036f*Sin(t*12)),hue*1.48f);
        switch(kind)
        {
            case 0:
                Whirlpool(p,x,y,z,t,size);
                break;
            case 1:
                Blades(p,z,t,size*.47f,q);
                break;
            case 2:
                // Air threading through the fingers tightens into a small
                // funnel. Once steering, just the connecting wind remains.
                for(int j=0;j<4;j++)
                {
                    float offset=t*8+j*1.57f;
                    for(int i=0;i<=42;i++)
                    {
                        float u=i/42f;
                        float a=offset+u*7.4f;
                        var r=Wheel(Vector3.right,Vector3.forward,a);
                        var at=p+size*(Vector3.up*(u-.48f)+r*(.084f+.38f*u*u));
                        skin.Band(i,at,at-Vector3.up*(.22f*size),u*6+j,Silver,q*Sin(u*PI));
                    }
                }
                break;
            case 3:
                for(int j=0;j<6;j++)
                {
                    float a=t*1.6f+j*Tau/6;
                    var r=(Wheel(x,y,a)+z*(.25f*Sin(a*2)))*size;
                    var tangent=Wheel(x,y,a+1.57f)*size;
                    var point=p+r*.59f;
                    ice.Shard(p,point,size*.074f,a,q);
                    for(int k=0;k<2;k++)
                    for(int h=-1;h<=1;h+=2)
                    {
                        var b=p+r*(.14f+k*.17f);
                        ice.Shard(b,b+(r+tangent*h)*(.18f-k*.051f),size*.037f,a,q);
                    }
                    Star(point,.137f*size,Foam);
                }
                break;
            default:
                // A stack of vibrating brass wavefronts in the shape of a bell.
                for(int j=0;j<7;j++)
                {
                    float v=j/6f;
                    var at=p+z*(v-.42f)*size*.57f;
                    Ring(at,x,y,(.11f+.42f*v*v+.021f*Sin(t*19-j))*size,.077f*size,
                        j==6?Ivory:Brass,q,t+j);
                }
                break;
        }
        for(int i=0;i<44;i++)
        {
            float v=Repeat(t*(.86f+Salt(i))+.618f*i,1);
            var r=Wheel(x,y,2.4f*i+t*3+v*2);
            var at=p+(r*(.093f+.66f*(1-v))+z*(Salt(i+31)-.5f)*.47f)*size;
            var tangent=Vector3.Cross(z,r);
            float w=Sin(PI*v)*size;
            if(kind==0)Drop(at,tangent*1.4f,.011f*w,Foam,q);
            else light.Line(at,at-tangent*.12f*w,.024f*w,hue*w*1.52f,.04f);
        }
    }

    void Ring(Vector3 p,Vector3 x,Vector3 y,float radius,float width,Color tint,float alpha,float phase)
    {
        Vector3 last=default;
        for(int j=0;j<=56;j++)
        {
            float a=j*Tau/56;
            var r=Wheel(x,y,a);
            var at=p+r*(radius+width*(.073f*Sin(a*7+phase*12)+.047f*Sin(a*11+phase*8)));
            skin.Band(j,at,at-r*width,j*.17f+phase,tint,alpha,4);
            if(j>0)light.Line(last,at,width*.17f,tint*(alpha*.91f));
            last=at;
        }
    }

    // The advancing ridge has a cold leading edge, trailing splinters, and
    // deep translucent blades leaning forward in the direction of travel.
    public void Wake(Vector3 tip,Vector3 dir,Vector3[] marks,int count,float t,float period,int seed)
    {
        var y=Vector3.up;var x=Right(dir);
        if(t<.28f)
        {
            float pulse=1-SmoothStep(0,1,t/.28f);
            var focus=count>0?marks[0]:tip+dir*.9f-y;
            for(int i=-2;i<=2;i++)
            {
                var bend=Vector3.Lerp(tip,focus,.41f)+x*(i*.13f)+dir*.26f;
                light.Line(tip,bend,.13f,Frost*pulse);
                light.Line(bend,focus,.12f,Frost*pulse,.53f);
            }
            Star(focus,1.3f,Foam*pulse);
        }
        for(int j=0;j<count;j++)
        {
            float age=t-(j+1)*period;
            if(age>1.7f)continue;
            int k=seed+j*97;
            var p=marks[j];
            float gain=.49f+.59f*SmoothStep(0,1,j*.18f);
            float chill=1-SmoothStep(0,1,(age-.7f)/.9f);
            float flash=Exp(-age*5);
            light.Glow(p+y*.18f,(.91f+age)*gain,Frost*(.71f*chill),2.7f,true);
            if(age<.44f)
            {
                Star(p+y*.39f,1.37f*gain,Foam*flash);
                for(int h=-1;h<=1;h+=2)
                {
                    var last=p+y*.078f;
                    for(int b=0;b<6;b++)
                    {
                        var next=last+x*(h*.29f*gain)+dir*(.51f*Sin(k+b*5));
                        light.Line(last,next,.061f*gain,Frost*flash*2);
                        last=next;
                    }
                }
            }
            for(int i=-3;i<=3;i++)
            {
                int id=k+i*31;
                float u=age-Abs(i)*.014f-Salt(id)*.034f;
                if(u<=0)continue;
                float h=(1-Pow(1-Clamp01(u/.161f),4))*(1-SmoothStep(0,1,(u-.54f-Salt(id+1)*.42f)/.64f));
                if(h<=.002f)continue;
                float size=(.79f+.36f*Salt(id+2))*gain;
                float reach=(3.16f-.69f*Abs(i))*size;
                var root=p+x*(i*.31f)+dir*((Salt(id+3)-.5f)*.73f)-y*.18f;
                var peak=root+(y*reach+x*(i*.36f+Salt(id+5)*.5f-.25f)+dir*size*(.48f+.42f*Salt(id+7)))*h;
                float width=(.42f-.066f*Abs(i))*size*Sqrt(h);
                ice.Shard(root,peak,width,id*.7f,chill*.72f+flash);
                var spur=Vector3.Lerp(root,peak,.29f);
                var fork=(peak-spur)*.6f-dir*(width*1.76f);
                ice.Shard(spur,spur+fork,width*.47f,i+u,chill);
                if(age<.51f)
                {
                    light.Line(root,peak,width*.62f,Frost*flash*1.63f,.05f);
                    light.Glow(peak,width*.64f,Foam*flash*.7f);
                }
            }
            for(int b=0;b<17;b++)
            {
                int id=k+b*47;
                float u=age-(b<11?0:.69f);
                float fade=1-u/.92f;
                if(u<=0 || fade<=0)continue;
                var speed=x*(Salt(id+3)-.5f)*7+y*(2+Salt(id+5)*5)+dir*(2*Salt(id+8));
                var at=p+speed*u-y*(u*u*5.3f);
                float w=(.021f+.049f*Salt(id))*fade;
                var spin=Wheel(x,y,id+u*11);
                ice.Shard(at,at+spin*w*4,w,id+u*7,chill);
                light.Glow(at,w*5,Foam*fade);
            }
        }
    }
}
