using System.Collections.Generic;
using UnityEngine;

// Soft quads share one additive draw call, including sparks and windblown dust.
internal sealed class Veil
{
    readonly Mesh mesh = new Mesh();
    readonly List<Vector3> points = new();
    readonly List<Color> colors = new();
    readonly List<Vector2> uv = new();
    readonly List<int> triangles = new();
    readonly Vector3[] sparks = new Vector3[110];
    readonly Vector3[] motes = new Vector3[210];
    readonly AudioClip castSound, hitSound;
    readonly AudioSource[] voices=new AudioSource[3];
    int nextVoice;
    readonly Transform view;
    readonly bool ambient;
    public bool Dominant=true;
    Vector3 center, right, forward, origin;
    readonly Breakables props;
    readonly AudioSource rumble;
    readonly Transform wave;
    readonly Material rift;
    readonly Transform[] shards=new Transform[28];
    readonly Vector3[] scatter=new Vector3[28];
    readonly Light moon;
    readonly Quaternion rest;
    Vector3 contact;
    static readonly Color tint=new(2.2f,2.05f,1.8f);

    internal Veil(Transform camera,Breakables props,bool ambient=true)
    {
        this.props=props;
        this.ambient=ambient;
        moon=Object.FindFirstObjectByType<Light>();
        rest=moon.transform.rotation;
        wave=GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
        wave.name="Pressure front";
        Object.Destroy(wave.GetComponent<Collider>());
        rift=new Material(Resources.Load<Shader>("Rift"));
        var renderer=wave.GetComponent<Renderer>();
        renderer.sharedMaterial=rift;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var gravel=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        gravel.color=new Color(.18f,.155f,.13f);
        for(int i=0;i<shards.Length;i++)
        {
            var chip=GameObject.CreatePrimitive(PrimitiveType.Cube);
            chip.name="Loose shale";
            Object.Destroy(chip.GetComponent<Collider>());
            var rock=chip.GetComponent<MeshFilter>().mesh;
            var corners=rock.vertices;
            for(int j=0;j<corners.Length;j++)
            {
                var p=corners[j];
                corners[j]=p*(.84f+.36f*Mathf.Sin(p.x*3+p.y*5+p.z*9+i));
            }
            rock.vertices=corners;
            rock.RecalculateNormals();
            rock.RecalculateBounds();
            chip.GetComponent<Renderer>().sharedMaterial=gravel;
            shards[i]=chip.transform;
            scatter[i]=new Vector3(Random.Range(-1.68f,1.68f),Random.Range(.45f,2.4f),Random.Range(1.6f,4.7f));
        }
        view=camera;
        var fx=new GameObject("Mist and veil");
        fx.AddComponent<MeshFilter>().sharedMesh=mesh;
        fx.AddComponent<MeshRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("Radiance"));
        mesh.MarkDynamic();
        for(int i=0;i<motes.Length;i++)
            motes[i]=new Vector3(Random.Range(-9f,9f),Random.Range(0f,7f),Random.Range(-9f,9f));
        for(int i=0;i<voices.Length;i++)
        {
            voices[i]=camera.gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake=false;
            voices[i].spatialBlend=0;
        }
        castSound=Resources.Load<AudioClip>("Audio/VeilcleaveCast");
        hitSound=Resources.Load<AudioClip>("Audio/VeilcleaveHit");
        rumble=camera.gameObject.AddComponent<AudioSource>();
        if(!castSound || !hitSound) throw new System.InvalidOperationException("Missing Veilcleave audio");
        rumble.clip=ThunderLoop(hitSound);
        rumble.loop=true;
        rumble.playOnAwake=false;
        rumble.pitch=.68f;
    }

    // Overlap the tail with the start so holding the button never repeats the attack.
    static AudioClip ThunderLoop(AudioClip source)
    {
        int rate=source.frequency, channels=source.channels;
        int frames=rate*3/2, fade=rate/4;
        var input=new float[(frames+fade)*channels];
        if(!source.GetData(input,rate/2)) throw new System.InvalidOperationException("Unreadable thunder recording");
        var samples=new float[frames*channels];
        for(int i=0;i<samples.Length;i++)
        {
            float weight=Mathf.SmoothStep(0,1,(float)i/(fade*channels));
            samples[i]=i<fade*channels?Mathf.Lerp(input[samples.Length+i],input[i],weight):input[i];
        }
        var loop=AudioClip.Create("Rolling thunder",frames,channels,rate,false);
        loop.SetData(samples,0);
        return loop;
    }

    internal void Clear()
    {
        if(wave) wave.gameObject.SetActive(false);
        foreach(var chip in shards) if(chip) chip.gameObject.SetActive(false);
        foreach(var voice in voices) if(voice) voice.Stop();
        if(rumble) rumble.Stop();
        if(moon) moon.transform.rotation=rest;
        Shader.SetGlobalVector("_Pressure",Vector4.zero);
        Shader.SetGlobalVector("_Slice",Vector4.zero);
    }

    internal void Prime()
    {
        rumble.volume=0;
        rumble.time=0;
        rumble.Play();
    }

    void Play(AudioClip clip,float volume)
    {
        foreach(var voice in voices) voice.volume*=.14f;
        var speaker=voices[nextVoice];
        nextVoice=(nextVoice+1)%voices.Length;
        speaker.Stop();
        speaker.clip=clip;
        speaker.volume=volume;
        speaker.Play();
    }

    internal void CancelCharge() => rumble.Stop();

    internal void Sweep(Vector3 start,Vector3 direction,Vector3 lateral)
    {
        rumble.Stop();
        origin=start;
        right=lateral;
        forward=direction;
        Play(castSound,.73f);
    }

    internal void Contact(Vector3 at)
    {
        contact=at;
        Play(hitSound,1);
        for(int i=0;i<sparks.Length;i++)
            sparks[i]=Random.insideUnitSphere*3+right*Random.Range(-3f,3f);
    }

    void Quad(Vector3 p, Vector3 x, Vector3 y, Color c)
    {
        int k=points.Count;
        points.Add(p-x-y); points.Add(p+x-y); points.Add(p+x+y); points.Add(p-x+y);
        for(int i=0;i<4;i++) colors.Add(c);
        uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
        triangles.Add(k); triangles.Add(k+1); triangles.Add(k+2);
        triangles.Add(k); triangles.Add(k+2); triangles.Add(k+3);
    }

    internal void Draw(float charge,float t,float distance,float sinceHit)
    {
        points.Clear(); colors.Clear(); uv.Clear(); triangles.Clear();
        Vector3 x=view.right, y=view.up;
        float time=Time.unscaledTime;
        bool firing=t<.83f;
        float pulse=Mathf.Exp(-t*10);
        float impact=Mathf.Exp(-sinceHit*6);
        float stress=charge*.57f+pulse+impact;
        float flicker=Mathf.Clamp01(stress*(.65f+.33f*Mathf.Sin(time*49)));
        if(Dominant) moon.transform.rotation=Quaternion.Euler(stress*3,stress*-5,0)*rest;
        if(Dominant) Shader.SetGlobalVector("_Pressure",new Vector4(flicker,.34f*charge+.17f*impact,.82f*impact,0));
        if(charge>0)
        {
            rumble.volume=.58f*charge;
        }
        if(ambient) foreach(var source in props.Gas)
        {
            Vector3 p=source;
            var front=p+(view.position-p).normalized*.265f;
            Quad(front,x*1.62f,y*1.62f,new Color(.35f,.162f,.054f)*source.w*(1-flicker));
            Quad(front,x*.86f,y*.04f,new Color(.51f,.28f,.122f)*source.w*(1-flicker));
        }
        if(ambient) foreach(var m in motes)
        {
            var p=m+new Vector3(.47f*Mathf.Sin(time*.45f+m.z),.32f*Mathf.Cos(time*.6f+m.x),0);
            Quad(p,x*.024f,y*.038f,new Color(.7f,.84f,1)*(.6f+.45f*Mathf.Sin(m.y*14+time)));
        }
        Shader.SetGlobalColor("_SlashColor",tint);
        wave.gameObject.SetActive(firing || charge>.01f);
        if(firing)
        {
            float travel=Mathf.Max(1.25f,distance);
            var pos=origin+forward*travel;
            wave.position=pos;
            wave.rotation=Quaternion.LookRotation(forward,Vector3.Cross(forward,right));
            float scale=Mathf.SmoothStep(.38f,1,travel/4);
            wave.localScale=new Vector3(5.25f,3.55f,1)*scale;
            rift.SetVector("_Phase",new Vector4(0,t,Mathf.Clamp01((.83f-t)*7),1));
            Shader.SetGlobalVector("_Slice",new Vector4(pos.x,pos.y,pos.z,1));
        }
        else
        {
            wave.position=view.position+view.forward*1.35f;
            wave.rotation=view.rotation;
            wave.localScale=Vector3.one;
            rift.SetVector("_Phase",new Vector4(charge,time,charge*.8f,0));
            if(Dominant) Shader.SetGlobalVector("_Slice",Vector4.zero);
        }
        float lift=charge>0?charge:Mathf.Clamp01(1-t*1.35f);
        for(int i=0;i<shards.Length;i++)
        {
            var chip=shards[i];
            if(chip.gameObject.activeSelf!=(lift>0)) chip.gameObject.SetActive(lift>0);
            if(lift<=0) continue;
            var v=scatter[i];
            var p=charge>0?view.position:origin;
            p.y=.06f+v.y*lift+.07f*Mathf.Sin(time*5+i)*lift;
            float blast=charge>0?0:t;
            chip.position=p+(charge>0?x:right)*v.x*(1+blast*3)
                +(charge>0?Vector3.Cross(x,Vector3.up):forward)*(v.z+blast*7);
            chip.rotation=Quaternion.Euler(i*36+time*90,i*76,time*63);
            chip.localScale=new Vector3(.035f,.016f,.048f)*lift*(.5f+i%4*.32f);
            Quad(chip.position,x*.38f,y*.12f,new Color(.021f,.019f,.015f)*lift);
            for(int j=1;j<=4;j++)
            {
                var speck=chip.position+x*(.16f*Mathf.Cos(i+j*4+time))+y*(.18f*Mathf.Sin(j*5+time));
                Quad(speck,x*.012f,y*.018f,new Color(.46f,.39f,.29f)*lift);
            }
        }
        if(sinceHit<1.68f)
        {
            float age=sinceHit;
            // A second low cloud spreads as the released stone lands.
            if(age>.82f)
            {
                float settle=age-.82f;
                foreach(var v in sparks)
                {
                    var p=contact+right*(1.4f)+v*settle*.59f;
                    p.y=.08f+Mathf.Abs(v.y)*settle*.24f;
                    Quad(p,x*(.18f+settle),y*(.1f+settle*.48f),
                        new Color(.043f,.038f,.032f)*Mathf.Sin(settle*3.65f));
                }
            }
            Vector3 edge=contact-forward*Mathf.Min(1.24f,Vector3.Dot(contact-origin,forward)*.45f);
            Quad(edge,right*3.4f,y*.055f,tint*impact*3);
            Quad(edge,right*1.2f,y*.51f,tint*impact*.42f);
            foreach(var v in sparks)
            {
                float gravity=4.4f;
                Vector3 p=edge+v*age+Vector3.down*gravity*age*age;
                Quad(p,(v-Vector3.up*gravity*2*age)*.016f+x*.008f,y*.02f,tint*(1-age/1.68f));
                var dust=edge+v*(.07f+.48f*age)+Vector3.down*age*.58f;
                float radius=.15f+age*.73f;
                Quad(dust,x*radius,y*radius,new Color(.044f,.039f,.033f)*(1-age/1.68f));
            }
        }
        mesh.Clear();
        mesh.SetVertices(points); mesh.SetUVs(0,uv); mesh.SetColors(colors); mesh.SetTriangles(triangles,0);
    }
}
