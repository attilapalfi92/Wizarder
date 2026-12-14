using UnityEngine;
using static UnityEngine.Mathf;

internal sealed class ElementArt
{
    const float Tau=2*PI;
    static readonly Color Blue=new(.08f,.74f,1.56f),Snow=new(.55f,1.43f,1.66f),
        Violet=new(.43f,.17f,1.68f),Bolt=new(.48f,.63f,2.6f),Gold=new(1.91f,.87f,.28f);
    readonly SpellMesh light,ice;
    readonly Transform eye;
    readonly Vector3[] trunk=new Vector3[65],branch=new Vector3[17],twig=new Vector3[9];
    public ElementArt(Transform camera)
    {
        eye=camera;
        light=new SpellMesh("Arc",eye);
        ice=new SpellMesh("Rime",eye);
    }
    public void Flush(){light.Flush();ice.Flush();}

    // Stable variation per stroke and particle. Never consume gameplay random state.
    static float Noise(int i)
    {
        uint n=(uint)i*0x9E3779B9u;
        n=(n^(n>>16))*0x7feb352du;
        n=(n^(n>>15))*0x846ca68bu;
        return ((n^(n>>16))&65535)/65535f;
    }
    static Vector3 Jitter(int i)=>new(Noise(i)-.5f,Noise(i+17)-.5f,Noise(i+79)-.5f);
    static Vector3 Wheel(Vector3 x,Vector3 y,float a)=>x*Cos(a)+y*Sin(a);
    static float Pulse(float x)=>Exp(-x*x);
    static Vector3 Right(Vector3 axis)=>Vector3.Cross(Abs(axis.y)>.95f?Vector3.forward:Vector3.up,axis).normalized;

    void Glint(Vector3 p,float size,Color c)
    {
        light.Glow(p,size,c*.67f);
        light.Glow(p,size*.059f,c,22);
        light.Glow(p,size*.63f,c*.65f,.052f);
    }

    public void Gather(Vector3 p,float charge,bool storm,float time)
    {
        float now=time*(storm?4:2.4f);
        float size=charge*Min(1,Vector3.Distance(p,eye.position)*.57f);
        if(size<.01f)return;
        Color hue=storm?Violet:Blue;
        var x=eye.right;var y=eye.up;var z=eye.forward;
        light.Glow(p,.68f*size,hue*.63f);
        light.Glow(p,.19f*size,hue*2);
        for(int i=0;i<24;i++)
        {
            float t=Repeat(time*1.52f+i*.618f,1);
            var radial=Wheel(x,y,2.4f*i+t+now*.38f);
            var at=p+(radial*(1-t)+z*Sin(i*13)*.23f)*size*.64f;
            light.Line(at,at+radial*.073f*size,.018f*size,hue*Sin(t*PI)*1.6f,0);
        }
        if(charge>=1)Glint(p-z*.04f,(.32f+.033f*Sin(11*time))*size,hue);
        if(storm)
        {
            // Two counter-rotating arcs of ball lightning orbit the staff head.
            for(int j=0;j<2;j++)
            {
                for(int k=0;k<33;k++)
                {
                    float a=k*Tau/39+now*(j==0?1:-1);
                    var ring=Wheel(x,y,a);
                    trunk[k]=p+(ring*(.38f+.043f*Sin(a*5+time*5))+z*(.23f*Sin(a+j*PI)))*size;
                }
                light.Ribbon(trunk,33,.023f*size,Bolt*.84f,.06f);
                Glint(trunk[0],size*.21f,Bolt);
            }
            int phase=FloorToInt(time*17);
            for(int i=0;i<7;i++)
            {
                float a=i*Tau/7+now;
                Vector3 end=p+(Wheel(x,y,a)*(.23f+.14f*Noise(i+phase))+z*.2f*Sin(2*a+now))*size;
                Fractal(branch,p,end,.22f*size,phase*29+i);
                light.Ribbon(branch,17,.041f*size,i%3==0?Violet:Bolt,.04f);
                light.Glow(branch[9],size*.095f,Violet*.62f);
            }
        }
        else
        {
            for(int i=0;i<36;i++)
            {
                float a=i*2.4f+now*(1+Noise(i)*.84f);
                var radial=Wheel(x,y,a);
                var b=p+(radial*SwarmScale*(.14f+.29f*Noise(i+31))+z*.17f*Sin(a*2+time))*size;
                var axis=(Wheel(x,y,a+1.57f)+z*.57f*Cos(a*3))*size;
                float width=.015f+.023f*Noise(i+17);
                ice.Shard(b-axis*width*1.5f,b+axis*width*2,width*size,a,charge);
                light.Glow(b,width*4*size,Snow*.85f);
                light.Line(b,b-axis*.14f,width*size,Blue*.61f,0);
            }
        }
    }

    public const float SwarmScale=2;
    public const float Drift=3.2f;
    public const float Speed=36;
    public void Swarm(Vector3 start,Vector3 staff,Vector3 dir,float distance,float after,int seed)
    {
        var x=Right(dir);var y=Vector3.Cross(dir,x);
        float phase=Noise(seed)*Tau;
        Vector3 Path(float d)=>start+dir*d+(staff-start)*(1-SmoothStep(0,1,d/5));
        // Each shard spirals around the same swept gameplay path. The trailing
        // edge catches up during the first instant of the shatter.
        if(after<.09f)
        {
            for(int i=0;i<64;i++)
            {
                int id=seed+i*17;
                float lag=Noise(id)*2.85f;
                float d=distance-lag+after*Speed;
                if(d<0 || d>distance)continue;
                float a=i*2.39996f+phase+d*(.6f+.51f*Noise(id+2));
                var radial=Wheel(x,y,a);
                float r=SwarmScale*(.09f+.43f*Noise(id+7))*SmoothStep(.22f,1,d*.42f);
                var p=Path(d)+radial*r;
                var tangent=Wheel(x,y,a+PI*.5f);
                float width=.022f+.049f*Noise(id+5);
                var axis=(dir+tangent*r+Jitter(id+11)*.92f).normalized;
                ice.Shard(p-axis*width*2,p+axis*width*1.5f,width,a+d,1);
                light.Line(p,p-dir*(.18f+width*5)-tangent*r*.38f,width*.69f,Blue,0);
                if(i%5==0)Glint(p,width*2.9f,Snow*.74f);
                else light.Glow(p,width*3.6f,Blue*.39f);
            }
        }
        // Reconstruct the frozen wake by distance rather than frame count.
        // The head can be long gone while the air behind it still glitters.
        int sections=CeilToInt(distance/.46f);
        int skip=1;
        for(int i=0;i<sections;i+=skip)
        {
            skip=i>=48?2:1;
            float d=i*.46f;
            float time=after+(distance-d)/Speed;
            if(time>Drift)continue;
            float fade=1-SmoothStep(0,1,time/Drift);
            float a=phase+d*.93f;
            var center=Path(d);
            var next=Path(Min(distance,d+.46f*skip));
            var fall=Vector3.down*(time*time*.048f);
            float radius=SwarmScale*(.13f+.21f*SmoothStep(0,1,d*.52f))*(1+.22f*time);
            for(int k=0;k<5;k++)
            {
                int id=seed+i*29+k;
                float angle=a+k*Tau/5+.17f*Sin(d*1.8f+k);
                var point=center+Wheel(x,y,angle)*radius+fall;
                var end=next+Wheel(x,y,angle+.43f*skip)*radius+fall;
                float intensity=(.32f+.39f*Exp(-time*4))*fade;
                light.Line(point,end,.052f*fade,Blue*(intensity*(.34f+Noise(id))),.64f);
                var mote=point+Jitter(id+41)*(.48f+.49f*time);
                float glimmer=.43f+.56f*Pulse(Sin(time*3.2f+id)*4);
                light.Glow(mote,(.059f+.111f*Noise(id+7))*fade,Snow*(glimmer*fade));
                if(k==0)light.Glow(point,.53f*fade,Blue*(.21f*fade),1.38f,true);
                if(k==1 && i%4==0)Glint(mote,.19f*fade,Snow*glimmer*fade);
            }
        }
    }
    public void Shatter(Vector3 p,Vector3 normal,float age,int seed,bool contact)
    {
        if(age>1.03f)return;
        float grow=1-Pow(1-Clamp01(age/.156f),3);
        float fade=1-SmoothStep(0,1,(age-.22f)/.78f);
        float size=Min(1,Vector3.Distance(eye.position,p)*.36f)*(contact?1:.49f);
        var x=Right(normal);var y=Vector3.Cross(normal,x);
        var center=p+normal*.055f;
        Glint(center,size*(.28f+.62f*grow),Snow*(1.04f*Exp(-age*13)));
        // A fan of split hexagonal crystals rooted on the actual contact plane.
        if(contact)
        for(int j=0;j<18;j++)
        {
            float a=j*Tau/18+.16f*Noise(seed+j);
            var r=Wheel(x,y,a);
            var tangent=Wheel(x,y,a+1.57f);
            float f=Noise(seed+61+j);
            float length=size*grow*(1-SmoothStep(0,1,(age-.18f-f*.21f)/.49f));
            if(length<.01f)continue;
            var root=center+r*length*.13f;
            var tip=center+(r*(j%3==0?1.48f:.48f+.59f*f)+normal*(.19f+.72f*Noise(seed+33+j)))*length;
            ice.Shard(root,tip,(.084f+.061f*f)*length,a,fade);
            var b=Vector3.Lerp(root,tip,.41f);
            ice.Shard(b,b+(.28f*r+tangent*.22f+normal*.21f)*length,.057f*length,a+1,fade);
            if(j%3==0)
            {
                Glint(tip,.19f*length,Snow*fade);
                for(int k=1;k<=3;k++)
                {
                    var joint=Vector3.Lerp(root,tip,.2f+k*.16f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        var point=joint+(r+s*tangent+normal*.33f)*((.46f-k*.086f)*length);
                        ice.Shard(joint,point,.046f*length,a+k,fade);
                        light.Line(joint,point,.032f*length,Blue*fade,.05f);
                    }
                }
            }
            light.Glow(b,.42f*length,Blue*(.12f*fade));
        }
        // Splintering outer rim outruns the crystal growth and evaporates.
        if(age<.39f)
        {
            float reach=size*(.17f+2.32f*(1-Pow(1-age/.39f,3)));
            float wave=1-SmoothStep(0,1,(age-.06f)/.33f);
            for(int i=0;i<48;i++)
            {
                float a=i*Tau/48;
                var r=Wheel(x,y,a);
                var pos=center+r*reach+normal*(reach*.14f);
                var end=center+Wheel(x,y,a+.12f)*reach+normal*(reach*.14f);
                light.Line(pos,end,.072f*size,Blue*(wave*(.26f+Noise(i+seed)*.62f)),.39f);
                if(i%2==0)light.Line(pos,pos+r*(.29f*size),.034f*size,Snow*wave,0);
            }
        }
        for(int i=0;i<10;i++)
        {
            var r=Wheel(x,y,i*2.4f);
            var at=center+(r*(.46f*grow+age)+Vector3.up*(age*.48f)+normal*.29f)*size;
            light.Glow(at,(.53f+age*.97f)*size,Snow*(fade*.28f),1.37f,true);
        }
        Scatter(center,normal,age,seed,false,size);
    }

    void Scatter(Vector3 p,Vector3 normal,float t,int seed,bool storm,float size)
    {
        int count=storm?83:74;
        for(int i=0;i<count;i++)
        {
            int k=seed+i*3;
            float life=.22f+Noise(k+1)*(storm?.39f:.77f);
            if(t>=life)continue;
            float fade=1-t/life;
            var speed=(Jitter(k)*2+normal*.43f)*(3+Noise(k+2)*10);
            var at=p+(speed*(t/(1+1.9f*t))+Vector3.down*(t*t*3.7f))*size;
            float w=(.013f+.043f*Noise(k+43))*size*fade;
            var c=(storm?(i%4==0?Bolt:Gold):Snow)*fade;
            if(!storm && i%2==0)
            {
                var spin=Jitter(i+45)*Cos(i+12*t)+Jitter(i+13)*Sin(9*t);
                ice.Shard(at,at+spin*w*5,w,i+t*7,fade);
            }
            else light.Line(at,at-(speed-Vector3.up*(7*t))*w*.71f,w,c*2,0);
            if(i%3==0)light.Glow(at,w*4,c);
        }
    }

    // Midpoint displacement gives long stepped leaders and finer local kinks.
    // The outer levels survive the return stroke, the last levels flicker.
    static void Fractal(Vector3[] path,Vector3 a,Vector3 b,float spread,int seed,int flicker=0)
    {
        path[0]=a;path[^1]=b;
        for(int step=path.Length/2;step>0;step/=2)
        {
            for(int j=step;j<path.Length;j+=2*step)
                path[j]=(path[j-step]+path[j+step])*.5f+
                    Jitter(seed+113*j+(step<=4?flicker:0))*spread;
            spread*=.59f;
        }
    }
    void Channel(Vector3 from,Vector3 to,int seed,float energy,float width,int flash,int forks)
    {
        float length=Vector3.Distance(from,to);
        if(length<.06f)return;
        float spread=Min(length*.37f,3.7f);
        Fractal(trunk,from,to,spread,seed,flash);
        light.Ribbon(trunk,65,width,Bolt*(1.68f*energy),.72f);
        for(int j=1;j<65;j+=2)
        {
            float radius=Min(width*3.6f,Vector3.Distance(eye.position,trunk[j])*.099f);
            float spacing=(trunk[j]-trunk[j-1]).magnitude;
            light.Glow(trunk[j],radius,Violet*(energy*.33f*Clamp01(4*spacing/Max(.001f,radius))));
        }
        for(int i=0;i<forks;i++)
        {
            int k=seed+243*i+flash;
            int j=length>12?44+FloorToInt(Noise(k)*20):6+FloorToInt(Noise(k)*49);
            var root=trunk[j];
            var end=root+(to-from).normalized*spread*.42f+Jitter(k+5)*spread*1.28f;
            Fractal(branch,root,end,spread*.31f,k);
            light.Ribbon(branch,17,width*.46f,(i%2==0?Violet:Bolt)*energy,.04f);
            var split=branch[7];
            Fractal(twig,split,split+Jitter(k+8)*spread*.52f,spread*.12f,k+9);
            light.Ribbon(twig,9,width*.24f,Bolt*(.75f*energy),.03f);
            light.Glow(root,Min(width*3.7f,Vector3.Distance(eye.position,root)*.068f),Violet*(.22f*energy));
        }
    }
    // A single long thunderclap, with a stronger return stroke and a slow
    // blue afterimage in the clouds. Extra channels are entirely visual.
    public static float Flash(float age)=>.82f*Exp(-age*9)+.78f*Pulse((age-.134f)*17)+.19f*Exp(-age*3);
    void Thunderhead(Vector3 p,Vector3 sky,Vector3 ground,bool grounded,float t,int seed,float size)
    {
        float height=sky.y-p.y;
        float peak=Pulse((t-.136f)*13);
        int frame=FloorToInt(t*20)*71;
        var side=Right(Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized);
        if(side.sqrMagnitude<.1f)side=eye.right;
        var forward=Vector3.Cross(side,Vector3.up);
        if(height>1.8f)
        {
            float spread=Min(1,height/9)*size;
            for(int s=-1;s<=1;s+=2)
            {
                float age=t-(s<0?.055f:.116f);
                if(age<0 || age>.36f)continue;
                float arc=(1-SmoothStep(0,1,age/.36f))*spread;
                var root=p+Vector3.up*Min(height,8.6f)+side*(s*4.2f*spread);
                var tip=grounded?ground+side*(s*2.16f*spread):p;
                var knee=Vector3.Lerp(tip,root,.32f)+side*(s*1.29f*spread);
                Fractal(trunk,root,knee,1.71f*spread,seed+31*s,frame);
                light.Ribbon(trunk,65,.136f*size,Violet*arc*1.84f,.76f);
                Fractal(trunk,knee,tip,1.06f*spread,seed+213*s,frame);
                light.Ribbon(trunk,65,.111f*size,Bolt*arc*1.42f,.48f);
                for(int k=1;k<5;k++)
                {
                    var b=trunk[k*11];
                    var end=b+(side*(s*(.54f+Noise(k*33+s)))+Vector3.down*.69f)*spread;
                    Fractal(branch,b,end,.69f*spread,seed+k*13+s,frame);
                    light.Ribbon(branch,17,.057f*size,Violet*arc,.02f);
                }
                Glint(tip,1.25f*size,Bolt*arc);
                light.Glow(knee,1.32f*size,Violet*(.36f*arc),1,true);
            }
            for(int j=1;j<=9;j++)
            {
                var at=p+Vector3.up*(j*.55f);
                if(j*.55f>height)break;
                light.Glow(at,(.87f+.17f*j)*size,Bolt*(.24f*peak),1.34f,true);
            }
        }
        if(!grounded)return;
        float fade=1-SmoothStep(0,1,(t-.14f)/.57f);
        float reach=size*3.91f*(1-Exp(-t*8));
        for(int i=0;i<15;i++)
        {
            var radial=Wheel(side,forward,i*Tau/15);
            var tip=ground+radial*(reach*(.58f+.49f*Noise(i+seed)));
            Fractal(branch,ground,tip,reach*.26f,seed+i,frame);
            for(int j=0;j<17;j++)branch[j].y=ground.y+Abs(branch[j].y-ground.y)*.46f;
            light.Ribbon(branch,17,.074f*size,(i%3==0?Bolt:Violet)*fade,.06f);
            light.Glow(tip,.64f*size,Violet*(.47f*fade),1.8f,true);
            if(i%2==0)
            {
                var up=Vector3.up*(.41f+Noise(seed+i)*1.14f)*size*fade;
                Fractal(twig,tip,tip+up,.28f*size,i+seed,frame);
                light.Ribbon(twig,9,.047f*size,Bolt*fade,.03f);
            }
        }
        light.Glow(ground+Vector3.up*.16f,1.25f*size,Violet*(fade*.82f),3.6f);
    }
    public void Storm(Vector3 staff,Vector3 p,Vector3 sky,Vector3 normal,Vector3[] jumps,int count,float t,int seed,bool contact,Vector3 ground,bool grounded,bool dim)
    {
        if(t>.76f)return;
        float flash=Flash(t)*(dim?.28f:1);
        float power=(dim?.26f:.53f)+flash;
        power=power*(1-SmoothStep(0,1,(t-.18f)/.27f));
        int frame=FloorToInt(t*24)*67;
        float size=Min(1,Vector3.Distance(p,eye.position)*.31f);
        if(power>0)
        {
            Channel(staff,p,seed,power*(1-SmoothStep(0,1,(t-.12f)/.19f)),.12f,frame,9);
            if(contact)
            {
                Channel(sky,p,seed+89,power*(.74f+Pulse((t-.134f)*19)),.31f,frame,16);
                light.Ribbon(trunk,65,.074f,power*new Color(1.53f,2.58f,3.31f),.83f);
            }
            for(int j=0;j<count;j++)
            {
                Channel(p,jumps[j],seed+115+j,power,.093f,frame,5);
                Glint(jumps[j],.88f,Violet*power);
            }
        }
        var center=p+normal*.053f;
        Glint(center,(.57f+.86f*flash)*size,Bolt*(power*.81f));
        light.Glow(center,size*2.78f,Violet*(flash*.51f));
        if(!contact)return;
        Thunderhead(p,sky,ground,grounded,t,seed,size*(dim?.52f:1));
        Scatter(center,normal,t,seed,true,size);
        for(int j=0;j<9;j++)
        {
            float fade=1-SmoothStep(0,1,(t-.08f)/(.24f+.31f*Noise(seed+j)));
            if(fade<=0)continue;
            var r=Wheel(eye.right,eye.up,j*2.4f);
            var end=center+(r*(.38f+Noise(seed+j)*1.5f)+normal*.28f)*size;
            Fractal(branch,center,end,.59f*size,seed+j,frame);
            light.Ribbon(branch,17,.043f*size,Violet*fade,.035f);
            light.Glow(end,.61f*size,Violet*(fade*.24f),1,true);
        }
    }
}
