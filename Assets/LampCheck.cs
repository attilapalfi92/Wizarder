using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static LanternKilns;
using Section=Structures.Section;

public sealed partial class Courtyard
{
    internal IEnumerator LampCheck()
    {
        yield return null;
        StartJourney(TestSlot("lamps"),false);
        using var input=new FieldInput(this);
        bool ok=true;
        var world=props.buildings;
        void Check(bool pass,string report)
        {
            ok&=pass;
            Debug.Log($"Lamp {pass} {report}");
        }
        void Ready(Vector3 at)
        {
            Travel(at.x,at.z,180);
            for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
            Marches.GroundView(at);
            Physics.SyncTransforms();
        }
        void View(string name,Vector3 eye,Vector3 at)
        {
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(at-eye));
            Capture("Lamp"+name,tick:false);
        }
        MeshFilter Lamps(Section s)=>s?.obj.transform.Find("Lamplight")?.GetComponent<MeshFilter>();
        int Count(MeshFilter f)=>f?(int)f.sharedMesh.GetIndexCount(0)/6:-1;
        bool Strike(Section s,Ray ray,float power)
        {
            if(!Physics.Raycast(ray,out var hit,12,1<<11) || hit.collider!=s.collider)
            {
                Debug.Log($"Lamp missed {s.obj.name} from {ray} (first hit {hit.collider})");
                return false;
            }
            return props.Focus(hit.collider,hit.point,ray.direction,
                new(Grimoire.Spring,SpellDamage.Spring,power));
        }

        Ready(P(-10,0,64));
        var pot=world.Find("Melting pots",P(-17.8f,0,64));
        var deck=world.Find(Span,P(0,Gallery,30.5f));
        var chamber=signals[0]?world.Find("Sounding chamber",signals[0].transform.position):null;
        var furnace=Lamps(pot);var pair=Lamps(deck);var chimes=Lamps(chamber);
        if(!furnace || !pair || !chimes)
        {
            Check(false,"missing furnace, gallery pendants or east chamber");
            Debug.Log("Lamp check passed=False");
            Application.Quit(1);yield break;
        }
        var initial=furnace.sharedMesh;
        var pendants=pair.sharedMesh;
        var original=chimes.sharedMesh;
        var kiln=pot.obj.GetComponent<MeshRenderer>().sharedMaterial;
        var at=pot.obj.transform.position;
        int Index(Vector4[] positions)
        {
            if(positions!=null)for(int i=0;i<positions.Length;i++)
                if(positions[i].w>0 && ((Vector3)positions[i]-at).sqrMagnitude<.01f)return i;
            return -1;
        }
        Vector4 Shutters()
        {
            int i=Index(kiln.GetVectorArray("_KilnPots"));
            var masks=kiln.GetVectorArray("_KilnDark");
            return i<0?Vector4.one:masks==null || masks.Length<=i?default:masks[i];
        }
        Vector4 Pendant()
        {
            var p=deck.obj.transform.position;
            var lamps=kiln.GetVectorArray("_KilnLights");
            if(lamps!=null)foreach(var l in lamps)
                if(l.w<0 && ((Vector3)l-p).sqrMagnitude<9)return l;
            return default;
        }

        var origin=P(-10.45f,2.61f,64);
        var eye=origin+new Vector3(2.2f,.7f,2.7f);
        View("Furnace",eye,at+Vector3.up*1.62f);
        Check(Count(furnace)==4 && Shutters()==Vector4.zero,"four furnace mouths project on intact flags");
        // Use a real travelling spring to dislodge the glass from one
        // mouth. A second direct blow would destroy the entire section.
        battle.Cast(Grimoire.Spring,new Ray(origin,Vector3.back),origin,1);
        yield return new WaitForSeconds(.45f);
        Check(!pot.Broken && pot.damage==1 && Count(furnace)==3 && Shutters()==new Vector4(1,0,0,0),
            $"one actual bolt darkens the north mouth and its barred projection only, {Count(furnace)} remain, mask {Shutters()}");
        View("Three",eye,at+Vector3.up*1.62f);
        var lamps=pendants.vertices;
        if(lamps.Length<8)
        {
            Check(false,"expected a pair of pendants on the iron gallery");
            Debug.Log("Lamp check passed=False");
            Application.Quit(1);yield break;
        }
        var a=pair.transform.TransformPoint(lamps[0]);
        var b=pair.transform.TransformPoint(lamps[4]);
        Check(Count(pair)==2 && Mathf.Abs(Pendant().w+2.21f)<.005f,"two pendants share the underpass light");
        var view=P(0,1.63f,24.1f);
        View("Pair",view,(a+b)*.5f);
        Check(Strike(deck,new Ray(a-Vector3.up*2,Vector3.up),3.5f) && Count(pair)==1 &&
            ((Vector3)Pendant()-b).sqrMagnitude<.01f && Mathf.Abs(Pendant().w+1.105f)<.005f,
            $"only the surviving pendant casts light, {Count(pair)} left, source={Pendant()}");
        var fallen=world.LastLoose?world.LastLoose.GetComponent<MeshFilter>():null;
        Check(fallen && fallen.name=="Fallen "+deck.obj.name &&
            !System.Array.Exists(fallen.sharedMesh.colors,c=>c.a<.35f) &&
            System.Array.Exists(deck.original.colors,c=>c.a<.35f),
            "the separated pendant loses its luminous glass tag without modifying the original");
        yield return new WaitForSeconds(.69f);
        View("One",view,(a+b)*.5f);
        Check(deck.damage==1,$"the falling pendant cannot break its own mounting twice, damage={deck.damage}");
        Check(Strike(deck,new Ray(b-Vector3.up*2,Vector3.up),3.5f) && Count(pair)==0 &&
            Pendant()==Vector4.zero && !deck.Broken,
            $"the remaining pendant goes out, bridge stays up, damage={deck.damage}, lamps={Count(pair)}, source={Pendant()}");

        // A directed hit on the suspended lantern disconnects its echo.
        // The other four roof finials and the opposite school remain lit.
        var centre=signals[0].transform.position;
        Ready(centre);
        combat.Bless();
        LightSignal(Grimoire.Spring);
        game.westSignal=Studies.Fire+1;
        signals[1].Attune(Studies.Fire);
        var east=Shader.GetGlobalVector("_EastLamp");
        var west=Shader.GetGlobalVector("_WestLamp");
        Check(east.w==1 && west.w==1 && Count(chimes)==5,"both signals attuned");
        var socket=centre+Vector3.up*7.32f;
        var ray=new Ray(socket+Vector3.forward*4,Vector3.back);
        View("Bell",centre+new Vector3(1,1.45f,4),socket);
        Check(Strike(chamber,ray,3) && !chamber.Broken && Count(chimes)==4 &&
            !signals[0].isActiveAndEnabled && Shader.GetGlobalVector("_EastLamp")==Vector4.zero &&
            Shader.GetGlobalVector("_EastChime")==Vector4.zero &&
            SignalHint(0,false).Contains("Hold R") && SignalHint(0,true).Contains("Hold R"),
            $"partial chamber breach, {Count(chimes)} lights remain, {SignalHint(0,false)}");
        LightSignal(Grimoire.Lance);
        SaveNow();
        yield return new WaitForSeconds(.81f);
        View("Rupture",centre+new Vector3(1,1.45f,4),socket);
        Check(!signals[0].enabled && game.Signal(0)==Studies.Water &&
            files.Read(files.Slot)?.Signal(0)==Studies.Water && Shader.GetGlobalVector("_WestLamp")==west,
            "a broken lamp cannot change the school, independent west signal still saved");
        var camp=Hearthfires.At(0);
        Ready(camp+Vector3.forward*2);
        yield return input.For(.31f);
        yield return input.Tap(Key.X);
        yield return Settle(input);
        Check(Seated && !signals[0].enabled && Shader.GetGlobalVector("_EastLamp")==Vector4.zero &&
            Count(chimes)==4 && Count(furnace)==3 && Count(pair)==0 && game.Valid(),
            $"saving, streaming out and meditating preserve breaches, seated={Seated}, east={Count(chimes)}, furnace={Count(furnace)}, lamps={Count(pair)}, valid={game.Valid()}");
        if(Seated){yield return input.Tap(Key.X);yield return Settle(input);}
        Ready(at+Vector3.forward*7);
        Check(Shutters()==new Vector4(1,0,0,0) && Pendant()==Vector4.zero,
            "returning to the works keeps only the surviving projections");
        yield return input.For(1.39f,Key.R);
        yield return input.Frame();
        for(int j=0;restoring && j<60;j++)yield return null;
        Ready(at+Vector3.forward*7);
        Check(!restoring && pot.damage==0 && deck.damage==0 && chamber.damage==0 &&
            furnace.sharedMesh==initial && pair.sharedMesh==pendants && chimes.sharedMesh==original &&
            Count(chimes)==5 && Count(furnace)==4 && Count(pair)==2 &&
            Shutters()==Vector4.zero && Mathf.Abs(Pendant().w+2.21f)<.005f,
            "holding R restores all original fixtures, projectors and colliders");
        Ready(centre);
        Check(signals[0].isActiveAndEnabled && Shader.GetGlobalVector("_EastLamp")==east &&
            Shader.GetGlobalVector("_WestLamp")==west,"both schools survive reconstruction");
        LightSignal(Grimoire.Lance);
        Check(game.Signal(0)==Studies.Fire,"the repaired bell accepts a new school");
        Debug.Log($"Lamp check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
