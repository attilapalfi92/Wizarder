using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

internal sealed partial class Marches
{
    const int TileSize=48, MeadowSize=24;
    void LayLand()
    {
        var saved=state;
        InitState(9226);
        var surface=new Texture2D(CoreSamples,CoreSamples,TextureFormat.RGBAHalf,false,true)
            {name="Ground elevations and verges",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        var data=new ushort[CoreSamples*CoreSamples*4];
        for(int z=(int)CoreSouth;z<=North;z++)
        for(int x=(int)CoreWest;x<=CoreEast;x++)
        {
            int i=Index(x,z);
            data[i*4]=FloatToHalf(Relief.y[i]);
            data[i*4+1]=FloatToHalf(LanternKilns.Protect(x,z)?0:Relief.road[i]);
            data[i*4+2]=FloatToHalf(PerlinNoise(x*.091f,z*.091f));
            data[i*4+3]=FloatToHalf(Fen(x,z));
        }
        surface.SetPixelData(data,0);
        surface.Apply(false,true);
        grass.SetTexture("_Relief",surface);
        grass.SetVector("_Extent",new Vector4(.5f-CoreWest,.5f-CoreSouth,1f/CoreSamples,Waterline));
        var land=new GameObject("The Marches").transform;
        var indices=new int[TileSize*TileSize*6];
        allFaces=indices;
        for(int u=0;u<TileSize;u++)
        for(int v=0;v<TileSize;v++)
        {
            int n=v*(TileSize+1)+u;
            int i=(v*TileSize+u)*6;
            indices[i]=n;indices[i+1]=n+TileSize+1;indices[i+2]=n+TileSize+2;
            indices[i+3]=n;indices[i+4]=n+TileSize+2;indices[i+5]=n+1;
        }
        var fields=new[]{Field(),Field(),Field()};
        for(int x=(int)CoreWest;x<CoreEast;x+=TileSize)
        for(int z=(int)CoreSouth;z<North;z+=TileSize)
        {
            var tile=Tile(x,z,indices);
            tile.transform.SetParent(land,false);
            for(int u=x;u<x+TileSize;u+=MeadowSize)
            for(int v=z;v<z+TileSize;v+=MeadowSize)
            {
                // Leave the entire fringe to the continuous, per-blade
                // sand and snow masks. Cull only the fully dry interior.
                if(v+MeadowSize<=-271 && v>=-370 && u+MeadowSize<=85)continue;
                float low=float.MaxValue,high=float.MinValue;
                for(int i=0;i<=MeadowSize;i++)
                for(int j=0;j<=MeadowSize;j++)
                {
                    float h=Relief.y[Index(u+i,v+j)];
                    low=Min(low,h);high=Max(high,h);
                }
                var patch=fields[Range(0,fields.Length)];
                // Above 52 m even the last blade is fully buried. Leave
                // those patches out of the depth and forward passes.
                if(low>52.1f)continue;
                var go=new GameObject("Bentgrass"){layer=16};
                go.transform.SetParent(tile.transform,false);
                go.transform.position=new(u,0,v);
                go.AddComponent<MeshFilter>().sharedMesh=patch;
                var r=go.AddComponent<MeshRenderer>();
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.sharedMaterial=grass;
                r.localBounds=new(new(MeadowSize*.5f,(low+high)*.5f+.6f,MeadowSize*.5f),
                    new(MeadowSize+2,high-low+3,MeadowSize+2));
            }
        }
        state=saved;
    }

    GameObject Tile(int x,int z,int[] indices)
    {
        const int size=(TileSize+1)*(TileSize+1);
        var vertices=new Vector3[size];
        var normals=new Vector3[size];
        var masks=new Color32[size];
        int n=0;
        for(int b=z;b<=z+TileSize;b++)
        for(int a=x;a<=x+TileSize;a++)
        {
            int i=Index(a,b);
            float h=Relief.y[i];
            float l=Relief.y[a==CoreWest?i:i-1],r=Relief.y[a==CoreEast?i:i+1];
            float t=Relief.y[b==North?i:i+CoreSamples],s=Relief.y[b==CoreSouth?i:i-CoreSamples];
            vertices[n]=new(a,h,b);
            normals[n]=a==CoreWest || a==CoreEast || b==CoreSouth ?
                NormalAt(a,b,Pitch):new Vector3(l-r,2,s-t).normalized;
            masks[n]=new Color(Clamp01(Relief.road[i]/8),PerlinNoise(a*.13f,b*.13f),Fen(a,b),
                Clamp01(.71f-(l+r+t+s-4*h)*.65f));
            n++;
        }
        MatchVerge(x,z,normals,masks);
        var mesh=new Mesh{name="Downland",vertices=vertices,normals=normals,colors32=masks,triangles=indices};
        var tile=new GameObject("Downland");
        AddPatch(x,z,1,tile,mesh);
        return tile;
    }

    // Reuse three patches across the realm. Each card samples the terrain
    // in the vertex shader. No streaming, allocations or CPU updates.
    static Mesh Field()
    {
        var field=new Batch();
        var roots=new List<Vector2>();
        for(int i=0;i<4350;i++)
        {
            float a=value*MeadowSize,b=value*MeadowSize;
            Vector3 p=new(a,0,b);
            var tint=new Color(value,value,value);
            float h=Range(.17f,.53f);
            for(int k=0;k<2;k++)
            {
                var dir=Quaternion.Euler(0,92*k+i*131,0)*Vector3.right;
                var bend=Vector3.Cross(dir,Vector3.up)*Range(-.27f,.27f)+Vector3.right*.12f;
                field.Blade(p,dir*Range(.2f,.38f),p+(Vector3.up+bend)*h,tint);
                var block=new Vector2((i+k)%2,(i/2+k)%2);
                for(int j=field.uv.Count-4;j<field.uv.Count;j++)
                    field.uv[j]=(field.uv[j]*.98f+block+Vector2.one*.01f)*.5f;
                for(int j=0;j<4;j++)roots.Add(new(a,b));
            }
        }
        var mesh=new Mesh{name="Windblown verges"};
        mesh.SetVertices(field.v);
        mesh.SetColors(field.c);
        mesh.SetUVs(1,roots);
        mesh.SetUVs(0,field.uv);
        mesh.SetTriangles(field.tris,0);
        mesh.UploadMeshData(true);
        return mesh;
    }
}
