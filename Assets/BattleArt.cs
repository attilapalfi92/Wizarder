using UnityEngine;
using static UnityEngine.Mathf;
using static Grimoire;

internal sealed partial class BattleSpells
{
    const float Tau=2*PI;
    readonly TempestSurface air=new();
    readonly SpellMesh arc,skin,frost;
    const int StarSides=40,StarRows=25;
    readonly Vector3[] starShell=StarShell();
    static readonly Color flame=new(2.42f,.24f,.024f),gold=new(1.92f,.77f,.13f),
        pearl=new(.63f,1.04f,1.46f),water=new(.055f,.71f,1.43f),
        wind=new(.39f,1.14f,.76f),violet=new(.76f,.39f,1.48f);
    float lumens;
    Color colour;
    Vector3 lamp;
    static Color Ink(int art)=>art switch
    {
        Spring or Rain=>water,Brand or Lance=>flame,Razor or Thunder=>wind,_=>violet
    };
    static Vector3 Circle(float a)=>new(Cos(a),0,Sin(a));
    static Vector3 Side(Vector3 dir)=>Vector3.Cross(Abs(dir.y)>.94f?Vector3.forward:Up,dir).normalized;
    static float Fraction(int j)=>Repeat(j*.618034f,1);
    void Illuminate(Vector3 at,Color tint,float intensity)
    {
        if(lumens>intensity)return;
        lamp=at;colour=tint;lumens=intensity;
    }

    // The depressions in the meteor's crust rotate with the body. Its
    // falling core and every shard share one profile, down to the seam.
    static Vector3[] StarShell()
    {
        var shell=new Vector3[(StarRows+1)*(StarSides+1)];
        int i=0;
        for(int j=0;j<=StarRows;j++)
        {
            float v=j/(float)StarRows;
            float along=Cos(PI*v),radius=Max(.001f,Sin(PI*v));
            for(int k=0;k<=StarSides;k++)
            {
                float a=Tau*(k/(float)StarSides);
                float r=radius*(1+.18f*Cos(3*a+7*v)+.11f*Sin(7*a+21*v)+.059f*Cos(11*a-37*v));
                shell[i++]=new(Cos(a)*r,Sin(a)*r,along);
            }
        }
        return shell;
    }

    // The head, tail and wake share a local frame. The irregular lip
    // of a water bolt flexes in flight, unlike the rigid stone profile.
    void Shape(Vector3 at,Vector3 dir,int mode,float length,float width,float t,float fade)
    {
        var x=Side(dir);var y=Vector3.Cross(dir,x);
        var tint=new Color(1,1,1,fade);
        if(mode==3)
        {
            float angle=t*1.46f,c=Cos(angle)*width,s=Sin(angle)*width;
            var frame=Matrix4x4.identity;
            frame.SetColumn(0,x*c+y*s);
            frame.SetColumn(1,y*c-x*s);
            frame.SetColumn(2,dir*length);
            frame.SetColumn(3,new(at.x,at.y,at.z,1));
            int i=0;
            for(int j=0;j<=StarRows;j++)
            for(int k=0;k<=StarSides;k++)
            {
                var point=frame.MultiplyPoint3x4(starShell[i++]);
                skin.GridVertex(point,k/(float)StarSides,j/(float)StarRows,mode,tint,StarSides+1);
            }
            return;
        }
        const int n=20,rows=13;
        for(int j=0;j<=rows;j++)
        {
            float v=j/(float)rows;
            float along=mode<=1?-v*length:Cos(PI*v)*length;
            float radius=width*Max(.001f,Sin(PI*v))*(mode<=1?(1.69f-1.51f*v):1);
            if(mode==1)radius*=.4f+.67f*Cos(v*1.61f);
            for(int k=0;k<=n;k++)
            {
                float u=k/(float)n;
                float a=Tau*u+t*6.81f;
                float warp=mode switch {
                    0=>.095f*Sin(5*a+27*v-13*t)+.061f*Cos(11*a+6*v),
                    1=>.18f*Cos(6*a+8*v)+.11f*Sin(a*13-19*t),
                    _=>0};
                var p=at+dir*along+(x*Cos(a)+y*Sin(a))*radius*(1+warp);
                skin.GridVertex(p,u,v,mode,tint,n+1);
            }
        }
    }
    void Inscribe(Vector3 p,float radius,Color color,float t,float fade,bool star)
    {
        for(int i=0;i<3;i++)
        {
            var last=Vector3.zero;
            for(int j=0;j<=76;j++)
            {
                float a=Tau*j/76f;
                float r=radius*(i==0?1:i==1?.86f:.67f+.18f*Cos(a*(star?8:5)));
                var q=p+Circle(a+t*(i==0?-.76f:.58f))*r;
                q.y+=.03f+.043f*Sin(9*a+t*2);
                float f=fade*(i==2?.64f:.28f+.72f*Pow(Abs(Cos(a*6)),3));
                if(j>0)arc.Line(last,q,.084f,color*f);
                if(i==0 && j%4==0)arc.Glow(q,.32f,color*(.64f*f));
                last=q;
            }
        }
    }
    void Gather(int art,float f,Ray ray,Vector3 palm)
    {
        float t=Time.time;
        var tint=Ink(art);
        if(art is Meteor or Brand or Rain)
        {
            var p=Site(art,ray);
            Inscribe(p,art==Meteor?5.3f:art==Rain?RainRadius:2.54f,tint,t,f*.74f,art==Meteor);
            if(art==Meteor)
            {
                for(int i=0;i<56;i++)
                {
                    float q=Repeat(Fraction(i)+t*.46f,1);
                    var v=p+Circle(i*2.4f+t*.24f)*(3.71f+Cos(i*31))+Up*(q*q*11);
                    arc.Line(v,v+Up*(q*1.28f),.055f,Color.Lerp(flame,tint,q)*(f*Sin(PI*q)),0);
                }
            }
        }
        var x=Side(ray.direction);var y=Vector3.Cross(ray.direction,x);
        int count=art==Meteor?72:42;
        for(int j=0;j<count;j++)
        {
            float q=Repeat(Fraction(j)+t*1.62f,1);
            float a=2.4f*j+t*(5+2*Sin(j))+.94f*q;
            var v=(x*Cos(a)+y*Sin(a));
            var p=palm+v*((1-q)*.57f+.064f)*(.5f+.5f*f)+ray.direction*(.23f*Sin(2*a));
            float shine=Sin(PI*q)*f;
            arc.Line(p,p+(v*.099f+Vector3.Cross(v,ray.direction)*.08f),.019f,tint*shine,0);
            if(j%2==0)arc.Glow(p,.056f,tint*shine);
        }
        if(art==Orbit)Shape(palm,ray.direction,2,f*.16f,f*.15f,t,1);
        else if(art is Spring or Lance)Shape(palm+ray.direction*.21f,ray.direction,art==Spring?0:1,.41f,f*.132f,t,f);
        if(art!=Orbit)arc.Glow(palm,.57f,tint*(f*1.4f));
        arc.Glow(palm,.93f,tint*(.37f*f),1,true);
        Illuminate(palm,tint,1.91f*f);
    }

    void Draw(Shot s)
    {
        switch(s.art)
        {
            case Meteor:Star(s);break;
            case Brand:Seal(s);break;
            case Rain:Shower(s);break;
            case Thunder:Clap(s);break;
            default:Bolt(s);break;
        }
    }
    void Bolt(Shot s)
    {
        float t=s.age,after=s.After;
        var tint=Ink(s.art);
        float trail=Min(s.distance,s.art==Razor?2.3f:4.8f);
        float fade=Clamp01(1-after*7.3f);
        var dir=s.dir;
        var x=Side(dir);var y=Vector3.Cross(dir,x);
        // Bend from the moving hand into the collision ray, with no change
        // to the committed contact distance as the player looks elsewhere.
        Vector3 Path(float behind)
        {
            float d=Max(0,s.distance-behind);
            float blend=SmoothStep(0,1,d*.39f);
            if(s.hit)blend*=1-SmoothStep(0,1,behind/Max(.02f,s.distance));
            var stem=Vector3.Lerp(s.palm,s.start,blend)+dir*d;
            return s.hit?Vector3.Lerp(stem,s.at-dir*behind,1-SmoothStep(0,1,behind*.58f)):stem;
        }
        var head=Path(0);
        if(!s.Ended)
        {
            if(s.art==Spring)Shape(head,dir,0,Min(.97f,s.distance+.08f),.239f,t,1);
            if(s.art==Lance)Shape(head,dir,1,Min(1.84f,s.distance+.08f),.167f,t,1);
            if(s.art==Orbit)
            {
                Shape(head,dir,2,.31f,.31f,t,1);
                for(int i=0;i<3;i++)
                {
                    Vector3 last=default;
                    var normal=Quaternion.AngleAxis(i*57+12,dir)*x;
                    for(int j=0;j<=37;j++)
                    {
                        float q=j/37f,a=Tau*q+4*t;
                        var p=head+normal*(Cos(a)*.55f)+(Vector3.Cross(dir,normal)*.26f+dir*.42f)*Sin(a);
                        if(j>0)arc.Line(last,p,.043f,(i==2?pearl:violet)*Sin(PI*q));
                        last=p;
                    }
                }
            }
            if(s.art==Razor)
            {
                var side=Quaternion.AngleAxis(-27+65*Sin(t*5),dir)*x;
                for(int i=0;i<3;i++)
                {
                    Vector3 last=default;
                    for(int j=0;j<=48;j++)
                    {
                        float u=j/48f,m=2*u-1;
                        var p=head+side*(m*1.31f)-dir*(1.23f*m*m+.17f*i)+Vector3.Cross(dir,side)*(.156f*i*m+.1f*Sin(u*4));
                        float k=Sin(u*PI);
                        air.Band(j,p,p-dir*(k*.72f),u*4+t,tint,k*(1-i*.24f));
                        if(j>0)arc.Line(last,p,.039f,pearl*(k*.68f));
                        last=p;
                    }
                }
            }
            if(s.art!=Orbit)arc.Glow(head,.79f,tint*(s.art==Lance?.92f:.3f));
            Illuminate(head,tint,2.6f);
        }
        if(fade>0)
        {
            for(int band=0;band<3;band++)
            {
                Vector3 last=default;
                for(int i=0;i<=25;i++)
                {
                    float q=i/25f,a=band*2.094f+8*q+(.6f*Sin(q*9+t*17))+t*14;
                    float span=(s.art==Orbit?.33f:.156f)+q*.16f;
                    var p=Path(q*trail)+(x*Cos(a)+y*Sin(a))*span*(1-.61f*q);
                    float gain=fade*(1-q)*(.52f+.48f*Cos(q*11-7*t));
                    if(i>0)arc.Line(last,p,.046f,tint*gain,.81f);
                    if(i%2==0)arc.Glow(p,.32f,tint*(.48f*gain),1,true);
                    last=p;
                }
            }
            for(int j=0;j<64;j++)
            {
                float q=Repeat(Fraction(j)+t*3,1),a=j*2.4f;
                var p=Path(q*trail)+(x*Cos(a)+y*Sin(a))*(.18f+q*(.32f+.14f*Sin(j*24)));
                float shine=fade*Sin(PI*q);
                if(s.art==Spring)air.Fleck(p,eye.right*.028f,eye.up*.038f,pearl,shine,true);
                else arc.Line(p,p-dir*.12f,.024f,tint*shine,.13f);
            }
        }
        Kick=Max(Kick,.36f*Exp(-17*t));
        if(!s.hit)return;
        float f=Exp(-6.3f*after),spread=1-f;
        var origin=s.at+s.normal*.05f;
        arc.Glow(origin,1.71f,tint*(1.42f*f));
        for(int j=0;j<87;j++)
        {
            float q=Fraction(j);
            var radial=Circle(j*2.4f)+Up*Cos(j*44);
            var v=(radial*(1.13f+q*5.71f)+s.normal*(1.67f+3*q)+Up*2);
            if(s.art==Orbit)v=-radial*6;
            else if(Vector3.Dot(v,s.normal)<0)v=Vector3.Reflect(v,s.normal);
            var p=origin+v*after-Up*(4.9f*after*after);
            if(s.art==Orbit)p=origin+radial*(2.1f*f);
            var col=j%4==0?(s.art==Lance?gold:pearl):tint;
            arc.Line(p,p-v*(.019f+.012f*q),.016f+.017f*q,col*(f*1.55f),0);
            if(s.art==Spring)air.Fleck(p,eye.right*(.046f*f),eye.up*(.057f*f),pearl,f,true);
            if(j%3==0)arc.Glow(p,.37f+spread*.41f,col*(f*.51f),1,true);
        }
        Illuminate(origin,tint,5.21f*f);
    }

    void Star(Shot s)
    {
        if(!s.Ended)
        {
            float t=s.age/FallTime;
            float progress=t*(.28f+.72f*t);
            var p=Vector3.Lerp(s.start,s.at,progress);
            var dir=Quaternion.AngleAxis(t*113,Side(s.dir))*s.dir;
            Shape(p,dir,3,1.72f,1.56f,s.age,1);
            arc.Glow(p,4.72f,flame*.72f);
            Inscribe(s.at,5.3f-2.7f*t,violet,s.age,.94f,true);
            var x=Side(s.dir);var y=Vector3.Cross(s.dir,x);
            for(int i=0;i<195;i++)
            {
                float f=Repeat(Fraction(i)+t*2.73f,1);
                float a=i*2.4f+1.46f*f;
                float r=1.48f+.44f*Cos(i*19)+f*(2.48f*Sin(i*3));
                var q=p+(x*Sin(a)+y*Cos(a))*r-s.dir*(.27f+f*Min(15,33*progress+2));
                float glow=(1-f)*(.46f+.5f*Fraction(i*7));
                var col=Color.Lerp(gold,flame,Min(1,f*2));
                arc.Glow(q,1.14f+f*1.31f,col*(glow*.31f),1,true);
                if(i%3==0)arc.Line(q,q-s.dir*(1.37f+f*2.57f),.061f,(i%2==0?violet:gold)*glow,0);
            }
            Illuminate(p,flame,14f);
            return;
        }
        Eruption(s,true);
    }
    void Seal(Shot s)
    {
        if(s.Ended){Eruption(s,false);return;}
        float t=s.age;
        float size=SmoothStep(0,1,t*5);
        Inscribe(s.at,2.54f*size,flame,t,1,false);
        for(int i=0;i<71;i++)
        {
            float f=Repeat(Fraction(i)+t*.68f,1);
            var p=s.at+Circle(i*2.4f+t*.58f)*((2.14f+.31f*Sin(i*11))*size)+Up*(f*f*.87f);
            arc.Line(p,p+Up*.14f,.029f,gold*Sin(PI*f),0);
            arc.Glow(p,.49f,flame*(Sin(PI*f)*.47f),1,true);
        }
        arc.Glow(s.at+Up*.16f,.94f,flame*(1.14f+.51f*Sin(t*7)));
        Illuminate(s.at+Up*.61f,flame,4);
    }
    void Eruption(Shot s,bool star)
    {
        float t=s.After;
        float strength=star?1:.56f;
        float u=t/strength;
        var p=s.at+Up*.37f;
        float pulse=Exp(-u*4.28f),spread=1-Exp(-u*5.11f);
        Kick=Max(Kick,(star?1.67f:.72f)*Exp(-t*5.4f)*(.71f+.29f*Cos(t*62)));
        float r=(.36f+spread*7.21f)*strength;
        for(int j=0;j<=(star?100:65);j++)
        {
            float a=Tau*j/(star?100:65);
            var v=Circle(a);
            var q=p+v*(r+.12f*Sin(a*7));
            air.Band(j,q,q-v*(1.13f*strength),a*3,star?violet:flame,Clamp01(1-u*1.23f),5);
            if(u<1)arc.Glow(q,.82f,flame*(pulse*.62f),1,true);
        }
        float fade=1-SmoothStep(0,1,u*.51f);
        for(int i=0;i<(star?198:96);i++)
        {
            var v=Circle(2.4f*i);
            float q=Fraction(i);
            var velocity=v*(1.26f+q*9.77f)+Up*(3.37f+6.41f*Fraction(i*19));
            var at=p+(velocity*t-Up*(6.7f*t*t))*strength;
            if(i%16==0 && star)
            {
                Shape(at,velocity.normalized,3,(.07f+.12f*q)*fade,.129f*fade,i+t*4,fade);
            }
            else arc.Line(at,at-(velocity-Up*(13.4f*t))*.049f,.053f,(i%3==0?gold:flame)*fade,0);
            if(i%3!=1 || u>1.72f)continue;
            var puff=p+v*((.72f+q*3.37f)*strength*spread)+Up*((1+q*5.83f)*t);
            arc.Glow(puff,(1.09f+1.38f*spread)*strength,Color.Lerp(gold,flame,spread)*(fade*.175f),1,true);
        }
        arc.Glow(p,(5+4*spread)*strength,(flame+gold)*pulse);
        Illuminate(p,flame,(star?23:9)*Exp(-t*3.7f));
    }
    void Shower(Shot s)
    {
        float t=s.age;
        float fade=Clamp01((2.48f-t)*2.36f)*Clamp01(t*6);
        var basePoint=s.at;
        Inscribe(basePoint,RainRadius,water,-t,.52f*fade,false);
        for(int i=0;i<245;i++)
        {
            float u=Repeat(t*2.73f+Fraction(i),1);
            float a=2.4f*i;
            var p=basePoint+Circle(a)*(RainRadius*Sqrt(Fraction(19*i)))+Up*(8.23f*(1-u*u));
            float v=Sin(PI*u)*fade;
            var drop=Up*(.28f+u*.68f)-Vector3.right*.073f;
            arc.Line(p,p+drop,.018f,pearl*(v*.79f),.12f);
            if(i%6==0 && v>.051f)frost.Shard(p+drop*.61f,p,.031f*v,a,v);
            if(i%3==0)
            {
                var q=p;q.y=basePoint.y+.24f+.12f*Sin(t*9+a);
                arc.Glow(q,.99f,water*(fade*.34f),1.36f,true);
                arc.Glow(p,.11f,pearl*v);
            }
        }
        for(int j=0;j<34;j++)
        {
            var p=basePoint+Circle(j*2.4f+t*.37f)*(1.4f+2.4f*Fraction(j))+Up*(7.6f+Cos(j));
            arc.Glow(p,2.37f,water*(.39f*fade),1.38f,true);
        }
        Illuminate(basePoint+Up,water,3.87f*fade);
    }
    void Clap(Shot s)
    {
        var x=Side(s.dir);
        var y=Vector3.Cross(s.dir,x);
        float t=s.age,fade=1-SmoothStep(0,1,s.After/.36f);
        float reach=Min(t*34,WaveRange);
        for(int k=0;k<7;k++)
        {
            float phase=k*.96f;
            Vector3 last=default;
            for(int i=0;i<=48;i++)
            {
                float f=i/48f,a=(f-.5f)*1.47f;
                var dir=(s.dir*Cos(a)+x*Sin(a)+y*(.13f*Cos(phase+f*4))).normalized;
                var p=s.start+dir*reach*(1-.061f*k);
                air.Band(i,p,p-dir*1.82f,f*5+t,wind,fade*Sin(f*PI),k%2==0?4:5);
                if(i>0)arc.Line(last,p,.073f,pearl*(fade*Sin(f*PI)*.47f),.76f);
                last=p;
            }
        }
        Kick=Max(Kick,.87f*Exp(-11*t));
        Illuminate(s.at,wind,3.26f*fade);
    }
}
