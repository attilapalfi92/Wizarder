using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // These two camera fixtures used to start on the ground beneath
    // closed bedrock. Only drop onto a reachable face with headroom.
    const int RidgeMask=Physics.DefaultRaycastLayers & ~(1<<12);
    bool RidgeLanding(Vector3 spot,bool groundOnly,out Vector3 feet)
    {
        feet=default;
        float ground=Marches.Height(spot.x,spot.z);
        spot.y=ground+34;
        if(!Physics.Raycast(spot,Vector3.down,out var h,35,RidgeMask,QueryTriggerInteraction.Ignore) ||
            h.normal.y<.735f || h.collider.name is not ("Bedrock" or "Downland") ||
            groundOnly && Abs(h.point.y-ground)>.06f)return false;
        feet=h.point;
        return !Physics.CheckCapsule(feet+Vector3.up*.465f,feet+Vector3.up*1.476f,
            .314f,RidgeMask,QueryTriggerInteraction.Ignore);
    }
    void SettleRidge(Vector3 feet)
    {
        walker.enabled=false;
        walker.transform.position=feet+Vector3.up*.16f;
        walker.enabled=true;
        Physics.SyncTransforms();
        walker.Move(Vector3.down*.416f);
    }
    bool SafeShoulder(float x,float z,float heading,float tilt,bool groundOnly=false)
    {
        var direction=Quaternion.Euler(-tilt,heading,0);
        var offset=direction*new Vector3(1.04f,.12f,-3.24f);
        var origin=new Vector3(x,Marches.Height(x,z),z);
        Marches.GroundView(origin);
        Physics.SyncTransforms();
        float best=float.PositiveInfinity;
        var chosen=origin;
        for(int ring=0;ring<=29;ring++)
        {
            float r=ring*.416f;
            if(r>best)break;
            int count=ring==0?1:32;
            for(int i=0;i<count;i++)
            {
                float a=i*(2*PI/count)+ring*.377f;
                var at=origin+new Vector3(Cos(a),0,Sin(a))*r;
                if(!RidgeLanding(at,groundOnly,out var feet))continue;
                var pivot=feet+Vector3.up*1.64f;
                float score=r+.093f*Abs(feet.y-origin.y);
                if(Physics.SphereCast(pivot,.216f,offset.normalized,out var obstruction,
                    offset.magnitude,RidgeMask,QueryTriggerInteraction.Ignore))
                    score+=1.1f*(offset.magnitude-obstruction.distance);
                var sight=direction*Vector3.forward;
                if(Physics.Raycast(pivot,sight,out var wall,6,RidgeMask,QueryTriggerInteraction.Ignore))
                    score+=(6-wall.distance)*.861f;
                if(score>=best)continue;
                best=score;chosen=feet;
            }
        }
        if(float.IsInfinity(best))return false;
        Travel(chosen.x,chosen.z,heading);
        SettleRidge(chosen);
        pitch=-tilt;
        PositionCamera();
        Debug.Log($"Shoulder moved {origin:F2} onto {Player:F2}, ground={groundOnly}");
        return walker.isGrounded && (Player-chosen).sqrMagnitude<.151f;
    }

    // Pick a side of the exact stone covering the old spawn point.
    // Neighbouring boulders can share this collider, so compare the
    // triangle range, including on the final check at arm's length.
    bool OrbitRidge(string name,Vector2 source)
    {
        var u=Vector3.up;
        var here=OnPath(source);
        Marches.GroundView(here);
        Physics.SyncTransforms();
        if(!Physics.Raycast(here+u*34,Vector3.down,out var original,35,1<<11) ||
            !props.buildings.Resolve(original.collider,out var bed) || bed.rocks==null)
        {
            Debug.Log("Shoulder missing rock at "+here);return false;
        }
        int point=original.triangleIndex*3;
        var rock=bed.rocks.Find(s=>s.first<=point && point<s.first+s.length);
        if(rock==null)return false;
        bool SameStone(RaycastHit hit)=>hit.collider==original.collider &&
            3*hit.triangleIndex>=rock.first && 3*hit.triangleIndex<rock.first+rock.length;
        var v=bed.original.vertices;
        var tri=bed.original.triangles;
        var options=new List<(Vector3 feet,Vector3 inward,float reach,float rank)>();
        Vector3 Vertex(int k)=>bed.obj.transform.TransformPoint(v[tri[k]]);
        for(int j=rock.first;j<rock.first+rock.length;j+=3)
        {
            var a=Vertex(j);var b=Vertex(j+1);var c=Vertex(j+2);
            var mid=(a+b+c)*(1f/3);
            var normal=Vector3.Cross(b-a,c-a).normalized;
            if(Abs(normal.y)>.766f)continue;
            normal.y=0;normal.Normalize();
            // A wide triangle can straddle the ground or meet a
            // neighbour. Sample its three corners as well as the centre.
            for(int k=0;k<4;k++)
            {
                var face=k==0?mid:Vector3.Lerp(mid,k==1?a:k==2?b:c,.69f);
                for(float r=.65f;r<2;r+=.391f)
                {
                    if(!RidgeLanding(face+normal*r,false,out var feet))continue;
                    var delta=face-feet;
                    if(delta.y<.211f || delta.y>1.65f)continue;
                    var start=feet+u*delta.y;
                    if(!Physics.Raycast(start,-normal,out var edge,r+.11f,RidgeMask,
                        QueryTriggerInteraction.Ignore) || !SameStone(edge) || edge.distance<.34f)continue;
                    float score=r+Abs(delta.y-1.45f);
                    options.Add((feet,-normal,edge.distance,score));
                    break;
                }
            }
        }
        options.Sort((a,b)=>a.rank.CompareTo(b.rank));
        float contact=9;
        int faceIndex=-1;
        foreach(var site in options)
        {
            SettleRidge(site.feet);
            if(!walker.isGrounded)continue;
            for(float length=0;length<site.reach;length+=.069f)
            {
                walker.Move(site.inward*.069f-u*.087f);
                contact=9;
                for(int j=0;j<15;j++)
                {
                    var ray=Player+u*(.147f+j*.103f);
                    if(!Physics.Raycast(ray,site.inward,out var h,.41f,RidgeMask,
                        QueryTriggerInteraction.Ignore) || !SameStone(h) || h.distance>=contact)continue;
                    contact=h.distance;faceIndex=h.triangleIndex;
                }
                if(contact<.299f)break;
            }
            if(contact<.41f)break;
        }
        if(contact>=.41f)
        {
            Debug.Log($"Shoulder {name} no contact in {options.Count} side drops at {here}, triangle {original.triangleIndex}");
            return false;
        }
        int samples=0,blocked=0;
        float minBoom=9,maxBoom=0;
        var pivot=Player+u*1.6f;
        foreach(float angle in new[]{-23f,-5f,22f})
        for(int i=0;i<72;i++)
        {
            yaw=i*5;pitch=angle;
            PositionCamera();
            var eye=transform.position;
            var boom=eye-pivot;
            minBoom=Min(minBoom,boom.magnitude);maxBoom=Max(maxBoom,boom.magnitude);
            samples++;
            if(!TraceShoulder(name+" orbit",false) ||
                Physics.Linecast(pivot,eye,RidgeMask,QueryTriggerInteraction.Ignore))
            {
                if(blocked++==0)Capture("Realm"+name+"Obstruction",native:true);
            }
        }
        Debug.Log($"Shoulder orbit {name} {Player:F3} rock t{original.triangleIndex}, touched t{faceIndex} at {contact:F3} m. {samples} views, {blocked} blocked, boom {minBoom:F2} to {maxBoom:F2} m");
        return samples==216 && blocked==0 && minBoom<.9f && maxBoom>.9f;
    }
}
