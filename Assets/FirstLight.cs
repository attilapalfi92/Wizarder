using UnityEngine;
using static UnityEngine.Mathf;

// Two apprentice spells. An instant cast can repeat on a held button. A
// released tide keeps its own center, expansion front and per-target hit set.
internal sealed class FirstLight
{
    readonly Hunt hunt;
    readonly WorldAudio audio;
    readonly SpellMesh trails;
    static readonly Color gold=new(2.4f,1.17f,.36f),blue=new(.22f,1.17f,1.68f),
        silver=new(.96f,1.31f,1.64f),deep=new(.11f,.26f,1.2f);
    const int scenery=Physics.DefaultRaycastLayers & ~(1<<12);
    const float spread=.32f;
    internal const float Focus=.85f;
    internal bool Charging {get;private set;}
    internal float Charge=>Charging?Clamp01((Time.unscaledTime-began)*rate/Focus):0;
    internal float Recovery=>Clamp01((ready-Time.unscaledTime)/period);
    float began,rate,power,ready,period=1;
    int cursor;

    sealed class Cast
    {
        internal float born=-100,radius,energy;
        internal int damage;
        internal Vector3 from,to,normal;
        internal readonly bool[] touched;
        internal Cast(int count)=>touched=new bool[count];
    }
    // Longest tail is .78 s, shortest interval .20 s.
    readonly Cast[] pool=new Cast[5];
    internal FirstLight(Transform camera,Hunt hunt,WorldAudio audio)
    {
        this.hunt=hunt;this.audio=audio;
        trails=new SpellMesh("Arc",camera);
        for(int i=0;i<pool.Length;i++)pool[i]=new Cast(hunt.Count);
    }

    Cast Start(float delay)
    {
        period=delay;
        ready=Time.unscaledTime+period;
        var c=pool[cursor];
        cursor=(cursor+1)%pool.Length;
        c.born=Time.unscaledTime;
        return c;
    }

    internal bool Shoot(Ray ray,Vector3 tip,Spellcraft craft)
    {
        if(Recovery>0 || Charging)return false;
        var c=Start(.32f/craft.Rate);
        c.from=tip;
        c.radius=0;
        c.to=ray.GetPoint(78);
        c.normal=-ray.direction;
        if(Physics.Raycast(ray,out var hit,78,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            c.to=hit.point;c.normal=hit.normal;
            hunt.Hit(hit.collider,RoundToInt(17*craft.Strength),ray.direction);
            if(hit.rigidbody && !hit.rigidbody.isKinematic)Debris.Strike(hit.rigidbody,c.to,ray.direction*.75f);
            audio.Play(WorldAudio.Cue.StaffTap,c.to,.51f,1.5f);
        }
        audio.Play(WorldAudio.Cue.Chitin,tip,.52f,1.39f+.06f*cursor);
        return true;
    }

    internal void Gather(Spellcraft craft)
    {
        if(Recovery>0 || Charging)return;
        rate=craft.Rate;power=craft.Strength;
        began=Time.unscaledTime;
        Charging=true;
    }

    internal void Release(Vector3 feet)
    {
        if(!Charging)return;
        var c=Start(.46f/rate);
        c.energy=Charge;
        c.damage=RoundToInt(Lerp(14,58,c.energy)*power);
        c.radius=Lerp(2.8f,6.4f,c.energy);
        c.from=feet+Vector3.up*.94f;
        System.Array.Clear(c.touched,0,c.touched.Length);
        Charging=false;
        audio.Play(WorldAudio.Cue.WingAir,c.from,.78f,.79f);
        audio.Play(WorldAudio.Cue.ChoirBell,c.from,.28f+.28f*c.energy,1.28f-.57f*c.energy);
    }

    internal void Cancel()=>Charging=false;
    internal void Clear()
    {
        Cancel();ready=0;
        foreach(var c in pool)c.born=-100;
        trails.Flush();
        Shader.SetGlobalVector("_StellarCast",Vector4.zero);
    }

    void Touch(Cast c,float radius)
    {
        for(int i=0;i<hunt.Count;i++)
        {
            if(c.touched[i])continue;
            var m=hunt.At(i);
            if(!m.Alive || !m.root.gameObject.activeSelf || m.hitbox.bounds.SqrDistance(c.from)>radius*radius)continue;
            if((m.hitbox.ClosestPoint(c.from)-c.from).sqrMagnitude>radius*radius)continue;
            c.touched[i]=true;
            if(Physics.Linecast(c.from,m.Center,scenery,QueryTriggerInteraction.Ignore))continue;
            hunt.Hit(m.hitbox,c.damage,(m.Center-c.from).normalized);
        }
    }

    void Comet(Cast c,float t)
    {
        float flare=Exp(-t*14),trail=Exp(-t*9);
        var path=c.to-c.from;
        var side=Vector3.Cross(path,Vector3.up).normalized;
        var at=c.to+c.normal*.04f;
        trails.Line(c.from,c.to,.092f,gold*(2*flare),.35f);
        trails.Glow(c.from,.47f,gold*flare);
        trails.Glow(at,.84f,gold*(2.1f*flare));
        trails.Glow(at,.057f,gold*(3*trail),11);
        for(int i=0;i<30;i++)
        {
            float a=i*2.4f;
            var velocity=(c.normal*(1.9f+Sin(i)) + new Vector3(Sin(a),Cos(a),Cos(i*4.2f))*2.4f);
            var p=at+velocity*t-Vector3.up*(t*t*4.9f);
            trails.Line(p,p-velocity*.037f,.022f,gold*trail*2,0);
            float u=(i+.5f)/30;
            var knot=c.from+path*u+(side*Cos(a)+Vector3.up*Sin(a))*(.02f+t*.47f);
            trails.Glow(knot,.038f+.061f*u,gold*(trail*1.34f));
        }
    }

    void Ring(Vector3 center,float r,float t,float strength,bool drawing)
    {
        const int count=84;
        float floor=Marches.Height(center.x,center.z);
        Vector3 last=default,lastCrest=default,lastRidge=default;
        for(int j=0;j<=count;j++)
        {
            float a=2*PI*j/count;
            var radial=new Vector3(Cos(a),0,Sin(a));
            var p=center+radial*r;
            float curl=Sin(5*a-t*9)+.38f*Sin(13*a+t*16);
            float foam=Cos(a*7+t*13);
            p.y+=.09f*curl;
            if(!drawing)p.y+=.75f*Clamp(Marches.Height(p.x,p.z)-floor,-1.4f,1.4f);
            // A trailing ridge breaks up into streaks behind the damaging
            // front. The two currents slide past each other as the wave opens.
            float wake=drawing?.18f:r*.135f;
            float rise=.11f*curl+foam*.14f;
            var crest=p-radial*(wake*(.73f+.24f*curl))+Vector3.up*rise;
            var ridge=p-radial*(wake*(1.36f+.23f*foam))+Vector3.up*(.27f*foam-.18f);
            if(j>0)
            {
                trails.Line(last,p,.089f,blue*(.87f*strength));
                trails.Line(lastCrest,crest,.139f,deep*strength*(.51f+.46f*foam));
                trails.Line(lastRidge,ridge,.042f,silver*strength*(.24f+.16f*curl));
                trails.Line(last,crest,.033f,blue*(.26f*strength),.17f);
                var debris=p+radial*((drawing?.15f:t)*.5f*foam)+Vector3.up*((drawing?.1f:t)*(1+Sin(j*13))*1.47f);
                var tangent=new Vector3(-radial.z,0,radial.x);
                float phase=Repeat(j*.618f-t*1.46f,1);
                float arc=Sin(phase*PI);
                var spray=Vector3.Lerp(crest,debris,phase)+arc*(tangent*.17f+Vector3.up*(.23f+.22f*foam));
                trails.Line(spray,spray-(radial*.097f+tangent*.062f+Vector3.up*(.075f+.07f*foam)),
                    .019f,silver*strength*arc,.06f);
                trails.Glow(debris,j%7==0?.117f:.056f,blue*strength*arc);
                if(j%3==0)trails.Glow(p,drawing?.48f:.83f,deep*((drawing?.13f:.32f)*strength),1.29f,true);
                if(!drawing)
                {
                    var mist=Vector3.Lerp(crest,ridge,.53f+.34f*foam);
                    trails.Glow(mist,.65f,blue*(.23f*strength),.89f,true);
                }
            }
            last=p;lastCrest=crest;lastRidge=ridge;
        }
    }

    internal void Tick(Vector3 feet,Vector3 tip)
    {
        Vector3 source=Vector3.zero;
        Color tint=blue;
        float light=0;
        float now=Time.unscaledTime;
        if(Charging)
        {
            float q=Charge;
            source=tip;light=.33f+q;
            trails.Glow(tip,.22f+.32f*q,blue*light);
            Ring(feet+Vector3.up*(.19f+.48f*q),1.36f-.53f*q,now,.36f+.74f*q,true);
        }
        foreach(var c in pool)
        {
            float t=now-c.born;
            if(t>.78f && (c.radius==0 || c.damage==0))continue;
            bool tide=c.radius>0;
            float value=tide?(1.68f+3*c.energy)*Exp(-t*5):2.75f*Exp(-t*13);
            if(value>light)
            {
                light=value;source=tide?c.from:c.to;tint=tide?blue:gold;
            }
            if(!tide){Comet(c,t);continue;}
            float fraction=Clamp01(t/spread);
            float r=c.radius*fraction*(2-fraction);
            if(c.radius>0 && c.damage!=0)
            {
                Touch(c,r);
                if(fraction>=1)c.damage=0;
            }
            Ring(c.from-Vector3.up*.48f,r,t,(1+c.energy)*(1-SmoothStep(0,1,t/.78f)),false);
        }
        trails.Flush();
        Shader.SetGlobalVector("_StellarCast",new Vector4(source.x,source.y,source.z,light));
        Shader.SetGlobalColor("_StellarTint",tint);
    }
}
