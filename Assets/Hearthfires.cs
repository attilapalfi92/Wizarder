using UnityEngine;
using static UnityEngine.Mathf;

// The light marks a place, independent of the brass instrument beside it.
internal sealed partial class Hearthfires
{
    internal static readonly Vector2 Lens=new(-12,-648);
    internal const int Summit=10; // Stable compass index after the ten guardians
    internal static int LensStop=>Marches.Hearths.Length;
    readonly Transform[] bases=new Transform[LensStop+1],rings=new Transform[LensStop+1];
    readonly SpellMesh glints;
    static readonly Vector3 Up=Vector3.up;
    static Vector3 Arm(float a)=>new(Cos(a),0,Sin(a));
    static Vector3 Arch(float a)=>new(Cos(a),Sin(a),0);
    static readonly Color brass=new(.36f,.177f,.039f,.85f),iron=new(.054f,.046f,.041f,.72f),
        gold=new(.61f,.32f,.074f,.91f),inlay=new(.038f,.091f,.104f,.42f);
    const float Tau=2*PI;
    internal const string GlowKey="_HearthGlow";
    internal int Near {get;private set;}=-1;
    internal static Vector3 At(int i)
    {
        var q=i==LensStop?Lens:Marches.Hearths[i];
        return new(q.x,Marches.Height(q.x,q.y),q.y);
    }
    internal static string Name(int i)=>i<0?"High Court of Orra":i==LensStop?"The Last Lens":Marches.HearthName(i);
    internal Hearthfires(Transform eye,Breakables props)
    {
        glints=new SpellMesh("Arc",eye);
        var surface=new Material(Resources.Load<Shader>("Bronzework"));
        var seat=new Shape();
        seat.Band(iron,24,0,(-.162f,.64f,.64f,0),(.041f,.64f,.64f,0),(.09f,.56f,.56f,0),(.098f,.001f,.001f,0));
        seat.Band(brass,32,.017f,(.063f,.56f,.56f,0),(.12f,.53f,.53f,0),(.11f,.49f,.49f,0),
            (.097f,.47f,.47f,0),(.11f,.31f,.31f,0),(.18f,.28f,.28f,0),(.21f,.33f,.33f,0),(.23f,.012f,.012f,0));
        for(int j=0;j<8;j++)
        {
            var v=Arm(Tau*j/8);
            seat.Spindle(v*.38f+Up*.129f,v*.47f+Up*.34f,.064f,.008f,gold);
            seat.Gem(v*.57f+Up*.09f,.046f,inlay);
            seat.Curve(v*.29f+Up*.17f,v*.64f+Up*.51f,v*.38f+Up*.53f,.048f,.009f,brass);
        }
        var dial=new Shape();
        for(int j=0;j<2;j++)
        {
            float radius=j==0?.51f:.46f;
            dial.Seam(f=>Arch(f*Tau)*radius,48,j==0?.027f:.014f,j==0?gold:brass,7);
        }
        for(int j=0;j<24;j++)
        {
            var v=Arch(j*Tau/24);
            dial.Spindle(v*.524f,v*(j%6==0?.71f:j%3==0?.61f:.57f),j%6==0?.043f:.022f,.002f,gold);
            if(j%6==0)dial.Gem(v*.42f,.063f,inlay);
        }
        dial.Seam(f=>new Vector3(Cos(Tau*f),.26f*Sin(Tau*f),.81f*Sin(Tau*f))*.47f,44,.018f,brass,6);
        MountLens(props,surface,seat,dial);
        Ordinary(props,surface,seat,dial);
        Hide();
    }
    internal void Hide()
    {
        Near=-1;
        foreach(var t in bases)t.gameObject.SetActive(false);
        System.Array.Clear(flame,0,flame.Length);
        Shader.SetGlobalVector(GlowKey,Vector4.zero);
        glints.Flush();
    }

    // These are light rays only. Their footprint conforms to freshly cut
    // ground and stays usable even after the last brass fragment falls.
    void Circle(int i,Vector3 p,Vector3 focus,Color color,float time)
    {
        Vector3 Floor(float angle,float radius)
        {
            var at=p+Arm(angle)*radius;
            at.y=Marches.Height(at.x,at.z)+.054f;
            return at;
        }
        Vector3 Meridian(float a)=>focus+Arch(a)*.421f+Vector3.forward*(.321f*Sin(a));
        float phase=time*.337f+.671f*i;
        for(int j=0;j<32;j++)
        {
            float a=Tau*j/32;
            float b=a+Tau/32;
            glints.Line(Floor(a,.916f),Floor(b,.916f),.032f,color*.736f);
            if(j%4!=0)glints.Line(Floor(a,.772f),Floor(b,.772f),.017f,color*.67f);
            else
            {
                glints.Line(Floor(a,.544f),Floor(a,1.104f),.057f,color*.96f,.02f);
                glints.Glow(Floor(a,.922f),.162f,color*.563f);
            }
            if(j%8<6)glints.Line(Meridian(a+phase),Meridian(b+phase),.022f,color*.953f);
        }
        // Narrow, rising filaments connect the moving star to the inlay.
        // Keep their low ends inside the ring even on recently cut slopes.
        for(int strand=0;strand<3;strand++)
        {
            float angle=Tau*strand/3+time*.93f;
            var previous=Floor(angle,.257f);
            for(int step=1;step<=10;step++)
            {
                float f=step*.1f;
                var tip=Vector3.Lerp(p,focus,f)+Arm(angle+f*4.37f)*
                    ((1-f)*(.257f+.088f*Sin(f*7.45f-time*2.16f)));
                glints.Line(previous,tip,.021f+f*.024f,color*(.32f+.5f*f),.63f);
                previous=tip;
            }
        }
        if(!rings[i].gameObject.activeInHierarchy)return;
        var hub=rings[i].position+rings[i].forward*.236f;
        var pointer=rings[i].TransformDirection(Arch(phase));
        glints.Line(hub,hub+pointer*.527f,.027f,color*1.251f,.133f);
        glints.Glow(hub,.173f,color*.698f);
    }

    internal void Tick(Vector3 player,Journey data)
    {
        float t=Time.time,closest=22*22;
        Vector4 glow=Vector4.zero;
        Near=-1;
        for(int i=0;i<bases.Length;i++)
        {
            var p=At(i);
            bool final=i==LensStop;
            float d=(player-p).sqrMagnitude;
            if(final)
            {
                p=LensSite();
                d=Min(d,(player-p).sqrMagnitude);
            }
            bool close=d<124*124;
            if(bases[i].gameObject.activeSelf!=close)bases[i].gameObject.SetActive(close);
            flame[i]=d<228*228;
            if(!flame[i])continue;
            if(d<(final?18f:10.24f))Near=i;
            bool lit=final?data.Aligned:data.Lit(i);
            var color=lit?new Color(.089f,.93f,1.57f):new Color(2.06f,.63f,.086f);
            float size=final?LensScale:1;
            var focus=p+Up*((1.34f+.072f*Sin(t*1.74f+i))*size);
            float pulse=.85f+.13f*Sin(t*2+i);
            if(d<closest)
            {
                // A signed strength encodes the two states in one uniform.
                // Keep light spill anchored to the fire, never to debris.
                closest=d;
                float fade=SmoothStep(1,0,InverseLerp(12*12,22*22,d));
                glow=new(focus.x,focus.y,focus.z,(lit?1:-1)*fade*(.69f+.37f*pulse));
            }
            float far=InverseLerp(12,50,Sqrt(d));
            glints.Glow(focus,(1.49f+3*far)*size,color*(pulse*.43f));
            glints.Glow(focus,.41f*size,color*1.47f);
            glints.Line(focus,focus+Up*(6+11*far)*size,(.21f+.43f*far)*size,color*(pulse*(.29f+.48f*far)),.03f);
            if(!close)continue;
            if(final)TurnLens(focus,color,t);
            else if(d<48*48)Circle(i,p,focus,color,t);
            glints.Glow(p+Up*.573f*size,.646f*size,color*.319f,1.49f,true);
            int count=d<37*37?74:15;
            for(int j=0;j<count;j++)
            {
                float f=Repeat(j*.618f+t*(.46f+.24f*Sin(j*14)),1);
                float a=2.4f*j+t*1.61f+f*2.8f;
                var v=Arm(a);
                var q=focus+size*(v*(.087f+f*.31f)+Up*((f-.37f)*(1.19f+Cos(j))));
                glints.Line(q,q+(Up*.093f-v*.049f)*size,.021f*size,color*Sin(PI*f),.06f);
                if(j%3==0)glints.Glow(q,.26f*size,color*(.43f*Sin(PI*f)),.73f,true);
            }
        }
        Shader.SetGlobalVector(GlowKey,glow);
        glints.Flush();
    }
}
