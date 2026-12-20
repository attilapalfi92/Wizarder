using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Grimoire;

// A spray is a collection of thin, windblown leaves. Test a projectile
// against their individual oriented faces without inserting any camera,
// movement, or targeting collider between them.
internal sealed class AshSpray
{
    internal readonly struct Card
    {
        internal readonly Vector3 centre;
        internal readonly float rise;
        readonly Vector3 u,v,n;
        readonly float inverseU,inverseV,extent;
        internal Card(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            centre=(a+c)*.5f;
            rise=Max(Abs(a.y-centre.y),Max(Abs(b.y-centre.y),Abs(d.y-centre.y)));
            var x=(b-a)*.5f;var y=(d-a)*.5f;
            n=Vector3.Cross(x,y).normalized;
            var right=Vector3.Cross(y,n);var up=Vector3.Cross(n,x);
            u=right/Max(.00001f,Vector3.Dot(right,x));
            v=up/Max(.00001f,Vector3.Dot(up,y));
            inverseU=u.magnitude;inverseV=v.magnitude;
            extent=.5f*Max((c-a).magnitude,(d-b).magnitude);
        }

        // A narrow ellipsoid inside the transparent margins of the card.
        // The nearest point is computed in the leaf's own scaled frame,
        // so the same test works edge-on and for a fast moving blade.
        internal bool Touch(Vector3 from,Vector3 span,float inv,float radius,out float t)
        {
            var a=from-centre;
            t=Clamp01(-Vector3.Dot(a,span)*inv);
            if(n.sqrMagnitude<.5f || (a+span*t).sqrMagnitude>(radius+extent)*(radius+extent))return false;
            if(radius>2.5f*extent)return true;
            float x=1/(.83f+radius*inverseU);
            float y=1/(.89f+radius*inverseV);
            float z=1/(.031f+radius);
            var p=new Vector3(Vector3.Dot(a,u)*x,Vector3.Dot(a,v)*y,Vector3.Dot(a,n)*z);
            var d=new Vector3(Vector3.Dot(span,u)*x,Vector3.Dot(span,v)*y,Vector3.Dot(span,n)*z);
            t=Clamp01(-Vector3.Dot(p,d)/Max(.000001f,d.sqrMagnitude));
            return (p+d*t).sqrMagnitude<=1;
        }
    }

    // Field and yard share this immutable table and the uncut GPU mesh.
    internal sealed class Layout
    {
        internal readonly Mesh original;
        internal readonly Card[] cards;
        internal readonly int[] triangles;
        internal Layout(Mesh mesh)
        {
            original=mesh;
            var v=mesh.vertices;
            triangles=mesh.triangles;
            cards=new Card[v.Length/4];
            for(int j=0;j<cards.Length;j++)
            {
                int i=j*4;
                cards[j]=new(v[i],v[i+1],v[i+2],v[i+3]);
            }
        }
    }
    readonly Layout layout;
    readonly MeshFilter source;
    readonly bool[] removed;
    readonly int[] roots;
    MeshFilter display;
    Mesh altered;
    internal int Lost {get;private set;}
    internal int Count=>removed.Length;

    internal AshSpray(MeshFilter source,Layout layout,int[] roots=null)
    {
        display=this.source=source;
        this.layout=layout;
        this.roots=roots;
        removed=new bool[layout.cards.Length];
    }
    internal void Move(Transform body)
    {
        foreach(Transform child in body)
            if(child.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh==display.sharedMesh)
            {display=f;return;}
    }
    internal void Restore()
    {
        display=source;
        if(Lost==0)return;
        Lost=0;
        System.Array.Clear(removed,0,removed.Length);
        source.sharedMesh=layout.original;
        Object.Destroy(altered);
        altered=null;
    }

    internal bool Sight(Ray ray,ref float distance)
    {
        if(!display.gameObject.activeInHierarchy || Lost==Count || distance<.002f)return false;
        var t=display.transform;
        var start=t.InverseTransformPoint(ray.origin);
        var travel=t.InverseTransformVector(ray.direction*distance);
        float fraction=1,inv=1/Max(.000001f,travel.sqrMagnitude);
        for(int i=0;i<Count;i++)
            if(!removed[i] && layout.cards[i].Touch(start,travel,inv,.027f,out float step))
                fraction=Min(fraction,step);
        if(fraction>=1)return false;
        distance*=fraction;
        return true;
    }

    internal bool Clip(Vector3 start,Vector3 end,float radius,float thin,SpellLoad load,
        bool area,float inner,Vector3 direction,float cone,List<int> live,out Vector3 contact)
    {
        contact=default;
        if(!display || !display.gameObject.activeInHierarchy || Lost==removed.Length)return false;
        var t=display.transform;
        var local=t.worldToLocalMatrix;
        float scale=Max(.001f,t.lossyScale.x);
        float depth=radius/scale;
        var from=local.MultiplyPoint3x4(start);
        var span=local.MultiplyVector(end-start);
        var bounds=layout.original.bounds;
        var delta=from+span*.5f-bounds.center;
        var limit=bounds.extents;
        if(Abs(delta.x)>limit.x+depth+Abs(span.x)*.5f ||
           Abs(delta.y)>limit.y+depth+Abs(span.y)*.5f ||
           Abs(delta.z)>limit.z+depth+Abs(span.z)*.5f)return false;
        float inv=1/Max(.000001f,span.sqrMagnitude);
        int before=Lost;
        var cards=layout.cards;
        for(int j=0;j<cards.Length;j++)
        {
            if(removed[j] || !cards[j].Touch(from,span,inv,depth,out float hit))continue;
            var at=t.TransformPoint(cards[j].centre);
            var rayPoint=Vector3.Lerp(start,end,hit);
            if(thin>=0 && Abs(at.y-rayPoint.y)>thin+scale*(roots==null?1:cards[j].rise))continue;
            if(area && ((at-rayPoint).magnitude<=inner ||
                cone>0 && Vector3.Dot((at-rayPoint).normalized,direction)<cone ||
                Physics.Linecast(rayPoint,at,1<<11,QueryTriggerInteraction.Ignore)))continue;
            if(Lost==before)contact=at;
            removed[j]=true;Lost++;
        }
        if(Lost==before)return false;
        bool wind=load.spell is Shear or Razor or Funnel;
        if(roots!=null)
        {
            // A bent reed is made from many successive strips. Losing
            // its stem takes its head and side shoots with it.
            int startCard=0;
            foreach(int limitCard in roots)
            {
                int first=startCard;
                while(first<limitCard && !removed[first])first++;
                if(first<limitCard)
                    for(int j=startCard;j<limitCard;j++)
                        if(!removed[j]){removed[j]=true;Lost++;}
                startCard=limitCard;
            }
        }
        else if(!area && (wind || load.Burning))
        {
            // Light a cluster or tear a narrow furrow only after the
            // weapon actually touches a leaf. Empty gaps stay empty.
            float power=Clamp01(load.Against(SpellLoad.Material.Leaves)/134);
            float spread=wind?.47f+1.38f*power:.86f+2.07f*power;
            var seed=local.MultiplyPoint3x4(contact);
            for(int j=0;j<cards.Length;j++)
            {
                if(removed[j] || (cards[j].centre-seed).sqrMagnitude>spread*spread)continue;
                removed[j]=true;Lost++;
            }
        }
        live.Clear();
        for(int i=0;i<removed.Length;i++)
            if(!removed[i])for(int k=i*6;k<i*6+6;k++)live.Add(layout.triangles[k]);
        if(!altered)
        {
            altered=Object.Instantiate(layout.original);
            altered.name=roots==null?"Parted ash sprays":"Cut "+layout.original.name;
            display.sharedMesh=altered;
        }
        // One index buffer controls forward, depth and shadow passes.
        altered.SetTriangles(live,0,false);
        return true;
    }
}

internal sealed partial class Structures
{
    readonly Dictionary<Mesh,AshSpray.Layout> leafLayouts=new();
    readonly List<int> leafIndices=new();
    internal AshSpray Leaves(Section branch)
    {
        foreach(Transform child in branch.obj.transform)
        {
            if(child.name!="Ash sprays" || !child.TryGetComponent<MeshFilter>(out var f))continue;
            var mesh=f.sharedMesh;
            if(!leafLayouts.TryGetValue(mesh,out var data))leafLayouts.Add(mesh,data=new(mesh));
            return new(f,data);
        }
        return null;
    }
    internal void Trim(Vector3 from,Vector3 to,float radius,SpellLoad load,float thin=-1,
        bool area=false,float inner=-1,Vector3 direction=default,float cone=-1)
    {
        if(load.Against(SpellLoad.Material.Leaves)<10)return;
        foreach(var tree in groves)
            if(tree)tree.Trim(owner,from,to,radius,load,thin,area,inner,direction,cone,leafIndices);
    }
}

internal sealed partial class TimberFall
{
    internal int LeavesLost
    {
        get
        {
            int count=0;
            foreach(var limb in crown)count+=limb.spray?.Lost??0;
            return count;
        }
    }
    internal int LeavesTotal
    {
        get
        {
            int count=0;
            foreach(var limb in crown)count+=limb.spray?.Count??0;
            return count;
        }
    }
    internal void Trim(Breakables owner,Vector3 from,Vector3 to,float radius,SpellLoad load,
        float thin,bool area,float inner,Vector3 direction,float cone,List<int> live)
    {
        var line=to-from;
        float t=Clamp01(Vector3.Dot(pivot-from,line)/Max(.00001f,line.sqrMagnitude));
        float distance=46*baseWood.obj.transform.lossyScale.x+radius;
        if(Released==0 && (pivot-from-line*t).sqrMagnitude>distance*distance)return;
        bool sounded=false;
        foreach(var limb in crown)
        {
            if(limb.spray==null || !limb.spray.Clip(from,to,radius,thin,load,area,inner,direction,cone,live,out var point))continue;
            float size=limb.part.obj.transform.lossyScale.x;
            var motion=(area?(point-from).normalized:line.normalized)*Min(14,load.energy*.13f);
            owner.Shed(point,motion,size,load.Burning);
            if(!sounded)world.TimberSound(point,WorldAudio.Cue.Rustle,.64f,.79f);
            sounded=true;
        }
    }
}
