using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class Westreach
{
    const int Turf=24;
    // The outer terrain has a two metre grid. All patches in a province
    // read that same small height map. No per-blade GameObjects or updates.
    internal static void Grass(Transform parent,int west,int south,int size,float line=52,
        System.Func<float,float,bool> omit=null,bool burnt=false)
    {
        var meadow=FieldFinish("Bentgrass");
        var shade=Resources.Load<Shader>("WestreachGrass");
        if(!meadow || !shade)return;
        int n=size/2+1,span=Turf/2;
        var data=new ushort[n*n*4];
        for(int j=0;j<n;j++)
        for(int i=0;i<n;i++)
        {
            int x=west+2*i,z=south+2*j,k=(j*n+i)*4;
            float h=Marches.Height(x,z);
            data[k]=FloatToHalf(h);
            if(h>line || Marches.WaterDepth(x,z)>.025f || (omit!=null && omit(x,z)))continue;
            data[k+1]=FloatToHalf(Min(8,Marches.RoadDistance(x,z)));
            data[k+2]=FloatToHalf(PerlinNoise(x*.081f,z*.081f));
            data[k+3]=FloatToHalf(Clamp01((line-h)*.097f));
        }
        var relief=new Texture2D(n,n,TextureFormat.RGBAHalf,false,true)
            {name="Outer verges",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        relief.SetPixelData(data,0);
        relief.Apply(false,true);
        var mat=new Material(shade){name="Windblown fescue",enableInstancing=true};
        mat.SetTexture("_Brush",meadow.GetTexture("_Brush"));
        mat.SetTexture("_Ground",relief);
        mat.SetVector("_Region",new(west,south,n-2,burnt?2:line>80?1:0));
        var rand=new Sequence(11569+west*71+south);
        var field=new[]{Fescue(rand),Fescue(rand)};
        for(int j=0;j+span<n;j+=span)
        for(int i=0;i+span<n;i+=span)
        {
            float low=float.MaxValue,high=float.MinValue;
            bool any=false;
            for(int v=0;v<=span;v++)
            for(int u=0;u<=span;u++)
            {
                int k=((j+v)*n+i+u)*4;
                float h=HalfToFloat(data[k]);
                low=Min(low,h);high=Max(high,h);
                any|=data[k+1]!=0 && data[k+3]!=0;
            }
            if(!any)continue;
            var r=Render(parent,"Fescue",field[rand.Pick(field.Length)],mat,16,false);
            r.transform.position=new(west+2*i,(low+high)*.5f,south+2*j);
            r.localBounds=new(new(Turf*.5f,.4f,Turf*.5f),new(Turf+2,high-low+3,Turf+2));
        }
    }

    static Mesh Fescue(Sequence rand)
    {
        const int tufts=2048,vertices=tufts*8;
        var p=new Vector3[vertices];
        var roots=new Vector2[vertices];
        var uv=new Vector2[vertices];
        var variation=new Color32[vertices];
        var triangles=new int[tufts*12];
        for(int i=0;i<tufts;i++)
        {
            Vector3 root=new(rand.Unit*Turf,0,rand.Unit*Turf);
            float angle=rand.Unit*PI,height=rand.Range(.21f,.56f);
            var tint=new Color(rand.Unit,rand.Unit,rand.Unit);
            for(int card=0;card<2;card++)
            {
                int a=i*8+card*4,b=i*12+card*6;
                var side=Radial(angle+card*1.54f)*rand.Range(.27f,.45f);
                var tip=root+height*(Vector3.up+Radial(angle+1.57f)*rand.Range(-.27f,.27f));
                p[a]=root-side;p[a+1]=root+side;p[a+2]=tip+side;p[a+3]=tip-side;
                int block=rand.Pick(4);
                var start=new Vector2((block&1)*.5f+.005f,(block>>1)*.5f+.005f);
                uv[a]=start;uv[a+1]=start+Vector2.right*.49f;
                uv[a+2]=start+Vector2.one*.49f;uv[a+3]=start+Vector2.up*.49f;
                for(int v=a;v<a+4;v++){roots[v]=new(root.x,root.z);variation[v]=tint;}
                triangles[b]=a;triangles[b+1]=a+1;triangles[b+2]=a+2;
                triangles[b+3]=a;triangles[b+4]=a+2;triangles[b+5]=a+3;
            }
        }
        var mesh=new Mesh{name="Fescue",vertices=p,uv=uv,uv2=roots,colors32=variation,triangles=triangles};
        mesh.UploadMeshData(true);
        return mesh;
    }
}
