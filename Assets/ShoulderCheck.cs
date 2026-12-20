using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // A probe dropped on the underlying heightfield can start underneath a
    // solid crag. Distinguish this from a camera entering cover on foot.
    bool TraceShoulder(string name,bool inspect)
    {
        var eye=transform.position;
        var pivot=Player+Vector3.up*1.6f;
        float clearance=eye.y-Marches.Height(eye.x,eye.z);
        const int terrain=(1<<11)|1;
        bool clear=clearance>.065f;
        RaycastHit Cast(Vector3 start,Vector3 direction,float max)
        {
            Physics.Raycast(start,direction,out var hit,max,terrain,QueryTriggerInteraction.Ignore);
            return hit;
        }
        string Face(RaycastHit hit)=>hit.collider?$"{hit.collider.name} t{hit.triangleIndex} at {hit.distance:F3}":"air";
        if(inspect)
        {
            var above=Cast(eye+Vector3.up*30,Vector3.down,31);
            var roof=Cast(pivot+Vector3.up*30,Vector3.down,31);
            Debug.Log($"Shoulder {name} feet {Player:F3} eye {eye:F3} boom {(eye-pivot).magnitude:F3} terrain clearance {clearance:F3}, from 30 m above eye {Face(above)} pivot {Face(roof)}");
        }
        // Probe the centre and the narrow, dark edge seen in the upper
        // right of the shoulder view. Compare visible and back faces on
        // the same ray. Never leave two-sided queries enabled for play.
        var previous=Physics.queriesHitBackfaces;
        try
        {
            float slope=Tan(GetComponent<Camera>().fieldOfView*Deg2Rad*.5f);
            int count=inspect?6:2;
            for(int i=0;i<count;i++)
            {
                var sample=i switch
                {
                    0=>new Vector2(0,0),
                    1=>new Vector2(.312f,.551f),
                    2=>new Vector2(.361f,.268f),
                    3=>new Vector2(.489f,.046f),
                    4=>new Vector2(-.15f,-.49f),
                    _=>new Vector2(-.773f,.291f)
                };
                var direction=transform.rotation*new Vector3(sample.x*slope,sample.y*slope,1).normalized;
                Physics.queriesHitBackfaces=false;
                var front=Cast(eye,direction,8);
                Physics.queriesHitBackfaces=true;
                var both=Cast(eye,direction,8);
                bool back=both.collider && (!front.collider || both.distance+.002f<front.distance);
                if(back && both.distance<2.5f || both.collider && both.distance<.065f)clear=false;
                if(inspect || !clear)
                    Debug.Log($"Shoulder {name} ray {i} front {Face(front)} both {Face(both)}");
            }
        }
        finally{Physics.queriesHitBackfaces=previous;}
        return clear;
    }

    // Leave every nearby obstacle standing. Start on the marked road,
    // follow its centre line, then leave it for the original view. A
    // physical barrier may block the hike but the camera must stay clear.
    IEnumerator ShoulderChecks(System.Action<bool,string> verify)
    {
        float prior=Time.captureDeltaTime;
        IEnumerator Walk(string name,Vector2 a,Vector2 b,Vector2 destination,float angle,float tilt)
        {
            Travel(a.x,a.y,angle);
            walker.Move(Vector3.down*.45f);
            TravelDirection(Vector3.zero);
            int sampled=0,failed=0;
            float walked=0;
            bool road=false;
            foreach(var target in new[]{b,destination})
            {
                int stalled=0;
                for(int i=0;i<330;i++)
                {
                    var before=Player;
                    var remaining=target-new Vector2(before.x,before.z);
                    if(remaining.magnitude<.21f)
                    {
                        if(target==b)road=true;
                        break;
                    }
                    yaw=Atan2(remaining.x,remaining.y)*Rad2Deg;
                    pitch=-5;
                    var direction=Quaternion.Euler(0,yaw,0)*Vector3.forward;
                    float speed=remaining.magnitude<6?3.9f:9;
                    travelYaw=yaw;
                    heldMove=Vector3.forward;
                    MoveWizard(direction*speed);
                    AdvanceWizard(before,Time.deltaTime,Time.unscaledDeltaTime);
                    PositionCamera();
                    var step=Player-before;
                    walked+=step.magnitude;
                    stalled=Vector3.Dot(step,direction)<.008f?stalled+1:0;
                    if(i%5==0)
                    {
                        sampled++;
                        if(!TraceShoulder(name+" hike",false))
                        {
                            if(failed==0)Capture("Realm"+name+"Blocked",native:true);
                            failed++;
                        }
                    }
                    if(stalled>14)break;
                    yield return null;
                }
                if(!road)break;
            }
            TravelDirection(Vector3.zero);
            yaw=angle;pitch=-tilt;
            PositionCamera();
            if(!TraceShoulder(name+" arrival",true))failed++;
            Capture("Realm"+name+"Trail",native:true);
            Debug.Log($"Shoulder {name} walked {walked:F1} m, road {road}, {failed} blocked in {sampled+1} samples, {Vector2.Distance(destination,new(Player.x,Player.z)):F2} m from view");
            verify(road && failed==0,name+" shoulder camera on foot");
        }
        try
        {
            Time.captureDeltaTime=1f/30;
            yield return null;
            var east=Marches.Trails[12];
            yield return Walk("Spur",east[1],east[2],new(166.1f,-494.4f),204,11);
            var pass=Marches.Passes[4];
            yield return Walk("Shoulder",pass[3],pass[4],new(283,-437),211,15);
            verify(OrbitRidge("Spur",new(166.1f,-494.4f)),"orbit at eastern spur");
            verify(OrbitRidge("Shoulder",new(283,-437)),"orbit at eastern shoulder");
        }
        finally
        {
            Time.captureDeltaTime=prior;
            TravelDirection(Vector3.zero);
        }
    }
}
