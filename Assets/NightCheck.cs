using System.Collections;
using UnityEngine;

public sealed partial class Courtyard
{
    IEnumerator NightCheck()
    {
        yield return null;
        bool ok=true;
        void Check(bool success,string message)
        {
            Debug.Log($"Night {success} {message}");
            ok &= success;
        }
        Capture("NorthCourt");
        Check(journal.Prompt!=null && journal.Collect(combat.audio) && journal.Count==1 && !journal.Collect(combat.audio),"collect once at spawn");
        ToggleJournal();
        Check(Time.timeScale==0 && journal.Open,"reading pauses the court");
        ToggleJournal();
        Check(Time.timeScale==1 && !journal.Open,"reading restores play");
        void Take(float x,float z)
        {
            journal.Tick(new Vector3(x,Marches.Height(x,z),z));
            Check(journal.Collect(combat.audio),"reach "+x+" / "+z);
        }
        Take(0,-17);Take(-38,-48);Take(12,-193);Take(0,-281);
        journal.Turn(1);
        Check(journal.Count==5,"five objects");
        ResetCourt();
        Check(journal.Count==0 && journal.Prompt!=null,"reset restores objects");
        void View(string name,float x,float z,float direction,float up)
        {
            Travel(x,z,direction);
            journal.Tick(walker.transform.position);
            pitch=-up;
            PositionCamera();
            Capture(name,native:true);
        }
        Check(skyRenderer.sharedMaterial.GetTexture("_Stars") is Texture2D stars && stars.width==4096,"star map at full resolution");
        View("Meridian",0,-18,180,27);
        View("NorthSky",0,-28,20,30);
        View("Valley",41,-82,157,7);
        View("MilkyWay",-38,-48,218,18);
        View("Abyss",12,-193,200,24);
        View("Oculus",-42,-186,200,26);
        View("Corona",0,-281,166,13);

        ResetCourt();
        var hunt=props.hunt;
        var m=hunt.At(0);
        var stage=new Vector3(0,64,0);
        m.root.position=stage+Vector3.forward*12;
        m.root.gameObject.SetActive(true);
        Physics.SyncTransforms();
        var ray=new Ray(stage+Vector3.up,(m.Center-stage-Vector3.up).normalized);
        var stats=new Spellcraft();
        stats.Adjust(50,60);
        bool fired=apprentice.Shoot(ray,ray.origin,stats);
        Check(fired && m.hp==m.data.Health-26 && !apprentice.Shoot(ray,ray.origin,stats),"instant damage and recovery");
        yield return new WaitForSecondsRealtime(.22f);
        Check(apprentice.Shoot(ray,ray.origin,stats),"speed shortens interval");
        apprentice.Clear();
        m.root.position=stage+Vector3.forward*2;
        var second=hunt.At(1);
        second.root.position=stage-Vector3.forward*4.8f;
        second.root.gameObject.SetActive(true);
        Physics.SyncTransforms();
        int before=m.hp;
        apprentice.Gather(craft);
        apprentice.Release(stage);
        yield return new WaitForSecondsRealtime(.39f);
        apprentice.Tick(stage,stage);
        Check(m.hp==before-14 && second.hp==second.data.Health,"tap touches near target once");
        apprentice.Clear();
        var cover=GameObject.CreatePrimitive(PrimitiveType.Cube);
        cover.transform.localScale=new Vector3(4,4,.12f);
        cover.transform.position=stage+Vector3.up+Vector3.forward;
        Physics.SyncTransforms();
        apprentice.Gather(stats);
        stats.Adjust(-50,-60);
        yield return new WaitForSecondsRealtime(.56f);
        Check(apprentice.Charge>=1,"rate captured at charge start");
        apprentice.Release(stage);
        yield return new WaitForSecondsRealtime(.38f);
        apprentice.Tick(stage,stage);
        Check(m.hp==before-14 && !second.Alive,"charged tide expands, respects cover");
        Destroy(cover);
        ResetCourt();
        Travel(0,-17,180);
        LookAtTarget(hunt.At(0).Center);
        Select(4);BeginCast();Capture("Starshot");
        Select(5);
        yield return new WaitForSecondsRealtime(.35f);
        BeginCast();
        yield return new WaitForSecondsRealtime(.88f);
        PositionCamera();Capture("TideHeld");
        ReleaseCast();
        yield return new WaitForSecondsRealtime(.12f);
        PositionCamera();Capture("HighTide");
        ResetCourt();
        Check(!Charging && apprentice.Recovery==0 && Shader.GetGlobalVector("_StellarCast")==Vector4.zero,"reset clears lights, cooldowns and casts");
        // Elevated targets isolate direct damage and chains from scenery.
        var guard=hunt.At(3);
        void Place(Hunt.Mob target,Vector3 p)
        {
            target.root.position=p;
            target.root.gameObject.SetActive(true);
            Physics.SyncTransforms();
        }
        Place(guard,stage);
        Place(m,stage+Vector3.right*4);
        var strike=new Ray(guard.Center-Vector3.forward*7,Vector3.forward);
        elements.Begin(1,1.5f,1.6f);
        yield return new WaitForSecondsRealtime(.21f);
        elements.Release(strike,strike.origin);
        Check(guard.hp==guard.data.Health-57 && m.hp==m.data.Health-36,"scaled lightning and jump");
        elements.Begin(0,1.5f,1.6f);
        yield return new WaitForSecondsRealtime(.13f);
        elements.Release(strike,strike.origin);
        yield return new WaitForSecondsRealtime(.28f);
        elements.Tick(strike.origin);
        Check(guard.hp==guard.data.Health-96 && guard.ice>0,"scaled ice reaches its target");
        ResetCourt();
        Place(guard,stage);
        hunt.Blast(guard.Center,Vector3.forward,.5f);
        Check(guard.hp==guard.data.Health-Mathf.RoundToInt(143*.5f),"scaled fire blast");
        var seen=new System.Collections.Generic.HashSet<Collider>();
        hunt.Sweep(guard.Center-Vector3.forward*4,Vector3.forward,Vector3.right,0,5,seen,out _,.5f);
        Check(guard.hp==guard.data.Health-Mathf.RoundToInt(143*.5f)-59,"scaled piercing wave");
        ResetCourt();
        craft.Adjust(0,60);
        Select(0);
        bool rapid=true;
        for(int k=0;k<4;k++)
        {
            BeginCast();
            yield return new WaitForSecondsRealtime(.42f);
            rapid &= Charging && Charge>=1;
            spell.Release(new Ray(stage,Vector3.up));
        }
        Check(rapid,"successive fast fracture holds");
        craft.Adjust(0,-60);
        ResetCourt();
        var witness=hunt.Witness;
        var host=witness.Host;
        var observer=stage+Vector3.forward*7;
        host.root.SetPositionAndRotation(stage,Quaternion.identity);
        host.root.gameObject.SetActive(true);
        Physics.SyncTransforms();
        combat.Step(2);
        witness.Tick(observer,combat,1);
        Check(witness.Seen && witness.Exposure>.2f && hunt.Owner(host.mouth)==host,"gaze builds and eyes can be targeted");
        var pillar=GameObject.CreatePrimitive(PrimitiveType.Cube);
        pillar.transform.localScale=new Vector3(3,6,1);
        pillar.transform.position=stage+Vector3.forward*3;
        Physics.SyncTransforms();
        witness.Tick(observer,combat,1);
        Check(!witness.Seen && witness.Exposure==0,"cover breaks the gaze");
        pillar.SetActive(false);Destroy(pillar);
        witness.Tick(observer,combat,.85f);
        hunt.Hit(host.mouth,17,Vector3.back);
        witness.Tick(observer,combat,.48f);
        Check(!witness.Seen && witness.Exposure==0 && host.stun>.8f,"direct eye hit interrupts gaze");
        host.stun=0;
        witness.Tick(observer,combat,4.3f);
        Check(combat.Health==69 && witness.Exposure==0,"complete exposure deals one hit");
        combat.Toggle();
        witness.Tick(observer,combat,6);
        Check(!witness.Seen && combat.Health==100,"free casting protects from the gaze");
        combat.Toggle();ResetCourt();
        Travel(12,-193,200);pitch=-6;PositionCamera();Capture("WitnessRoad");
        ToggleArchive();
        archive.Show(CreatureArt.Catalog.Length+1);
        yield return null;
        Capture("TheWitness",native:true);
        ToggleArchive();
        Check(witness.Exposure==0 && host.hp==164,"reset clears gaze");
        Debug.Log($"Night check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
