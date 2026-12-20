using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class HeartwoodBarrow
{
    sealed partial class Builder
    {
        readonly Transform parent;
        readonly Breakables props;
        readonly Material earth=new(Resources.Load<Shader>("HeartwoodStone"));
        readonly Material living,wheel;
        readonly Material glow=new(Resources.Load<Shader>("LanternGlass"));
        internal Builder(Breakables props,Transform parent)
        {
            this.parent=parent;
            this.props=props;
            living=new(earth){name="Living ash"};
            living.SetFloat("_Growth",1);
            wheel=new(earth){name="The nine rings"};
            wheel.SetFloat("_Growth",2);
        }

        static readonly Vector3 X=Vector3.right,U=Vector3.up,N=Vector3.forward;
        const float Tau=PI*2;
        static Vector3 Rad(float t)=>N*Cos(t)+X*Sin(t);
        static readonly Color Limestone=new(.42f,.367f,.266f),Lichen=new(.291f,.309f,.217f),
            Shale=new(.179f,.161f,.157f),Black=new(.088f,.09f,.087f),
            Grass=new(.142f,.19f,.041f,.8f),Moss=new(.234f,.278f,.091f,.8f),
            Oxide=new(.101f,.206f,.145f,.6f),DarkGold=new(.298f,.148f,.031f,.6f),
            Brass=new(.723f,.394f,.123f,.6f),Gold=new(.964f,.612f,.201f,.6f),
            Bark=new(.162f,.098f,.063f,.45f),Pale=new(.44f,.233f,.123f,.45f),
            Wood=new(.254f,.157f,.084f,.45f),Cord=new(.51f,.343f,.161f,.45f),
            Wisp=new(.244f,1.71f,2.616f,.18f),Honey=new(3.366f,1.083f,.083f,.18f),
            Fire=new(5.71f,2.147f,.48f,.18f);
        Part Place(Masonry m,string name,Vector3 at,int strength,Part support=null,
            Mat surface=Mat.Stone,LanternGlass lights=null,float yaw=0)
        {
            var material=name is Stump or Stem or Root or Bough?living:name==Wheel?wheel:earth;
            var go=m.Build(name,material);
            m.SetFurrows(go.GetComponent<MeshFilter>().sharedMesh);
            go.transform.SetParent(parent,false);
            go.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
            lights?.Attach(glow,go.transform,11);
            return props.buildings.Register(go,strength,support,surface);
        }
        static void Close(Masonry m,Vector3[] lower,Vector3[] upper,Color tint)
        {
            int k=lower.Length;
            Vector3 inside=default;
            for(int i=0;i<k;i++)inside+=lower[i]+upper[i];
            inside*=.5f/k;
            m.Polygon(lower,inside,tint,-2);
            m.Polygon(upper,inside,tint,-2);
            for(int i=0;i<k;i++)
            {
                int j=(i+1)%k;
                m.Polygon(new[]{lower[i],lower[j],upper[j],upper[i]},inside,tint,-2);
            }
        }
        static void Rod(Masonry m,Vector3 start,Vector3 end,float r,float top,Color c,int sides=7)
        {
            var axis=(end-start).normalized;
            var x=Vector3.Cross(axis,Abs(axis.y)>.88f?N:U).normalized;
            var y=Vector3.Cross(axis,x);
            var a=new Vector3[sides];
            var b=new Vector3[sides];
            for(int i=0;i<sides;i++)
            {
                float t=i*Tau/sides;
                var d=x*Cos(t)+y*Sin(t);
                a[i]=start+d*r;
                b[i]=end+d*top;
            }
            Close(m,a,b,c);
        }
        static void Hoop(Masonry m,Vector3 at,Vector3 along,Vector3 up,float radius,float thickness,
            float depth,Color c,int count=14,float start=0,float span=Tau)
        {
            var face=Vector3.Cross(along,up).normalized*(.5f*depth);
            Vector3 Axis(int index)
            {
                float t=start+index*span/count;
                return along*Cos(t)+up*Sin(t);
            }
            for(int i=0;i<count;i++)
            {
                var a=Axis(i);var b=Axis(i+1);
                float r=radius-thickness;
                Vector3[] Cut(int sign)
                {
                    var p=at+face*sign;
                    return new[]{p+a*r,p+a*radius,p+b*radius,p+b*r};
                }
                Close(m,Cut(-1),Cut(1),c);
            }
        }
        // Roughly dressed uprights with a broken arris. Keep the bevels
        // geometric so a spell can remove a real corner from the stone.
        static void Menhir(Masonry m,Vector3 foot,float h,float width,float depth,Color c,
            float taper=.764f,float lean=0,float yaw=0,float bevel=.18f)
        {
            var rot=Quaternion.Euler(0,yaw,0);
            var x=rot*X*(width*.5f);var z=rot*N*(depth*.5f);
            Vector3[] Course(Vector3 p,float s)
            {
                float f=(1-bevel)*s;
                return new[]{p+x*s+z*f,p+x*f+z*s,p-x*f+z*s,p-x*s+z*f,
                    p-x*s-z*f,p-x*f-z*s,p+x*f-z*s,p+x*s-z*f};
            }
            var cap=foot+U*h+x*lean;
            var a=Course(foot,1);
            var b=Course(cap,taper);
            for(int i=0;i<8;i++)b[i]-=U*(Min(width*.067f,h*.081f)*(.5f+.5f*Sin(i*2.119f+width)));
            Close(m,a,b,c);
        }

        static void Flame(Masonry m,LanternGlass lights,Vector3 p,float size,bool blue=false)
        {
            void Bowl(float h,float lip,float y,float r,Color c,int sides=8)=>
                m.Block(p+U*((y+h*.5f)*size),new(2*r*size,h*size,2*r*size),c,lip/r,sides);
            Bowl(.25f,.41f,-.3f,.133f,Oxide);
            Bowl(.104f,.433f,-.064f,.42f,Brass);
            Bowl(.061f,.321f,.021f,.326f,blue?Wisp:Honey);
            var colour=blue?Wisp:Fire;
            if(blue)
            {
                Rod(m,p+U*(.04f*size),p+U*(.264f*size),.041f*size,.161f*size,Wisp);
                Rod(m,p+U*(.264f*size),p+U*(.691f*size),.161f*size,.019f*size,Wisp);
            }
            for(int j=0;j<4;j++)
            {
                var d=Rad(j*PI*.5f);
                Rod(m,p+d*(.333f*size),p+(d*.481f+U*.254f)*size,size*.057f,size*.013f,DarkGold,5);
                if(!blue)lights.Add(p+(d*.171f+U*.24f)*size,size*.286f,Honey,LanternGlass.Kind.Brazier,1.95f);
            }
            lights.Add(p+U*(.287f*size),1.748f*size,colour*.72f,LanternGlass.Kind.Halo);
        }
    }
}
