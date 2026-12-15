using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class TempestArt
{
    void Drop(Vector3 p,Vector3 speed,float size,Color c,float alpha)
    {
        var forward=eye.forward;
        var move=Vector3.ProjectOnPlane(speed,forward);
        float length=move.magnitude;
        var axis=length<.0001f?eye.up:move/length;
        var side=Vector3.Cross(axis,forward);
        skin.Fleck(p,side*size,axis*(size+Min(size*5.34f,length*.0048f)),c,alpha,true);
    }

    void Whirlpool(Vector3 p,Vector3 x,Vector3 y,Vector3 z,float t,float scale)
    {
        // Water winds towards the mouth of a hollow, tipped vortex.
        const int sides=32;
        for(int j=0;j<=22;j++)
        {
            float u=j/22f;
            for(int i=0;i<=sides;i++)
            {
                float a=i*Tau/sides;
                var r=Wheel(x,y,a);
                float wave=Sin(a*4+u*7-t*8);
                float radius=.064f+.46f*u*u+u*.039f*wave;
                var at=p+(r*radius+z*(.28f-.49f*u+u*.07f*Sin(a*2+t*4)))*scale;
                var n=(r+z*(-.1f-u*2)).normalized;
                skin.Skin(at,n,a+u*1.8f-t*4.1f,u*2-t*2,.14f*u*u,.85f,j*i>0?sides+1:0);
            }
        }
        for(int j=0;j<6;j++)
        {
            Vector3 last=default;
            for(int i=0;i<=25;i++)
            {
                float u=i/25f;
                var r=Wheel(x,y,j*Tau/6+u*2.78f+t*4.1f);
                var at=p+(r*(.61f-.51f*u)+z*(u*.54f-.29f))*scale;
                if(i>0)light.Line(last,at,.051f*scale,Sea*Sin(PI*u)*1.26f,.8f);
                last=at;
            }
        }
    }

    // The head collides once, the back of the column keeps arriving for the
    // duration of the discharge. Moving the camera cannot move the nozzle.
    public void Jet(Vector3 start,Vector3 tip,Vector3 dir,float distance,Vector3 point,
        Vector3 normal,float t,float after,bool contact,int seed)
    {
        const float speed=48,burst=.38f;
        var x=Right(dir);var y=Vector3.Cross(dir,x);
        float back=Max(0,(t-burst)*speed);
        float front=distance;
        float head=speed*t;
        Vector3 Path(float d)=>start+dir*d+(tip-start)*(1-SmoothStep(0,1,d/Min(5,Max(.25f,distance))));
        float Radius(float d)
        {
            float w=SmoothStep(.14f,.41f,d*.27f)*SmoothStep(0,1,(d-back+.25f)*.78f);
            float bow=head-d;
            float bowWave=1+.76f*Peak((bow-.68f)*1.57f);
            return w*bowWave*SmoothStep(.05f,1,bow*3.3f);
        }

        if(front>back)
        {
            const int sides=24;
            int sections=Max(5,CeilToInt((front-back)*5));
            for(int j=0;j<=sections;j++)
            {
                float d=Lerp(back,front,j/(float)sections);
                var center=Path(d);
                float radius=Radius(d);
                float v=d-head;
                for(int i=0;i<=sides;i++)
                {
                    float a=i*Tau/sides;
                    float ripples=.128f*Sin(a*3+v*1.26f)+.086f*Sin(a*7-v*1.76f)+.04f*Cos(a*5+v*3.47f);
                    var radial=Wheel(x,y,a);
                    var at=center+radial*(radius*(1+ripples));
                    var n=(radial+dir*(.31f*Sin(a*4+v*1.54f)+.39f*Peak(v*1.29f))).normalized;
                    float foam=.03f+.66f*ripples+.14f*Peak((v+.48f)*.87f);
                    skin.Skin(at,n,a+v*.34f,v*.62f,foam,.84f,j*i>0?sides+1:0);
                }
            }
            // Spiralling runners pull away from the core, breaking into beads.
            for(int j=0;j<11;j++)
            {
                Vector3 last=default;
                float phase=j*Tau/11+t*8;
                for(int i=0;i<=sections;i++)
                {
                    float d=Lerp(back,front,i/(float)sections);
                    float v=d-head;
                    float roll=phase+d*(1.17f+Sin(j)*.32f);
                    float w=Radius(d);
                    var r=Wheel(x,y,roll);
                    var at=Path(d)+r*w*(1.18f+.28f*Sin(phase+v*1.73f));
                    float strength=.35f+.61f*Peak(Sin(v*.58f+j)*2);
                    if(i>0)light.Line(last,at,w*.14f,(j%3==0?Sea:Foam)*strength,.72f);
                    last=at;
                }
            }
            for(int i=0;i<211;i++)
            {
                int k=seed+31*i;
                float d=head-Salt(k)*burst*speed;
                if(d<=back || d>=front)continue;
                float a=i*2.4f+d*1.18f;
                var r=Wheel(x,y,a);
                float radius=Radius(d)*(.88f+.98f*Salt(k+7));
                var p=Path(d)+r*radius;
                var flow=(dir+Vector3.Cross(dir,r)*.36f)*(18+Salt(k+3)*14);
                float w=.012f+.024f*Salt(k+1);
                Drop(p,flow,w,Foam,.91f);
                if(i%5==0)light.Glow(p,w*7,Sea*.57f);
            }
        }
        if(t<burst+.11f)
        {
            float pulse=1-SmoothStep(0,1,(t-.21f)/.28f);
            light.Glow(tip,.81f,Sea*(pulse*1.42f));
            Star(tip,.39f,Foam*pulse);
            for(int j=0;j<3;j++)
            {
                float u=Repeat(t*4+j/3f,1);
                Ring(tip+dir*u*.67f,x,y,.046f+u*.57f,.16f,Sea,pulse*(1-u),t+j);
            }
        }
        if(contact)Splash(point,dir,normal,after,seed);
        else if(after<.37f)
        {
            float fade=1-SmoothStep(0,1,after/.37f);
            light.Glow(point,.84f,Sea*fade);
            for(int j=0;j<24;j++)
            {
                var r=Wheel(x,y,j*2.4f);
                var at=point+r*(.27f+Salt(j)*.51f)-dir*(Salt(j+11)*1.28f);
                light.Glow(at,.53f,Foam*(fade*.38f),1,true);
            }
        }
    }

    void Splash(Vector3 p,Vector3 dir,Vector3 n,float t,int seed)
    {
        var x=Right(n);var y=Vector3.Cross(n,x);
        var along=Vector3.ProjectOnPlane(dir,n);
        float size=Min(1,Vector3.Distance(p,eye.position)*.31f);
        float glow=Exp(-t*6);
        var center=p+n*.14f;
        if(t<.48f)
        {
            Star(center,size*1.69f,Foam*glow*1.47f);
            light.Glow(center,3.29f*size,Sea*glow);
        }

        // Two successive crowns break into a ragged lip at the impact plane.
        for(int j=0;j<2;j++)
        {
            float u=t-j*.174f;
            if(u<0 || u>.61f)continue;
            float fade=1-SmoothStep(0,1,(u-.18f)*2.34f);
            float reach=(1-Exp(-u*9))*size*(j==0?3.26f:2.17f);
            const int sides=72;
            for(int h=0;h<=6;h++)
            {
                float v=h/6f;
                for(int i=0;i<=sides;i++)
                {
                    float a=i*Tau/sides;
                    var r=Wheel(x,y,a);
                    float crest=Sin(a*9+j*3)*.21f+Sin(a*17+u*7)*.12f+Cos(a*31-u*3)*.12f;
                    float radius=reach*(.23f+v*(.63f+crest*v));
                    float lift=reach*(.07f+v*v*v*(.28f+.63f*crest));
                    var at=center+(r+along*.49f)*radius+n*lift;
                    skin.Skin(at,(n-r*v*v).normalized,a,v*1.42f-u*4,.23f*v,.76f*fade,h*i>0?sides+1:0);
                }
            }
        }
        for(int i=0;i<219;i++)
        {
            int k=seed+i*59;
            float age=t-Salt(k)*.36f;
            float life=.41f+.5f*Salt(k+8);
            if(age<=0 || age>=life)continue;
            float fade=1-SmoothStep(0,1,age/life);
            var r=Wheel(x,y,i*2.4f);
            var speed=(r+along*.69f)*(4+Salt(k+5)*14)+n*(2+Salt(k+2)*11);
            var offset=speed*(age/(1+1.91f*age))+Vector3.down*(6.1f*age*age);
            if(Vector3.Dot(offset,n)<0)continue;
            var at=center+offset*size;
            var velocity=speed/(1+1.91f*age)+Vector3.down*(age*12);
            float w=(.019f+.056f*Salt(k+7))*size*fade;
            Drop(at,velocity,w,Foam,fade);
            if(i%6==0)light.Glow(at,w*4,Foam*fade*.59f);
            if(i%9==0)light.Glow(at,(.56f+age*1.61f)*size,Foam*(fade*.42f),1.23f,true);
        }
    }
}
