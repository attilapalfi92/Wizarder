using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The robes, hair and articulated arms are built around local joint pivots.
internal sealed class Wizard
{
    readonly Transform root,torso,skirt,head,focus;
    readonly Transform[] arms=new Transform[2], elbows=new Transform[2],boots=new Transform[2];
    readonly Material material=new Material(Resources.Load<Shader>("Vestment"));
    static readonly Color silk=new(.015f,.011f,.036f,.07f), velvet=new(.036f,.022f,.073f,.13f),
        plate=new(.074f,.084f,.123f,.81f), gold=new(.51f,.312f,.129f,.86f),
        silver=new(.52f,.57f,.65f,.86f), jewel=new(.29f,.118f,.68f,.69f),
        hair=new(.48f,.453f,.42f,.24f), skin=new(.64f,.42f,.31f,.05f);
    float stride,pace;
    public bool Visible=>root.gameObject.activeSelf;
    public Vector3 Hand=>focus.position+root.forward*.34f;

    sealed class Shape
    {
        readonly List<Vector3> v=new();
        readonly List<Color> c=new();
        readonly List<int> tri=new();
        public void Band(Color tint,int sides,float folds,params (float y,float x,float z,float back)[] rings)
        {
            int start=v.Count;
            for(int j=0;j<rings.Length;j++)
            {
                var ring=rings[j];
                for(int i=0;i<sides;i++)
                {
                    float a=i*2*PI/sides;
                    float s=1+folds*(.8f*Cos(a*14)+.32f*Cos(a*7));
                    v.Add(new Vector3(ring.x*Cos(a)*s,ring.y,ring.z*Sin(a)*s+ring.back));
                    c.Add(tint);
                    if(j==0) continue;
                    int b=start+(j-1)*sides+i,d=start+(j-1)*sides+(i+1)%sides;
                    tri.AddRange(new[]{b,b+sides,d,d,b+sides,d+sides});
                }
            }
        }
        public void Spindle(Vector3 a,Vector3 b,float r,float tip,Color color,int sides=7)
        {
            var axis=(b-a).normalized;
            var side=Vector3.Cross(axis,Abs(axis.z)<.95f?Vector3.forward:Vector3.up).normalized;
            var up=Vector3.Cross(axis,side);
            for(int i=0;i<sides;i++)
            {
                float t=i*2*PI/sides;
                var d=side*Cos(t)+up*Sin(t);
                int n=v.Count;
                v.Add(a+r*d);v.Add(b+tip*d);c.Add(color);c.Add(color);
                int k=i==sides-1?n-2*i:n+2;
                tri.AddRange(new[]{n,k,n+1,n+1,k,k+1});
            }
        }
        public void Gem(Vector3 at,float size,Color color)
        {
            Spindle(at-Vector3.up*size,at,.001f,.59f*size,color,5);
            Spindle(at,at+Vector3.up*size,.59f*size,.001f,color,5);
        }
        public Transform Mount(Transform parent,Vector3 offset,Material mat,string id)
        {
            var go=new GameObject(id);
            go.transform.SetParent(parent,false);
            go.transform.localPosition=offset;
            var mesh=new Mesh{name=id};
            mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(tri,0);
            mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return go.transform;
        }
    }

    internal Wizard()
    {
        root=new GameObject("Vesper • elf of the ash court").transform;
        var robe=new Shape();
        robe.Band(silk,84,.067f,(-.86f,.364f,.321f,-.061f),(-.74f,.341f,.287f,-.04f),
            (-.43f,.26f,.214f,-.018f),(-.11f,.194f,.163f,0),(.08f,.134f,.11f,0));
        robe.Band(gold,84,.067f,(-.857f,.369f,.325f,-.061f),(-.842f,.364f,.32f,-.06f));
        robe.Band(velvet,84,.071f,(-.804f,.363f,.31f,-.05f),(-.708f,.341f,.287f,-.04f));
        for(int i=0;i<20;i++)
        {
            float a=i*PI/10;
            Vector3 At(float h,float w,float d)=>new(Cos(a)*w,h,Sin(a)*d-.05f);
            robe.Spindle(At(-.8f,.37f,.321f),At(-.69f,.346f,.289f),.011f,.001f,gold);
        }
        for(int j=-1;j<=1;j++)
        {
            var top=new Vector3(.106f*j,-.08f,-.15f);
            var end=new Vector3(.21f*j,-.69f+.12f*Abs(j),-.359f+.083f*Abs(j));
            robe.Spindle(top,end,.038f,.012f,velvet);
            robe.Spindle(top-Vector3.forward*.038f,end-Vector3.forward*.018f,.009f,.005f,gold);
            robe.Gem(end,.041f,silver);
        }
        for(int sign=-1;sign<=1;sign+=2)
        {
            for(int i=0;i<8;i++)
            {
                float a=i/8f;
                Vector3 p=new(sign*(.16f-.072f*a),-.06f-.56f*a,-.126f-.195f*a);
                Vector3 q=new(sign*(.151f-.072f*a),-.13f-.56f*a,-.15f-.195f*a);
                robe.Spindle(p,q,.006f,.005f,silver);
                robe.Spindle(q,q+new Vector3(sign*.045f,.039f,.013f),.005f,.001f,gold);
            }
        }
        skirt=robe.Mount(root,Vector3.up*.975f,material,"Pleated train");
        var coat=new Shape();
        coat.Band(velvet,40,.022f,(-.07f,.189f,.154f,0),(.09f,.144f,.117f,0),(.37f,.234f,.153f,0),(.48f,.216f,.13f,0),(.526f,.087f,.09f,0));
        coat.Band(plate,24,0,(-.037f,.194f,.152f,0),(.074f,.161f,.139f,0),(.093f,.147f,.13f,0));
        coat.Band(gold,24,0,(.02f,.185f,.153f,0),(.043f,.178f,.149f,0));
        coat.Band(plate,28,0,(.44f,.15f,.145f,0),(.584f,.173f,.152f,-.021f));
        coat.Band(gold,28,0,(.571f,.174f,.153f,-.021f),(.585f,.176f,.155f,-.021f));
        for(int sign=-1;sign<=1;sign+=2)
        {
            for(int k=0;k<4;k++)
            {
                var a=new Vector3(0,.13f+k*.052f,-.148f);
                var b=new Vector3(sign*(.16f+.018f*k),.31f+k*.051f,-.116f);
                coat.Spindle(a,b,.031f,.015f,plate);
                coat.Spindle(a-Vector3.forward*.026f,b-Vector3.forward*.018f,.007f,.004f,k%2==0?gold:silver);
            }
            for(int j=0;j<3;j++)
            {
                var a=new Vector3(sign*.174f,.437f-j*.037f,-.012f);
                var b=new Vector3(sign*(.37f+.027f*j),.59f-.066f*j,-.109f);
                coat.Spindle(a,b,.098f,.002f,plate,8);
                coat.Spindle(a-Vector3.forward*.09f,b,.016f,.003f,gold);
                coat.Spindle(a+Vector3.up*.066f,b,.021f,.002f,silver);
            }
        }
        coat.Gem(new(0,.272f,-.17f),.109f,gold);
        coat.Gem(new(0,.272f,-.194f),.082f,jewel);
        torso=coat.Mount(root,Vector3.up*.975f,material,"Star mantle");
        var elf=new Shape();
        elf.Band(skin,24,0,(-.05f,.068f,.07f,0),(.036f,.079f,.106f,.023f),(.111f,.105f,.116f,.01f),(.21f,.085f,.089f,0));
        elf.Band(hair,36,.027f,(.12f,.115f,.129f,-.016f),(.2f,.119f,.127f,-.014f),(.247f,.077f,.094f,0),(.264f,.002f,.002f,0));
        for(int i=-11;i<=11;i++)
        {
            float a=i*.167f;
            var p=new Vector3(.109f*Sin(a),.158f+.024f*Cos(i),-.119f*Cos(a));
            var end=new Vector3(p.x*1.19f,-.139f+.077f*Abs(Sin(a))+.047f*Cos(i*7),p.z-.104f);
            elf.Spindle(p,end,.029f,.002f,i%3==0?new Color(.34f,.31f,.275f,.18f):hair);
        }
        for(int k=0;k<2;k++)
        {
            int sign=k*2-1;
            elf.Spindle(new(.089f*sign,.097f,.014f),new(.217f*sign,.184f,-.067f),.04f,.001f,skin);
            elf.Gem(new(.137f*sign,.088f,-.01f),.024f,gold);
            var sleeve=new Shape();
            sleeve.Band(silk,20,0,(-.317f,.066f,.071f,0),(-.2f,.084f,.079f,0),(-.05f,.106f,.116f,0),(.044f,.052f,.063f,0));
            sleeve.Band(gold,20,0,(-.258f,.08f,.081f,0),(-.235f,.083f,.084f,0));
            arms[k]=sleeve.Mount(torso,new(sign*.235f,.409f,0),material,"Sleeve");
            var hand=new Shape();
            hand.Band(plate,16,0,(-.277f,.048f,.054f,0),(-.206f,.056f,.061f,0),(-.05f,.078f,.076f,0),(.035f,.061f,.058f,0));
            hand.Band(gold,16,0,(-.255f,.057f,.059f,0),(-.227f,.06f,.065f,0));
            hand.Spindle(new(0,-.23f,0),new(0,-.357f,0),.054f,.04f,silk);
            for(int f=-2;f<=2;f++) hand.Spindle(new(f*.017f,-.329f,0),new(f*.022f,-.408f,.026f),.012f,.009f,plate);
            elbows[k]=hand.Mount(arms[k],Vector3.down*.301f,material,"Gauntlet");
            var boot=new Shape();
            boot.Band(plate,14,0,(-.492f,.081f,.175f,.064f),(-.426f,.079f,.173f,.065f),(-.35f,.066f,.079f,0),(0,.085f,.09f,0));
            boots[k]=boot.Mount(root,new(.124f*sign,.51f,0),material,"Boot");
        }
        for(int j=0;j<21;j++)
        {
            float angle=j*.131f-1.31f;
            var start=new Vector3(.069f*Sin(angle),.233f,-.065f*Cos(angle));
            var mid=new Vector3(.116f*Sin(angle),.117f,-.15f*Cos(angle));
            var end=new Vector3(.103f*Sin(angle),-.166f+.07f*Cos(j*2),-.213f*Cos(angle));
            elf.Spindle(start,mid,.015f,.022f,hair);
            elf.Spindle(mid,end,.024f,.001f,hair);
        }
        head=elf.Mount(torso,Vector3.up*.553f,material,"Silver hair");
        var blade=new Shape();
        blade.Spindle(new(0,0,-.21f),new(0,0,.16f),.024f,.026f,gold);
        blade.Gem(new(0,0,-.204f),.046f,jewel);
        for(int sign=-1;sign<=1;sign+=2)
        {
            blade.Spindle(new(0,0,.131f),new(sign*.176f,0,.261f),.048f,.002f,gold);
            blade.Spindle(new(sign*.067f,0,.223f),new(0,0,1.08f),.031f,.001f,silver,4);
        }
        blade.Spindle(new(0,0,.17f),new(0,0,1.08f),.065f,.001f,jewel,4);
        blade.Gem(new(0,0,.14f),.08f,gold);
        focus=blade.Mount(elbows[1],new(0,-.329f,0),material,"Astral thorn");
    }

    public void Pose(Vector3 at,float yaw,Vector3 move,float charge,float elapsed,bool visible,bool fire,float pitch)
    {
        root.gameObject.SetActive(visible);
        if(!visible) return;
        root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        pace=MoveTowards(pace,Clamp01(move.magnitude),Time.unscaledDeltaTime*7);
        stride+=Time.deltaTime*9*pace;
        float step=Sin(stride)*pace;
        float reach=Exp(-elapsed*4.1f);
        float lift=SmoothStep(0,1,charge);
        float draw=Max(lift,1-SmoothStep(0,1,elapsed/.145f));
        reach*=SmoothStep(0,1,elapsed/.095f);
        torso.localPosition=Vector3.up*(.975f+.009f*Sin(Time.time*3)+.031f*Abs(step)-draw*.08f);
        torso.localRotation=Quaternion.Euler(6*pace+reach*18,-draw*29+reach*18+step*5,draw*-5);
        head.localRotation=Quaternion.Euler(pitch*.51f,draw*26,0);
        skirt.localRotation=Quaternion.Euler(8*pace,step*6,step*3);
        for(int k=0;k<2;k++)
        {
            float sign=k*2-1;
            boots[k].localRotation=Quaternion.Euler(step*sign*32,0,0);
            arms[k].localRotation=Quaternion.Euler(-9+sign*step*24-draw*(k==1?88:59)-reach*(97-pitch*.6f),-sign*17,sign*(14+draw*36));
            elbows[k].localRotation=Quaternion.Euler(-18-draw*(k==1?43:24),0,-sign*9);
        }
        focus.localRotation=Quaternion.Euler(-21+draw*64+reach*98,62-draw*41-reach*26,fire?35:0);
    }
}
