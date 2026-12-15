using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class TempestArt
{
    public static Vector3 Vane(Vector3 dir,float t)
    {
        var x=Right(dir);
        return Wheel(x,Vector3.Cross(dir,x),t*13);
    }

    // Curved blades twist out from the low-pressure core. The leading edge
    // is fine and reflective, the body rolls away into translucent vapor.
    void Blades(Vector3 p,Vector3 dir,float t,float size,float power)
    {
        var x=Vane(dir,t);var y=Vector3.Cross(dir,x);
        for(int j=0;j<3;j++)
        {
            Vector3 last=default;
            for(int i=0;i<=44;i++)
            {
                float u=i/44f;
                float a=j*Tau/3+u*1.68f-u*u*2.84f;
                var r=Wheel(x,y,a);
                var tangent=Vector3.Cross(dir,r);
                float w=Pow(Sin(u*PI*.9999f),.72f);
                var edge=p+size*(r*(.07f+u*1.39f)-dir*(u*u*1.24f));
                var tail=edge-(tangent*.59f+dir*.71f-r*.17f)*(size*w);
                skin.Band(i,edge,tail,u*4.8f+j,Silver,power);
                if(i>0)
                {
                    light.Line(last,edge,(.017f+.079f*w)*size,Silver*(1.26f*power),.9f);
                    light.Line(last,edge,(.017f+.23f*w)*size,Jade*(.51f*power));
                }
                last=edge;
            }
            Star(last,size*.24f,Silver*power);
        }
        light.Glow(p,size*1.43f,Jade*(.72f*power));
        Star(p,size*.48f,Silver*power);
    }

    public void Gale(Vector3 start,Vector3 tip,Vector3 dir,float distance,Vector3 at,
        Vector3 normal,float t,float after,bool hit,int seed)
    {
        var x=Right(dir);var y=Vector3.Cross(dir,x);
        Vector3 Path(float d)=>start+dir*d+(tip-start)*(1-SmoothStep(0,1,d/Min(4,Max(distance,.25f))));
        float span=SmoothStep(.32f,1,distance*.31f);
        if(after<.12f)Blades(Path(distance),dir,t,span,1-after/.12f);
        float length=Min(distance,12);
        if(length>.05f && after<.56f)
        for(int j=0;j<7;j++)
        {
            float phase=j*Tau/7;
            Vector3 last=default;
            for(int i=0;i<=56;i++)
            {
                float u=i/56f;
                float d=distance-u*length;
                float age=after+(distance-d)/39;
                float fade=1-SmoothStep(0,1,age/.56f);
                var r=Wheel(x,y,phase+u*9.7f+t*8.6f);
                float radius=(.51f+.59f*u+.21f*Sin(u*9+phase)+age)*SmoothStep(.18f,1,d*.47f);
                var point=Path(d)+r*radius;
                var tangent=Vector3.Cross(dir,r);
                float width=Sin(PI*u)*SmoothStep(0,1,length*.37f);
                skin.Band(i,point,point-(r*.32f+tangent*.68f+dir*.41f)*width,
                    u*7+j+t*3,j%2==0?Jade:Silver,fade*width*.7f);
                if(i>0)light.Line(last,point,.041f*width,Jade*fade*width);
                last=point;
            }
        }
        if(!hit)return;
        var side=Vane(dir,t-after);
        var cross=Vector3.Cross(dir,side);
        float force=1-SmoothStep(0,1,after/.63f);
        float radiusHit=Min(1,Vector3.Distance(at,eye.position)*.28f)*(1-Exp(-after*13));
        Star(at+normal*.11f,1.61f,Silver*Exp(-after*12));
        for(int j=0;j<4;j++)
        {
            float roll=j*PI*.5f;
            var axis=Wheel(side,cross,roll);
            Vector3 last=default;
            for(int i=0;i<=40;i++)
            {
                float u=i/40f;
                float a=u*3.63f;
                var r=(axis*Cos(a)+Vector3.Cross(dir,axis)*Sin(a))*(.41f+u*2.91f);
                var point=at+(r+normal*(.26f+u*u))*radiusHit;
                float w=Sin(u*PI);
                skin.Band(i,point,point-(r*.34f+dir*.71f)*(w*radiusHit),u*5,Silver,force);
                if(i>0)light.Line(last,point,.13f*w,Jade*force);
                last=point;
            }
        }
        for(int i=0;i<94;i++)
        {
            int k=seed+i*23;
            var velocity=side*((Salt(k)-.5f)*31)+cross*((Salt(k+3)-.5f)*8)+normal*5;
            var point=at+velocity*(after/(1+after*1.74f));
            float w=.04f*force;
            if(i%4==0)skin.Fleck(point,eye.right*w*1.61f,eye.up*w,Fog,force,false);
            else light.Line(point,point-velocity*.056f*force,w,Silver*force,0);
        }
    }

    public void Echo(Vector3 tip,Vector3[] marks,int count,Vector3 focus,float t,bool hit,float delay,int seed)
    {
        float fade=1-SmoothStep(0,1,(t-.04f)/.42f);
        var from=tip;
        for(int j=0;j<count && fade>0;j++)
        {
            var end=marks[j];
            float length=Vector3.Distance(from,end);
            var dir=(end-from).normalized;
            var x=Right(dir);var y=Vector3.Cross(dir,x);
            int n=Clamp(CeilToInt(length/.24f),4,210);
            for(int h=0;h<3;h++)
            {
                Vector3 last=from;
                for(int i=1;i<=n;i++)
                {
                    float u=i/(float)n;
                    float a=h*Tau/3+u*length*1.47f-t*12;
                    float amp=(.17f+.24f*Sin(t*19+u*length*2.9f))*Sin(u*PI);
                    var at=Vector3.Lerp(from,end,u)+Wheel(x,y,a)*amp;
                    light.Line(last,at,h==0?.083f:.058f,(h==0?Ivory:Brass)*fade);
                    last=at;
                }
            }
            int rings=Clamp(CeilToInt(length*.49f),1,21);
            for(int b=0;b<rings;b++)
            {
                float u=(b+.49f+t)/rings;
                float size=(.19f+.44f*Sin(PI*u)+t*.76f)*Min(1,length*.64f);
                Ring(Vector3.Lerp(from,end,u),x,y,size,.24f,Brass,fade*.85f,b+t*4);
            }
            Star(end-dir*.15f,1.17f,Ivory*fade);
            if(j<count-1)Ring(end-dir*.17f,x,y,.22f+t*4,.32f,Ivory,fade,t*4);
            from=end;
        }
        if(!hit)return;
        float age=t-delay;
        float energy=age<0?1:1-SmoothStep(0,1,age/.76f);
        float radius=age<0?.22f-age*5.7f:.22f+4.67f*(1-Exp(-age*5));
        for(int j=0;j<4;j++)
        {
            var x=Wheel(Vector3.right,Vector3.forward,j*PI*.25f+t*3);
            Ring(focus,x,Vector3.up,radius*(1-j*.044f),.34f,j==0?Ivory:Brass,energy,t*5+j);
        }
        if(age<0)return;
        Star(focus,2.57f,Ivory*(1.9f*Exp(-age*9)));
        for(int i=0;i<81;i++)
        {
            int k=seed+i*7;
            var r=Jitter(k).normalized;
            var p=focus+r*radius*(.52f+Salt(k+4)*.61f);
            light.Line(p,p-r*.54f*energy,.063f*energy,Brass*energy,.06f);
            if(i%4==0)light.Glow(p,.47f*energy,Ivory*energy*.56f);
        }
    }

    public void Spire(Vector3 basePoint,float t,float force,int seed)
    {
        if(force<=.001f){HideSpire();return;}
        funnel.gameObject.SetActive(true);
        float height=15*force;
        var span=new Vector3(12.8f*force,height,12.8f*force);
        funnel.localScale=span;
        funnel.position=basePoint+Vector3.up*(height*.495f);
        cloud.SetVector("_Span",span);
        cloud.SetVector("_Spin",new Vector4(t,force,Salt(seed)*27,0));
        // Positions match the centreline and pressure trough in TempestSpire.
        Vector3 Axis(float v)=>basePoint+new Vector3(v*1.64f*Sin(t*1.42f+v*6),v*15,
            v*1.28f*Cos(t*1.83f+v*4))*force;
        float Width(float v)=>.51f+1.73f*v+2.34f*v*v*v;
        var up=Vector3.up;
        for(int j=0;j<27;j++)
        {
            int id=seed+43*j;
            float phase=Repeat(t*.29f+j*.618f,1);
            float speed=4.7f+Salt(id)*5;
            float start=t*speed+j*2.4f;
            Vector3 last=default;
            for(int i=0;i<=38;i++)
            {
                float u=i/38f;
                float v=phase*.86f+.13f*u;
                float a=start+u*5.76f;
                var r=Wheel(Vector3.right,Vector3.forward,a);
                float radius=Width(v)+.11f+.74f*Salt(id+6)+.18f*Sin(a*4-t*6);
                var at=Axis(v)+r*(radius*force);
                float taper=Sin(PI*u)*Sin(PI*phase)*force;
                var inner=at-(up*.89f+r*.71f)*taper;
                skin.Band(i,at,inner,u*7+t*3+j,j%5==0?Jade:Fog,taper*.62f);
                if(j%3==0 && i>0)light.Line(last,at,.067f*taper,Silver*(taper*.32f));
                last=at;
            }
        }
        for(int j=0;j<234;j++)
        {
            int k=seed+j*31;
            float life=Repeat(t*(.21f+.38f*Salt(k))+j*.618f,1);
            float v=life*life*.85f;
            float a=j*2.4f+t*(4+4.65f*Salt(k+7));
            var r=Wheel(Vector3.right,Vector3.forward,a);
            var tangent=Vector3.Cross(r,up);
            float radius=Width(v)+Salt(k+1)*1.64f+2.74f*Exp(-life*11);
            var at=Axis(v)+r*(radius*force);
            float size=force*Sin(life*PI)*(.031f+.117f*Salt(k+9));
            var spin=Wheel(eye.right,eye.up,a*2.3f);
            var edge=Vector3.Cross(spin,eye.forward);
            var tint=j%6==0?new Color(.39f,.22f,.067f):new Color(.065f,.075f,.081f);
            skin.Fleck(at,spin*size,edge*size*.63f,tint,force,false);
            if(j%4==0)light.Line(at,at-tangent*size*6,size*.43f,Fog*.72f,.01f);
        }
    }
}
