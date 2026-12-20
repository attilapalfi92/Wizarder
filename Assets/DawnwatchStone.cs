using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class Dawnwatch
{
    sealed partial class Theatre
    {
        static readonly int[] Both={-1,1};
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        static readonly Color
            Slate=new(.114f,.138f,.183f),Grey=new(.258f,.292f,.344f),
            Ivory=new(.476f,.465f,.432f),Pearl=new(.646f,.638f,.579f),
            Ash=new(.159f,.156f,.17f),Night=new(.052f,.082f,.143f),
            Bronze=new(.512f,.236f,.058f),Gold=new(.818f,.486f,.14f),
            Brass=new(.663f,.352f,.086f),Rime=new(.517f,.771f,.916f),
            Opal=new(1.41f,3.91f,6.73f),Amber=new(6.67f,2.88f,.519f),
            Pale=new(3.74f,5.07f,6.19f),Violet=new(3.04f,1.91f,6.86f);
        const float Tau=2*PI;
        Material stone,brass,ice,light,wire;
        partial void Materials()
        {
            stone=new Material(Resources.Load<Shader>("Abbey")){name="Dawnwatch marble"};
            brass=new Material(Resources.Load<Shader>("Bronzework")){name="Dawnwatch gilt"};
            ice=new Material(Resources.Load<Shader>("GlassmereIce")){name="White harp ice"};
            ice.SetFloat("_Fissure",.31f);
            light=new Material(Resources.Load<Shader>("SouthBeacon")){name="Chime sparks"};
            var lamp=Resources.Load<Shader>("DawnwatchWire");
            wire=lamp?new Material(lamp){name="Chords of the dawn"}:stone;
        }

        // Draw the entire plan on the same axes, then move each pivot
        // to its own centre. This matters for streaming and spell impacts.
        Section Set(Masonry m,string title,int strength,Section support=null,
            Fabric material=Fabric.Stone,LanternGlass emit=null,Material finish=null)
        {
            var mesh=m.Geometry(title);
            var pivot=mesh.bounds.center;
            var v=mesh.vertices;
            for(int i=0;i<v.Length;i++)v[i]-=pivot;
            mesh.vertices=v;
            mesh.RecalculateBounds();
            var go=new GameObject(title);
            go.transform.SetParent(parent,false);
            go.transform.position=P(0,0,0)+pivot;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=finish?finish:stone;
            if(emit!=null)
            {
                emit.Attach(light,go.transform);
                if(go.transform.childCount>0)go.transform.GetChild(0).localPosition=-pivot;
            }
            return props.buildings.Register(go,strength,support,material);
        }
        static void Round(Masonry m,Vector3 p,float r,float h,Color c,float taper=1,int sides=8)
            =>m.Block(p,new(2*r,h,2*r),c,taper,sides);
        static Vector3 Dial(float a)=>new(Cos(a),Sin(a),0);
        static Vector3 Compass(float a)=>new(Cos(a),0,Sin(a));

        // A closed, tapered solid with both end caps. Spell cuts can
        // expose the full cross-section of any curved rib or arch stone.
        static void Solid(Masonry m,Color c,Vector3[] low,Vector3[] high)
        {
            int n=low.Length;
            Vector3 inside=default;
            for(int i=0;i<n;i++)inside+=low[i]+high[i];
            inside/=2*n;
            int tag=c.r>1?-3:c.r<.1f?-5:-2;
            m.Polygon(low,inside,c,tag);
            m.Polygon(high,inside,c,tag);
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                m.Polygon(new[]{low[i],low[j],high[j],high[i]},inside,c,tag);
            }
        }
        static void Extrude(Masonry m,Color c,Vector3 d,params Vector3[] points)
        {
            var rear=new Vector3[points.Length];
            for(int i=0;i<points.Length;i++)rear[i]=points[i]+d;
            Solid(m,c,points,rear);
        }
        static void Bar(Masonry m,Vector3 a,Vector3 b,float w,float depth,Color c,float taper=1)
        {
            var d=(b-a).normalized;
            var across=Vector3.Cross(Abs(d.z)>.91f?Y:Z,d).normalized;
            var u=across*(w*.5f);
            var v=Vector3.Cross(d,across)*(depth*.5f);
            Solid(m,c,new[]{a-u-v,a+u-v,a+u+v,a-u+v},
                new[]{b-(u+v)*taper,b+(u-v)*taper,b+(u+v)*taper,b+(v-u)*taper});
        }
        static void Arch(Masonry m,Vector3 at,Vector3 axis,float r,float rise,float band,
            float depth,Color c,int count=18,float start=0,float sweep=PI)
        {
            var normal=Vector3.Cross(axis,Y).normalized;
            Vector3 Point(int i,float w)
            {
                float a=start+sweep*i/count;
                return at+axis*((r+w)*Cos(a))+Y*((rise+w)*Sin(a))-normal*(depth*.5f);
            }
            for(int i=0;i<count;i++)
                Extrude(m,c,normal*depth,Point(i,0),Point(i+1,0),Point(i+1,band),Point(i,band));
        }
        static void Pillar(Masonry m,Vector3 p,float r,float h,Color c,int count=8)
        {
            Round(m,p+Y*(h*.493f),r,h,c,.816f,count);
            for(int i=0;i<count;i++)
            {
                var arm=Compass(i*Tau/count)*r;
                m.Rib(p+Y*(h*.093f)+arm,p+Y*(h*.919f)+arm*.827f,r*.095f,r*.057f,i%2==1?Ivory:Grey);
            }
            for(int i=0;i<3;i++)
            {
                var tint=i==1?Bronze:Ivory;
                Round(m,p+Y*r*(.134f+.21f*i),r*(1.47f-.153f*i),r*.259f,tint,.93f,count);
                Round(m,p+Y*(h-r*(.086f+.196f*i)),r*(1.29f-.151f*i),r*.24f,tint,1.09f,count);
            }
        }
        static void Gem(Masonry m,LanternGlass halo,Vector3 origin,float r,Color c,float spread=4)
        {
            Round(m,origin-Y*(r*.697f),r*.112f,r*1.43f,c,8.74f,6);
            Round(m,origin+Y*(r*.697f),r*.981f,r*1.43f,c,.11f,6);
            Round(m,origin,r*1.087f,r*.221f,Gold,1,6);
            for(int i=0;i<6;i++)
            {
                var side=origin+Compass((i+.5f)*PI/3)*(r*1.13f);
                foreach(int s in Both)
                    m.Rib(side,origin+Y*(s*r*1.41f),r*.059f,r*.038f,Brass);
            }
            halo.Add(origin,spread*r,c*.91f,LanternGlass.Kind.Halo);
        }
        static void Pinnacle(Masonry m,Vector3 at,float r,float h,Color c)
        {
            Round(m,at+Y*(h*.123f),r,h*.25f,c,.73f);
            Round(m,at+Y*(h*.572f),r*.77f,h*.674f,c,.112f);
            foreach(float t in new[]{.084f,.252f,.481f,.754f})
                Round(m,at+Y*(h*t),r*(1.13f-t),h*.037f,Bronze,.854f);
            Round(m,at+Y*(h*.917f),r*.163f,h*.188f,Gold,.042f,6);
        }
    }
}
