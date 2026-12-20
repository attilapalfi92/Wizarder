using System.Collections;
using UnityEngine;
using static HeartwoodBarrow;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    IEnumerator BarrowCheck()
    {
        yield return null;
        StartJourney(TestSlot("barrow"),false);
        var hunt=props.hunt;
        var buildings=props.buildings;
        bool ok=true;
        void Ready()
        {
            Travel(Gate.x,Gate.z,180);
            for(int j=0;j<hunt.Count;j++)hunt.At(j).root.gameObject.SetActive(false);
            treasures.Tick(Secrets[0],game);
            Physics.SyncTransforms();
        }
        void Check(bool pass,string label)
        {
            ok&=pass;
            Debug.Log($"Barrow {pass} {label}");
        }
        void Both(string name,Vector3[] route)
        {
            Check(WalkRoute("Barrow "+name,route),name+" out");
            Check(WalkRoute("Barrow "+name,route,true),name+" back");
        }
        void View(string label,Vector3 eye,Vector3 focus)
        {
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
            Capture("Barrow"+label,tick:false);
        }
        Ready();
        var north=OnPath(Westreach.Trails[16][0]);
        var south=OnPath(Westreach.Trails[17][0]);
        View("Fork",north+Vector3.up*2.117f,P(-2,13,22));
        View("South",south+Vector3.up*2.37f,P(24,10,94));
        View("Gate",P(2,3.37f,-15),P(0,5.963f,0));
        View("Choice",P(.62f,1.987f,4.11f),P(-3,4.11f,20));
        View("Stair",P(-11.93f,1.88f,8.53f),P(-13,8.39f,33.26f));
        View("Low",P(-2.075f,2.15f,30),P(-11.6f,3.6f,42));
        View("Eye",P(-12.53f,1.836f,42.59f),Ash+Vector3.up*2.477f);
        View("Roots",P(-17.19f,2.008f,45.01f),P(-23.038f,2.885f,51.69f));
        View("Under",P(-22.614f,2.137f,59.66f),P(-14.317f,2.47f,65.717f));
        View("Ring",P(-12.69f,10.14f,36.48f),P(-18.37f,11.12f,46.07f));
        View("Span",P(-25.97f,10.121f,45.161f),P(-28,9.36f,58.36f));
        View("Descent",P(-12.54f,10.42f,69.738f),P(-12.839f,4.72f,86.61f));
        View("Mortuary",P(9.56f,1.96f,40.72f),P(21.426f,2.48f,42.34f));
        View("Urns",P(16.531f,1.912f,41.38f),P(16.3f,1.997f,46.66f));
        View("Outer",P(39,2.129f,31),P(41.31f,3.571f,42));
        View("Court",P(3.54f,2.29f,66.37f),P(16.171f,3.64f,73.036f));
        View("Floor",P(14,22,67.32f),Boss);
        View("Ash",P(22.311f,3.111f,78.643f),P(-6,14.816f,55.964f));
        View("Vault",P(-7.884f,2.122f,91.312f),P(-9,2.92f,97.373f));
        View("Survey",P(56,63,-14),P(-2,6,49));
        View("Overview",P(36,26.4f,31.33f),P(-6,10.11f,49.84f));
        View("Bark",P(-15.41f,2.43f,47.25f),P(-13.33f,2.39f,49.82f));
        var eye=P(-12.11f,18.3f,2.913f);
        var focus=P(-15.79f,20.711f,54);
        View("Tree",eye,focus);

        for(int j=16;j<=17;j++)
        {
            var path=System.Array.ConvertAll(Westreach.Trails[j],OnPath);
            Both("approach "+j,path);
            Check(Vector3.Distance(path[^1],j==16?Gate:Rear)<.12f,"arrival "+j);
        }
        for(int j=0;j<Routes.Length;j++)
        {
            Both("route "+j,Routes[j]);
            yield return null;
        }

        int samples=0;
        for(int x=-14;x<=14;x++)
        for(int z=-14;z<=14;z++)
        {
            if(x*x+z*z>196)continue;
            var q=Boss+new Vector3(x,0,z);
            float ground=Hunt.Support(q,q.y);
            if(Abs(ground-q.y)<.119f &&
                !Physics.CheckCapsule(q+Vector3.up*.51f,q+Vector3.up*2.387f,.367f,1<<11))samples++;
            else Check(false,$"obstruction at {q}, support {ground:F2}");
        }
        Check(samples==613,$"clear 14 m arena, {samples} samples");
        foreach(var q in Watch)
        {
            float ground=Hunt.Support(q,q.y);
            var cover=Physics.OverlapCapsule(q+Vector3.up*.64f,q+Vector3.up*1.891f,.49f,1<<11);
            Check(Abs(ground-q.y)<.134f && cover.Length==0,
                $"watch at {q}, support {ground:F2}, nearby {(cover.Length>0?cover[0].name:"clear")}");
        }
        Check(Breach(SecretDoors[0],SecretApproaches[0],Secrets[0]+Vector3.forward*1.24f),
            "open the thorn chamber");
        View("Prize",P(-9,1.89f,96.483f),P(-9,1.36f,102));

        var stump=buildings.Find(Stump);
        var bole=buildings.Find(Stem);
        var span=buildings.Find(Bridge);
        var tree=bole?.obj.GetComponent<TimberFall>();
        var origin=P(-13,2.34f,42.28f);
        var ray=new Ray(origin,Vector3.back);
        bool see=Physics.Raycast(ray,out var eyeHit,14,1<<11) && eyeHit.collider==stump?.collider;
        Check(see && tree && !tree.Down && !tree.Falling && !span.Broken,
            "the heart of the ash is reachable from the root walk, found "+eyeHit.collider);
        if(see && tree)
        {
            buildings.TraceTimber=true;
            props.Focus(stump.collider,eyeHit.point,ray.direction,new(Grimoire.Spring,SpellDamage.Spring));
            Check(!tree.Falling && !stump.Broken && stump.wear>0,"one bolt scores the bark");
            int impacts=0;
            while(impacts<4 && !tree.Falling)
            {
                if(!stump.collider.Raycast(ray,out var hit,21))break;
                props.Focus(stump.collider,hit.point,ray.direction,new(Grimoire.Meteor,SpellDamage.Meteor));
                Physics.SyncTransforms();
                impacts++;
                if(impacts==1)
                {
                    // Allow the sheared pieces to clear the new surface.
                    // Rendering in the same tick still shows the whole plug.
                    int live=stump.damage,secondary=buildings.SecondaryHits;
                    Check(!tree.Falling && live>0 && live<stump.capacity && stump.filter.sharedMesh!=stump.original,
                        $"first impact removes a plug, initial support damage {live}/{stump.capacity}");
                    yield return new WaitForSeconds(.812f);
                    Physics.SyncTransforms();
                    int roots=0;
                    foreach(var part in buildings.Originals)
                        if(part.obj.name==Root && part.damage>0)roots++;
                    Debug.Log($"Barrow plug after settling at {buildings.LastLoose?.bounds.center}, impact {hit.point}");
                    Check(!tree.Falling && !stump.Broken,
                        $"stable after the initial impact, damage {stump.damage}/{stump.capacity}, struck roots {roots}, secondary impacts {buildings.SecondaryHits-secondary}");
                    View("Cut",P(-15.41f,2.43f,47.25f),P(-13.33f,2.39f,49.82f));
                }
            }
            buildings.TraceTimber=false;
            Check(stump.Broken && tree.Falling && impacts>1,
                $"crown releases after {impacts} unmodified meteors, wear {stump.wear:F1}");
            if(tree.Falling)
            {
                float before=Time.time;
                while(tree.Angle<38 && Time.time-before<3.7f)yield return null;
                Physics.SyncTransforms();
                View("Tipping",eye,focus);
                Check(tree.Angle>=38 && tree.Angle<83 && tree.Falling,$"mid-fall angle {tree.Angle:F1}");
                while(!tree.Down && Time.time-before<5)yield return null;
                Check(tree.Down && tree.Released==13 && tree.Trunk && span.Broken,
                    $"trunk and branches released {tree.Released}, angle {tree.Angle:F1}, western bearer broken={span.Broken}");
                yield return new WaitForSeconds(2.36f);
                Physics.SyncTransforms();
                View("Down",eye,focus);
                View("Ruin",P(-22,14,32),P(-28,5,54));
                Check(!span.obj.activeInHierarchy && !bole.obj.activeInHierarchy,
                    "original western span and bole no longer block movement");
                Both("outside after the fall",Routes[3]);
                Both("mortuary after the fall",Routes[5]);
            }
        }

        ResetCourt();
        Ready();
        Check(tree && !tree.Falling && !tree.Down && tree.Released==0 && tree.Angle==0 &&
            !stump.Broken && stump.wear==0 && !span.Broken && !bole.Broken &&
            bole.obj.activeInHierarchy && !buildings.Find(SecretDoors[0]).Broken &&
            Vector3.Distance(bole.obj.transform.position,Ash+Vector3.up*8.25f)<.01f,
            "reset restores the entire ash, bridge and seal");
        Both("restored western walk",Routes[2]);
        Debug.Log($"Barrow check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}
