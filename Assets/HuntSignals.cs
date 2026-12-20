using UnityEngine;
using static UnityEngine.Mathf;
using static HuntingArt;

// All members of a species draw into these same reusable world-space
// batches. The strike geometry also sets the boundaries of each warning.
internal sealed partial class HuntSignals
{
    readonly SpellMesh fire,ice,thorn,veil,glass;
    static readonly Color pollen=new(.87f,.66f,.048f),sap=new(1,.298f,.063f),
        rime=new(.146f,.59f,1.18f),sun=new(1,.48f,.092f),flare=new(1,.86f,.59f);
    static readonly Vector3 up=Vector3.up;
    internal HuntSignals(Transform eye)
    {
        fire=new("Arc",eye);
        ice=new("Rime",eye);
        thorn=new("Briar",eye);
        veil=new("Canticle",eye);
        glass=new("BlownGlass",eye);
    }
    internal void Flush()
    {
        fire.Flush();ice.Flush();thorn.Flush();veil.Flush();glass.Flush();
    }
    internal void Lantern(Hunt.Mob m)
    {
        var p=m.regalia.transform.TransformPoint(.049f,-.39f,.051f);
        float active=Clamp01(m.call/Hunt.Mob.CallTime);
        fire.Glow(p,.47f+.63f*active,sun*(.42f+.093f*Sin(9*Time.time+m.Id)+.73f*active));
        if(active<=0)return;
        Arc(m.root.position,Vector3.forward,180,Lerp(3.67f,.46f,active),sun*(.57f*active),.075f,29,true);
        for(int j=0;j<11;j++)
        {
            var d=Ray(j*137.51f+active*180);
            var q=p+(up+d*.49f)*((1-active)*(1+.67f*Grain(9*j)));
            fire.Line(q,q+up*.11f,.037f,flare*active,.17f);
            fire.Glow(q,.21f,sun*active);
        }
    }
    internal void Answer(Hunt.Mob m)
    {
        float t=1-m.answer/Hunt.Mob.CallTime;
        if(t<.17f)return;
        float glow=Sin(PI*InverseLerp(.17f,1,t));
        var p=m.head.TransformPoint(0,.04f,.107f);
        fire.Glow(p,.48f,sun*(.39f*glow));
        for(int j=0;j<6;j++)
        {
            var q=p+Ray(60*j+t*140)*(.16f+.17f*t)+up*((t-.24f)*(.42f+.38f*Grain(j)));
            fire.Line(q,q+up*.071f,.037f,flare*glow,.17f);
            fire.Glow(q,.15f,sun*glow);
        }
    }
    static Vector3 Land(Vector3 p)
    {
        float ground=Marches.Height(p.x,p.z)+Marches.WaterDepth(p.x,p.z);
        if(Hunt.InYard(p))ground=Hunt.Surface(p,p.y);
        else if(Hunt.LayeredRegion(p))ground=Max(ground,Hunt.Surface(p,p.y));
        p.y=ground+.089f;
        return p;
    }
    static Vector3 Ray(float degrees)
    {
        float a=degrees*Deg2Rad;
        return new(Sin(a),0,Cos(a));
    }
    static Vector3 Turn(Vector3 v,float degrees)
    {
        var c=Ray(degrees);
        return new(v.x*c.z+v.z*c.x,0,v.z*c.z-v.x*c.x);
    }
    static float Grain(int k)=>Repeat(Sin(31.177f*k+13.197f)*3411.179f,1);
    // Billboard halos disappear at the ground plane. Conform the small
    // pools of reflected light to the same surface as the aiming rings.
    void Light(Vector3 p,float radius,Color c)
    {
        Vector3 At(float x,float z)=>Land(p+new Vector3(x*radius,0,z*radius));
        int n=radius>1?4:2;
        for(int k=0;k<n;k++)
        {
            float v0=2f*k/n-1,v1=2f*(k+1)/n-1;
            var a=At(-1,v0);var b=At(-1,v1);
            for(int j=0;j<n;j++)
            {
                float u0=2f*j/n-1,u1=2f*(j+1)/n-1;
                var d=At(u1,v0);var e=At(u1,v1);
                fire.Patch(a,d,b,e,c,u0,u1,v0,v1,1);
                a=d;b=e;
            }
        }
    }
    // Keep the ground marks visible at changes of grade and along the
    // waterline without leaving a permanent mark on a moving creature.
    void Arc(Vector3 center,Vector3 direction,float half,float radius,Color c,float width,
             int count,bool broken=false)
    {
        Vector3 last=Land(center+Turn(direction,-half)*radius);
        for(int j=1;j<=count;j++)
        {
            var p=Land(center+Turn(direction,half*(2f*j/count-1))*radius);
            if(!broken || j%4!=0)fire.Line(last,p,width,c);
            last=p;
        }
    }
    void Rail(Vector3 a,Vector3 b,float width,Color c,bool broken=false)
    {
        var last=Land(a);
        int n=Max(2,CeilToInt((b-a).magnitude*1.5f));
        for(int j=1;j<=n;j++)
        {
            var p=Land(Vector3.Lerp(a,b,(float)j/n));
            if(!broken || (j&3)!=0)fire.Line(last,p,width,c);
            last=p;
        }
    }
    internal void Draw(Hunt.Mob m)
    {
        var art=m.art;
        float t=m.windup>0?0:m.strikePhase;
        float charge=m.windup>0?m.tell:1;
        float brightness=.31f+.59f*charge;
        // A short glint marks the instant the creature stops leading the
        // player. Leave the warning on the ground until the strike arrives.
        if(!art.Ring && charge>=HuntingArt.Commit)
            brightness+=.57f*(1-SmoothStep(0,1,(charge-HuntingArt.Commit)/.22f));
        var p=m.head.TransformPoint(new Vector3(0,0,.27f));
        if(art.form==Form.Blackfeather && m.quill)p=m.quill.transform.TransformPoint(.014f,-.076f,-.242f);
        if(art.Live && m.windup>0)
        {
            Color c=art.form switch
            {
                Form.Mortar=>pollen,Form.Furrow=>sap,Form.Surge=>spray,Form.Iris=>iris,Form.Undertide=>salt,
                Form.Whirlpool=>spray,Form.Refrain=>amber,Form.Glassburst=>Celadon,
                Form.Growth=>seed,Form.Scales=>citrine,
                Form.Avalanche or Form.Breath or Form.Crownfall or Form.Snowslide or Form.Arpeggio=>rime,_=>sun
            };
            fire.Glow(p,.46f+.58f*charge,c*(.35f+.4f*charge));
        }
        switch(art.form)
        {
            case Form.Stars: case Form.Mortar: Rain(art,t,brightness,charge);break;
            case Form.Furrow: Furrow(art,t,brightness);break;
            case Form.Fangs: Fangs(art,t,brightness);break;
            case Form.Knell: Knell(art,t,brightness);break;
            case Form.Breath: Breath(art,t,brightness,m);break;
            case Form.Avalanche: case Form.Nova: Tide(art,t,brightness);break;
            case Form.Meridian: Sweep(art,t,brightness,p);break;
            case Form.Surge: Surge(art,t,brightness,m);break;
            case Form.Iris: Eye(art,t,brightness,m);break;
            case Form.Undertide: Undertide(art,t,brightness);break;
            case Form.Crownfall: Crownfall(art,t,brightness);break;
            case Form.Snowslide: Snowslide(art,t,brightness);break;
            case Form.Refrain: Refrain(art,t,brightness);break;
            case Form.Whirlpool: Whirlpool(art,t,brightness);break;
            case Form.Arpeggio: Arpeggio(art,t,brightness);break;
            case Form.Glassburst: Glassburst(m,t,brightness,charge);break;
            case Form.Growth: RaiseAsh(art,t,brightness,charge);break;
            case Form.Scales: Balance(art,t,brightness,charge);break;
            case Form.Blackfeather: InkVolley(art,t,brightness,charge,p);break;
            case Form.None when m.Legacy==Hunt.Rook: Counterstroke(m.cleaver,t,charge);break;
        }
    }

    // Chipped facets. These fragments are drawn in the same batch
    // as the root spell but use the mineral surface in the shader.
    void Splinter(Vector3 p,Vector3 d,float radius,int seed,bool glass)
    {
        var n=d.normalized;
        var u=Vector3.Cross(n,Abs(n.y)>.91f?Vector3.forward:up).normalized;
        var v=Vector3.Cross(n,u);
        Vector3 Edge(int i,bool shoulder)
        {
            float a=i*PI*.4f+seed*2.4f;
            float width=radius*(.88f+.17f*Sin(11*a))*(shoulder?.77f:1);
            float h=glass?.36f:shoulder?.78f:.17f;
            if(shoulder)a+=.38f;
            return p+(u*Cos(a)+v*Sin(a)*.77f)*width+d*(h+.12f*Cos(3*a));
        }
        var tint=glass?new Color(.019f,.012f,.023f,1):new Color(.138f,.125f,.113f,.54f);
        var tip=p+d+u*(radius*(glass?.18f:.54f)*Cos(seed*7));
        var a=Edge(0,false);
        var c=glass?a:Edge(0,true);
        float cut=glass?.42f:.17f;
        for(int j=1;j<=5;j++)
        {
            var b=Edge(j,false);
            var e=glass?b:Edge(j,true);
            float field=1+Grain(11*seed+j);
            thorn.Patch(p,p,a,b,tint,0,1,0,cut,field);
            if(!glass)thorn.Patch(a,b,c,e,tint,0,1,cut,.78f,field);
            thorn.Patch(c,e,tip,tip,tint,0,1,glass?cut:.78f,1,field);
            a=b;c=e;
        }
    }
    void Knell(HuntingArt art,float t,float glow)
    {
        if(t<.35f)
        {
            Arc(art.at,art.heading,180,art.reach,sun*(glow*.76f),.096f,128,true);
            float radius=Lerp(5.6f,.73f,(glow-.3f)*.85f+t*1.31f);
            Arc(art.at,art.heading,180,radius,sun*glow,.14f,48,true);
            for(int j=0;j<16;j++)
            {
                var a=Ray(22.5f*j);
                Rail(art.at+a*radius,art.at+a*(radius+1.3f),.061f,sun*glow);
            }
            return;
        }
        float front=art.Front(t);
        float fade=SmoothStep(0,1,front*.74f)*(1-SmoothStep(0,1,InverseLerp(.91f,1,t)));
        Arc(art.at,art.heading,180,front,sun*fade,.17f,112);
        for(int j=0;j<83;j++)
        {
            var d=Ray(j*360f/83+1.4f*Sin(13*j));
            var p=Land(art.at+d*(front+.24f*Cos(j*8)));
            float r=Grain(9*j),h=fade*(.41f+.77f*r);
            var tan=Vector3.Cross(up,d);
            Splinter(p-up*.28f,(up+d*.39f+tan*.28f*Sin(j))*h,.28f*h,j,false);
            fire.Glow(p+up*.49f,.84f,sun*(.38f*fade),1,true);
            fire.Line(p,p+up*h,.094f,flare*(.47f*fade),.05f);
            var debris=p-d*(.17f+.96f*r)+up*(1.64f*h);
            Splinter(debris,(d+tan*Sin(j))*(.137f*h),.087f*h,j+13,false);
        }
    }
    void Fangs(HuntingArt art,float t,float glow)
    {
        float front=art.Front(t);
        for(int i=0;i<art.Lanes;i++)
        {
            var d=art.Lane(i);
            var side=Vector3.Cross(up,d);
            if(t<art.SweepEnd)
            {
                var end=art.at+d*art.reach;
                for(int s=-1;s<=1;s+=2)
                {
                    var offset=side*(art.LaneWidth*s);
                    Rail(art.at+offset+d*front,end+offset,.073f,sap*glow,true);
                }
            }
            if(t<art.SweepStart)continue;
            float fade=1-SmoothStep(0,1,InverseLerp(art.SweepEnd,1,t));
            for(int j=0;j<16;j++)
            {
                float r=Grain(31*j+i);
                Vector3 at=art.at+d*(front-.82f*r)+side*(.67f*Sin(2.4f*j));
                var p=Land(at)+up*(.14f+1.17f*Grain(8*j));
                float length=(1.12f-.68f*r)*fade;
                var blade=(d+side*(.11f*Sin(j))+up*(.23f*Cos(13*j)))*length;
                Splinter(p,blade,.136f*length,j,true);
                fire.Line(p,p-d*(length*1.61f),.118f,sap*(.73f*fade),.07f);
                fire.Glow(p,.35f,sap*fade);
                if((j&3)==0)fire.Glow(p-d,.93f,sap*(.32f*fade),1,true);
            }
        }
    }
    // The swamp brood coughs up arcing orbs. The Keeper writes the same
    // warning as a constellation and calls its stars down from above.
    void Rain(HuntingArt art,float t,float glow,float charge)
    {
        bool bog=art.form==Form.Mortar;
        float phase=t/art.ContactTime;
        float blast=InverseLerp(art.ContactTime,1,t);
        Color hue=bog?pollen:sun,core=bog?new(.66f,1,.12f):flare;
        Vector3 center=Land(art.aim);
        for(int j=0;j<art.Targets;j++)
        {
            var mark=Land(art.Target(j));
            var tint=hue*(glow*(1-blast));
            var turn=Ray(12*j+22+42*Min(charge,HuntingArt.Commit)+phase*43);
            float radius=art.Radius;
            Arc(mark,turn,180,radius,tint,.091f,28);
            if(phase<1)
            {
                Arc(mark,turn,180,(.27f+.63f*(1-phase))*radius,tint*.72f,.062f,24,true);
                if(j>0 && !bog)Rail(center,mark,.036f,tint*.48f);
                for(int k=0;k<4;k++)
                {
                    var axis=Turn(turn,k*90);
                    var a=Land(mark+axis*(radius*.77f));
                    var b=Land(mark+axis*(radius*1.14f));
                    fire.Line(a,b,.096f,tint);
                    fire.Glow(b,.21f,tint);
                }
                Light(mark,radius*.97f,tint*.55f);
                if(t<=0)continue;
                Vector3 Path(float u)
                {
                    if(!bog)return mark+(up*18+art.heading*4.7f)*(1-u*u);
                    return Vector3.Lerp(art.launch,mark,u)+up*(13*u*(1-u));
                }
                var orb=Path(phase);
                fire.Glow(orb,bog?.83f:.68f,hue*1.75f);
                fire.Glow(orb,.42f,core*3.8f);
                for(int k=0;k<10;k++)
                {
                    float u=phase-k*.022f;
                    if(u<=0)break;
                    float f=1-k*.098f;
                    var a=Path(u);var b=Path(Max(0,u-.023f));
                    fire.Line(a,b,.23f*f,core*(f*f),.92f);
                    fire.Glow(b,.74f*f,hue*(.33f*f),1,true);
                    var chip=b+Ray(k*137+t*683)*(.37f*f);
                    fire.Glow(chip,.12f*f,core*f);
                }
            }
            else
            {
                float power=1-blast;
                Arc(mark,turn,180,radius*Sqrt(blast),core*power,.19f,32);
                fire.Glow(mark+up*.19f,2.9f*power,hue*1.4f);
                for(int k=0;k<21;k++)
                {
                    var axis=Ray(k*137.51f);
                    float crest=.52f+.48f*Sin(k*5);
                    Vector3 offset=axis*(radius*blast*(.61f+.67f*(1-crest)))+
                        up*((bog?5:7)*blast*power*crest);
                    var p=mark+offset;
                    fire.Line(p,p+offset.normalized*(.21f*power),.082f,hue*power,.09f);
                    fire.Glow(p,.11f+.13f*power,core*power);
                    if((k&1)==0)fire.Glow(p,.51f+.67f*blast,hue*(.51f*power),1,true);
                }
            }
        }
    }

    // A twisting, tapered six-sided thorn, with one hooked barb.
    void Thorn(Vector3 a,Vector3 axis,float h,float r,float turn,bool barb)
    {
        Vector3 b=a+up*(.42f*h)-axis*(.08f*h);
        Vector3 c=b+(up*.36f+axis*.09f)*h;
        Vector3 tip=c+(up*.22f+axis*.27f)*h;
        Vector3 x=Ray(turn)*r,y=Ray(turn+90)*r;
        Vector3 Base(float u)=>a+x*Cos(u)+y*Sin(u);
        Vector3 Stem(float u)=>b+(x*Cos(u+.46f)+y*Sin(u+.46f))*.69f;
        Vector3 Neck(float u)=>c+(x*Cos(u+.97f)+y*Sin(u+.97f))*.38f;
        for(int i=0;i<6;i++)
        {
            float u=i*PI/3,v=(i+1)*PI/3;
            var tint=new Color(.109f,.046f,.021f,.56f);
            thorn.Patch(Base(u),Base(v),Stem(u),Stem(v),tint,u,v,0,.42f,0);
            thorn.Patch(Stem(u),Stem(v),Neck(u),Neck(v),tint,u,v,.42f,.78f,0);
            thorn.Patch(Neck(u),Neck(v),tip,tip,tint,u,v,.78f,1,0);
        }
        fire.Glow(tip,.19f,sap*Min(h*.41f,.52f));
        if(barb)Thorn(Vector3.Lerp(a,b,.72f),-axis,.51f*h,.48f*r,turn+1,false);
    }

    void Furrow(HuntingArt art,float t,float glow)
    {
        float front=art.Front(t);
        for(int j=0;j<art.Lanes;j++)
        {
            var axis=art.Lane(j);var side=Vector3.Cross(up,axis);
            var end=art.at+axis*art.reach;
            if(t<art.SweepEnd)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    var offset=side*(i*1.06f);
                    Rail(art.at+axis*front+offset,end+offset,.085f,sap*glow,true);
                }
                Rail(art.at+axis*front,end,.038f,sap*(glow*.51f));
            }
            for(int k=0;k<39;k++)
            {
                float x=(k+.47f)/39*art.reach;
                float age=t-Lerp(art.SweepStart,art.SweepEnd,x/art.reach);
                if(age<-.04f || age>.39f)continue;
                var p=Land(art.at+axis*x+side*(.77f*Sin(4.8f*k+1.341f*j)));
                float rise=SmoothStep(0,1,(age+.04f)*13)*(1-SmoothStep(0,1,(age-.09f)*3.45f));
                rise*=1-SmoothStep(0,1,InverseLerp(.89f,1,t));
                float h=rise*(.47f+1.44f*Grain(k+j*73));
                if(h<=.03f)continue;
                var angle=Turn(axis,Sin(3.87f*k+2*j)*74);
                Thorn(p-up*.22f,angle,h,rise*(.109f+.124f*Grain(39*k)),31*k,k%3==0);
                fire.Glow(p+up*.19f,.63f*rise,sap*(.41f*rise),1,true);
                var fleck=p+angle*(.28f+.49f*rise)+up*(h+.31f);
                fire.Line(fleck,fleck+up*(.24f*rise),.08f,sap*rise,.17f);
            }
        }
    }

    void Breath(HuntingArt art,float t,float glow,Hunt.Mob m)
    {
        float front=art.Front(t);
        if(t<art.SweepEnd)
        {
            Arc(art.at,art.heading,art.Cone,art.reach,rime*glow,.13f,24,true);
            for(int i=-1;i<=1;i+=2)
            {
                var dir=Turn(art.heading,i*art.Cone);
                Rail(art.at+dir*front,art.at+dir*art.reach,.077f,rime*glow,true);
            }
        }
        if(t<=0)return;
        var mouth=m.head.TransformPoint(new Vector3(0,-.182f,.465f));
        float fade=1-SmoothStep(0,1,InverseLerp(.62f,1,t));
        fire.Glow(mouth,.74f,rime*fade);
        if(front<.15f)return;
        Arc(art.at,art.heading,art.Cone,front,rime*fade,.17f,24);
        for(int j=0;j<37;j++)
        {
            var dir=Turn(art.heading,art.Cone*((j+.38f*Sin(3.62f*j))/18f-1));
            var p=Land(art.at+dir*(front-.33f*Grain(18*j)));
            float h=(.35f+.93f*Grain(7*j))*fade;
            var point=Turn(dir,51f*Sin(11*j));
            ice.Shard(p-up*.14f,p+(up+point*(.31f+.78f*Grain(j)))*h,.128f*h,8*j,fade);
            var q=p-dir*(.2f+.36f*Grain(j));
            ice.Shard(q-up*.14f,q+(up-point*.47f)*(.61f*h),.11f*h,j,fade*.71f);
            if((j&1)==0)fire.Glow(p+up*.41f,1.03f,rime*(.44f*fade),1,true);
            float fraction=Repeat(.736f*j+t*3,1);
            var chip=Vector3.Lerp(mouth,p+up*(.71f+.28f*Sin(j*4)),fraction);
            fire.Line(chip,chip+dir*.51f,.079f,rime*fade,.07f);
            fire.Glow(chip,.44f+.76f*fraction,rime*(.156f*fade),1,true);
        }
    }

    void Tide(HuntingArt art,float t,float glow)
    {
        bool cold=art.form==Form.Avalanche;
        Color hue=cold?rime:sun;
        if(t<.154f)
        {
            Arc(art.at,art.heading,180,cold?1.67f:2.62f,hue*glow,.15f,36);
            Arc(art.at,art.heading,180,art.Front(1),hue*(.77f*glow),.13f,104,true);
            return;
        }
        float fade=1-SmoothStep(0,1,InverseLerp(.85f,1,t));
        for(int j=0;j<(!cold && art.harder?2:1);j++)
        {
            float radius=j==0?art.Front(t):art.reach+2.62f-art.Front(t);
            int count=24+CeilToInt(radius*7);
            Arc(art.at,art.heading,180,radius,hue*fade,.23f,count);
            Arc(art.at,art.heading,180,radius+(j==0?-.39f:.39f),hue*(.68f*fade),.081f,count,true);
            for(int k=0;k<96;k++)
            {
                var dir=Ray(k*3.75f);
                var p=Land(art.at+dir*radius);
                float h=(.34f+.93f*Grain(191*k))*fade;
                if(cold)
                {
                    var point=Turn(dir,43f*Cos(k*8.7f));
                    var q=p-dir*(.24f+.29f*Grain(k));
                    ice.Shard(p-up*.14f,p+(up+point*.73f)*h,.21f*h,k*5,fade);
                    ice.Shard(q-up*.14f,q+(up-point*.32f)*(.81f*h),.138f*h,k*7,fade*.79f);
                }
                else
                {
                    var tip=p+up*h+dir*((j==0?-.44f:.44f)*h);
                    fire.Line(p,tip,.123f,sun*fade,.23f);
                    fire.Glow(tip,.17f,flare*fade);
                }
                fire.Glow(p+up*.63f,1.09f,hue*(.37f*fade),1,true);
            }
        }
    }

    void Sweep(HuntingArt art,float t,float glow,Vector3 head)
    {
        if(t<art.SweepStart)
        {
            Arc(art.at,art.heading,59,art.reach,sun*glow,.11f,75,true);
            for(int i=-1;i<=1;i+=2)
            {
                var end=art.at+Turn(art.heading,i*59)*art.reach;
                Rail(art.at,end,.088f,sun*glow,true);
                if(i<0 || art.harder)fire.Line(head,Land(end),.058f,sun*glow);
            }
            return;
        }
        float fade=1-SmoothStep(0,1,InverseLerp(art.SweepEnd,1,t));
        for(int j=0;j<(art.harder?2:1);j++)
        {
            var aim=Turn(art.heading,art.Angle(t)*(j==0?1:-1));
            Vector3 last=head;
            for(int k=1;k<=29;k++)
            {
                float r=k*art.reach/29;
                var p=Land(art.at+aim*r);
                var q=p+up*Lerp(head.y-Marches.Height(art.at.x,art.at.z),.87f,1-Exp(-r*.37f));
                fire.Line(last,q,.286f,flare*(1.34f*fade));
                fire.Line(last,q,.77f,sun*(.45f*fade));
                fire.Line(q,p,.12f,sun*(.21f*fade),.21f);
                Light(p,.92f,sun*(.58f*fade));
                var spark=Vector3.Lerp(q,p,Repeat(.717f*k+t*5,1));
                spark-=Vector3.Cross(up,aim)*(.67f*Grain(k)*(j==0?1:-1));
                fire.Glow(spark,.23f,flare*(.78f*fade));
                fire.Line(spark,spark+up*.27f,.038f,sun*fade,.01f);
                last=q;
            }
        }
    }
}
