using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

public sealed partial class Courtyard
{
    // Exercise only the signed junctions. The long legs and the interiors
    // of the three dungeons are tested on their own regional runs.
    IEnumerator GuideCheck()
    {
        yield return null;
        bool ok=true;
        void Check(bool condition,string detail)
        {
            Debug.Log($"Guide {condition} {detail}");
            ok&=condition;
        }
        var hunt=props.hunt;
        hunt.SetCampaign(true,1);
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        var plans=Marches.Survey();
        var posts=new List<Section>();
        foreach(var s in props.buildings.Originals)
            if(s.obj.name==GuideCarver.Upright && s.obj.transform.position.z<0)posts.Add(s);
        Check(posts.Count==plans.Length,$"{posts.Count} of {plans.Length} signed junctions");
        int arms=0,walks=0;
        Section first=null;
        Vector3 up=Vector3.up;
        void Photo(string title,Vector3 eye,Vector3 target)
        {
            eye.y=Max(eye.y,Marches.Height(eye.x,eye.z)+1.6f);
            // Keep the wizard a step behind the lens on rising ground.
            var operatorSpot=eye+Vector3.ProjectOnPlane(eye-target,up).normalized*2.6f;
            Travel(operatorSpot.x,operatorSpot.z,Quaternion.LookRotation(target-eye).eulerAngles.y);
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            Capture("Guide"+title,tick:false);
            // Travel wakes local patrols. Keep their home positions for
            // spacing checks without letting a wanderer block the next leg.
            for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        }
        for(int j=0;j<plans.Length;j++)
        {
            var plan=plans[j];
            var place=plan[0].origin;
            Section post=posts.Find(s=>{
                var p=s.obj.transform.position;
                return (place-new Vector2(p.x,p.z)).sqrMagnitude<15*15;
            });
            if(post==null || post.above.Count!=plan.Length)
            {
                Check(false,$"missing post or arm at {place}");
                continue;
            }
            var at=post.obj.transform.position;
            Marches.GroundView(at);
            var spot=new Vector2(at.x,at.z);
            float verge=Marches.RoadDistance(at.x,at.z);
            float patrol=100;
            for(int i=0;i<hunt.Count;i++)
            {
                var m=hunt.At(i);
                patrol=Min(patrol,(m.home-at).magnitude);
            }
            bool intact=Marches.SignClear(spot) && post.obj.activeInHierarchy &&
                Abs(at.y-Marches.Height(at.x,at.z))<.01f && post.collider.enabled &&
                !post.obj.GetComponent<MeshRenderer>().forceRenderingOff && patrol>1.26f;
            for(int i=0;i<plan.Length;i++)
            {
                var arm=plan[i];
                var part=post.above[i];
                var t=part.obj.transform;
                var delta=arm.Axis;
                bool aimed=Vector3.Dot(t.right,new Vector3(delta.x,0,delta.y))>.9999f;
                bool marked=part.original.name==GuideCarver.Finger+" / "+arm.label;
                bool clear=true;
                for(int k=0;k<11;k++)
                {
                    var end=t.position+t.right*(part.original.bounds.max.x*k*.1f);
                    clear&=Marches.RoadDistance(end.x,end.z)>1.55f;
                }
                intact&=aimed && marked && clear && part.collider.enabled &&
                    (place-arm.origin).sqrMagnitude<4 && part.material==SpellLoad.Material.Wood;
                arms++;
                var endPoint=Vector2.MoveTowards(arm.origin,arm.bend,11);
                var points=new[]{OnPath(arm.origin),OnPath(endPoint)};
                string label=$"Sign {j} {arm.label}";
                if(WalkRoute(label,points) && WalkRoute(label,points,true))walks++;
                else ok=false;
            }
            Check(intact,$"{j} {plan[0].label} at {at:F2}, shoulder {verge:F1} m, nearest patrol {patrol:F1} m");
            var target=at+up*2.05f;
            if(j==0)
            {
                first=post;
                Photo("First",target+new Vector3(1.9f,-.17f,5.22f),target);
                Photo("Reverse",target+new Vector3(-2.3f,.18f,-5.24f),target);
                Photo("Approach",OnPath(Marches.Trails[0][17])+up*2.16f,target);
            }
            if(j is 1 or 2 or 7 or 12 or 17)
            {
                var face=post.above[0].obj.transform;
                string title=j switch {1=>"Fen",2=>"East",7=>"Abbey",12=>"Crown",_=>"Dawn"};
                var offset=j==17?new Vector3(1.12f,.17f,5.74f):face.forward*5.4f+face.right*1.75f;
                Photo(title,target+offset,target+face.right*.54f);
            }
        }
        Check(walks==arms,$"{walks} bearings walked both ways, {routeMetres:F0} m");
        if(first!=null)
        {
            var p=first.obj.transform.position;
            Travel(p.x,p.z+6,180);
            Physics.SyncTransforms();
            var arm=first.above[0];
            var t=arm.obj.transform;
            var ray=new Ray(t.position+t.right*1.26f+t.forward,-t.forward);
            bool Shot()=>arm.collider.Raycast(ray,out var hit,2) &&
                props.Focus(arm.collider,hit.point,ray.direction,new(Grimoire.Spring,SpellDamage.Spring));
            Check(Shot() && !arm.Broken && arm.wear>0 && Shot() && arm.Broken &&
                !first.Broken && !first.above[1].Broken,"two Springbolts break only one enamel finger");
            var blow=new Ray(p+up+Vector3.forward,Vector3.back);
            bool sever=first.collider.Raycast(blow,out var cut,2) &&
                props.Focus(first.collider,cut.point,blow.direction,new(Grimoire.Meteor,SpellDamage.Meteor,2));
            Check(sever && first.Broken && first.above.TrueForAll(s=>s.Broken && !s.obj.activeSelf),
                "breaking the oak bearing drops every other finger");
            ResetCourt();
            Check(first.obj.activeInHierarchy && !first.Broken && first.above.TrueForAll(s=>
                !s.Broken && s.obj.activeInHierarchy && s.collider.sharedMesh==s.original && s.wear==0),
                "reset returns the inscribed meshes and their colliders");
        }
        Debug.Log($"Guide check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
