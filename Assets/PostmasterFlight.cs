using UnityEngine;
using static UnityEngine.Mathf;

// The entire feather and its blotter use the same direction, reach and
// travelling edge as the hit test. The troughs between stripes stay clear.
internal sealed partial class HuntSignals
{
    // A short rim of light travels from the knuckle guard to the tip
    // as the cleaver locks. Keep it on the metal until the swing passes.
    void Counterstroke(Transform hand,float phase,float charge)
    {
        float end=InverseLerp(.43f,.84f,charge);
        float strength=SmoothStep(0,1,Min(end*3,1))*(1-SmoothStep(0,1,InverseLerp(.32f,.52f,phase)));
        if(strength<=.001f || !hand)return;
        Vector3 p=hand.TransformPoint(CreatureArt.CleaverEdge(0));
        for(int i=1;i<=12;i++)
        {
            var q=hand.TransformPoint(CreatureArt.CleaverEdge(end*i/12f));
            fire.Line(p,q,.018f,Color.Lerp(sun,flare,i/12f)*strength);
            p=q;
        }
        fire.Glow(p,.27f+.14f*end,flare*(strength*.86f));
    }

    void InkVolley(HuntingArt art,float t,float light,float charge,Vector3 nib)
    {
        float front=art.Front(t);
        float warn=light*(1-SmoothStep(0,1,InverseLerp(art.SweepStart,art.SweepEnd,t)));
        var scarlet=new Color(1,.137f,.042f);
        var chalk=new Color(1,.714f,.33f);
        if(t>0 && t<=art.SweepStart)
        {
            fire.Line(art.launch,nib,.044f,scarlet,.58f);
            fire.Glow(nib,.62f,chalk);
        }
        for(int i=0;i<art.Lanes;i++)
        {
            Vector3 dir=art.Lane(i),side=Vector3.Cross(up,dir);
            // Stop the paint on the near side of a wall. A broken gate
            // immediately exposes whatever remains of the advancing wave.
            float reach=art.reach;
            if(Physics.Raycast(art.at+.99f*up,dir,out var wall,reach,
                Physics.DefaultRaycastLayers & ~(1<<12),QueryTriggerInteraction.Ignore))reach=wall.distance;
            float from=Max(1.01f,front-.37f);
            if(from+.04f<reach && warn>.001f)
            {
                Vector3 half=side*art.LaneWidth;
                int count=Max(2,CeilToInt((reach-from)*.85f));
                var p=art.at+dir*from;
                var a=Land(p-half);
                var b=Land(p+half);
                var tint=new Color(charge+t,charge,0,.54f+.39f*warn);
                for(int j=1;j<=count;j++)
                {
                    float d=Lerp(from,reach,j/(float)count);
                    p=art.at+dir*d;
                    var c=Land(p-half);
                    var e=Land(p+half);
                    veil.Patch(a,b,c,e,tint,-1,1,(j-1f)/count,(float)j/count,4);
                    fire.Line(a,c,.026f,scarlet*warn);
                    fire.Line(b,e,.026f,scarlet*warn);
                    a=c;b=e;
                }
            }
            if(t<art.SweepStart || t>art.SweepEnd || front>reach)continue;
            float rise=SmoothStep(0,1,InverseLerp(art.SweepStart,art.SweepStart+.035f,t));
            var ground=Land(art.at+dir*front);
            var head=Vector3.Lerp(nib,ground+up*.907f,rise);
            // Tapered brass nib, two swept vanes, and a row of ink drops.
            var point=head+dir*.342f;
            var end=head-dir*1.04f;
            float roll=.61f*Sin(13*t+.8f*i)+.35f;
            var cut=(side*Cos(roll)+up*Sin(roll))*.294f;
            Color dark=new(.016f,.019f,.052f,.78f);
            for(int s=-1;s<=1;s+=2)
            {
                var a=head;
                for(int j=1;j<=9;j++)
                {
                    float u=j/9f;
                    float r=Pow(Max(0,Sin(PI*u)),.68f)*(j%4==0?.63f:1);
                    Vector3 b=Vector3.Lerp(head,end,u);
                    Vector3 lip=b+cut*(r*s)-dir*(.169f*r);
                    thorn.Patch(a,lip,Vector3.Lerp(head,end,u-1/9f),b,dark,0,1,0,1,0);
                    fire.Line(a,lip,.021f,s>0?scarlet:chalk*.61f);
                    a=lip;
                }
            }
            fire.Line(head,point,.118f,chalk*1.47f,.06f);
            fire.Line(head,end,.039f,scarlet*1.35f,.26f);
            fire.Glow(head,.47f,scarlet*.68f);
            fire.Glow(ground,.49f,sun*.49f);
            for(int k=0;k<7;k++)
            {
                float u=Repeat(t*6+.139f*k,1),r=1-u;
                var q=end-dir*(1.11f*u)+u*(side*(.76f*Sin(k*79+i))+up*(.65f*Cos(k*31+i)));
                fire.Line(q,q-dir*.23f,.034f*r,chalk*r,.03f);
            }
        }
    }
}
