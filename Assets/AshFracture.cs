using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

internal sealed partial class Structures
{
    readonly Collider[] touchingWood=new Collider[32];

    // Deep cuts in the ash meet roots on both sides. A single convex
    // plug wedges across the entire notch, masking the exposed wood.
    // Split along the grain, carry the original cut faces outwards and
    // let the splinters settle individually. The standing wood and its
    // supports retain their own collision and resistance throughout.
    bool Splinter(Section tree,Mesh plug,Vector3 hit,Vector3 wave,Color wood,float stamp)
    {
        if(!tree.heartwood || tree.obj.name!=HeartwoodBarrow.Stump || wave.sqrMagnitude<.01f)return false;
        var t=tree.obj.transform;
        var b=plug.bounds;
        var radial=Vector3.ProjectOnPlane(t.InverseTransformPoint(hit),Vector3.up);
        if(radial.sqrMagnitude<.36f)radial=Vector3.ProjectOnPlane(t.InverseTransformDirection(-wave),Vector3.up);
        if(radial.sqrMagnitude<.01f)return false;
        radial.Normalize();
        var side=Vector3.Cross(Vector3.up,radial);
        static float Span(Vector3 n,Vector3 s)=>Abs(n.x)*s.x+Abs(n.y)*s.y+Abs(n.z)*s.z;
        float half=Span(side,b.extents);
        if(Span(radial,b.size)<1.24f || half<.47f)return false;
        var timing=TraceTimber?System.Diagnostics.Stopwatch.StartNew():null;
        float scale=t.lossyScale.x;
        float speed=Sqrt(scale);
        var outward=t.TransformDirection(radial);
        var tangent=t.TransformDirection(side);
        var up=t.up;
        float volume=Debris.Volume(b.size,t);

        // The two cleavage planes have a slight opposing slant. Avoid
        // multiplying tiny chips or repeatedly partitioning a dense cut.
        bool Split(Mesh source,float sign,out Mesh low,out Mesh high)
        {
            var n=(side+sign*up*.139f+radial*.105f).normalized;
            var plane=new Plane(n,b.center+side*(sign*half*.274f));
            (low,high)=MeshCut.Divide(source,plane,stamp,wood);
            float enough=volume*.037f;
            if(low && high && Debris.Volume(low.bounds.size,t)>enough &&
                Debris.Volume(high.bounds.size,t)>enough)
            {
                Object.Destroy(source);
                return true;
            }
            if(low)Object.Destroy(low);
            if(high)Object.Destroy(high);
            low=high=null;
            return false;
        }
        Mesh left=null,right=null,centre=plug;
        if(plug.vertexCount<47600 && Split(plug,-1,out left,out var rest))
        {
            centre=rest;
            if(rest.vertexCount<24800 && Split(rest,1,out var middle,out right))centre=middle;
        }
        float Volume(Mesh m)=>m?Debris.Volume(m.bounds.size,t):0;
        float density=540*.62f*volume/Max(.0001f,Volume(left)+Volume(centre)+Volume(right));
        int adjacent=0,pieces=0;
        void Throw(Mesh piece,int lane)
        {
            if(!piece)return;
            pieces++;
            Loose(tree,piece,hit,Vector3.zero,false,mass:Volume(piece)*density,punched:true);
            var hull=LastLoose;
            var body=hull.attachedRigidbody;
            var exit=(outward+tangent*(lane*.32f)).normalized;
            float launch=(6.53f+Min(4.5f,wave.magnitude*.396f)-Abs(lane)*.48f)*speed;
            body.maxDepenetrationVelocity=1.08f;
            body.linearVelocity=exit*launch+up*((lane==0?1.04f:.76f)*speed);
            body.angularVelocity=(tangent*(1.14f+lane*.238f)+up*(lane*.87f)-outward*.353f)/speed;

            // Free only the faces the splinter already intersects. A
            // different wall or tree in the flight path remains solid.
            var shell=piece.bounds;
            float trailing=Vector3.Dot(radial,shell.center)-Span(radial,shell.extents);
            float travel=Clamp(5.78f-trailing,1.1f,5.68f)*scale;
            float hold=Clamp(travel/launch*1.29f,.143f,.93f);
            ClearSill(tree.collider,hull,exit,travel,hold);
            int count=Physics.OverlapBoxNonAlloc(t.TransformPoint(shell.center),shell.extents*scale,
                touchingWood,t.rotation,1<<Layer,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                var wall=touchingWood[i];
                if(wall==tree.collider || !Resolve(wall,out var other) || !other.heartwood)continue;
                var pose=wall.transform;
                if(!Physics.ComputePenetration(hull,body.position,body.rotation,wall,pose.position,pose.rotation,
                    out _,out _))continue;
                ClearSill(wall,hull,exit,travel,hold);
                adjacent++;
            }
        }
        Throw(left,-1);
        Throw(right,1);
        Throw(centre,0);
        if(timing!=null)Debug.Log($"Ash split {pieces} pieces at {hit:F2}, matching faces {adjacent}, "+
            $"split and release {timing.Elapsed.TotalMilliseconds:F2} ms");
        return true;
    }
}
