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
                float a=j*Tau/3+u*1.1f-u*u*2.72f;
                var r=Wheel(x,y,a);
                var tangent=Vector3.Cross(dir,r);
                float w=Pow(Sin(u*PI*.9999f),.72f);
                var edge=p+size*(r*(.07f+u*1.47f)-dir*(u*u*.98f));
                var tail=edge-(tangent*.86f+dir*.76f-r*.31f)*(size*w);
                skin.Band(i,edge,tail,u*4.8f+j,Color.Lerp(Jade,Silver,u),power);
                if(i>0)
                {
                    light.Line(last,edge,(.012f+.091f*w)*size,Silver*(1.08f*power),.84f);
                    light.Line(last,edge,(.012f+.21f*w)*size,Jade*(.41f*power));
                }
                last=edge;
            }
            for(int k=0;k<21;k++)
            {
                float v=Repeat(t*3+k*.618f,1);
                var radial=Wheel(x,y,j*Tau/3-1.62f-v*.96f);
                var at=last+size*v*(radial*.42f-Vector3.Cross(dir,radial)*.83f-dir*.39f);
                var trail=Vector3.Cross(dir,radial)*(.16f*size);
                light.Line(at,at+trail,.021f*size,Silver*((1-v)*power),0);
            }
        }
        light.Glow(p,size*1.21f,Jade*(.53f*power),1,true);
        Star(p,size*.32f,Silver*power);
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
        for(int j=0;j<5;j++)
        {
            float phase=j*Tau/5;
            Vector3 last=default;
            for(int i=0;i<=56;i++)
            {
                float u=i/56f;
                float d=distance-u*length;
                float age=after+(distance-d)/39;
                float fade=1-SmoothStep(0,1,age/.56f);
                var r=Wheel(x,y,phase+u*7.4f+t*8.6f);
                float radius=(.62f-.31f*u+.19f*Sin(u*8+phase)+age)*SmoothStep(.14f,1,d*.41f);
                var point=Path(d)+r*radius;
                var tangent=Vector3.Cross(dir,r);
                float width=Sin(PI*u)*SmoothStep(0,1,length*.37f);
                skin.Band(i,point,point-(r*.26f+tangent*.53f+dir*.68f)*width,
                    u*7+j+t*3,j%2==0?Jade:Fog,fade*width*.54f);
                if(i>0)light.Line(last,point,.044f*width,Jade*fade*width*.54f);
                if(i%3==0)
                {
                    var speck=point+r*(.15f+.59f*Salt(seed+i*43+j));
                    float w=.045f*width*fade;
                    skin.Fleck(speck,tangent*w*2,eye.up*w,new Color(.27f,.17f,.06f),fade,false);
                    light.Line(speck,speck-dir*(.36f*width)-tangent*.17f,.021f*width,Silver*fade*.55f,0);
                }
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
            for(int h=0;h<2;h++)
            {
                Vector3 last=from;
                for(int i=1;i<=n;i++)
                {
                    float u=i/(float)n;
                    float a=h*Tau/3+u*length*1.47f-t*12;
                    float amp=(.089f+.13f*Sin(t*19+u*length*2.9f))*Sin(u*PI);
                    var at=Vector3.Lerp(from,end,u)+Wheel(x,y,a)*amp;
                    light.Line(last,at,h==0?.071f:.043f,(h==0?Ivory:Brass)*fade*.74f);
                    last=at;
                }
            }
            int rings=Clamp(CeilToInt(length*.42f),1,18);
            for(int b=0;b<rings;b++)
            {
                float u=(b+.49f+t)/rings;
                float size=(.11f+.37f*u+t*.59f)*Min(1,length*.64f);
                Ring(Vector3.Lerp(from,end,u),x,y,size,.13f,Brass,fade*.67f,b+t*4);
            }
            Star(end-dir*.15f,.64f,Ivory*fade);
            if(j<count-1)Ring(end-dir*.17f,x,y,.22f+t*4,.32f,Ivory,fade,t*4);
            from=end;
        }
        if(!hit)return;
        float age=t-delay;
        float energy=age<0?1:1-SmoothStep(0,1,age/.76f);
        float radius=age<0?.22f-age*5.7f:.22f+4.67f*(1-Exp(-age*5));
        var normal=(eye.position-focus).normalized;
        var across=Right(normal);
        var vertical=Vector3.Cross(normal,across);
        // A single pressure front folds the scene, then a pair of weaker
        // echoes follows it through the dust. Keep the struck target visible.
        for(int j=0;j<3;j++)
        {
            float gain=energy*(1-.26f*j);
            float span=radius*(1-.16f*j);
            for(int h=0;h<=96;h++)
            {
                float a=h*Tau/96;
                float vibration=.058f*Sin(a*9+t*17)+.022f*Sin(a*25-t*23);
                var r=Wheel(across,vertical,a);
                var rim=focus+r*span*(1+vibration);
                var inner=focus+(r*.59f+normal*.67f)*span;
                skin.Band(h,rim,inner,a*1.57f+t*4,j==0?Brass:Ivory,gain,5);
            }
        }
        if(age<0)return;
        Star(focus,2.27f,Ivory*(1.43f*Exp(-age*11)));
        for(int i=0;i<172;i++)
        {
            int k=seed+i*7;
            var r=Jitter(k).normalized;
            var p=focus+r*radius*(.52f+Salt(k+4)*.66f)-Vector3.up*(age*age*4);
            if(i%3==0)
            {
                var w=.067f*energy;
                skin.Fleck(p,r*w*1.72f,eye.up*w,new Color(.27f,.136f,.054f),energy,false);
            }
            else light.Line(p,p-r*.79f*energy,.061f*energy,Brass*energy,.06f);
            if(i%6==0)light.Glow(p,.92f*energy,Ivory*energy*.33f,1.42f,true);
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
