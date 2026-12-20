using System.Collections;
using UnityEngine;
using static Dawnwatch;

public sealed partial class Courtyard
{
    IEnumerator DawnCheck()
    {
        yield return null;
        Travel(Boss.x,Boss.z,180);
        var hunt=props.hunt;
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        bool ok=true;
        void Check(bool pass,string title)
        {
            ok&=pass;Debug.Log($"Dawnwatch {pass} {title}");
        }
        void View(string name,Vector3 eye,Vector3 at)
        {
            eye.y=Mathf.Max(eye.y,Marches.Height(eye.x,eye.z)+1.7f);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(at-eye));
            Capture("Dawn"+name,tick:false);
        }
        View("Approach",P(-14,9,-48),P(0,33,51));
        View("Hearth",P(-1,2.08f,1.8f),P(0,28.44f,59));
        View("Court",P(2,2.4f,19),P(0,14,54));
        View("Dial",P(2,19,18),P(0,0,39));
        View("Aisle",P(0,2.11f,47),P(0,4.18f,64));
        View("Steps",P(24.47f,6.93f,58.76f),P(12,9.81f,58.76f));
        View("Rim",P(-27,7,51),P(0,8,49));
        View("Bridge",P(-12,11.4f,SpanAt),P(8,11.18f,SpanAt));
        View("Vault",P(0,6.8f,67),P(0,7.3f,73));
        View("Strings",P(17,43,7),P(0,38,70));
        View("Above",P(-18,96,-19),P(0,6,41));
        // Run the last stretch of each high road, through the actual
        // hearth junction and into the arena in both directions.
        int entries=0;
        foreach(var road in FarSouth.Roads)
        {
            if((road[^1]-P(0,0,0)).sqrMagnitude>.001f)continue;
            var turn=road[^2];
            turn.y=Marches.Height(turn.x,turn.z);
            var path=new[]{turn,P(0,0,0),Boss};
            Check(WalkRoute("hearth",path) && WalkRoute("hearth",path,true),"arrival via "+turn);
            entries++;
        }
        Check(entries>=3,"three high roads");
        for(int i=0;i<Routes.Length;i++)
        {
            Check(WalkRoute("Dawn "+i,Routes[i]),"out "+i);
            Check(WalkRoute("Dawn "+i,Routes[i],true),"return "+i);
            yield return null;
        }
        foreach(var at in Watch)
        {
            int mask=Physics.DefaultRaycastLayers & ~(1<<12);
            bool floor=Physics.Raycast(at+Vector3.up*.41f,Vector3.down,out var hit,.72f,mask)
                && Mathf.Abs(hit.point.y-at.y)<.19f;
            var nearby=Physics.OverlapCapsule(at+Vector3.up*.69f,at+Vector3.up*1.95f,.51f,mask);
            Check(floor && nearby.Length==0,$"sentry {at}, floor {hit.point.y}, nearby {(nearby.Length>0?nearby[0].name:"clear")}");
        }
        var obstacles=Physics.OverlapSphere(Boss+Vector3.up*1.46f,13,1<<11);
        var obstacle=System.Array.Find(obstacles,part=>part.name!=ArenaInlay.Dial ||
            part.bounds.max.y>Boss.y+.028f || part.bounds.min.y>Boss.y);
        Check(!obstacle && TestInlay(Boss,ArenaInlay.Dial,false),"clear arena and flush dial"+
            (obstacle?": "+obstacle.name:""));
        Check(Breach(SecretDoors[0],SecretApproaches[0],Secrets[0]+Vector3.forward*.95f),"bell chamber");
        var pier=props.buildings.Find(Bearing);
        var span=props.buildings.Find(Bridge);
        if(pier!=null)
        {
            var touch=pier.collider.bounds.center;
            touch.y=P(0,5.47f,0).y;
            props.Focus(pier.collider,touch,Vector3.back,new(Grimoire.Meteor,SpellDamage.Meteor,3));
            Physics.SyncTransforms();
        }
        Check(pier is {Broken:true} && span is {Broken:true},"bridge collapse");
        Check(WalkRoute("high route bypass",Routes[1]),"upper path after collapse");
        int Strings()
        {
            int n=0;
            foreach(var s in props.buildings.Originals)
                if(s.obj.name=="Harp string" && !s.Broken && s.obj.transform.position.z< -1900)n++;
            return n;
        }
        var chord=props.buildings.Find("Harp string",P(0,29.675f,70.185f));
        if(chord!=null)
        {
            props.Focus(chord.collider,chord.collider.bounds.center,Vector3.back,
                new(Grimoire.Meteor,SpellDamage.Meteor,2));
            Physics.SyncTransforms();
        }
        Check(chord is {Broken:true} && chord.above.Count==1 && chord.above[0].Broken &&
            Strings()==24 && props.buildings.Find("Harp neck") is {Broken:false},"sever one glowing string");
        Check(TestInlay(Boss,ArenaInlay.Dial,true),"crack one hour of the dial");
        ResetCourt();
        Physics.SyncTransforms();
        Check(TestInlay(Boss,ArenaInlay.Dial,false),"restored twelve hours");
        Check(span!=null && !span.Broken && Strings()==25 &&
            props.buildings.Find(SecretDoors[0]) is {Broken:false},"restored");
        Debug.Log($"Dawnwatch check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}
