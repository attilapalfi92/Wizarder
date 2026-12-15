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
        // A narrow nozzle and mostly axial flow keep the stream legible
        // when looking almost directly down the line of fire.
        var end=contact?point:start+dir*front;
        var line=(end-tip).normalized;
        Vector3 Path(float d)
        {
            float v=d/Max(.01f,front);
            return Vector3.Lerp(tip,end,v)+y*(.09f*Sin(v*PI)*Min(1,front*.27f));
        }
        float Radius(float d)
        {
            float w=.113f+.165f*SmoothStep(0,1,d*.13f);
            float surge=1+.19f*Sin(d*2.7f-t*28)+.28f*Peak((head-d-.37f)*3);
            return w*surge*SmoothStep(.07f,1,(head-d)*4)*SmoothStep(.2f,1,(d-back+.09f)*4);
        }

        if(front>back)
        {
            const int sides=20;
            int sections=Max(9,CeilToInt((front-back)*6));
            for(int j=0;j<=sections;j++)
            {
                float d=Lerp(back,front,j/(float)sections);
                var center=Path(d);
                float radius=Radius(d);
                float v=d-head;
                for(int i=0;i<=sides;i++)
                {
                    float a=i*Tau/sides;
                    float ripples=.13f*Sin(a*3+v*.74f)+.074f*Sin(a*7-v*1.2f)+.04f*Cos(a*5+v*3.47f);
                    var radial=Wheel(x,y,a);
                    var at=center+radial*(radius*(1+ripples));
                    var n=(radial+line*(.17f*Sin(a*4+v*1.54f)+.36f*Peak(v*1.29f))).normalized;
                    float foam=.018f+.58f*ripples+.12f*Peak((v+.48f)*.87f);
                    skin.Skin(at,n,a+v*.041f,v*.29f,foam,.96f,j*i>0?sides+1:0);
                }
            }
            // The reservoir unwinds into two uneven ribbons. They break free
            // of the main stream and pitch inwards again at the pressure head.
            // Keep their phase in metres so a hit never rescales the spin.
            for(int band=0;band<2;band++)
            {
                const int rim=6;
                int strips=Max(20,sections);
                for(int j=0;j<=strips;j++)
                {
                    float d=Lerp(back,front,j/(float)strips);
                    float a=band*3.24f+d*.77f-12.4f*t+.19f*Cos(d*1.63f+band-t*9);
                    var radial=Wheel(x,y,a);
                    var tangent=Wheel(x,y,a+1.57f);
                    float wave=Sin(d*1.24f-23*t+band);
                    float free=SmoothStep(0,1,(d-back)*1.4f)*SmoothStep(0,1,(front-d)*.75f);
                    float bloom=.74f+.18f*Sin(1.93f*d-t*9.2f)+.068f*wave;
                    var mid=Path(d)+radial*(bloom*free);
                    for(int i=0;i<=rim;i++)
                    {
                        float b=Tau*i/rim;
                        var ribbonNormal=(radial*Cos(b)+tangent*Sin(b)-line*(wave*.27f)).normalized;
                        var p=mid+free*((.071f+.034f*wave)*radial*Cos(b)+(.168f+.063f*wave)*tangent*Sin(b));
                        skin.Skin(p,ribbonNormal,b,d*.4f-t*8,.12f+.12f*wave,.78f,i*j>0?rim+1:0);
                    }
                    if(j%2==0)
                    {
                        var flow=(line+radial*.18f+tangent*.37f)*21;
                        Drop(mid+tangent*.18f,flow,.023f,Foam,free);
                        light.Glow(mid,.27f,Sea*(.25f*free),1,true);
                    }
                }
            }
            // Uneven sheaths of air break away into very fine streamwise streaks.
            for(int j=0;j<13;j++)
            {
                int k=seed+j*137;
                Vector3 last=default;
                float phase=j*Tau/13+t*.83f;
                for(int i=0;i<=sections;i++)
                {
                    float d=Lerp(back,front,i/(float)sections);
                    float v=d-head;
                    float roll=phase+d*(.14f+Sin(j)*.061f);
                    float w=Radius(d);
                    var r=Wheel(x,y,roll);
                    float spread=Sin(v*.93f+j*2.4f)*.49f+.91f*Salt(k);
                    var at=Path(d)+r*w*(1.17f+spread);
                    float strength=.23f+.66f*Peak(Sin(v*.98f+j)*1.92f);
                    skin.Band(i,at,at-r*w*.45f,v*.55f+j,j%4==0?Sea:Foam,strength*.63f);
                    if(i>0 && j%3==0)light.Line(last,at,w*.14f,Foam*(strength*.54f),.84f);
                    last=at;
                }
            }
            for(int i=0;i<396;i++)
            {
                int k=seed+31*i;
                float d=head-Salt(k)*burst*speed;
                if(d<=back || d>=front)continue;
                float a=i*2.4f+d*.33f;
                var r=Wheel(x,y,a);
                float launch=Salt(k+7);
                float radius=Radius(d)*(1.19f+launch*launch*4.6f);
                var p=Path(d)+r*radius-Vector3.up*(d*d*.0021f*launch);
                var flow=(line+r*.17f)*(27+Salt(k+3)*18);
                float w=.006f+.013f*Salt(k+1);
                Drop(p,flow,w,Foam,.81f);
            }
        }
        if(t<burst+.08f)
        {
            float pulse=1-SmoothStep(0,1,(t-.26f)/.2f);
            light.Glow(tip,.36f,Sea*(pulse*.51f));
            for(int j=0;j<48;j++)
            {
                float u=Repeat(t*3.7f+j*.618f,1);
                var r=Wheel(x,y,j*2.4f);
                var at=tip+r*(.23f*u)+line*(.39f*u)-Vector3.up*(.24f*u*u);
                Drop(at,r+line*3-Vector3.up*3*u,.012f*(1-u),Foam,pulse);
            }
        }
        if(contact)Splash(point,dir,normal,after,seed);
        else if(after<.37f)
        {
            float fade=1-SmoothStep(0,1,after/.37f);
            for(int j=0;j<61;j++)
            {
                var r=Wheel(x,y,j*2.4f);
                float d=Salt(j+11)*Min(2,front);
                var at=point+r*(.12f+Salt(j)*.36f)-dir*d;
                Drop(at,dir*26+r*7,.019f,Foam,fade);
                if(j%6==0)light.Glow(at,.42f,Foam*(fade*.25f),1,true);
            }
        }
    }

    void Splash(Vector3 p,Vector3 dir,Vector3 n,float t,int seed)
    {
        var x=Right(n);var y=Vector3.Cross(n,x);
        var along=Vector3.ProjectOnPlane(dir,n);
        float size=Min(1,Vector3.Distance(p,eye.position)*.31f);
        var center=p+n*.14f;
        light.Glow(center,1.62f*size,Sea*(.84f*Exp(-t*5)),1.24f,true);

        // A fan of overlapping ballistic sheets. Different launch speeds,
        // drag and gravity open gaps as the water rolls off the surface.
        for(int j=0;j<25;j++)
        {
            int k=seed+j*17;
            float u=t-Salt(k)*.32f;
            if(u<=0 || u>.76f)continue;
            float fade=1-SmoothStep(0,1,(u-.14f)/.62f);
            float a=j*2.4f;
            float span=.18f+Salt(k+7)*.44f;
            float speed=5+Salt(k+11)*12;
            float lift=2+Salt(k+19)*7;
            const int sides=9;
            for(int h=0;h<=8;h++)
            {
                float v=h/8f;
                float age=u*(.09f+.91f*v);
                float drag=age/(1+age*2.34f);
                for(int i=0;i<=sides;i++)
                {
                    float f=i/(float)sides;
                    float angle=a+(f-.5f)*span+v*.089f*Sin(j);
                    var r=Wheel(x,y,angle);
                    float crest=.84f+.22f*Sin(PI*f)+.044f*Sin(f*14+v*4+u*6);
                    var flow=(r+along*.51f)*(speed*crest)+n*(lift*(.51f+v*v*.59f));
                    var offset=flow*drag+Vector3.down*(age*age*6.38f);
                    offset-=n*Min(0,Vector3.Dot(offset,n));
                    float opacity=fade*Sin(f*PI)*SmoothStep(0,1,v*2)*(.28f+.54f*v);
                    skin.Skin(center+offset*size,(n-r*v*v).normalized,angle*3,v-u*4,.21f*v,
                        opacity,h*i>0?sides+1:0);
                }
            }
        }
        for(int i=0;i<377;i++)
        {
            int k=seed+i*59;
            float age=t-Salt(k)*.36f;
            float life=.41f+.5f*Salt(k+8);
            if(age<=0 || age>=life)continue;
            float fade=1-SmoothStep(0,1,age/life);
            var r=Wheel(x,y,i*2.4f);
            var speed=(r+along*.69f)*(4+Salt(k+5)*15)+n*(2+Salt(k+2)*11);
            var offset=speed*(age/(1+1.91f*age))+Vector3.down*(6.1f*age*age);
            if(Vector3.Dot(offset,n)<0)continue;
            var at=center+offset*size;
            var velocity=speed/(1+1.91f*age)+Vector3.down*(age*12);
            float w=(.013f+.046f*Salt(k+7))*size*fade;
            Drop(at,velocity,w,Foam,fade);
            if(i%5==0)light.Line(at,at-velocity*w*.59f,w*.72f,Foam*(fade*.59f),0);
            if(i%9==0)light.Glow(at,(.51f+age*1.71f)*size,Foam*(fade*.33f),1.23f,true);
        }
    }
}
