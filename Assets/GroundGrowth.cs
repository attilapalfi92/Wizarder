using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// A cluster of flexible stalks needs a hit test, not a rigidbody. Index
// the root once, then look only along an actual spell's travelled segment.
// This also lets a bolt mow a strip of flowers without stopping mid-flight.
internal sealed partial class Breakables
{
    internal readonly struct Pebble
    {
        internal readonly Vector3 at;
        internal readonly float width,height;
        internal readonly int end;
        internal Pebble(Vector3 at,float width,float height,int end)
        {
            this.at=at;this.width=width;this.height=height;this.end=end;
        }
    }
    sealed class Scree
    {
        internal readonly Mesh mesh;
        internal readonly List<Pebble> stones;
        internal readonly bool[] removed;
        readonly List<int> original;
        internal Scree(Mesh mesh,List<Pebble> stones,List<int> indices)
        {
            this.mesh=mesh;this.stones=stones;original=indices;removed=new bool[stones.Count];
        }
        // Keep vertices and normals shared. Removing whole stones from the
        // index buffer removes their silhouettes from depth and shadows too.
        internal void Rebuild(List<int> live)
        {
            live.Clear();
            int start=0;
            for(int i=0;i<stones.Count;i++)
            {
                int end=stones[i].end;
                if(!removed[i])for(int j=start;j<end;j++)live.Add(original[j]);
                start=end;
            }
            mesh.SetTriangles(live,0,false);
        }
        internal void Restore()
        {
            System.Array.Clear(removed,0,removed.Length);
            mesh.SetTriangles(original,0,false);
        }
    }
    readonly struct Tuft
    {
        internal readonly Vector3 at;
        internal readonly float half,width;
        internal readonly object owner;
        internal readonly int slot;
        internal Tuft(Vector3 at,float height,float width,object owner=null,int slot=0)
        {
            this.at=at;half=height*.5f;this.width=width;this.owner=owner;this.slot=slot;
        }
    }
    readonly Dictionary<Vector2Int,List<Tuft>> growth=new();
    readonly HashSet<Scree> looseBeds=new(),editedBeds=new();
    readonly List<int> liveStones=new();
    readonly List<Vector2> anchors=new();
    int plantsCut,stonesLost,grassCuts;

    void Root(Tuft tuft)
    {
        var key=Patch(tuft.at);
        if(!growth.TryGetValue(key,out var patch))growth.Add(key,patch=new());
        patch.Add(tuft);
    }
    internal void Cover(GameObject bush)
    {
        var b=bush.GetComponent<MeshRenderer>().bounds;
        Root(new(new(b.center.x,b.min.y,b.center.z),b.size.y,Max(b.extents.x,b.extents.z),bush));
    }
    internal void Gravel(Mesh mesh,List<Pebble> stones,List<int> triangles)
    {
        var bed=new Scree(mesh,stones,triangles);
        for(int i=0;i<stones.Count;i++)
        {
            var stone=stones[i];
            Root(new(stone.at,stone.height,stone.width,bed,i));
        }
    }

    // A crossed set of leaf cards shares one mask sample even at full
    // wind deflection. The UVs are world-space roots, not animated tips.
    internal void Underbrush(Mesh mesh,List<Vector3> vertices,Vector3 origin,List<Vector2> sheet=null,
        List<Vector3> roots=null)
    {
        anchors.Clear();
        // A curved blade can occupy several consecutive quads. Share
        // its ground root even for the sections suspended above it.
        Vector3 Handle(int index)=>roots==null?(vertices[index]+vertices[index+1])*.5f:roots[index/4];
        int i=0;
        while(i<vertices.Count)
        {
            int page=sheet==null?-1:FloorToInt(sheet[i].x*4)+4*FloorToInt(sheet[i].y*4);
            var basePoint=Handle(i);
            var root=basePoint+origin;
            float height=.02f,width=.035f*.035f;
            do
            {
                for(int k=0;k<4;k++)
                {
                    var delta=vertices[i++]-basePoint;
                    height=Max(height,delta.y);
                    width=Max(width,delta.x*delta.x+delta.z*delta.z);
                    anchors.Add(new(root.x,root.z));
                }
            }while(i<vertices.Count && (Handle(i)-basePoint).sqrMagnitude<.011f);
            Root(new(root,height,Min(.95f,Sqrt(width)),slot:page));
        }
        mesh.SetUVs(1,anchors);
    }

    // Ground grass is painted by the GPU from a shared height field.
    // A low pass combs a narrow strip without lowering the terrain.
    bool Skim(Vector3 from,Vector3 span,float width,float height,SpellLoad load)
    {
        int count=Max(1,CeilToInt(span.magnitude*1.67f));
        bool changed=false;
        for(int i=0;i<=count;i++)
        {
            var p=from+span*(i/(float)count);
            if(p.x<Marches.West || p.x>Marches.East || p.z<Marches.South || p.z>Marches.North)continue;
            float ground=Marches.Height(p.x,p.z);
            float elevation=p.y-ground;
            if(elevation<-.05f || elevation>height+.46f || scars!=null && scars.Density(p)>.48f)continue;
            if(Marches.WaterDepth(p.x,p.z)>.18f || Marches.RoadDistance(p.x,p.z)<1.28f ||
               AboveDeck(p,ground))continue;
            (scars??=new GroundScars()).Mark(p,Max(.86f,width+.18f),load,defer:true);
            grassCuts++;
            changed=true;
        }
        return changed;
    }

    internal void CutGrowth(Vector3 from,Vector3 to,float radius,SpellLoad load,bool soil=false,float thickness=-1)
    {
        if(growth.Count==0 || Min(from.z,to.z)>Marches.North+radius+2)return;
        if(load.energy<13)
        {
            float foliage=load.Against(SpellLoad.Material.Leaves);
            if(foliage<13)return;
            load=new(load.spell,foliage);
        }
        if(thickness<0)thickness=radius;
        var span=to-from;
        float inv=span.sqrMagnitude>.00001f?1/span.sqrMagnitude:0;
        var fringe=Vector3.one*(radius+(soil?2.85f:1.05f));
        var lo=Patch(Vector3.Min(from,to)-fringe);
        var hi=Patch(Vector3.Max(from,to)+fringe);
        bool rustle=false,crunch=false;
        var direction=inv==0?Vector3.down:span.normalized;
        for(int x=lo.x;x<=hi.x;x++)
        for(int z=lo.y;z<=hi.y;z++)
        {
            if(!growth.TryGetValue(new(x,z),out var patch))continue;
            foreach(var plant in patch)
            {
                if(soil && plant.owner==null)continue;
                var mid=plant.at+Vector3.up*plant.half;
                var delta=mid-from;
                float t=Clamp01(Vector3.Dot(delta,span)*inv);
                var gap=delta-span*t;
                float extent=radius+plant.width;
                if(Abs(gap.y)>thickness+plant.half || gap.x*gap.x+gap.z*gap.z>extent*extent)
                {
                    // On a steep bank the root can be well outside the
                    // blast sphere even when its terrain sample was cut.
                    if(!soil || scars==null || scars.Density(plant.at)<.53f ||
                        plant.at.y-Marches.Height(plant.at.x,plant.at.z)<.045f)continue;
                }
                if(!soil)
                {
                    var point=from+span*t;
                    if(point.y+.05f<Marches.Height(point.x,point.z))continue;
                    if(Physics.Linecast(point+Vector3.up*.018f,plant.at+Vector3.up*.012f,1<<11,Ignore))continue;
                }
                if(plant.owner is Scree bed)
                {
                    if(load.Against(SpellLoad.Material.Rock)<24 || bed.removed[plant.slot])continue;
                    bed.removed[plant.slot]=true;
                    looseBeds.Add(bed);
                    stonesLost++;
                    if(!crunch)Stress(mid,direction,SpellLoad.Material.Rock,load);
                    crunch=true;
                    continue;
                }
                if(plant.owner is GameObject shrub)
                {
                    if(!shrub || !shrub.activeInHierarchy)continue;
                    shrub.SetActive(false);removedCover.Add(shrub);
                }
                else
                {
                    if(scars!=null && scars.Density(plant.at)>.48f)continue;
                    (scars??=new GroundScars()).Mark(plant.at,Max(radius,.83f),load,defer:true);
                }
                plantsCut++;
                if(!rustle)Stress(mid,direction,SpellLoad.Material.Leaves,load);
                rustle=true;
            }
        }
        bool skimmed=!soil && Skim(from,span,radius,thickness,load);
        if(rustle || skimmed)scars?.Upload();
        if(looseBeds.Count==0)return;
        foreach(var bed in looseBeds)
        {
            bed.Rebuild(liveStones);
            editedBeds.Add(bed);
        }
        looseBeds.Clear();
    }
    void RestoreGrowth()
    {
        foreach(var bed in editedBeds)bed.Restore();
        editedBeds.Clear();
        plantsCut=stonesLost=grassCuts=0;
    }
}
