using System.Collections;
using UnityEngine;

// Exercise a narrow rear obstruction, one entering during a gesture, and
// front cover on the actual projectile line with the live shoulder camera.
public sealed partial class Courtyard
{
    IEnumerator AimCheck()
    {
        yield return null;
        StartJourney(TestSlot("aim"),false);
        var pivot=new Vector3(0,600,-83);
        walker.enabled=false;
        walker.transform.position=pivot-Vector3.up*1.6f;
        walker.enabled=true;
        bodyYaw=yaw=pitch=bodyPitch=recoil=0;
        bool ok=true;
        void Check(bool valid,string item)
        {
            ok&=valid;
            Debug.Log($"Aim {valid} {item}, boom={transform.position-pivot}, direction={Aim().direction:F3}");
        }
        BoxCollider Post(string label,Vector3 size)
        {
            var go=new GameObject(label){layer=11};
            var box=go.AddComponent<BoxCollider>();box.size=size;
            return box;
        }
        var wall=Post("Distant face",new(4,4,.16f));
        var rail=Post("Broken upright",new(.19f,3,.19f));
        var close=Post("Low wall corner",new(.36f,1,.24f));
        close.enabled=false;
        foreach(float tilt in new[]{0f,-51,48})
        foreach(float azimuth in new[]{0f,64,173})
        {
            yaw=azimuth;pitch=tilt;
            var pose=Quaternion.Euler(pitch,yaw,0);
            void Place(BoxCollider obj,Vector3 local)=>obj.transform.SetPositionAndRotation(pivot+pose*local,pose);
            Place(wall,new(0,0,14));
            rail.enabled=false;
            Physics.SyncTransforms();
            PositionCamera();
            var open=transform.position;
            rail.enabled=true;
            Place(rail,new(1.04f,.12f,-1.2f));
            Physics.SyncTransforms();
            bool obstructed=Physics.Raycast(open,transform.forward,out var hit,3.24f) && hit.collider==rail;
            Check(obstructed && wall.Raycast(Aim(),out _,20),"debris entering after camera placement");
            PositionCamera();
            Check((transform.position-pivot).magnitude<1.6f && wall.Raycast(Aim(),out _,20) &&
                Physics.Raycast(transform.position,transform.forward,out hit,20) && hit.collider==wall,
                $"clear view at {tilt}/{azimuth}");
            rail.enabled=false;
            Physics.SyncTransforms();PositionCamera();
            Check((transform.position-open).sqrMagnitude<.00001f,"recover shoulder framing");
        }
        yaw=pitch=0;
        wall.transform.SetPositionAndRotation(pivot+Vector3.forward*14,Quaternion.identity);
        close.transform.position=pivot+new Vector3(.07f,0,1.06f);
        Physics.SyncTransforms();PositionCamera();
        foreach(bool block in new[]{false,true})
        {
            close.enabled=block;
            Physics.SyncTransforms();
            var aim=Aim();
            var first=block?close:wall;
            Check(Physics.Raycast(aim,out var hit,20) && hit.collider==first,"nearest shoulder cover");
            battle.Cast(Grimoire.Spring,aim,aim.origin,1);
            for(int i=0;i<60;i++)
            {
                yield return null;
                if((battle.Contact-hit.point).sqrMagnitude<.2f)break;
            }
            Check((battle.Contact-hit.point).sqrMagnitude<.2f,"Springbolt reached "+first.name);
        }
        Debug.Log($"Aim check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
