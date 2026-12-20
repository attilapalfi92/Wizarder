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
        var hunt=props.hunt;
        void Prepare()
        {
            ResetCourt();
            Travel(728,-1132,180);
            for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
            Physics.SyncTransforms();
        }
        Prepare();
        Verify(WorldAudio.Ground(P(-62,8,62))==WorldAudio.Cue.StepSlate &&
            WorldAudio.Ground(Boss)==WorldAudio.Cue.StepSlate &&
            WorldAudio.Ground(P(0,0,-12))==WorldAudio.Cue.Sand,
            "stone on the gallery and throne, sand on the high plateau");
        var desert=LandscapeAudio.Beds(Boss);
        var well=LandscapeAudio.Beds(new Vector3(839,20,-291));
        var lake=LandscapeAudio.Beds(new Vector3(9,35,-1064));
        var wood=LandscapeAudio.Beds(new Vector3(-537,29,-172));
        var glacier=LandscapeAudio.Beds(new Vector3(-389,162,-1804));
        Verify(desert.w>.08f && desert.x<.03f && wood.y>.06f && well.z>.119f &&
            lake.z>.119f && glacier.x>.11f && glacier.w<.005f,
            "regional ambience separates the plateau, western forest, oasis, lake and glacier");
        Look("Gate",P(-7,5,-29),P(0,11,9));
        Look("Ibis",P(-18.2f,2.35f,-9.93f),P(-10,4.51f,-2));
        Look("Crossing",P(-52,10,51),P(0,10,93));
        Look("Ascent",P(28.6f,1.79f,16.72f),P(35,1.88f,16.32f));
        Look("Descent",P(58.2f,9.76f,16.59f),P(53,8.45f,15.84f));
        Look("Seat",P(-4,12,119),P(0,21,159));
        Look("High",P(-104,82,-17),P(1,6,89));
        Look("Seal",P(-60,10,85),P(-68,10,85));
        Look("Vault",P(-63,10,56),P(-62,11.1f,85));
        Look("River",P(-17,1.86f,58),P(-12,4.1f,86));
        Look("Standard",P(-15,5.45f,-3),P(-17.21f,6.34f,4.2f));
        Look("Clock",P(-14,4.72f,63),P(0,6.341f,86));
        Look("Sluice",P(0,2.13f,107),P(0,3.468f,122));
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
            // A toppled keystone can itself be hit. Clear any that fell
            // across the path with the same second cuts players can make.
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
        Prepare();
        yield return null;
        var wheel=walls.Find("Tidal hand");
        var shutter=walls.Find(Throne);
        var left=walls.Find("Tide line",P(-4.343f,5.678f,102.937f));
        var right=walls.Find("Tide line",P(4.52f,7.37f,91.645f));
        bool Closed()=>shutter.collider.Raycast(new Ray(P(0,1.241f,111),Vector3.back),out _,18);
        string State()=>$"left={left.damage}, right={right.damage}, wheel={wheel.damage}, door={shutter.damage}, y={shutter.obj.transform.position.y:F2}";
        if(wheel!=null && shutter!=null && left!=null && right!=null)
        {
            Verify(Closed(),"sluice shut at rest");
            props.Focus(wheel.collider,wheel.collider.bounds.center,Vector3.forward,heavy);
            yield return new WaitForSeconds(1.86f);
            Physics.SyncTransforms();
            Verify(wheel.Broken && !shutter.Broken && !Closed(),"destroying the regulator lowers the intact sluice");
            Look("OpenSluice",P(0,2.13f,107),P(0,3.468f,122));
            Walk("clock shortcut",new[]{P(0,0,111),Boss});
            Walk("upper walk above sluice",new[]{P(-27,8,122),P(27,8,122)});
            Prepare();
            yield return null;
            props.Focus(left.collider,left.collider.bounds.center,Vector3.left,heavy);
            yield return new WaitForSeconds(1.89f);
            Physics.SyncTransforms();
            Verify(left.Broken && !right.Broken && !wheel.Broken && Closed(),"one tide line holds the sluice "+State());
            props.Focus(right.collider,right.collider.bounds.center,Vector3.right,heavy);
            yield return new WaitForSeconds(1.89f);
            Physics.SyncTransforms();
            Verify(right.Broken && !wheel.Broken && !shutter.Broken && !Closed(),
                "severing the second line lowers the gate with the clock still standing "+State());
            Walk("severed lines",new[]{P(0,0,111),Boss});
            Prepare();
            yield return null;
            Physics.SyncTransforms();
            Verify(Closed() && !left.Broken && !right.Broken,"reset raises the sluice and reconnects both lines");
        }
        else Verify(false,"regulator, sluice and both lines present");
        Verify(span!=null && !span.Broken && span.obj.activeInHierarchy &&
            walls.Find(SecretDoors[0])?.Broken==false && walls.Find(SecretDoors[1])?.Broken==false &&
            walls.Find(Gate)?.Broken==false && walls.Find(Throne)?.Broken==false,"reset restores all passages");
        Debug.Log($"Crown check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}
