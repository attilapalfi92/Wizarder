using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Distances are metres and masses are kilograms. The density of a prop's
// envelope includes open space between its parts (staves, bars, branches).
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
internal static partial class Debris
{
    static PhysicsMaterial Surface(string name,float grip,float slide,float bounce) =>
        new PhysicsMaterial(name){staticFriction=grip,dynamicFriction=slide,bounciness=bounce};

    static PhysicsMaterial stone,wood,iron,soft;
    internal static PhysicsMaterial Stone=>stone??=Surface("Rough masonry",.82f,.60f,.025f);
    internal static PhysicsMaterial Wood=>wood??=Surface("Timber",.58f,.42f,.12f);
    internal static PhysicsMaterial Iron=>iron??=Surface("Ironwork",.49f,.34f,.16f);
    internal static PhysicsMaterial Soft=>soft??=Surface("Soft tissue",.78f,.65f,0);
    internal const float StoneDensity=2350;

    internal static (PhysicsMaterial surface,float density) Profile(string name) => name switch
    {
        "Tree" or "Amber ash" or "Hartwood ash" or "Silver fir" or "Fen cypress" => (Wood,330),
        "Stump" or "Log" => (Wood,430),
        "Ladder" => (Wood,13),
        "Barrel" or "Cask" or "Coffer" or "Pail" => (Wood,85),
        "Gaslight" => (Iron,110),
        "Lantern" => (Iron,180),
        "Lion" or "Sentinel" => (Stone,680),
        _ => (Stone,1550)
    };

    internal static float Volume(Vector3 size,Transform t)
    {
        var s=Vector3.Scale(size,t.lossyScale);
        return Abs(s.x*s.y*s.z);
    }

    // Collider creation is synchronous on the Unity thread. A burst
    // can create dozens of hulls before the next frame. The meshes copy
    // the final 78 support points, so retain only one set of input buffers.
    sealed class HullBuffers
    {
        internal readonly List<Vector3> vertices=new(8192),points=new(78);
        internal readonly List<int> indices=new(32768),submesh=new();
        internal readonly int[] extremes=new int[26],proxy=new int[78];
        internal HullBuffers()
        {
            for(int i=0;i<proxy.Length;i++)proxy[i]=i;
        }
        internal void Read(Mesh mesh)
        {
            mesh.GetVertices(vertices);
            mesh.GetTriangles(indices,0);
            for(int i=1;i<mesh.subMeshCount;i++)
            {
                mesh.GetTriangles(submesh,i);
                indices.AddRange(submesh);
            }
            points.Clear();
        }
    }
    static HullBuffers contactBuffers;

    // A detailed carving can exceed PhysX's convex polygon limit. Keep
    // surface triangles at the extremes in 26 directions for the contact
    // hull only. The renderer and subsequent cuts retain the original mesh.
    internal static MeshCollider Hull(GameObject obj,Mesh mesh,bool storey=false,Dictionary<Mesh,Mesh> cache=null,
        float clearance=0)
    {
        using var hullSample=FieldAllocations.In(FieldAllocations.Area.Hull);
        var filter=obj.GetComponent<MeshFilter>();
        filter.sharedMesh=null;
        var shape=obj.AddComponent<MeshCollider>();
        shape.convex=true;
        filter.sharedMesh=mesh;
        if(cache!=null && cache.TryGetValue(mesh,out var shared))shape.sharedMesh=shared;
        else if(mesh.vertexCount<=120 && !storey && clearance<=0)shape.sharedMesh=mesh;
        else
        {
            var buffers=contactBuffers??=new HullBuffers();
            buffers.Read(mesh);
            var vertices=buffers.vertices;
            var triangles=buffers.indices;
            var samples=buffers.points;
            var center=mesh.bounds.center;
            // Leave clearance between adjoining architectural modules.
            var scale=storey?new Vector3(.84f,.96f,.84f):Vector3.one;
            if(clearance>0)
            {
                // A newly excised plug otherwise bears on all four
                // matching edges at once, welding it in its own opening.
                var extents=Vector3.Scale(mesh.bounds.extents,obj.transform.lossyScale);
                float Inset(float extent)=>1-Min(.175f,clearance/Max(.001f,Abs(extent)));
                scale=new(Inset(extents.x),Inset(extents.y),Inset(extents.z));
            }
            // Indexed meshes reuse vertices heavily. Find both ends of
            // each axis together, then gather just the selected triangles.
            var faces=System.Buffers.ArrayPool<int>.Shared.Rent(vertices.Count);
            System.Array.Fill(faces,-1,0,vertices.Count);
            for(int i=triangles.Count-1;i>=0;i--)faces[triangles[i]]=i-i%3;
            var extremes=buffers.extremes;
            int count=0;
            for(int x=0;x<=1;x++)
            for(int y=-1;y<=1;y++)
            for(int z=-1;z<=1;z++)
            {
                if(x==0 && (y<0 || y==0 && z<=0))continue;
                int low=0,high=0;
                float min=float.PositiveInfinity,max=float.NegativeInfinity;
                for(int i=0;i<vertices.Count;i++)
                {
                    if(faces[i]<0)continue;
                    var p=vertices[i];
                    float dot=p.x*x+p.y*y+p.z*z;
                    if(dot>max){ high=i; max=dot; }
                    if(dot<min){ low=i; min=dot; }
                }
                extremes[count++]=low;
                extremes[count++]=high;
            }
            foreach(int vertex in extremes)
            {
                int face=faces[vertex];
                for(int k=0;k<3;k++)
                    samples.Add(center+Vector3.Scale(vertices[triangles[face+k]]-center,scale));
            }
            System.Buffers.ArrayPool<int>.Shared.Return(faces);
            if(vertices.Capacity>65536 || triangles.Capacity>262144)contactBuffers=null;
            var proxy=new Mesh{name="Contact hull"};
            proxy.SetVertices(samples);
            proxy.SetTriangles(buffers.proxy,0);
            shape.sharedMesh=proxy;
            if(cache!=null)cache.Add(mesh,proxy);
        }
        return shape;
    }

    internal static void ReleaseMesh(GameObject obj,Mesh mesh,bool ownsMesh=true)
    {
        if(obj.TryGetComponent<MeshCollider>(out var hull) && hull.sharedMesh!=mesh)
            Object.Destroy(hull.sharedMesh);
        if(ownsMesh)Object.Destroy(mesh);
    }

    internal static Rigidbody Body(Collider shape,float kg,GameObject root=null)
    {
        var body=(root?root:shape.gameObject).AddComponent<Rigidbody>();
        body.mass=Max(.02f,kg);
        body.interpolation=RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        body.maxDepenetrationVelocity=1.6f;
        body.maxAngularVelocity=kg>500?5:12;
        body.angularDamping=shape.sharedMaterial==Stone?.46f:.28f;
        body.solverIterations=8;
        body.solverVelocityIterations=3;
        return body;
    }

    // The parent may already be tumbling. Each new centre has its own
    // translational velocity, even if there is no second impact.
    internal static void Inherit(Rigidbody piece,Rigidbody parent)
    {
        if(!parent || parent.isKinematic)return;
        piece.linearVelocity=parent.GetPointVelocity(piece.worldCenterOfMass);
        piece.angularVelocity=parent.angularVelocity;
    }

    // A finite pulse transfers momentum through its projected contact area.
    // Broad light pieces move with the wave. Dense and thick pieces resist it.
    internal static Vector3 Transfer(Rigidbody body,Vector3 wave,float pressure=900)
    {
        var shape=body.GetComponentInChildren<Collider>();
        var scale=body.transform.lossyScale;
        var s=shape switch
        {
            BoxCollider box => Vector3.Scale(box.size,scale),
            MeshCollider hull => Vector3.Scale(hull.sharedMesh.bounds.size,scale),
            _ => shape.bounds.size
        };
        var n=Quaternion.Inverse(body.rotation)*wave.normalized;
        float area=Abs(n.x*s.y*s.z)+Abs(n.y*s.x*s.z)+Abs(n.z*s.x*s.y);
        float load=pressure*Min(5,area);
        return wave*(load/(body.mass+load));
    }

    internal static void Strike(Rigidbody body,Vector3 point,Vector3 wave,float pressure=900)
    {
        var dv=Transfer(body,wave,pressure);
        if(dv.sqrMagnitude<.000001f)return;
        // Spread pressure from the contact towards the centre. Resolve the
        // angular impulse now so Fracture can suspend it in the same frame.
        var arm=(point-body.worldCenterOfMass)*.36f;
        var axes=body.rotation*body.inertiaTensorRotation;
        var torque=Quaternion.Inverse(axes)*Vector3.Cross(arm,dv*body.mass);
        var i=body.inertiaTensor;
        var spin=new Vector3(torque.x/Max(.00001f,i.x),torque.y/Max(.00001f,i.y),torque.z/Max(.00001f,i.z));
        body.linearVelocity+=dv;
        body.angularVelocity=Vector3.ClampMagnitude(body.angularVelocity+axes*spin,body.maxAngularVelocity);
    }

    // Snapshot before fracturing. New fragments already receive their own
    // contact impulse and a compound body can intercept the pulse only once.
    // Each effect owns its scratch space to keep snapshots independent.
    internal sealed class Shock
    {
        Collider[] nearby=new Collider[96];
        readonly HashSet<Rigidbody> seen=new();
        int count;
        internal int Gather(Vector3 at,float radius,int layers=Physics.AllLayers,QueryTriggerInteraction triggers=QueryTriggerInteraction.UseGlobal)
        {
            // A full buffer can mean a truncated result in a dense ruin.
            // Retry at twice the capacity and retain it for the next blow.
            while((count=Physics.OverlapSphereNonAlloc(at,radius,nearby,layers,triggers))==nearby.Length)
                nearby=new Collider[nearby.Length*2];
            return count;
        }
        internal void Apply(Vector3 at,Vector3 direction,float radius)
        {
            for(int i=0;i<count;i++)
            {
                var col=nearby[i];nearby[i]=null;
                if(!col || !col.gameObject.activeInHierarchy)continue;
                var body=col.attachedRigidbody;
                if(!body || body.isKinematic || !seen.Add(body))continue;
                var delta=body.worldCenterOfMass-at;
                float falloff=Clamp01(1-delta.magnitude/radius);
                var radial=delta.normalized;
                float forward=Clamp01(Vector3.Dot(radial,direction)*.67f+.5f);
                Strike(body,col.ClosestPoint(at),(direction*(5.4f*forward)+radial*3)*falloff);
            }
            count=0;seen.Clear();
        }
    }
}
