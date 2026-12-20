using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

internal sealed partial class Abyss
{
    // A lens samples the opaque scene in screen space. Fire is integrated
    // in a closed world volume. Both pools grow only for overlapping casts.
    sealed class Pool
    {
        readonly List<(Transform root,Material mat)> objects=new();
        readonly string shader;
        readonly bool volume;
        int used;
        public Pool(string shader,bool volume=false){this.shader=shader;this.volume=volume;}
        public void Begin()=>used=0;
        public void End()
        {
            for(int i=used;i<objects.Count;i++)
                if(objects[i].root && objects[i].root.gameObject.activeSelf)objects[i].root.gameObject.SetActive(false);
        }
        public Material Draw(Vector3 position,Quaternion rotation,Vector3 span,Vector4 field)
        {
            if(used==objects.Count)
            {
                var box=GameObject.CreatePrimitive(volume?PrimitiveType.Cube:PrimitiveType.Quad);
                box.name=shader;
                var collider=box.GetComponent<Collider>();
                collider.enabled=false;Object.Destroy(collider);
                var renderer=box.GetComponent<Renderer>();
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var mat=new Material(Resources.Load<Shader>(shader));
                renderer.sharedMaterial=mat;
                objects.Add((box.transform,mat));
            }
            var (root,material)=objects[used++];
            if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
            root.SetPositionAndRotation(position,rotation);
            root.localScale=span;
            material.SetVector("_Span",span);
            material.SetVector("_Field",field);
            return material;
        }
    }
    readonly Pool lens=new("AbyssLens");
    readonly Pool flames=new("AbyssFire",true);
    readonly SpellMesh arcs,shale;
    readonly Rubble rubble=new();
    float light;
    static readonly Color Gold=new(1,.48f,.13f),Rose=new(1,.073f,.009f),
        Iris=new(.49f,.26f,1),Opal=new(.15f,.93f,.83f),Ice=new(.73f,.79f,1);
    void BeginFrame()
    {
        lens.Begin();flames.Begin();
        light=0;
        Shader.SetGlobalVector("_AbyssCast",Vector4.zero);
        Shader.SetGlobalVector("_AbyssRing",Vector4.zero);
    }
    void EndFrame()
    {
        lens.End();flames.End();
        arcs.Flush();shale.Flush();rubble.Flush();
    }
    void Glow(Vector3 p,float amount,Color color,float radius=0)
    {
        if(amount<=light)return;
        light=amount;
        Shader.SetGlobalVector("_AbyssCast",new Vector4(p.x,p.y,p.z,amount));
        Shader.SetGlobalColor("_AbyssTint",color);
        Shader.SetGlobalVector("_AbyssRing",new Vector4(p.x,p.y,p.z,radius));
    }
    static float Noise(int i)
    {
        uint h=unchecked((uint)i*0x85ebca6bu);
        h=unchecked((h^(h>>16))*0xc2b2ae35u);
        return (h>>8)*(1f/16777216f);
    }
    static Vector3 Radial(float angle)=>new(Cos(angle),0,Sin(angle));
    void Lens(Vector3 at,float width,float height,int kind,float strength,float age,float extra=0)
    {
        if(strength<.001f || width<.01f)return;
        if(kind==0)
        {
            // Draw on the near face of the shadow. Rubble inside the
            // horizon disappears, while nearer scenery can still occlude it.
            float distance=Vector3.Distance(at,eye.position);
            float scale=Max(.42f,1-width*.103f/Max(.1f,distance));
            at=Vector3.Lerp(eye.position,at,scale);
            width*=scale;height*=scale;
        }
        lens.Draw(at,eye.rotation,new Vector3(width,height,1),new Vector4(kind,strength,age,extra));
    }
    void Gather(int kind,float q,Ray ray,Vector3 feet,Vector3 tip)
    {
        float time=Time.time;
        var tint=kind switch {0=>Gold,1=>Iris,3=>Opal,_=>Rose};
        Glow(tip,q*2.1f,tint);
        arcs.Glow(tip,.29f*q,tint*(.8f+q));
        switch(kind)
        {
            case 0:
                var at=Seed(ray);
                float r=.33f*Ease(q);
                Lens(at,r*10,r*10,0,q,time);
                DrawIn(at,r,time,q,0,67);
                Glow(at,3*q,Gold);
                break;
            case 1:
                var target=Preview(ray);
                Canopy(target,q,-1,401,Ceiling(target),Hunt.Support(target,target.y));
                break;
            // Keep the sightline above the gathering crown. The released
            // front still erupts through its full height.
            case 2:Ring(feet,1.3f+1.34f*Ease(q),q*.46f,-1,17);break;
            case 3:
                var dir=Facing(ray);
                previewTide.Trace(feet,dir,preview:true);
                float reach=Min(2.38f,previewTide.Length);
                var center=previewTide.At(reach)+Up*.48f;
                Lens(center,5.2f*q,1.86f*q,2,q*.71f,time,-.18f);
                for(int j=0;j<70;j++)
                {
                    float u=Repeat(time*.6f+Noise(j),1);
                    if(!previewTide.Point(reach,(Noise(j+111)-.5f)*3.84f*q,out var root))continue;
                    var p=root+Up*(u*1.42f);
                    arcs.Line(p,p+Up*.21f,.027f,Opal*(q*Sin(PI*u)),.1f);
                }
                break;
            case 4:
                var spot=Preview(ray,true);
                int active=Fissure(spot,Facing(ray),previewVents);
                for(int j=0;j<5;j++)
                {
                    float power=Ease(q*2-j*.23f);
                    if(power<=0 || (active&(1<<j))==0)continue;
                    Seam(previewVents[j],power,j*73);
                }
                Glow(spot+Up*.31f,3.7f*q,Rose);
                break;
        }
        // Light crawls from the casting hand and leaves the target readable.
        for(int j=0;j<27;j++)
        {
            float u=Repeat(time*1.27f+Noise(j+503),1);
            var p=tip+Radial(time*4+j*2.4f)*(.41f*(1-u)*q)+Up*((Noise(j)-.5f)*(1-u));
            arcs.Line(p,Vector3.Lerp(p,tip,.23f),.022f,tint*(1.72f*q*Sin(PI*u)),.2f);
        }
    }
    void DrawIn(Vector3 at,float r,float time,float power,int seed,int count)
    {
        for(int j=0;j<count;j++)
        {
            int key=seed+j*37;
            float u=Repeat(Noise(key)+time*(.49f+.42f*Noise(key+2)),1);
            float angle=Noise(key+3)*6.28f+u*(1.33f+u*2.9f);
            float h=(Noise(key+4)-.5f)*2.1f;
            float orbit=1.46f+7.6f*(1-u)*(1-u);
            var dir=Radial(angle)+Up*(h+.16f*Cos(angle));
            var p=at+dir*(orbit*r);
            var v=(dir*2-Vector3.Cross(dir,Up)*orbit)*r*.065f;
            float energy=power*Sin(u*PI);
            if(j%4==0)shale.Shard(p,p+v*.4f,r*.055f*energy,angle,-energy);
            else arcs.Line(p,p+v,r*(.015f+.027f*u),Color.Lerp(Ice,Gold,u*1.35f)*energy*2,.11f);
        }
    }
    void Hole(CastState s,float t,float growth,float collapse)
    {
        float r=(.33f+.19f*Ease(s.travel/5)+.86f*growth)*(1-collapse);
        if(r>.01f)
        {
            Lens(s.at,r*10,r*10,0,1,Time.time,collapse);
            DrawIn(s.at,r,Time.time,1,s.seed,148);
            Glow(s.at,3+growth*6,Gold);
        }
        if(t<1.8f)return;
        float release=t-1.8f;
        float size=2.2f+release*31;
        Lens(s.at,size,size,3,Exp(-5.4f*release),release);
        arcs.Glow(s.at,size*.52f,Gold*(Exp(-12*release)*4));
    }
    void Canopy(Vector3 at,float charge,float age,int seed,float h,float landing)
    {
        float t=age-CrushTime;
        var floor=Ground(at);
        // The crush still spans the whole column. On an upper landing
        // the caster also needs to see its warning and impact at their feet.
        float raised=landing-floor.y;
        if(raised<.41f)raised=0;
        float drop=Pow(Clamp01((age-.26f)/.32f),2.8f);
        float fade=1-Ease(t/.27f);
        var cap=floor+Up*(h*(1-drop)+.15f);
        float r=CrushRadius*(.27f+.73f*Ease(charge));
        float strength=charge*fade;
        Glow(cap- Up*.36f,strength*(5+drop*9),Iris);
        // The lens opens into a broad hanging bowl. Its lower face travels
        // with the descending grit until the instant the pressure arrives.
        Lens(cap,r*3.3f,r*1.62f,1,strength,Time.time,drop);
        if(t<0)
        {
            var a=floor+Vector3.right*r+Up*.075f;
            for(int i=1;i<=128;i++)
            {
                float angle=i*(2*PI/128);
                var dir=Radial(angle);
                var b=Ground(floor+dir*r)+Up*(.075f+.021f*Sin(13*angle));
                float ripple=.57f+.27f*Sin(Time.time*4+angle*7)+.13f*Sin(angle*17-Time.time*6);
                arcs.Line(a,b,.147f,Iris*(charge*ripple));
                if(raised>0)
                {
                    float y=floor.y+raised+.078f;
                    arcs.Line(new(a.x,y,a.z),new(b.x,y,b.z),.131f,Iris*(charge*ripple));
                }
                a=b;
            }
        }
        if(t>=0)
        {
            Lens(floor+Up*(raised+.4f),11+t*16,3+t*5,3,Exp(-6*t),t);
            Glow(floor+Up*(raised+.6f),14*Exp(-6*t),Ice,CrushRadius);
        }
        for(int j=0;j<155;j++)
        {
            int key=j*37+seed;
            var dir=Radial(j*2.39996f);
            float radius=Sqrt(Noise(key+5));
            float u=Repeat(Noise(key)+Time.time*(.37f+Noise(key+1)*.3f),1);
            float y=h*(1-drop)*u;
            var p=floor+dir*(radius*r)+Up*(.075f+y);
            if(t<0)
            {
                float energy=Sin(u*PI)*charge;
                if(j%4==0)rubble.Add(p,.11f*energy,key,Time.time,false);
                else arcs.Line(p,p+Up*(.12f+ageOffset(age)*Noise(key+7)),.023f,
                    Color.Lerp(Iris,Ice,Noise(key+8))*(1.9f*energy),.15f);
            }
            else
            {
                var v=dir*(1.4f+Noise(key+2)*6.8f)+Up*(1.8f+Noise(key)*3.26f);
                p+=v*t-Up*(4.905f*t*t);
                if(p.y<floor.y)continue;
                rubble.Add(p,.033f+.124f*Noise(key+8),key,t,false);
                if(j%3==0)arcs.Glow(p,.38f+t,Ice*(.26f*Exp(-3*t)),1,true);
            }
        }
        static float ageOffset(float a)=>.38f+2.4f*Ease((a-.19f)*3.2f);
    }
    void Tide(CastState s)
    {
        float time=s.age,life=1-Ease((time-Max(.27f,s.tide.Length/20))/.37f);
        var axis=Vector3.Cross(Up,s.dir);
        var center=s.at+Up*2;
        Lens(center,11,8.7f,2,life,time,1);
        Glow(center,life*8,Opal);
        for(int i=0;i<274;i++)
        {
            int key=i*37+s.seed;
            float d=26*Noise(key);
            float t=time-d/20;
            if(t<0 || t>1.94f)continue;
            float x=(Noise(key+1)-.5f)*6.9f;
            float release=Max(0,time-1.43f);
            float launch=6.4f+Noise(key+5)*3.1f;
            float h=t*(launch-4.905f*t);
            if(h<=0)continue;
            if(!s.tide.Point(d,x,out var root))continue;
            var p=root+Up*(.06f+h)
                +s.dir*(t*3.24f+release*10)+axis*((Noise(key+4)-.5f)*1.8f*t);
            if(i%3==0)
            {
                float size=Noise(key+15);
                rubble.Add(p,(.031f+.158f*size*size)*Ease(h/.44f),key,t,true);
            }
            else
            {
                var velocity=Up*(launch-9.81f*t)+s.dir*(release>0?13:3.24f);
                arcs.Line(p,p-velocity*.11f,.042f,Opal*(1.45f*Sin(PI*t*4.905f/launch)),.08f);
            }
        }
    }

    void Ring(Vector3 at,float radius,float q,float age,int seed)
    {
        float rise=age<0?0:Ease(age/.39f);
        float fade=1-Ease((age-1.31f)/1.23f);
        float h=(.62f+2.67f*q+4.3f*rise);
        float diameter=2*(radius+1.12f+rise*1.67f);
        var fire=flames.Draw(at+Up*(h*.5f-.46f),Quaternion.identity,new(diameter,h,diameter),
            new Vector4(Time.time,q*fade,age,radius));
        fire.SetVector("_Flow",new Vector4(0,seed%39,rise,0));
        Glow(at+Up*.87f,(4+rise*11)*fade*q,new Color(1,.149f,.019f),radius);
        for(int i=0;i<304;i++)
        {
            int key=i*23+seed;
            float u=Repeat(Time.time*(.59f+.61f*Noise(key))+Noise(key+1),1);
            float angle=i*2.4f+.37f*Time.time+u*.44f;
            var dir=Radial(angle);
            float d=radius+(u-.5f)*2.4f*(.4f+rise)+Noise(key+5)-.5f;
            var p=at+dir*d+Up*(h*u*(.38f+.89f*Noise(key+6)));
            float near=Ease((Vector3.Dot(p-eye.position,eye.forward)-.41f)/2.28f);
            var v=(dir*(.15f+rise)+Up*1.38f+Vector3.Cross(dir,Up))*Lerp(.03f,.31f,Noise(key+7))*near;
            arcs.Line(p,p-v,(.017f+.041f*Noise(key+2))*near,Color.Lerp(Gold,Rose,u)*(q*fade*Sin(PI*u)*3),.12f);
        }
    }
    void Seam(Vector3 p,float scale,int seed)
    {
        arcs.Glow(p+Up*.17f,.82f*scale,Rose*(1.86f*scale),1.5f,true);
        for(int i=0;i<8;i++)
        {
            var dir=Radial(seed+i*2.4f);
            var a=p+Up*.063f;
            for(int j=0;j<4;j++)
            {
                var b=a+(dir+Radial(36*i+j*67)*.64f)*(.37f*scale);
                arcs.Line(a,b,.128f*scale*(1-j*.21f),Color.Lerp(Gold,Rose,j*.31f)*(scale*1.83f),.58f);
                a=b;
            }
        }
    }
    void Fuse(CastState s,float t)
    {
        float u=Clamp01(1+t/s.impact);
        var a=s.origin;
        for(int i=1;i<=26;i++)
        {
            float v=i*u/26;
            var b=Vector3.Lerp(s.origin,s.at,v)+Up*(v*(1-v)*5);
            arcs.Line(a,b,.04f+.17f*v,Color.Lerp(Rose,Gold,v)*2);
            a=b;
        }
        arcs.Glow(a,.56f,Gold*3);
        Glow(a,5,Rose);
    }
    void Erupt(Vector3 p,float t,int seed,float scale)
    {
        if(t<=0)
        {
            Seam(p,scale*Ease((t+.23f)/.23f),seed);
            return;
        }
        float height=scale*(.7f+8.3f*(1-Exp(-t*8)));
        float width=scale*(2.8f+Min(t,1)*2.2f);
        var volume=flames.Draw(p+Up*(height*.5f-.28f),Quaternion.identity,new(width,height,width),
            new Vector4(t,(1-Ease((t-.95f)/1.15f))*scale,t,width*.5f));
        volume.SetVector("_Flow",new Vector4(1,seed%39,scale,0));
        Glow(p+Up*(.98f+t),17*scale*Exp(-2*t),new Color(1,.19f,.03f));
        for(int i=0;i<116;i++)
        {
            int key=seed+i*43;
            float a=t-Noise(key)*.25f;
            if(a<0)continue;
            var dir=Radial(i*2.39996f);
            var v=Up*(4+Noise(key+1)*7.2f)+dir*(.54f+4.52f*Noise(key+2));
            var at=p+(v*a-Up*(5.6f*a*a))*scale;
            if(at.y<p.y)continue;
            float r=(.04f+.135f*Noise(key+4))*scale;
            var trail=(v-Up*(a*11.2f))*.057f;
            float hot=1-Ease((a-.34f)/1.64f);
            if(i%4==0)
            {
                shale.Shard(at-dir*r,at+dir*r,r,key+a*4,hot);
                arcs.Glow(at,r*3,Rose*hot);
            }
            arcs.Line(at,at-trail,r*.54f,Color.Lerp(Rose,Gold,Noise(key+3))*(3.4f*hot),.08f);
        }
    }
}
