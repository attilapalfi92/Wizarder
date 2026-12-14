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
        void View(string name,float x,float z,float direction,float up)
        {
            Travel(x,z,direction);
            pitch=-up;
            PositionCamera();
            Capture(name,native:true);
        }
        Check(skyRenderer.sharedMaterial.GetTexture("_Stars") is Texture2D stars && stars.width==4096,"star map at full resolution");
        View("Meridian",0,-18,180,27);
        View("NorthSky",0,-74,0,40);
        View("Valley",41,-82,157,7);
        View("MilkyWay",-38,-48,218,18);
        View("Abyss",0,-184,200,20);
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
        Capture("HighTide");
        ResetCourt();
        Check(!Charging && apprentice.Recovery==0 && Shader.GetGlobalVector("_StellarCast")==Vector4.zero,"reset clears lights, cooldowns and casts");
        Debug.Log($"Night check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
