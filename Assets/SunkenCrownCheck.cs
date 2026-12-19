using System.Collections;
using UnityEngine;
using static SunkenCrown;

// Focused Windows player check. Test intact routes first, then open each
// seal with spell force, demolish a bearing and repeat the lower bypasses.
public sealed partial class Courtyard
{
    internal IEnumerator CrownCheck()
    {
        yield return null;
        bool ok=true;
        void Verify(bool result,string label)
        {
            Debug.Log($"Crown {result} {label}");
            ok&=result;
        }
        void Walk(string name,Vector3[] path)
        {
            Verify(WalkRoute(name,path),name+" out");
            Verify(WalkRoute(name,path,true),name+" back");
        }
        void Look(string view,Vector3 at,Vector3 target)
        {
            transform.position=at;
            transform.LookAt(target);
            Capture("Crown"+view,tick:false);
        }
        ResetCourt();
        Travel(728,-1132,180);
        var hunt=props.hunt;
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        Look("Gate",P(-7,5,-29),P(0,11,9));
        Look("Ibis",P(-3,2,-11),P(-10,4,-2));
        Look("Crossing",P(-52,10,51),P(0,10,93));
        Look("Seat",P(-4,12,119),P(0,21,159));
        Look("High",P(-104,82,-17),P(1,6,89));
        Look("Seal",P(-60,10,81),P(-68,10,85));
        Look("Vault",P(-63,10,56),P(-62,11.1f,85));
        Look("River",P(-17,1.86f,58),P(-12,4.1f,86));
        Look("Standard",P(-15,5.45f,-3),P(-17.21f,6.34f,4.2f));
        for(int i=0;i<Routes.Length;i++)
        {
            Walk("Sunken Crown "+i,Routes[i]);
            yield return null;
        }
        foreach(var p in Watch)
        {
            var head=p+Vector3.up*.53f;
            bool grounded=Physics.Raycast(head,Vector3.down,out var hit,.8f,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.point.y-p.y)<.15f;
            Verify(grounded && !Physics.CheckCapsule(head,p+Vector3.up*1.78f,.472f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"sentry landing "+p);
        }
        var walls=props.buildings;
        var heavy=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2);
        var cloth=walls.Find("Banner of two currents",P(-17.214f,9.26f,4.168f));
        var aimed=new Ray(P(-17.214f,6.768f,-2),Vector3.back);
        if(cloth!=null && cloth.collider.Raycast(aimed,out var fabric,9))
        {
            props.Focus(cloth.collider,fabric.point,aimed.direction,new(Grimoire.Lance,SpellDamage.Lance));
            Physics.SyncTransforms();
            Verify(!cloth.Broken && cloth.damage==1 && !cloth.collider.Raycast(aimed,out _,9),
                "fire tears a physical opening in the woven standard");
        }
        else Verify(false,"woven standard present at the gate");
        void Open(string name,Vector3 from,Vector3 to)
        {
            var dir=(to-from).normalized;
            var origin=from+Vector3.up*1.21f;
            var ray=new Ray(origin,dir);
            float span=Vector3.Distance(from,to);
            bool shut=Physics.Raycast(ray,out var hit,span,1<<11) && hit.collider.name==name;
            Verify(shut,name+" blocks passage");
            if(!shut)return;
            props.Focus(hit.collider,hit.point,dir,new(Grimoire.Spring,SpellDamage.Spring));
            Verify(hit.collider.gameObject.activeInHierarchy && hit.collider.Raycast(ray,out _,span),
                name+" resists a starting spell");
            props.Focus(hit.collider,hit.point,dir,heavy);
            Physics.SyncTransforms();
            Verify(!Physics.Raycast(ray,span,1<<11),name+" opens after a stronger spell");
            // A toppled keystone can itself be hit. Use the same second
            // cuts a player can make instead of turning off rubble collision.
            for(int pass=0;pass<2;pass++)
            {
                var box=Physics.OverlapCapsule(origin,to+Vector3.up*1.21f,1.73f);
                foreach(var c in box)
                    if(walls.IsLoose(c))props.Focus(c,c.bounds.center,dir,heavy);
                Physics.SyncTransforms();
            }
            Walk(name,new[]{from,to});
        }
        Open(SecretDoors[0],P(-62,8,85),Secrets[0]);
        Open(SecretDoors[1],P(43,0,65),Secrets[1]);
        Open(Gate,P(0,0,20),P(0,0,60));
        Open(Throne,P(0,0,111),Boss);
        var pier=walls.Find("West clock pier");
        var span=walls.Find("The high meridian");
        Verify(pier!=null && span!=null && pier.above.Contains(span),"bridge bearing present");
        if(pier!=null && span!=null)
        {
            var impact=P(-10,1.36f,81.25f);
            for(int j=0;j<3 && !pier.Broken;j++)
                props.Focus(pier.collider,impact,Vector3.back,heavy);
            Physics.SyncTransforms();
            Verify(pier.Broken && span.Broken && !span.obj.activeInHierarchy,"upper crossing fails with its pier");
            Walk("west after collapse",Routes[0]);
            Walk("east after collapse",Routes[1]);
        }
        ResetCourt();
        Travel(728,-1132,180);
        Verify(span!=null && !span.Broken && span.obj.activeInHierarchy &&
            walls.Find(SecretDoors[0])?.Broken==false && walls.Find(SecretDoors[1])?.Broken==false &&
            walls.Find(Gate)?.Broken==false && walls.Find(Throne)?.Broken==false,"reset restores all passages");
        Debug.Log($"Crown check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}
