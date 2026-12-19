using System.Collections.Generic;
using UnityEngine;

// A removable surface over a shallow, permanent stone foundation.
internal sealed class Paving
{
    readonly GameObject root;
    readonly Material stone;
    readonly BoxCollider[,] tiles=new BoxCollider[16,16];
    readonly float[,] wear=new float[16,16];
    readonly List<GameObject> rubble=new();
    readonly Dictionary<Collider,float> chips=new();
    GameObject surface,intact;

    public Paving(Material material)
    {
        stone=material;
        root=new GameObject("Paving");
        for(int x=0;x<16;x++)
        for(int z=0;z<16;z++)
        {
            var tile=root.AddComponent<BoxCollider>();
            tile.sharedMaterial=Debris.Stone;
            tile.center=new Vector3(x-7.5f,-.09f,z-7.5f);
            tile.size=new Vector3(1,.18f,1);
            tiles[x,z]=tile;
        }
    }

    internal void ClearRubble()
    {
        foreach(var go in rubble)
        {
            go.SetActive(false);
            Object.Destroy(go.GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(go);
        }
        rubble.Clear();
        chips.Clear();
        if(surface && surface!=intact) RetireSurface();
    }

    public void Restore()
    {
        System.Array.Clear(wear,0,wear.Length);
        if(!intact)
        {
            Rebuild();
            intact=surface;
        }
        if(surface==intact)return;
        foreach(var tile in tiles) if(!tile.enabled)tile.enabled=true;
        surface=intact;
        surface.SetActive(true);
    }

    void RetireSurface()
    {
        surface.SetActive(false);
        if(surface!=intact)
        {
            Object.Destroy(surface.GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(surface);
        }
        surface=null;
    }

    void Rebuild()
    {
        if(surface) RetireSurface();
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

    internal bool Loose(Collider col)=>chips.ContainsKey(col);
    internal bool Grind(Collider col,SpellLoad load)
    {
        if(!chips.TryGetValue(col,out float wear))return false;
        wear+=load.Against(SpellLoad.Material.Stone);
        if(wear<26){chips[col]=wear;return true;}
        chips.Remove(col);
        var go=col.gameObject;
        rubble.Remove(go);
        go.SetActive(false);
        Object.Destroy(go.GetComponent<MeshFilter>().sharedMesh);
        Object.Destroy(go);
        return true;
    }

    // Only the paving immediately under a light bolt takes wear. A heavy
    // press can dislodge several courses and send the fragments outwards.
    public int Break(Vector3 point,Vector3 direction,SpellLoad? load=null,float radius=1.27f)
    {
        if(Mathf.Abs(point.x)>8+radius || Mathf.Abs(point.z)>8+radius || Mathf.Abs(point.y)>radius+.18f)return 0;
        int count=0;
        for(int x=0;x<16;x++)
        for(int z=0;z<16;z++)
        {
            var tile=tiles[x,z];
            if(!tile.enabled)continue;
            var distance=Vector3.Distance(tile.center,point);
            if(distance>radius)continue;
            if(load is SpellLoad hit)
            {
                float edge=Mathf.InverseLerp(.74f,radius,distance);
                wear[x,z]+=hit.At(edge).Against(SpellLoad.Material.Stone);
                if(wear[x,z]<83)continue;
            }
            tile.enabled=false;
            count++;
            for(int i=0;i<4 && rubble.Count<48;i++)
            {
                var offset=new Vector3((i%2)*.5f-.25f,0,(i/2)*.5f-.25f);
                var batch=new Masonry();
                batch.Block(Vector3.zero,new(.45f,.15f,.39f),new Color(.23f,.21f,.19f),.8f,6);
                var chip=batch.Build("Broken cobbles",stone);
                chip.transform.position=tile.center+offset;
                var hull=chip.AddComponent<MeshCollider>();
                hull.convex=true;
                hull.sharedMaterial=Debris.Stone;
                var body=Debris.Body(hull,Debris.Volume(hull.sharedMesh.bounds.size,chip.transform)*Debris.StoneDensity*.60f);
                // Lift from the underside, strongest directly under contact.
                var delta=Vector3.ProjectOnPlane(chip.transform.position-point,Vector3.up);
                float strength=Mathf.Clamp01(1-delta.magnitude/1.55f);
                var wave=(Vector3.ProjectOnPlane(direction,Vector3.up)*1.9f+delta.normalized*2.3f+Vector3.up*4.2f)*strength;
                Debris.Strike(body,hull.ClosestPoint(point+Vector3.down*.24f),wave*(load?.Push??1));
                rubble.Add(chip);
                chips.Add(hull,0);
            }
        }
        if(count>0) Rebuild();
        return count;
    }
}
