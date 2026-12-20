using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class KiteStair
{
    internal const string Root="Kite gallery pier",Deck="Kite gallery deck",Trim="Quill railing",
        Seat="East stair landing",Flight="Falcon steps",Lintel="Kite gate",
        Door="Falconer's vault",Coil="Bronze roost",Avian="Mountain kite",
        Eye="Kite eyes",Pinion="Copper flight feathers",Pennon="Swallowtail banner";
    sealed partial class Perch
    {
        static readonly Color Slate=new(.171f,.177f,.188f),Stone=new(.288f,.296f,.301f),
            Chalk=new(.544f,.542f,.482f),Ice=new(.706f,.72f,.731f),Bronze=new(.444f,.224f,.065f),
            Brass=new(.764f,.434f,.106f),Gold=new(.917f,.598f,.138f),Copper=new(.465f,.202f,.073f),
            Patina=new(.073f,.162f,.146f),Blue=new(.112f,.191f,.238f),Red=new(.318f,.08f,.04f),
            Coal=new(.119f,.122f,.132f),Sun=new(4.66f,2.27f,.432f),Cold=new(1.622f,4.22f,5.22f);
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        static readonly int[] Both={-1,1};
        readonly Structures walls;
        readonly Transform root;
        readonly Material stone,light;
        readonly Section[] piers=new Section[7],spans=new Section[6];
        internal Perch(Breakables props,Transform parent)
        {
            walls=props.buildings;root=parent;
            stone=new Material(Resources.Load<Shader>("EastreachStone")){name="Falconer's white granite"};
            stone.SetFloat("_North",1);
            light=new Material(Resources.Load<Shader>("SouthBeacon"));
        }

        partial void Gallery();
        partial void Stair();
        partial void Gate();
        partial void Vault();
        partial void Crest();
        internal void Build()
        {
            Gallery();Stair();Gate();Vault();Crest();
            Waypost(true);Waypost(false);
            foreach(int bend in Turns)TrailCairn(bend);
        }
        Section Set(Masonry m,string name,Vector3 point,int hp,Section parent=null,
            Fabric material=Fabric.Stone,LanternGlass lamps=null,float yaw=0)
        {
            var go=m.Build(name,stone);
            go.transform.SetParent(root,false);
            go.transform.SetPositionAndRotation(point,Quaternion.Euler(0,yaw,0));
            lamps?.Attach(light,go.transform);
            return walls.Register(go,hp,parent,material);
        }
        static float Depth(Vector3 at)=>Max(1.3f,at.y-Marches.Height(at.x,at.z)+.65f);
        static float Tag(Color c)=>c.r>1?-3:c.r<.1f?-5:-2;
        static void Solid(Masonry m,Vector3[] lower,Vector3[] upper,Color c)
        {
            var centre=Vector3.zero;
            for(int i=0;i<lower.Length;i++)centre+=lower[i]+upper[i];
            centre/=(2*lower.Length);
            float tag=Tag(c);
            m.Polygon(lower,centre,c,tag);
            m.Polygon(upper,centre,c,tag);
            for(int j=0;j<lower.Length;j++)
            {
                int k=(j+1)%lower.Length;
                m.Polygon(new[]{lower[j],lower[k],upper[k],upper[j]},centre,c,tag);
            }
        }
        static void Bar(Masonry m,Vector3 start,Vector3 end,float width,float depth,
            Color tint,float taper=1,int n=4,Vector3 face=default)
        {
            var axis=(end-start).normalized;
            if(face==default)face=Abs(axis.z)>.961f?X:Z;
            var x=Vector3.Cross(axis,face).normalized;
            var z=Vector3.Cross(x,axis);
            var low=new Vector3[n];
            var high=new Vector3[n];
            for(int i=0;i<n;i++)
            {
                float a=(2*i+1)*PI/n;
                var delta=(x*Cos(a)*width+z*Sin(a)*depth)*(.5f/Cos(PI/n));
                low[i]=start+delta;
                high[i]=end+delta*taper;
            }
            Solid(m,low,high,tint);
        }
        static void Round(Masonry m,Vector3 at,float w,float height,Color tint,float taper=1,int sides=8)
            =>m.Block(at,new(w,height,w),tint,taper,sides);
        static void Halo(Masonry m,Vector3 at,float radius,float width,Color tint,
            float start=0,float angle=2*PI,int n=16)
        {
            Vector3 Arc(int j)
            {
                float a=start+angle*j/n;
                return at+radius*(Cos(a)*X+Sin(a)*Y);
            }
            for(int i=0;i<n;i++)Bar(m,Arc(i),Arc(i+1),width,width,tint,1,6);
        }
        // A keel runs along each ridged plate, with shallow, offset
        // shoulders on either side. Tail feathers overlap like roof slates.
        static void Feather(Masonry m,Vector3 a,Vector3 b,float width,Vector3 face,Color tint,Color edge)
        {
            var along=b-a;
            var normal=Vector3.ProjectOnPlane(face,along).normalized;
            var side=Vector3.Cross(along.normalized,normal)*width;
            Vector3[] Cross(float t,float w)
            {
                var p=Vector3.Lerp(a,b,t);
                return new[]{p-side*(.51f*w),p+normal*(width*w*.157f),p+side*(.49f*w),p-normal*(width*w*.206f)};
            }
            var first=Cross(0,.37f);var middle=Cross(.38f,1);
            var shoulder=Cross(.772f,.68f);var last=Cross(1,.014f);
            Solid(m,first,middle,tint);
            Solid(m,middle,shoulder,tint);
            Solid(m,shoulder,last,edge);
            Bar(m,first[1],middle[1],width*.115f,width*.078f,edge,.761f);
            Bar(m,middle[1],shoulder[1],width*.093f,width*.069f,edge,.336f);
        }
    }
}
