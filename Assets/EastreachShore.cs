using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class Eastreach
{
    // Water drains in narrow tongues between gravel bars. Reeds follow
    // those tongues, turning to dry tussocks on the leeward bank. Keep
    // all blades of a root at the same anchor for the shared scar mask.
    static void ShoreGarden(Breakables props,Transform parent,Material straw)
    {
        var rng=new Seed(845342);
        var leaf=new Seed(891054);
        var chips=new Seed(37209);
        var stone=new Material(Resources.Load<Shader>("EastreachStone"));
        foreach(var spring in pools)
        {
            var tile=new Leaves();
            var shingle=new ShoreStones();
            int clusters=RoundToInt(spring.rx*3.8f);
            for(int j=0;j<clusters;j++)
            {
                float a=(j+rng.Value)*2*PI/clusters;
                float f=rng.Range(.84f,1.53f);
                float x=spring.x+Cos(a)*f*spring.rx,z=spring.z+Sin(a)*f*spring.rz;
                float spread=rng.Range(1.4f,5.89f);
                float shade=rng.Value;
                bool bar=Sin(a*7+1.9f*Sin(a*3))+rng.Range(-.59f,.72f)<-.23f;
                int count=(bar?8:6)+rng.Index(10);
                for(int k=0;k<count;k++)
                {
                    float u=x+rng.Range(-1,1)*spread,v=z+rng.Range(-1,1)*spread;
                    float distance=spring.Shore(u,v);
                    if(distance<.68f || distance>1.81f || Marches.RoadDistance(u,v)<1.94f)continue;
                    var ground=new Vector2(u,v);
                    bool built=false;
                    foreach(var site in Landmarks)if((ground-site).sqrMagnitude<26){built=true;break;}
                    foreach(var site in Fires)if((ground-site).sqrMagnitude<21){built=true;break;}
                    if(built)continue;
                    var pos=At(u,v);
                    float rise=pos.y-spring.level;
                    if(rise>5.14f || rise<-.44f)continue;
                    if(bar)
                    {
                        float radius=Lerp(.041f,.367f,Pow(rng.Value,3.3f));
                        if(rise>1.7f*radius && distance>1.5f)continue;
                        shingle.Add(pos,radius,rng,shade);
                        if(radius>.16f)
                        for(int i=0;i<4;i++)
                        {
                            var d=Radial(chips.Angle)*radius*chips.Range(1.13f,2.64f);
                            var chip=At(pos.x+d.x,pos.z+d.z);
                            shingle.Add(chip,chips.Range(.023f,.096f),chips,shade);
                        }
                        continue;
                    }
                    float wet=1-Blend(.14f,1.94f,rise);
                    if(wet<.31f && rng.Value>.69f)continue;
                    float size=Lerp(.41f,1.26f,wet)*rng.Range(.64f,1.21f);
                    float phase=rng.Angle;
                    // A seed-bearing rush grows with several smaller shoots
                    // on its rootstock. Fit each shoot to the sloping bank.
                    int shoots=wet>.41f?2+leaf.Index(3):1+leaf.Index(2);
                    float reach=Lerp(.61f,.39f,wet);
                    for(int i=0;i<shoots;i++)
                    {
                        var root=pos;
                        if(i>0)
                        {
                            var off=Radial(phase+2.4f*i)*reach*leaf.Range(.52f,1.35f);
                            root=At(pos.x+off.x,pos.z+off.z);
                        }
                        float h=i==0?size:size*leaf.Range(.39f,.75f);
                        Reed(tile,leaf,root-Vector3.up*.052f,h,wet,shade,i==0);
                    }
                }
            }
            Show(parent,"Dry rye",tile.Bake("Dry rye",props),straw,9,false);
            shingle.Finish(parent,props,stone);
        }
    }

    static void Reed(Leaves tile,Seed leaf,Vector3 root,float height,float wet,float dye,bool mature)
    {
        tile.Stem(root);
        var up=Vector3.up;
        var dry=Color.Lerp(new(.209f,.154f,.05f),new(.494f,.361f,.128f),dye);
        var green=Color.Lerp(new(.043f,.119f,.052f),new(.214f,.322f,.11f),dye);
        var tint=Color.Lerp(dry,green,wet*.73f+.27f*leaf.Value);
        int blades=(mature?8:4)+leaf.Index(4);
        float phase=leaf.Angle;
        // Outer blades, weighed down by salt, fold over the shoots.
        for(int i=0;i<blades;i++)
        {
            var arm=Radial(i*2.39996f+phase);
            float age=i/(float)blades;
            var across=Vector3.Cross(arm,up);
            var width=across*Min(.041f,.014f+.027f*height);
            float length=height*leaf.Range(.71f,1.143f);
            var sweep=arm*length*(.679f-.48f*age)*(1-.23f*wet);
            var crown=root+sweep*.489f+up*length*(.42f+.24f*age);
            var tip=root+sweep+across*length*leaf.Range(-.093f,.129f)+
                up*length*(.097f+.826f*age+.163f*wet);
            var heel=root+arm*height*.065f;
            var rib=Vector3.Lerp(heel,crown,.54f)-sweep*.091f+up*length*.056f;
            var paint=tint*leaf.Range(.71f,1.193f);
            if(age<.163f && mature)paint=Color.Lerp(paint,dry,.47f);
            if(mature)
            {
                tile.Strip(heel-width*.54f,heel+width*.54f,rib+width,rib-width,paint,0,.083f);
                tile.Strip(rib-width,rib+width,crown+width*.71f,crown-width*.71f,paint,.083f,.167f);
            }
            else tile.Strip(heel-width,heel+width,crown+width*.71f,crown-width*.71f,paint,0,.167f);
            tile.Strip(crown-width*.71f,crown+width*.71f,tip+width*.053f,tip-width*.053f,paint,.167f,.232f);
        }
        if(!mature || wet<.38f || leaf.Value>.52f)return;
        var axis=Radial(phase);
        var knot=root+(up*1.079f+axis*leaf.Range(.07f,.19f))*height;
        var a=axis*.014f;var b=Vector3.Cross(up,a);
        void Stalk(Vector3 edge)=>tile.Strip(root-edge,root+edge,knot+edge*.61f,knot-edge*.61f,tint,.0f,.194f);
        Stalk(a);Stalk(b);
        if(dye<.42f)
        {
            // Pendulous papyrus rays with copper-green spikelets.
            int rays=16+leaf.Index(8);
            for(int i=0;i<rays;i++)
            {
                var arm=Radial(i*2.39996f+phase);
                float radius=leaf.Range(.12f,.32f)*height;
                var rim=Vector3.Cross(arm,up)*.017f;
                var mid=knot+arm*radius*.46f+up*leaf.Range(.075f,.136f)*height;
                var tip=knot+arm*radius-up*leaf.Range(-.081f,.112f)*height;
                var paint=Color.Lerp(tint,dry,leaf.Range(.11f,.68f));
                tile.Strip(knot-rim*.62f,knot+rim*.62f,mid+rim,mid-rim,paint,.194f,.211f);
                tile.Strip(mid-rim,mid+rim,tip+rim*.36f,tip-rim*.36f,paint*1.21f,.211f,.238f);
            }
        }
        else
        {
            // Interrupted ochre heads, held above the sword leaves.
            var head=Color.Lerp(new(.235f,.063f,.023f),new(.446f,.201f,.043f),leaf.Value);
            var end=knot+up*leaf.Range(.14f,.31f)*height;
            void Head(Vector3 side)
            {
                var width=side*2.14f;
                var basePoint=knot+up*.031f;
                tile.Strip(knot-side,knot+side,basePoint+width,basePoint-width,head*.83f,.194f,.199f);
                tile.Strip(basePoint-width,basePoint+width,end+width*.91f,end-width*.91f,head,.199f,.232f);
                tile.Strip(end-width*.91f,end+width*.91f,end+up*.043f+side*.42f,end+up*.043f-side*.42f,dry,.232f,.237f);
            }
            Head(a);Head(b);
        }
    }

    // Small stones are rendered in one batch per basin, with an index
    // range and an independent fracture volume for each individual stone.
    sealed class ShoreStones
    {
        readonly List<Vector3> points=new();
        readonly List<Vector2> tags=new();
        readonly List<Color> colors=new();
        readonly List<int> indices=new();
        readonly List<Breakables.Pebble> stones=new();
        void Vertex(Vector3 point,Color tint)
        {
            points.Add(point);tags.Add(new(-6,0));colors.Add(tint);
        }
        void Face(int a,int b,int c)
        {
            indices.Add(a);indices.Add(b);indices.Add(c);
        }
        internal void Add(Vector3 pos,float radius,Seed rng,float shade)
        {
            int start=points.Count;
            float height=radius*rng.Range(.41f,1.13f);
            var axis=Radial(rng.Angle)*radius;
            var across=Vector3.Cross(axis,Vector3.up)*rng.Range(.52f,.97f);
            var tint=Color.Lerp(new(.27f,.144f,.072f),new(.682f,.426f,.257f),shade)*rng.Range(.63f,1.15f);
            const int n=5;
            for(int i=0;i<n;i++)
            {
                float angle=(i+rng.Range(-.18f,.18f))*2*PI/n;
                var side=(axis*Cos(angle)+across*Sin(angle))*rng.Range(.76f,1.3f);
                Vertex(pos+side-Vector3.up*(.69f*radius),tint*.49f);
                Vertex(pos+side*.73f+Vector3.up*height*rng.Range(.39f,.91f),tint);
                int a=start+2*i,b=start+2*((i+1)%n);
                Face(a,a+1,b);Face(b,a+1,b+1);Face(a+1,start+2*n,b+1);
            }
            Vertex(pos+Vector3.up*height+axis*.115f,tint*1.09f);
            stones.Add(new(pos,radius,height,indices.Count));
        }
        internal void Finish(Transform parent,Breakables props,Material stone)
        {
            if(stones.Count==0)return;
            var mesh=new Mesh{name="Scree"};
            mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetUVs(0,tags);
            mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
            Show(parent,mesh.name,mesh,stone,9,false);
            props.Gravel(mesh,stones,indices);
        }
    }
}
