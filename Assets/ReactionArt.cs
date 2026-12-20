using UnityEngine;
using static UnityEngine.Mathf;
using static Studies;

internal sealed partial class Reactions
{
    const float Tau=2*PI;
    static readonly Vector3 Up=Vector3.up;
    static Vector3 Ring(float a)=>new(Cos(a),0,Sin(a));
    internal static Color Light(int school)=>school switch {
        Water=>new(.087f,.68f,1.27f),Fire=>new(1.86f,.23f,.026f),
        Wind=>new(.23f,.93f,.59f),_=>new(.71f,.32f,1.31f)};
    // Paired moving crescents give a subtle target-sized cue for the
    // follow-up window. A stray impact leaves its mark on the ground.
    void DrawMark(Mark m,float age)
    {
        Vector3 p=m.At;
        bool following=m.target is {Alive:true};
        var axis=following || m.normal.sqrMagnitude<.5f?Up:m.normal;
        var plane=Quaternion.FromToRotation(Up,axis);
        if(!following)p+=axis*.086f;
        float remaining=Clamp01(1-age/Lifetime);
        float radius=following?Min(1.32f,m.target.hitbox.bounds.extents.x+.25f):.68f;
        float amount=SmoothStep(0,1,age*5)*Min(1,remaining*6);
        var tint=Light(m.school);
        for(int i=0;i<2;i++)
        {
            Vector3 last=default;
            for(int k=0;k<=18;k++)
            {
                float t=k/18f;
                float angle=age*2.24f+t*2.74f*remaining+PI*i;
                var q=p+(plane*Ring(angle))*radius+axis*(following?.16f*Sin(angle*2+age*3):.022f*Sin(angle*4));
                if(k>0)light.Line(last,q,.045f,tint*(amount*t*.71f));
                last=q;
            }
            light.Glow(last,.16f,tint*amount);
        }
    }
    void DrawBurst(Burst b)
    {
        float t=b.age;
        var p=b.at;
        var pair=Pairs[b.id];
        var c=Light(pair.a);var d=Light(pair.b);
        // Share the additive light budget only with reactions on this
        // target. Retain the brightest outlines of the newest strike.
        float overlap=0;
        foreach(var other in bursts)
        {
            if(other==b || !other.live)continue;
            float close=Clamp01(1-(other.at-p).sqrMagnitude*.07f);
            overlap+=close*Clamp01(1.27f-other.age);
        }
        float exposure=1/(1+overlap*Lerp(.27f,.87f,Clamp01(t*1.8f)));
        float fade=SmoothStep(1,0,(t-.68f)/.89f)*exposure;
        float r=pair.range+(b.depth-2)*.58f;
        float pulse=b.id==Nova?Max(0,t-.54f):t;
        if(b.id==Nova && t<.54f)
        {
            for(int j=0;j<96;j++)
            {
                float u=Repeat(j*.618f-t*1.67f,1);
                var v=Ring(j*2.4f+t*1.6f)+Up*Sin(j*8);
                var q=p+v*u*3.3f*(1-t);
                light.Line(q,q+v*.48f,.041f,(j%3==0?d:c)*(Sin(PI*u)*exposure),0);
            }
            light.Glow(p,t*3f,c*((1+t*4)*exposure));
            return;
        }
        float spread=1-Exp(-pulse*6.8f),hot=Exp(-pulse*7.4f);
        light.Glow(p,1+spread*3,(c+d)*(.61f*hot*exposure));
        if(b.depth>=3)
        {
            for(int i=0;i<(b.depth==4?4:2);i++)
            {
                Vector3 last=default;
                var plane=Quaternion.Euler(52+i*17,i*45+t*36,0);
                for(int k=0;k<=48;k++)
                {
                    float a=Tau*k/48f;
                    var q=p+plane*Ring(a)*spread*r*.76f;
                    if(k>0)light.Line(last,q,.066f,Light(i)*fade*(.54f+.46f*Cos(8*a+t*8)));
                    last=q;
                }
            }
        }
        if(b.id is Tide or Spiral)
        {
            // Continuous winding sheets tie the moving spray to the actual
            // direction of the pull, even when the caster circles the field.
            bool fire=b.id==Spiral;
            for(int arm=0;arm<3;arm++)
            {
                var last=p;
                for(int j=0;j<=46;j++)
                {
                    float u=j/46f;
                    float angle=Tau*arm/3+u*(fire?7.7f:6.4f)+t*(fire?5.1f:3.9f);
                    float radius=fire?spread*(.75f+1.11f*u+.12f*Sin(angle*2)):r*spread*(1-.89f*u);
                    float level=fire?u*3.85f-.71f:.76f*u-.55f+.095f*Cos(4*angle);
                    Vector3 outward=Ring(angle);
                    var q=p+outward*radius+Up*level;
                    var pigment=Color.Lerp(c,fire?new Color(2.07f,.73f,.16f):d,u);
                    float opacity=Sin(PI*u)*fade;
                    veil.Band(j,q,q-outward*.27f+Up*(fire?-.39f:.39f),u*7+t,pigment,.42f*opacity,5);
                    if(j>0)light.Line(last,q,.071f,pigment*(.58f*opacity));
                    last=q;
                }
            }
        }
        for(int j=0;j<92;j++)
        {
            // The angle and radius sequences must be independent. Taking
            // both from the golden angle made the entire cloud a single stripe.
            float a=2.3999632f*j;
            float f=Repeat(.75487767f*j+.17f,1);
            float lift=Repeat(.56984029f*j+.53f,1);
            var radial=Ring(a);
            var color=Color.Lerp(c,d,.5f+.5f*Sin(j*31));
            switch(b.id)
            {
                case Steam:
                {
                    var curl=Vector3.Cross(Up,radial)*(.29f*Sin(5*pulse+j*3.7f));
                    var q=p+radial*(spread*(1.1f+f*3.27f))+curl+Up*(pulse*(.97f+2.7f*lift)-.57f+.24f*Sin(a*4));
                    float scale=(.36f+.68f*pulse)*(.61f+.62f*lift);
                    Color steam=Color.Lerp(new Color(.27f,.49f,.62f),new(.87f,.73f,.52f),f);
                    light.Glow(q,scale,steam*((.088f+.11f*hot)*fade),.92f,true);
                    var velocity=radial*(.9f+f*4.6f)+Up*(3.3f+lift*2.71f);
                    var drop=p+velocity*pulse-Up*(6.21f*pulse*pulse);
                    light.Line(drop,drop-(velocity-Up*(12.42f*pulse))*.057f,.027f,color*(fade*(.49f+lift)),.14f);
                    if(j%3==0)light.Glow(drop,.24f,color*(fade*.36f));
                    break;
                }
                case Frost:
                {
                    var v=radial*(.47f+f)+Up*(.45f*Cos(j*18)+.26f);
                    var q=p+v*spread*2.5f-Up*.94f*t*t;
                    if(t<1.04f)ice.Shard(q,q+v*(.38f*(1-t)),.073f*Max(.003f,1-t),a,fade);
                    light.Glow(q,.73f,c*(.21f*fade),1.31f,true);
                    break;
                }
                case Spiral:
                case Tide:
                {
                    float u=Repeat(f+t*(b.id==Spiral?.92f:-.89f),1);
                    float y=b.id==Spiral?u*u*4.3f:.79f*u;
                    float radius=b.id==Spiral?(.65f+u*1.33f):u*r;
                    float angle=a+5*u+t*5;
                    var q=p+Ring(angle)*radius+Up*(y-.69f);
                    var end=p+Ring(angle+.36f)*radius+Up*(y-.61f);
                    var tint=b.id==Spiral?Color.Lerp(c,new Color(1.67f,.74f,.15f),u):color;
                    light.Line(q,end,.125f,tint*(Sin(PI*u)*fade),.22f);
                    light.Glow(q,.31f+u*.57f,tint*(.38f*fade),1.1f,true);
                    break;
                }
                case Nova:
                {
                    var v=radial*(1.3f+f*6.2f)+Up*(.6f+5.3f*lift);
                    var q=p+v*pulse-Up*(5*pulse*pulse);
                    light.Line(q,q-v*.077f,.068f,color*fade,.05f);
                    light.Glow(q,.59f,c*(fade*.33f),1,true);
                    break;
                }
                default:
                {
                    float u=Repeat(lift+t*1.46f,1);
                    var q=p+radial*(spread*(.62f+f*3))+Up*(u*3-.81f);
                    light.Line(q,q+Up*(t>.63f?-.94f:.86f),.072f,color*(Sin(u*PI)*fade),0);
                    break;
                }
            }
        }
        if(b.id is Steam or Rift or Nova)
        {
            for(int j=0;j<=72;j++)
            {
                var v=Ring(Tau*j/72);
                var at=p+v*(spread*r)-Up*.19f;
                veil.Band(j,at,at-v*(.56f+spread*.47f),j*.22f,(c+d)*.45f,Clamp01(1-pulse*1.63f)*exposure,5);
            }
        }
    }
}
