using UnityEngine;
using static UnityEngine.Mathf;
using Mat=SpellLoad.Material;

internal static partial class HeartwoodBarrow
{
    internal const string Root="Arched ash root";
    const string Path="Barrow causeway",Offering="Votive lamp";
    sealed partial class Builder
    {
        // A twisting tube with unequal flutes. All sections belong to the
        // same piece, so a cut removes bark, moss and the thin side roots.
        static void Bend(Masonry m,Vector3[] points,float[] width,Color c,int steps=11,float seed=0)
        {
            var rings=new Vector3[points.Length][];
            var across=X;
            float distance=0;
            bool bark=c.a>.383f && c.a<.498f;
            for(int i=0;i<points.Length;i++)
            {
                var centre=points[i];
                var axis=(points[Min(i+1,points.Length-1)]-points[Max(i-1,0)]).normalized;
                if(Abs(Vector3.Dot(axis,across))>.969f)across=N;
                var sides=Vector3.Cross(axis,across).normalized;
                across=Vector3.Cross(sides,axis);
                var ring=rings[i]=new Vector3[steps];
                for(int j=0;j<steps;j++)
                {
                    float a=Tau*j/steps+i*.147f+seed;
                    float f=1+.091f*Sin(a*4+.21f*i);
                    ring[j]=centre+width[i]*f*(across*Cos(a)+sides*Sin(a));
                }
                if(i==0 || i==points.Length-1)
                    m.Polygon(ring,points[i==0?1:i-1],c,-2);
                if(i==0)continue;
                var prev=rings[i-1];
                var inside=(points[i]+points[i-1])*.5f;
                float end=distance+Vector3.Distance(points[i],points[i-1]);
                for(int k=0;k<steps;k++)
                {
                    int l=(k+1)%steps;
                    if(bark)m.Furrow(prev[k],prev[l],ring[l],ring[k],inside,c,k,steps,
                        .77f*width[0],distance+seed,end+seed);
                    else m.Polygon(new[]{prev[k],prev[l],ring[l],ring[k]},inside,c,-2);
                }
                distance=end;
            }
        }

        void RootArch(float pos)
        {
            float sway=Sin(pos*8.39f);
            var m=new Masonry();
            var axis=new[]{
                U*-.46f,U*1.6f-N*.446f,U*4.27f-N*1.17f+X*(.359f*sway),
                U*5.976f-N*3.36f+X*(.98f*sway),U*6.123f-N*5.91f+X*(.73f*sway),
                U*4.84f-N*8.97f,U*3.581f-N*11.67f
            };
            Bend(m,axis,new[]{1.441f,.94f,.791f,.824f,.949f,1.156f,1.422f},Wood,14,pos);
            var outer=new Vector3[axis.Length];
            for(int sign=-1;sign<=1;sign+=2)
            {
                for(int i=0;i<axis.Length;i++)
                {
                    float t=i*.762f+pos*5+sign;
                    outer[i]=axis[i]+X*(sign*(.719f+.254f*Sin(t)))
                        +U*(.621f*Cos(t))+N*(.274f*Cos(t));
                }
                Bend(m,outer,new[]{.474f,.291f,.237f,.376f,.361f,.33f,.22f},
                    sign==1?Bark:Pale,7,pos);
                Bend(m,new[]{axis[1],X*(sign*1.21f)+N*.83f+U*.673f,
                    X*(sign*1.364f)+N*1.95f+U*.267f,X*(sign*1.93f)+N*3.177f-U*.184f},
                    new[]{.451f,.384f,.293f,.079f},Bark,8,pos);
            }
            // Amber-capped fungi grow along the outside of the arch.
            for(int j=0;j<7;j++)
            {
                float a=3.62f+j*.437f;
                float h=.732f+j*.29f+.119f*Sin(j*6.71f+pos);
                float r=.264f+.132f*Cos(pos+4.138f*j);
                var p=Rad(a)*.85f+U*h-N*(h*.25f);
                m.Block(p,new(r*2.136f,.104f,r*2),Cord,.89f,7);
                m.Block(p+U*.121f,new(r*2.12f,.154f,r*1.96f),j%3==0?Pale:Wood,.39f,7);
            }
            // Hanging bronze leaves always clear a standing wizard's head.
            var lamps=new LanternGlass();
            for(int j=0;j<4;j++)
            {
                var p=Vector3.Lerp(axis[3],axis[4],j*.294f);
                var q=p-U*(1.21f+.431f*Sin(j*1.618f+pos));
                Rod(m,p,q,.043f,.037f,Cord,5);
                Rod(m,q,q-U*.273f,.041f,.186f,Brass);
                Rod(m,q-U*.273f,q-U*.599f,.186f,.016f,j%2==0?Honey:Gold);
                if(j==2)lamps.Add(q-U*.41f,1.271f,Honey*.5f,LanternGlass.Kind.Halo);
            }
            var at=Ash+Rad(pos*PI/8)*14.97f;
            Place(m,Root,at,5,surface:Mat.Wood,lights:lamps,yaw:pos*22.5f);
        }

        void Causeway(Vector3 from,Vector3 to,int id)
        {
            var delta=to-from;
            float length=delta.magnitude;
            if(length<3)return;
            var mid=(from+to)*.5f;
            int pieces=CeilToInt(length/7);
            for(int i=0;i<pieces;i++)
            {
                var m=new Masonry();
                float span=(length-.741f)/pieces;
                int stones=RoundToInt(span/1.143f);
                float run=span/stones;
                for(int j=0;j<stones;j++)
                {
                    float phase=id*2.34f+i*8.79f+j*4.82f;
                    var p=N*(run*(j+.5f)-span*.5f);
                    float width=2.629f+.431f*Sin(phase*9.57f);
                    float shift=.126f*Cos(phase*3.651f);
                    var c=j%2==0?Shale:Lichen;
                    float h=.021f+.011f*Cos(phase*4.317f);
                    m.Block(p-U*(.144f-h)+X*shift,new(width,.288f,run-.039f),c,.973f,4,
                        Cos(phase*11.109f)*1.126f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        if(Sin(phase*side+3.56f)<-.316f)continue;
                        var edge=p+X*((width*.5f+.307f)*side+shift);
                        m.Block(edge-U*.109f,new(.471f,.264f,run-.14f),Moss,.86f,4,Sin(phase)*3.73f);
                        if((id+j)%3==1)m.Block(edge+U*.016f,new(.173f,.023f,run*.31f),Brass);
                    }
                }
                var at=mid+delta.normalized*(span*((i+.5f)-pieces*.5f));
                Place(m,Path,at,2,yaw:Atan2(delta.x,delta.z)*Rad2Deg);
            }
        }

        void Lamp(float x,float s,float size,bool blue)
        {
            var m=new Masonry();
            var light=new LanternGlass();
            Menhir(m,-U*.152f,.763f*size,.846f*size,.884f*size,Lichen,.816f);
            var basePoint=U*(.476f*size);
            Rod(m,basePoint,basePoint+U*.677f*size,.294f*size,.124f*size,DarkGold,8);
            var bowl=U*(1.38f*size);
            Flame(m,light,bowl,size,blue);
            var hoop=bowl+U*(.346f*size);
            Hoop(m,hoop,X,U,.769f*size,.071f*size,.091f*size,Brass,14);
            Hoop(m,hoop,N,U,.729f*size,.043f*size,.073f*size,DarkGold,14);
            Place(m,Offering,P(x,0,s),2,lights:light,yaw:x*17.682f);
        }

        internal void Underway()
        {
            float[] positions={1.428f,3.476f,4.522f,7.458f,8.524f,9.56f,10.531f,
                11.516f,12.39f,13.553f,14.49f,15.395f};
            foreach(float pos in positions)RootArch(pos);
            void Walk(Vector3[] path,int last,int first=0)
            {
                for(int i=first;i<last;i++)Causeway(path[i],path[i+1],i);
            }
            Walk(Routes[0],9);
            Walk(Routes[3],7,1);
            Walk(Routes[4],3);
            Causeway(P(0,0,11),P(-13,0,11),43);
            Causeway(P(-12,0,94),P(8,0,94),46);
            Causeway(P(8,0,94),P(14,0,88),47);
            Lamp(-3.33f,8.167f,1.02f,false);Lamp(3.85f,8.4f,1.131f,false);
            Lamp(-2.89f,19.07f,1.31f,false);Lamp(3.84f,23.03f,1.21f,false);
            Lamp(-8.53f,33.72f,1.13f,true);Lamp(-2.177f,38.91f,1.29f,true);
            Lamp(-19.263f,48.119f,.953f,true);Lamp(-21.119f,55.65f,.97f,true);
            Lamp(-15.278f,62.89f,1.06f,true);Lamp(-8.124f,61.53f,.957f,true);
            Lamp(-5.683f,91.07f,1.02f,false);Lamp(5.8f,96.9f,1.31f,false);
            Lamp(14.59f,10.43f,1.31f,false);Lamp(24.21f,26.53f,1.19f,false);
            Lamp(36.23f,33.72f,1.15f,true);Lamp(39.17f,46.53f,1.13f,true);
            Lamp(32.639f,57.35f,1.19f,true);Lamp(36.71f,68.79f,.819f,false);
            Lamp(23.831f,92.02f,1.046f,false);Lamp(25.04f,101.76f,1.111f,false);
        }
    }
}
