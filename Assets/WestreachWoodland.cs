using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Reuse the bark, crown and distant geometry already made by the Marches.
// Broadleaved stands have their own green and russet palettes. A whole
// stand shares its meshes, but each trunk is a separate spell target.
internal static partial class Westreach
{
    internal sealed class Sequence
    {
        readonly System.Random source;
        internal Sequence(int seed)=>source=new(seed);
        internal float Unit=>(float)source.NextDouble();
        internal int Pick(int count)=>source.Next(count);
        internal float Range(float lo,float hi)=>Lerp(lo,hi,Unit);
    }
    static Vector3 Ground(float x,float z,float offset=0)=>new(x,Marches.Height(x,z)+offset,z);
    internal static Vector3 Radial(float angle)=>new(Cos(angle),0,Sin(angle));
    internal static Material FieldFinish(string name)
    {
        var sample=GameObject.Find(name);
        if(sample && sample.TryGetComponent<MeshRenderer>(out var r))return r.sharedMaterial;
        // A sector may have streamed out before our generation stage.
        foreach(var mesh in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            if(mesh.name==name)return mesh.sharedMaterial;
        return null;
    }
    internal static MeshRenderer Render(Transform parent,string name,Mesh shape,Material material,int layer,bool shadows)
    {
        var item=new GameObject(name){layer=layer};
        item.transform.SetParent(parent,false);
        item.AddComponent<MeshFilter>().sharedMesh=shape;
        var r=item.AddComponent<MeshRenderer>();
        r.sharedMaterial=material;
        if(!shadows)r.shadowCastingMode=ShadowCastingMode.Off;
        return r;
    }

    internal sealed class Stand
    {
        readonly Mesh trunk,leaves,distant;
        readonly Material wood,foliage;
        readonly float size;
        readonly string name;
        internal Stand(Breakables.Part tree,Material leaf,float hue)
        {
            size=tree.ashSize;
            name=tree.obj.name;
            trunk=tree.mesh;
            wood=tree.obj.GetComponent<MeshRenderer>().sharedMaterial;
            foliage=leaf;
            var near=tree.leaves.GetComponent<MeshFilter>().sharedMesh;
            var lod=tree.obj.GetComponent<LODGroup>().GetLODs()[1];
            var far=lod.renderers[0].GetComponent<MeshFilter>().sharedMesh;
            if(name=="Silver fir")
            {
                leaves=near;distant=far;
                return;
            }
            if(hue>=0)name="Hartwood ash";
            leaves=hue<0?near:Paint(near,hue);
            distant=hue<0?Object.Instantiate(far):Paint(far,hue);
            FarStem(distant,size);
        }
        static Mesh Paint(Mesh mesh,float hue)
        {
            var result=Object.Instantiate(mesh);
            var c=result.colors;
            var pos=result.vertices;
            var lower=Color.Lerp(new(.046f,.179f,.073f),new(.139f,.167f,.033f),hue);
            var upper=Color.Lerp(new(.315f,.641f,.238f),new(.831f,.781f,.191f),hue);
            for(int i=0;i<c.Length;i+=4)
            {
                // The exposed side turns first. Colour whole sprays so
                // the gradient survives a change of LOD or a grazing spell.
                var p=(pos[i]+pos[i+2])*.5f;
                float light=Blend(result.bounds.min.y,result.bounds.max.y,p.y);
                float season=Blend(.56f,1,hue)*Blend(.41f,1.19f,.661f*light+.571f*Sin(p.x+p.z*.576f));
                var tip=Color.Lerp(upper,new(1.149f,.39f,.052f),season);
                for(int j=i;j<i+4;j++)
                    c[j]=Color.Lerp(lower,tip,Clamp01(c[j].r*.49f+c[j].g*.219f))*(.746f+.371f*light);
            }
            result.colors=c;
            return result;
        }
        static void FarStem(Mesh mesh,float size)
        {
            // The original ash keeps its detailed trunk even at long range.
            // In a whole valley, two tapered strips per distant trunk suffice.
            int count=mesh.vertexCount;
            var v=new List<Vector3>(count+8);mesh.GetVertices(v);
            var uv=new List<Vector2>(count+8);mesh.GetUVs(0,uv);
            var tint=new List<Color>(count+8);mesh.GetColors(tint);
            var indices=new List<int>();mesh.GetTriangles(indices,0);
            for(int i=0;i<2;i++)
            {
                int n=v.Count;
                var side=Radial(i*PI*.5f);
                v.Add((-Vector3.up*.61f-side*.37f)*size);
                v.Add((-Vector3.up*.61f+side*.37f)*size);
                v.Add((Vector3.up*5.71f+side*.11f)*size);
                v.Add((Vector3.up*5.71f-side*.11f)*size);
                indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                for(int j=0;j<4;j++)
                {
                    uv.Add(new(Marches.AshPage*.5f,.05f));
                    tint.Add(new(.173f,.113f,.071f));
                }
            }
            mesh.SetVertices(v);mesh.SetColors(tint);mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        }
        internal void Plant(Breakables props,Transform parent,float x,float z,float scale,float yaw,bool tall=false)
        {
            int layer=tall?15:14;
            var body=Render(parent,name,trunk,wood,layer,true);
            var t=body.transform;
            t.SetPositionAndRotation(Ground(x,z,-.25f*scale),Quaternion.Euler(0,yaw,0));
            t.localScale=Vector3.one*(scale/size);
            var crown=Render(t,"Crown",leaves,foliage,layer,true);
            var far=Render(t,"Distant tree",distant,foliage,layer,false);
            var group=t.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[]{
                new LOD(.29f,new Renderer[]{body,crown}),
                new LOD(.014f,new Renderer[]{far})
            });
            group.RecalculateBounds();
            props.Add(t.gameObject,ashSize:size,material:SpellLoad.Material.Wood).leaves=crown.gameObject;
        }
    }

    // A clear wedge between the trees allows a landmark to reappear after
    // a bend in the path. It widens near the object to keep the base visible.
    static bool Sight(Vector2 at,Vector2 start,Vector2 end,float width)
    {
        var v=end-start;
        float t=Clamp01(Vector2.Dot(v,at-start)/v.sqrMagnitude);
        float r=width*(.64f+.36f*t);
        return (at-start-t*v).sqrMagnitude<r*r;
    }
    static bool Clearing(float x,float z,float radius)
    {
        if(Reserved(x,z,radius))return true;
        var p=new Vector2(x,z);
        return Sight(p,Fires[0],Landmarks[1],10+radius) ||
               Sight(p,new(-625,-133),Landmarks[1],8+radius) ||
               Sight(p,new(-430,-361),Landmarks[3],10+radius) ||
               Sight(p,new(-832,-489),Landmarks[4],10+radius) ||
               Sight(p,new(-796,-868),new(-778,-1116),12+radius);
    }
    static void Forest(Breakables props,Transform parent)
    {
        var ash=new List<Stand>();
        var fir=new List<Stand>();
        var seen=new HashSet<Mesh>();
        Material leaf=null;
        foreach(var p in props.Originals)
        {
            if(!p.leaves || p.ashSize<=0 || !seen.Add(p.mesh))continue;
            if(p.obj.name=="Silver fir" && fir.Count<5)
                fir.Add(new(p,p.leaves.GetComponent<MeshRenderer>().sharedMaterial,0));
            if(p.obj.name=="Amber ash" && ash.Count<6)
            {
                leaf??=new Material(p.leaves.GetComponent<MeshRenderer>().sharedMaterial){enableInstancing=true};
                ash.Add(new(p,leaf,ash.Count==0?-1:(ash.Count-1)*.25f));
            }
            if(ash.Count==6 && fir.Count==5)break;
        }
        var rand=new Sequence(187035);
        // The old ash visible over the tree line is fully cuttable.
        var centre=Landmarks[1];
        ash[0].Plant(props,parent,centre.x,centre.y,4.16f,72,true);
        for(int u=-996;u< -349;u+=12)
        for(int v=-791;v< -41;v+=12)
        {
            float x=u+rand.Range(1,11),z=v+rand.Range(1,11);
            float road=Marches.RoadDistance(x,z),y=Marches.Height(x,z);
            if(road<4.9f || y>102 || Clearing(x,z,2.1f))continue;
            float density=PerlinNoise(x*.021f+42,z*.024f+17);
            float chance=(.31f+.96f*density)*Blend(101,45,y);
            if(road<14)chance+=.22f*Blend(91,48,y);
            if(rand.Unit>chance)continue;
            float grade=Abs(Marches.Height(x-1,z)-Marches.Height(x+1,z))+
                        Abs(Marches.Height(x,z-1)-Marches.Height(x,z+1));
            if(grade>1.92f)continue;
            bool conifer=rand.Unit<.19f+.73f*Blend(13,62,y)+.11f*Sin(z*.043f);
            var list=conifer?fir:ash;
            var plant=list[rand.Pick(list.Count)];
            float height=rand.Range(1.16f,2.38f)*Lerp(1,.46f,Blend(45,90,y));
            if(!conifer)height=Min(height,road*.29f);
            plant.Plant(props,parent,x,z,height,rand.Range(0,360));
        }
        HeartwoodBarrow.Grove(props,parent,ash,fir);
    }

    internal sealed class Sprays
    {
        readonly List<Vector3> v=new();
        readonly List<Vector2> uv=new();
        readonly List<Color> tint=new();
        readonly List<int> tris=new();
        internal void Leaf(int page,Vector3 root,Vector3 across,Vector3 end,float light)
        {
            int i=v.Count;
            v.Add(root-across);v.Add(root+across);v.Add(end+across);v.Add(end-across);
            var corner=new Vector2(page%4,page/4)*.25f+Vector2.one*.0025f;
            uv.Add(corner);uv.Add(corner+Vector2.right*.245f);
            uv.Add(corner+Vector2.one*.245f);uv.Add(corner+Vector2.up*.245f);
            var shade=Color.white*light;
            tint.Add(shade*.34f);tint.Add(shade*.34f);tint.Add(shade);tint.Add(shade);
            tris.Add(i);tris.Add(i+1);tris.Add(i+2);tris.Add(i);tris.Add(i+2);tris.Add(i+3);
        }
        internal void Finish(Transform parent,Material material,Vector3 origin,Breakables props)
        {
            if(v.Count==0)return;
            var mesh=new Mesh{name="Woodland floor"};
            mesh.SetVertices(v);mesh.SetColors(tint);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
            props.Underbrush(mesh,v,origin,uv);
            mesh.UploadMeshData(true);
            var r=Render(parent,"Ground cover",mesh,material,16,false);
            r.transform.position=origin;
            v.Clear();tint.Clear();tris.Clear();uv.Clear();
        }
    }
    // A tall tree needs space around a ruin. Low grass should instead
    // grow between its pillars and points of rubble, right up to the door.
    static bool Swept(float x,float z)
    {
        if(HeartwoodBarrow.Swept(x,z))return true;
        float dx=x-Landmarks[2].x,dz=z-Landmarks[2].y;
        if(Abs(.08716f*dx-.99619f*dz)<6.48f && Abs(.99619f*dx+.08716f*dz)<8.71f)return true;
        foreach(var p in Fires)
        {
            dx=x-p.x;dz=z-p.y;
            if(dx*dx+dz*dz<18)return true;
        }
        return false;
    }
    static void GroundCover(Transform parent,Breakables props)
    {
        // Reuse the live herbarium. Brush applies the same spell gusts and
        // burn scars to these clumps as it does to the bank of the old fen.
        var material=FieldFinish("Ground cover");
        if(!material)return;
        var rand=new Sequence(7172);
        var plants=new Sprays();
        for(int u=-1008;u< -336;u+=Cell)
        for(int v=-776;v< -8;v+=Cell)
        {
            var centre=Ground(u+24,v+24);
            for(int j=0;j<137;j++)
            {
                float x=u+rand.Unit*Cell,z=v+rand.Unit*Cell;
                var p=Ground(x,z,-.031f);
                if(p.y>79 || Marches.RoadDistance(x,z)<2.18f || Swept(x,z))continue;
                if(Abs(p.y-Marches.Height(x+.69f,z-.42f))>.54f)continue;
                bool flower=PerlinNoise(x*.093f,z*.079f)+rand.Unit*.35f>.77f;
                int page=flower?3+rand.Pick(5):rand.Pick(3);
                float h=rand.Range(.37f,.93f)*(flower?.83f:1);
                for(int k=0;k<(flower?3:6);k++)
                {
                    var dir=Radial(j*1.49f+k*2.39f);
                    var end=dir*(flower?.14f:rand.Range(.52f,1.14f))+
                            Vector3.up*rand.Range(flower?.86f:.31f,1.13f);
                    var side=Vector3.Cross(dir,Vector3.up)*(h*(flower?.43f:.32f));
                    plants.Leaf(page,p-centre,side,p-centre+h*end,rand.Range(.74f,1.26f)*(flower?1.54f:1));
                }
            }
            plants.Finish(parent,material,centre,props);
        }
    }

    // A jointed mass of slanting strata. The paint channels are those of
    // Outcrop.shader, including its per-face lichen and lee-side snow masks.
    static Mesh WeatheredStone(Sequence rand,bool alpine)
    {
        var m=new Masonry();
        int slabs=rand.Pick(3)+1;
        for(int k=0;k<slabs;k++)
        {
            var shift=Radial(2.39f*k)*(.57f*k);
            var lean=Radial(rand.Range(0,6.28f))*.38f;
            float height=(1+.51f*rand.Unit)*(alpine?2.5f:1.26f)/(1+.45f*k);
            float scale=1/(1+.32f*k);
            const int count=8;
            var lower=new Vector3[count];
            for(int row=0;row<=4;row++)
            {
                var upper=new Vector3[count];
                float t=(row-1)*.3333f;
                for(int i=0;i<count;i++)
                {
                    var arm=Radial(.7854f*i+.23f*Sin(i+3.92f*k));
                    arm.z*=.78f;
                    var point=arm*(scale*rand.Range(.87f,1.15f)*Lerp(1.13f,.55f,t*t));
                    point.y=row==0?-1.33f:t*height+.212f*arm.x+rand.Range(-.17f,.16f);
                    upper[i]=point+shift+lean*t;
                }
                var tint=new Color(rand.Range(.78f,1.12f),0,alpine?.09f:.69f,alpine?.97f:0);
                if(row==0)m.Polygon(upper,shift,tint,-2);
                else
                {
                    for(int i=0;i<count;i++)
                    {
                        int next=(i+1)%count;
                        var inside=shift+lean*t+Vector3.up*(height*t-.21f);
                        m.Polygon(new[]{lower[i],lower[next],upper[next]},inside,tint,-2);
                        m.Polygon(new[]{lower[i],upper[next],upper[i]},inside,tint,-2);
                    }
                }
                if(row==4)m.Polygon(upper,shift,tint,-2);
                lower=upper;
            }
        }
        return m.Geometry("Western granite");
    }
    static void Talus(Breakables props,Transform parent)
    {
        var rand=new Sequence(10593);
        var finish=FieldFinish("Bedrock");
        if(!finish)
        {
            finish=new Material(Resources.Load<Shader>("Outcrop"));
            finish.SetTexture("_Sandstone",Resources.Load<Texture2D>("Library/mossy_sandstone"));
            finish.SetTexture("_Lichen",Resources.Load<Texture2D>("Library/lichen_rock"));
        }
        Gorge(props,parent,finish);
        var rocks=new Mesh[12];
        for(int i=0;i<rocks.Length;i++)rocks[i]=WeatheredStone(rand,i>=6);
        for(int u=-998;u< -352;u+=27)
        for(int v=-1344;v< -40;v+=27)
        {
            float x=u+rand.Range(1,23),z=v+rand.Range(1,23);
            float y=Marches.Height(x,z);
            bool high=y>92;
            float slope=Abs(y-Marches.Height(x+1,z))+Abs(y-Marches.Height(x,z-1));
            if(rand.Unit>(high?.53f:.28f)+Min(.31f,slope*.16f))continue;
            float size=rand.Range(.81f,high?4.23f:2.43f);
            if(high && slope>1.34f)size*=1.5f;
            if(Marches.RoadDistance(x,z)<3.9f+size*2.14f || Clearing(x,z,size*2))continue;
            var mesh=rocks[rand.Pick(6)+(high?6:0)];
            var rock=Render(parent,"Western granite",mesh,finish,14,true).gameObject;
            rock.transform.SetPositionAndRotation(new(x,y-.15f*size,z),Quaternion.Euler(0,rand.Range(0,360),0));
            rock.transform.localScale=Vector3.one*size;
            props.buildings.Register(rock,Clamp(RoundToInt(size*2),2,10),material:SpellLoad.Material.Rock);
        }
    }
}
