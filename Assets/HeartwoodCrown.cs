using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

// One mesh per limb keeps a spell impact local. A limb's leafy sprays
// ride along with its timber, including when the crown comes down.
internal static partial class HeartwoodBarrow
{
    sealed partial class Builder
    {
        const float Hinge=8.25f,Length=16.4f;

        // Sections follow spiralling flutes instead of a tapered cylinder.
        // Thin, raised folds of paler sapwood follow the same curve.
        static void Burl(Masonry m,float height,float radius,float tip,int count,int rows,
            float seed,Vector3 bow,bool root=false,bool bole=false)
        {
            Vector3[] old=null;
            for(int j=0;j<=rows;j++)
            {
                float t=(float)j/rows;
                var axis=U*(height*t)+bow*Sin(PI*t);
                if(root && j==0)axis-=U*.33f;
                float diam=Lerp(radius,tip,t)+(root?1.486f*Pow(1-t,4):0);
                var ring=new Vector3[count];
                for(int k=0;k<count;k++)
                {
                    // Both sides of the hinge use the same last ring.
                    float a=Tau*k/count,s=bole && j==0?.731f:seed;
                    float progress=bole?t+1:t;
                    var n=Rad(a+.453f*progress+.083f*Sin(s+progress*5.1f+a));
                    float fold=.064f*Cos(a*7+s)+.046f*Cos(a*13-.631f*progress);
                    float r=diam*(1+fold+.079f*Sin(a*5+s+progress*3));
                    ring[k]=axis+n*r;
                }
                // A fluted cross-section is not convex. Fan it from its
                // own centre so no end grain protrudes between the flutes
                // when the tree stands on the flat exhibition floor.
                if(j==0 || j==rows)
                    for(int k=0;k<count;k++)
                        m.Polygon(new[]{axis,ring[k],ring[(k+1)%count]},axis+U*(j==0?1:-1),Wood,-8.96f);
                if(j>0)for(int k=0;k<count;k++)
                {
                    int l=(k+1)%count;
                    var colour=Color.Lerp(Bark,Wood,.44f+.114f*Cos(k*1.796f+seed));
                    float h=height*t+(bole?Hinge:0);
                    m.Furrow(old[k],old[l],ring[l],ring[k],axis,colour,k,count,
                        root || bole?3.711f:1.071f,h-height/rows-(root && j==1?.33f:0),h);
                    if(k%5==0 && j<rows && (root || j>=2))
                        Rod(m,old[k],ring[k],diam*.063f,diam*.051f,
                            k%3==0?Pale:Bark,5);
                }
                old=ring;
            }
        }

        // A deep, amber cleft at the root collar. Striking this eye or
        // striking the bark both apply wear to the same bearing section.
        static void Heart(Masonry m)
        {
            var centre=N*4.49f+U*2.39f;
            foreach(int side in new[]{-1,1})
            {
                Vector3 old=N*5.614f+U*.23f;
                for(int k=1;k<=12;k++)
                {
                    float t=k/12f;
                    Vector3 p=N*Lerp(5.614f,3.914f,t)+U*(.23f+4.431f*t)
                        +X*(side*Sin(t*PI)*(.98f+.16f*Cos(t*Tau)));
                    Rod(m,old,p,.236f,.242f,Wood);
                    Rod(m,old+N*.206f,p+N*.206f,.062f,.061f,Brass,6);
                    old=p;
                }
            }
            Rod(m,centre-U*1.64f,centre,.093f,.761f,Bark,9);
            Rod(m,centre,centre+U*1.66f,.761f,.04f,Bark,9);
            var face=centre+N*.78f;
            Hoop(m,face,X,U,.491f,.073f,.113f,Gold,17);
            Hoop(m,face-N*.04f,X,U,.283f,.049f,.113f,Honey,13);
            Rod(m,face-U*.206f,face,.012f,.116f,Fire);
            Rod(m,face,face+U*.206f,.116f,.012f,Fire);
            for(int i=0;i<9;i++)
            {
                float a=i*Tau/9;
                var n=X*Sin(a)+U*Cos(a);
                Rod(m,face+n*.453f,face+n*.587f,.046f,.02f,Brass,5);
            }
        }

        // The canopy consists of overlapping, irregular clouds at real
        // twig ends. Build all cards for a bough into a single draw call.
        static void Leaves(Part branch,Material brush,List<Vector3> tips,System.Random random)
        {
            float Unit()=>(float)random.NextDouble();
            var p=new List<Vector3>();var uv=new List<Vector2>();
            var tint=new List<Color>();var ids=new List<int>();
            var inv=Quaternion.Inverse(branch.obj.transform.rotation);
            var up=inv*U;
            for(int k=0;k<tips.Count;k++)
            {
                float extent=2.6f+2.341f*Unit();
                float flat=.548f+.263f*Unit();
                float gold=Unit();
                int count=RoundToInt(extent*extent*10.79f);
                for(int i=0;i<count;i++)
                {
                    var outwards=Rad(Tau*Unit());
                    float y=Unit()*2-1;
                    var d=outwards*Sqrt(1-y*y)+U*(y*flat);
                    var centre=tips[k]+inv*d*(extent*Pow(Unit(),.37f));
                    float w=.469f+.617f*Unit(),h=.814f+1.29f*Unit();
                    var tilt=Rad(Tau*Unit())+U*((Unit()-.5f)*1.64f);
                    var side=inv*tilt.normalized*w;
                    var growth=outwards*.781f+Rad(Tau*Unit())*.48f+U*(.81f*y+.54f*Unit());
                    var along=inv*growth.normalized*h;
                    var low=centre-.486f*along;
                    var high=centre+.514f*along;
                    float sun=Clamp01(.46f+.42f*y+Unit()*.156f);
                    var c=Color.Lerp(new(.41f,.076f,.016f),new(2.24f,1.23f,.179f),
                        Clamp01(sun*.695f+gold*.416f+.217f*(Unit()-.5f)));
                    c*=.53f+.54f*sun;
                    int s=p.Count;
                    p.Add(low-side);p.Add(low+side);p.Add(high+side);p.Add(high-side);
                    uv.Add(Vector2.zero);uv.Add(new(Marches.AshPage,0));
                    uv.Add(new(Marches.AshPage,1));uv.Add(Vector2.up);
                    tint.Add(c*.6f);tint.Add(c*.6f);tint.Add(c);tint.Add(c);
                    ids.Add(s);ids.Add(s+1);ids.Add(s+2);ids.Add(s);ids.Add(s+2);ids.Add(s+3);
                }
            }
            var mesh=new Mesh{name="Ash sprays"};
            mesh.SetVertices(p);mesh.SetUVs(0,uv);mesh.SetColors(tint);mesh.SetTriangles(ids,0);
            var child=new GameObject(mesh.name){layer=11};
            child.transform.SetParent(branch.obj.transform,false);
            child.AddComponent<MeshFilter>().sharedMesh=mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial=brush;
        }

        Part Limb(int i,Material brush)
        {
            var m=new Masonry();
            var random=new System.Random(91313+83*i);
            float Unit()=>(float)random.NextDouble();
            // Successively higher forks follow a rough golden spiral.
            float a=i*2.39996f+.381f;
            var outward=Rad(a);
            var start=Ash+outward*1.16f+U*(12.53f+i*.959f);
            var target=Ash+outward*(i<8?15.5f+3.7f*Unit():4.7f+6.003f*Unit())
                +U*(17.15f+i*1.592f+Unit()*3.3f);
            var delta=target-start;
            float length=delta.magnitude;
            var turn=Quaternion.FromToRotation(U,delta.normalized);
            var inv=Quaternion.Inverse(turn);
            var bow=inv*(-U*1.478f+Rad(a+PI*.5f)*(.423f+.848f*Unit()));
            Burl(m,length,1.466f,.439f,14,6,i,bow);
            var tips=new List<Vector3>{U*length};
            for(int k=0;k<5;k++)
            {
                float t=.391f+.114f*k;
                var foot=U*(length*t)+bow*Sin(t*PI);
                var angle=a+(k%2==0?-1:1)*(.735f+Unit()*.83f);
                var mid=foot+inv*(Rad(angle)*(1.29f+Unit()*2.853f)+U*(1.95f+Unit()*2.81f));
                var end=mid+inv*(Rad(angle+.33f)*(1+Unit()*2)+U*(1.42f+Unit()*2.69f));
                var fork=mid+inv*(Rad(angle-1.56f)*(1.73f+Unit()*2.17f)+U*(.88f+Unit()*2.17f));
                Rod(m,foot,mid,.537f,.286f,Wood);
                Rod(m,mid,end,.29f,.051f,Bark);
                Rod(m,mid,fork,.201f,.042f,Wood,5);
                tips.Add(end);tips.Add(fork);
            }
            var part=Place(m,Bough,start,4,surface:Mat.Wood);
            part.obj.transform.rotation=turn;
            timber[part.original]=(Vector3.zero,U*length,.91f);
            Leaves(part,brush,tips,random);
            return part;
        }
        internal void Tree(Part bridge)
        {
            var m=new Masonry();
            Burl(m,Hinge,4.083f,3.599f,44,9,.731f,X*.291f,true);
            Heart(m);
            var baseWood=Place(m,Stump,Ash,16,surface:Mat.Wood);
            m=new Masonry();
            Burl(m,Length,3.599f,2.325f,44,11,1.853f,-N*.814f+X*.34f,bole:true);
            var body=Place(m,Stem,Ash+U*Hinge,20,surface:Mat.Wood);
            timber[body.original]=(Vector3.zero,U*Length,2.9f);
            Material brush=null;
            foreach(var p in props.Originals)if(p.obj.name=="Amber ash" && p.leaves)
            {
                brush=p.leaves.GetComponent<MeshRenderer>().sharedMaterial;
                break;
            }
            var branches=new List<Part>();
            for(int i=0;i<12;i++)branches.Add(Limb(i,brush));
            TimberFall.Mount(baseWood,body,branches,U*Hinge,Vector3.left,bridge);
        }
    }
}
