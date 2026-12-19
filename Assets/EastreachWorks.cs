using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class Eastreach
{
    static partial void Works(Breakables props,Transform parent)
    {
        new Builder(props,parent).BuildSites();
    }

    sealed partial class Builder
    {
        internal void BuildSites()
        {
            Canal();Caravan();Lifts();Archive();Horizon();
        }
        const float Tau=2*PI;
        static readonly Vector3 U=Vector3.up,F=Vector3.forward,R=Vector3.right;
        static readonly Color Ochre=new(.59f,.302f,.131f),Brick=new(.352f,.141f,.068f),
            Bone=new(.812f,.626f,.379f),Clay=new(.724f,.415f,.189f),
            Turquoise=new(.112f,.461f,.431f),Lapis=new(.107f,.183f,.279f),
            Basalt=new(.128f,.089f,.077f),Brass=new(.788f,.446f,.111f),
            Timber=new(.247f,.113f,.039f),Copper=new(.406f,.224f,.082f),
            Ember=new(6.5f,2.517f,.383f),Source=new(1.34f,5.976f,6.77f);
        readonly Material stone=new(Resources.Load<Shader>("EastreachStone"));
        readonly Material halo=new(Resources.Load<Shader>("LanternGlass"));
        readonly Transform parent;
        readonly Breakables props;
        internal Builder(Breakables props,Transform parent){this.props=props;this.parent=parent;}
        partial void Caravan();
        partial void Lifts();
        partial void Archive();
        partial void Horizon();

        static Quaternion Turn(float angle)=>Quaternion.Euler(0,angle,0);
        static Vector3 Site(int id)=>Ground(Landmarks[id]);
        Section Install(Masonry body,string name,Vector3 at,Quaternion turn,int strength,
            Section support=null,Fabric material=Fabric.Stone,LanternGlass lamps=null)
        {
            var go=body.Build(name,stone);
            go.transform.SetParent(parent,false);
            go.transform.SetPositionAndRotation(at,turn);
            lamps?.Attach(halo,go.transform);
            return props.buildings.Register(go,strength,support,material);
        }
        static void Drum(Masonry m,Vector3 at,float width,float height,Color c,float taper=1,int n=12)
            =>m.Block(at,new(width,height,width),c,taper,n);
        // Convex faces are extruded from a single local drawing. All faces
        // are closed, so a cut exposes stone instead of one-sided scenery.
        static void Prism(Masonry m,Vector3[] path,Vector3 depth,Color tint)
        {
            Vector3 middle=Vector3.zero;
            var back=new Vector3[path.Length];
            for(int i=0;i<path.Length;i++)
            {
                middle+=path[i];
                back[i]=path[i]-depth*.5f;
                path[i]+=depth*.5f;
            }
            middle/=path.Length;
            float tag=tint.r>1?-3:-2;
            m.Polygon(path,middle,tint,tag);
            m.Polygon(back,middle,tint,tag);
            for(int i=0;i<path.Length;i++)
            {
                int j=(i+1)%path.Length;
                m.Polygon(new[]{path[i],path[j],back[j],back[i]},middle,tint,tag);
            }
        }
        static Vector3 Dial(float angle)=>new(Cos(angle),Sin(angle),0);
        static void Ring(Masonry m,Vector3 at,float r,float w,float d,Color tint,int n=24,float start=0,float arc=Tau)
        {
            for(int i=0;i<n;i++)
            {
                var a=Dial(start+arc*i/n);
                var b=Dial(start+arc*(i+1)/n);
                var block=new[]{at+a*r,at+b*r,at+b*(r+w),at+a*(r+w)};
                Prism(m,block,F*d,tint*(.96f+.04f*Cos(i*5.71f)));
            }
        }
        static void Sun(Masonry m,Vector3 at,float scale,Color light)
        {
            Ring(m,at,scale*.43f,scale*.19f,scale*.41f,Brass);
            Ring(m,at,scale*.34f,scale*.092f,scale*.32f,light);
            for(int i=0;i<12;i++)
            {
                var a=Dial(Tau*i/12)*scale;
                var side=Vector3.Cross(F,a)*.119f;
                Prism(m,new[]{at+.53f*a,at+.75f*a+side,at+(i%2==0?1.26f:1.01f)*a,
                    at+.75f*a-side},F*(.137f*scale),i%2==0?Bone:Turquoise);
            }
            Drum(m,at,.39f*scale,.38f*scale,light,.75f,8);
        }
        static void Column(Masonry m,Vector3 at,float h,float w,Color stone)
        {
            m.Block(at+U*(h*.5f-.4f),new(w,h+.8f,w),stone,.79f,12);
            for(int i=0;i<3;i++)
            {
                float width=w*(1.354f-.137f*i);
                Drum(m,at+U*w*(.074f+i*.196f),width,.21f*w,i==1?Lapis:Clay,.974f);
                Drum(m,at+U*(h-w*(.132f+i*.169f)),width*.94f,.19f*w,i==2?Brass:Bone,1.07f);
            }
            for(int i=0;i<8;i++)
            {
                var radial=Radial(Tau*i/8);
                var basePoint=at+radial*(.492f*w)+U*(.492f*w);
                var neck=at+radial*(.391f*w)+U*(h-.46f*w);
                m.Rib(basePoint,neck,.04f*w,.041f*w,i%2==0?Bone:Ochre);
                m.Rib(neck-U*(.72f*w),neck+radial*(.15f*w),.008f*w,.116f*w,Turquoise,7);
            }
        }
        internal void Canal()
        {
            const int count=7;
            var start=Ground(BridgeFrom,.074f);
            var end=Ground(BridgeTo,.074f);
            var line=Quaternion.LookRotation((end-start).normalized);
            var face=line*Turn(-90);
            float bay=Vector3.Distance(start,end)/count;
            float r=bay*.5f-1.57f,axis=-r-1.63f;
            var feet=new Section[count+1];
            for(int i=0;i<=count;i++)
            {
                var p=Vector3.Lerp(start,end,i/(float)count);
                float drop=Max(-axis+1.5f,p.y-Marches.Height(p.x,p.z)+3.1f);
                for(int edge=0;edge<4;edge++)
                {
                    var toe=p+face*new Vector3(edge%2==0?-2.48f:2.48f,0,edge<2?-3.94f:3.94f);
                    drop=Max(drop,p.y-Marches.Height(toe.x,toe.z)+1.27f);
                }
                var pier=new Masonry();
                pier.Block(U*(-drop*.5f-.44f),new(4.23f,drop-.77f,7.03f),Brick,.697f);
                pier.Block(U*(-drop+2.05f),new(5.17f,5.3f,8.06f),Ochre,.871f);
                pier.Block(U*(axis-.36f),new(3.61f,.97f,6.65f),Clay,1.1f);
                pier.Block(U*(axis+.17f),new(3.99f,.151f,6.91f),Turquoise);
                for(float y=axis-5;y> -drop+2.4f;y-=6.4f)
                {
                    float w=Lerp(3,4.23f,-y/drop);
                    pier.Block(U*y,new(w+.15f,.32f,w*1.66f+.22f),Ochre);
                    pier.Block(U*(y+.2f),new(w+.093f,.123f,w*1.66f+.077f),Bone);
                }
                foreach(int s in new[]{-1,1})
                {
                    var lower=F*(s*3.45f)-U*(drop-1.58f);
                    var upper=F*(s*2.67f)+U*(axis-.54f);
                    pier.Rib(lower,upper,.65f,.47f,Ochre,8);
                    pier.Rib(lower+F*(s*.61f),upper+F*(s*.421f),.112f,.067f,Brass);
                }
                feet[i]=Install(pier,"Sun canal pier",p,face,9);
            }
            // The channel is raised to one side. A four-metre clear deck
            // runs between the bronze drain and the low stone parapet.
            for(int i=0;i<count;i++)
            {
                var p=Vector3.Lerp(start,end,(i+.5f)/count);
                var span=new Masonry();
                var center=U*axis;
                Ring(span,center,r,1.06f,5.6f,Clay,19,0,PI);
                Ring(span,center,r-.119f,.32f,5.89f,Turquoise,19,0,PI);
                // Discrete sloping spandrels join the vault to the walkway.
                for(int j=0;j<18;j++)
                {
                    float a=PI*j/18,b=PI*(j+1)/18;
                    var u=center+Dial(a)*(r+.95f);var v=center+Dial(b)*(r+.95f);
                    Prism(span,new[]{u,v,new Vector3(v.x,-.42f,0),new Vector3(u.x,-.42f,0)},F*5.18f,
                        j%3==0?Brick:Ochre);
                }
                span.Block(-U*.57f,new(bay+.02f,.97f,6.33f),Ochre);
                span.Block(-U*.097f,new(bay+.012f,.194f,6.77f),Bone);
                span.Block(new(0,.288f,2.59f),new(bay,.581f,1.03f),Turquoise);
                foreach(int side in new[]{-1,1})
                    span.Block(new(0,.573f,2.59f+side*.476f),new(bay,.372f,.191f),Clay);
                for(int j=0;j<9;j++)
                {
                    float x=bay*((j+.5f)/9-.5f);
                    if((i*3+j)%11<3)continue;
                    span.Block(new(x,.24f,-2.92f),new(bay/9-.053f,.48f,.46f),Clay,.93f);
                    span.Block(new(x,.51f,-2.92f),new(bay/9-.015f,.119f,.57f),Bone);
                }
                var light=new LanternGlass();
                foreach(int s in new[]{-1,1})
                {
                    var at=new Vector3(-bay*.5f+.61f,.54f,2.87f*s);
                    Drum(span,at,1.14f,1.09f,Ochre,.84f,8);
                    Drum(span,at+U*.621f,.93f,.27f,Brass,1.11f);
                    Drum(span,at+U*1.31f,.84f,1.21f,i%2==0?Source:Turquoise,.091f,6);
                    if(i%2==0)light.Add(at+U*1.45f,1.61f,Source*.42f,LanternGlass.Kind.Halo);
                    var mark=U*(-.99f)+F*(s*3.23f);
                    Sun(span,mark,1.09f,Source);
                    light.Add(mark+F*(s*.21f),2.57f,Source*.47f,LanternGlass.Kind.Lens);
                }
                var slab=Install(span,"Sun canal span",p,face,6,feet[i],lamps:light);
                feet[i+1].above.Add(slab);
            }
        }
    }
}
