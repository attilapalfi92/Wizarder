using System.Collections.Generic;
using UnityEngine;

// A removable surface over a shallow, permanent stone foundation.
internal sealed class Paving
{
    readonly GameObject root;
    readonly Material stone;
    readonly BoxCollider[,] tiles=new BoxCollider[16,16];
    readonly List<GameObject> rubble=new();
    GameObject surface;

    public Paving(Material material)
    {
        stone=material;
        root=new GameObject("Paving");
        for(int x=0;x<16;x++)
        for(int z=0;z<16;z++)
        {
            var tile=root.AddComponent<BoxCollider>();
            tile.center=new Vector3(x-7.5f,-.09f,z-7.5f);
            tile.size=new Vector3(1,.18f,1);
            tiles[x,z]=tile;
        }
    }

    public void Reset()
    {
        foreach(var tile in tiles) tile.enabled=true;
        foreach(var go in rubble)
        {
            go.SetActive(false);
            Object.Destroy(go.GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(go);
        }
        rubble.Clear();
        Rebuild();
    }

    void Rebuild()
    {
        if(surface)
        {
            surface.SetActive(false);
            Object.Destroy(surface.GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(surface);
        }
        var batch=new Masonry();
        var state=Random.state;
        Random.InitState(118);
        foreach(var tile in tiles)
        {
            var a=tile.center+new Vector3(-.5f,.09f,-.5f);
            var b=a+Vector3.forward;
            var c=b+Vector3.right;
            var d=a+Vector3.right;
            var low=Vector3.down*.18f;
            if(tile.enabled)
            {
                batch.Polygon(new[]{a,b,c,d},tile.center,new Color(.23f,.23f,.24f),-4);
                if(Mathf.Abs(a.x)>5 || Mathf.Abs(a.z)>5)
                    for(int i=0;i<4;i++)
                    {
                        float s=Random.Range(.03f,.18f);
                        batch.Block(a+new Vector3(Random.value,0,Random.value),new(s,s*.68f,s*.74f),
                            new Color(.16f,.15f,.14f),.51f,5,Random.value*180);
                    }
            }
            else
            {
                var corners=new[]{a,b,c,d};
                for(int j=0;j<4;j++)
                {
                    var v=corners[j]; var w=corners[(j+1)%4];
                    batch.Polygon(new[]{v,w,w+low,v+low},2*v-tile.center,new Color(.16f,.14f,.13f),-2);
                }
            }
        }
        Random.state=state;
        batch.Polygon(new Vector3[]{new(-10,-.18f,-10),new(-10,-.18f,10),new(10,-.18f,10),new(10,-.18f,-10)},
            Vector3.down,new Color(.16f,.15f,.14f),-5);
        surface=batch.Build("Cobbles",stone);
    }

    public int Break(Vector3 point,Vector3 direction)
    {
        int count=0;
        foreach(var tile in tiles)
        {
            if(!tile.enabled || Vector3.Distance(tile.center,point)>1.27f) continue;
            tile.enabled=false;
            count++;
            if(rubble.Count>=48) continue;
            var batch=new Masonry();
            batch.Block(Vector3.zero,new(.43f,.15f,.36f),new Color(.23f,.21f,.19f),.8f,6);
            var chip=batch.Build("Broken cobbles",stone);
            chip.transform.position=tile.center+Vector3.up*.23f;
            chip.AddComponent<BoxCollider>();
            var body=chip.AddComponent<Rigidbody>();
            body.linearVelocity=direction*1.8f+Vector3.up*Random.Range(1.5f,3.4f);
            body.angularVelocity=Random.insideUnitSphere*7;
            rubble.Add(chip);
        }
        if(count>0) Rebuild();
        return count;
    }
}
