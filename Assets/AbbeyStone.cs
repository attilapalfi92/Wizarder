using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class HangingAbbey
{
    sealed partial class Works
    {
        static readonly Vector3 U=Vector3.up,F=Vector3.forward,R=Vector3.right;
        static readonly int[] Sides={-1,1};
        static readonly Color Grey=new(.206f,.214f,.226f),Bone=new(.373f,.362f,.339f),
            Pearl=new(.502f,.493f,.474f),Flint=new(.132f,.15f,.179f),Ash=new(.162f,.157f,.168f),
            Slate=new(.105f,.152f,.168f),Rust=new(.214f,.102f,.068f),Oak=new(.166f,.078f,.042f),
            Gold=new(.489f,.305f,.096f),Iron=new(.066f,.078f,.089f),Jade=new(.072f,.183f,.193f),
            Red=new(.261f,.033f,.049f),Fire=new(6.12f,1.96f,.235f),Opal=new(1.21f,4.56f,4.91f),
            Wine=new(2.47f,.117f,.132f),Amber=new(3.21f,.94f,.127f);
        const float Tau=2*PI;
        static Vector3 Ring(float a)=>new(Cos(a),Sin(a),0);
        static Vector3 Arm(float a)=>new(Cos(a),0,Sin(a));
        static void Column(Masonry m,Vector3 p,float radius,float height,Color c,float taper=1,int sides=8)=>
            m.Block(p,new(2*radius,height,2*radius),c,taper,sides);
        Section Place(Masonry m,string name,Vector3 p,int strength=4,float angle=0,
            Section below=null,Fabric substance=Fabric.Stone,LanternGlass emit=null)
        {
            var obj=m.Build(name,stone);
            obj.transform.SetParent(parent,false);
            obj.transform.SetPositionAndRotation(p,Quaternion.Euler(0,angle,0));
            emit?.Attach(glass,obj.transform);
            return props.buildings.Register(obj,strength,below,substance);
        }
        // A closed stone extruded along the face normal. Cap both ends
        // so the cutter exposes a solid section through ribs and slopes.
        static void Stone(Masonry m,Color c,Vector3 axis,params Vector3[] points)
            => CutStone(m,c,c.r>1?-3:c.r<.1f?-5:-2,axis,points);
        static void CutStone(Masonry m,Color c,float tag,Vector3 axis,params Vector3[] points)
        {
            Vector3 center=default;
            var rear=new Vector3[points.Length];
            for(int i=0;i<points.Length;i++)
            {
                center+=points[i];
                rear[i]=points[i]-axis*.5f;
                points[i]+=axis*.5f;
            }
            center/=points.Length;
            m.Polygon(points,center,c,tag);
            m.Polygon(rear,center,c,tag);
            for(int i=0;i<points.Length;i++)
            {
                int j=(i+1)%points.Length;
                m.Polygon(new[]{points[i],points[j],rear[j],rear[i]},center,c,tag);
            }
        }
        static void Beam(Masonry m,Vector3 a,Vector3 b,float w,float d,Color c)
        {
            var v=Vector3.Cross(b-a,F).normalized*(w*.5f);
            Stone(m,c,F*d,a+v,b+v,b-v,a-v);
        }
        static void Hoop(Masonry m,Vector3 p,float r,float w,float depth,Color c,int count=20)
        {
            for(int i=0;i<count;i++)
            {
                var a=Ring(Tau*i/count);var b=Ring(Tau*(i+1)/count);
                Stone(m,c,depth*F,p+a*r,p+b*r,p+b*(r+w),p+a*(r+w));
            }
        }
        // Twin circular arcs meet in a point. Unlike a full semicircle
        // this leaves space above the central lancet for a second light.
        static void Lancet(Masonry m,Vector3 p,float width,float rise,float band,float depth,Color c,int steps=9)
        {
            foreach(int sign in Sides)
            {
                Vector3 At(float t,float ring)
                {
                    float a=t*1.04719755f;
                    return p+R*(sign*(width+ring)*(2*Cos(a)-1))+U*((rise+1.32f*ring)*Sin(a)/.8660254f);
                }
                for(int j=0;j<steps;j++)
                {
                    float a=j/(float)steps,b=(j+1)/(float)steps;
                    Stone(m,c*(1-.065f*(j%3)),F*depth,At(a,0),At(b,0),At(b,band),At(a,band));
                }
            }
        }
        static void Pier(Masonry m,Vector3 at,float h,float r,Color c)
        {
            Column(m,at+U*(h*.5f-.23f),r,h+.46f,c,.93f);
            foreach(float v in new[]{.026f,.071f,.79f,.928f,.985f})
                Column(m,at+U*(h*v),v<.1f?1.36f*r:1.15f*r,Min(.47f,h*.047f),v==.79f?Flint:Bone,v<.1f?.9f:1.13f);
            foreach(int sign in Sides)
            {
                Column(m,at+F*(r*sign)+U*h*.495f,.229f*r,h*.97f,Bone);
                Column(m,at+R*(r*sign)+U*h*.495f,.19f*r,h*.97f,Grey);
            }
        }
        static void Needle(Masonry m,Vector3 p,float r,float h)
        {
            Column(m,p+U*(h*.13f),r,h*.26f,Ash,1);
            Column(m,p+U*(h*.29f),r*1.13f,h*.07f,Bone,.89f);
            Column(m,p+U*(h*.625f),r*1.07f,h*.63f,Slate,.043f);
            Column(m,p+U*(h*.85f),r*.267f,h*.035f,Gold);
            Column(m,p+U*(h*.95f),r*.108f,h*.17f,Gold,.013f,6);
        }
        static void Rose(Masonry m,Vector3 p,float r,int count,bool ornate)
        {
            Hoop(m,p,r*.923f,r*.094f,r*.18f,Bone,28);
            Hoop(m,p+F*r*.06f,r*.84f,r*.068f,r*.091f,Gold,28);
            Hoop(m,p,r*.224f,r*.039f,r*.131f,Gold,16);
            for(int i=0;i<count;i++)
            {
                float a=Tau*i/count;
                var d=Ring(a);var q=Ring(a+PI*.5f);
                Beam(m,p+d*.219f*r,p+d*.88f*r,.042f*r,.18f*r,Flint);
                var mid=p+d*.57f*r;
                float t=Min(.145f,1.17f/count);
                Stone(m,i%2==0?Jade:Red,F*r*.024f,p+d*.269f*r,mid-q*r*t,p+d*.849f*r,mid+q*r*t);
                if(ornate)
                {
                    Hoop(m,mid+F*.049f*r,t*r,.019f*r,.034f*r,Gold,8);
                    m.Rib(mid+F*r*.057f,mid+F*r*.086f,.068f*r,.054f*r,i%3==0?Opal:Wine,6);
                }
            }
            m.Block(p,new(.252f*r,.321f*r,.173f*r),Opal,.69f,8);
        }
        static void Light(Masonry m,LanternGlass lamp,Vector3 at,float size,Color c)
        {
            Column(m,at,.24f*size,.82f*size,c,.79f,6);
            Column(m,at+U*.478f*size,.315f*size,.19f*size,Gold,.16f,6);
            Column(m,at-U*.42f*size,.32f*size,.134f*size,Iron,1.2f,6);
            lamp.Add(at,1.78f*size,c*.46f,LanternGlass.Kind.Halo);
            lamp.Add(at,.428f*size,c*.46f,LanternGlass.Kind.Flame,1.35f);
        }
    }
}
