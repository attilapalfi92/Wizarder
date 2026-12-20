using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;

public sealed partial class Courtyard
{
    bool YardNoria(bool fire)
    {
        Part yard=null,field=null;
        var legs=new System.Collections.Generic.List<Part>(3);
        foreach(var s in props.buildings.Originals)
        {
            if(s.obj.name==NoriaDrive.Pier && Hunt.InYard(s.obj.transform.position))legs.Add(s);
            if(s.obj.name!=NoriaDrive.Wheel)continue;
            if(Hunt.InYard(s.obj.transform.position))yard=s;else field=s;
        }
        if(yard==null || field==null || !yard.obj.TryGetComponent<NoriaDrive>(out var axle) ||
            !axle.Turning || axle.Drawing || !axle.axle.isKinematic || field.Broken ||
            !field.obj.TryGetComponent<NoriaDrive>(out var pump) || pump.Turning || pump.Drawing ||
            pump.bearing.isPlaying || pump.cup.isPlaying || axle.cup || !axle.bearing.clip ||
            axle.bearing.clip!=pump.bearing.clip ||
            yard.collider.sharedMesh!=field.original)return false;
        if(legs.Count!=3 || axle.channel.Broken)return false;
        foreach(var leg in legs)if(leg.Broken || !leg.above.Contains(axle.channel))return false;
        if(!fire)return true;
        bool CutLeg(Part leg)
        {
            var pier=leg.obj.transform;
            var shot=new Ray(pier.TransformPoint(5,2,0),-pier.right);
            return leg.collider.Raycast(shot,out var face,6) &&
                props.Focus(leg.collider,face.point,shot.direction,new(Grimoire.Meteor,SpellDamage.Meteor,3)) && leg.Broken;
        }
        bool held=CutLeg(legs[0]) && !axle.channel.Broken;
        bool fallen=CutLeg(legs[1]) && axle.channel.Broken && !legs[2].Broken && !pump.channel.Broken;
        Debug.Log($"Yard noria pier loss: one held={held}, two dropped model only={fallen}");
        if(!held || !fallen)return false;
        var t=yard.obj.transform;
        var ray=new Ray(t.position+t.forward*1.6f,-t.forward);
        return axle.Travelled>.01f && yard.collider.Raycast(ray,out var hit,2.4f) &&
            props.Focus(hit.collider,hit.point,ray.direction,new(Grimoire.Meteor,SpellDamage.Meteor,2)) &&
            yard.Broken && !axle.Turning && !field.Broken && field.collider.sharedMesh==field.original;
    }

    IEnumerator NoriaCheck(System.Action<string,Vector3,Vector3> photo,System.Action<bool,string> check)
    {
        var wheel=props.buildings.Find(NoriaDrive.Wheel);
        if(wheel==null || !wheel.obj.TryGetComponent<NoriaDrive>(out var drive))
        {
            check(false,"missing waterwheel");
            yield break;
        }
        var shaft=wheel.obj.transform;
        var hub=shaft.position;
        var forward=drive.Face;
        var across=drive.Right;
        var up=Vector3.up;
        var tray=drive.channel;
        var knock=drive.bearing;
        var splash=drive.cup;
        var support=props.buildings.Find(NoriaDrive.Bearing,hub+1.87f*forward);
        var back=props.buildings.Find(NoriaDrive.Bearing,hub-1.87f*forward);
        if(support==null || back==null || support==back){check(false,"missing noria bearing");yield break;}
        void DamageTrace(string label)
        {
            string PartState(Part part)=>$"{part.damage}/{part.capacity} queued {part.queuedDamage} wear {part.wear:F2}";
            Debug.Log($"Jade shaft {label}: rotor {PartState(wheel)}, front {PartState(support)}, rear {PartState(back)}");
        }
        Vector3 P(float x,float y,float z)=>hub+across*x+up*y+forward*z;
        bool Strike(Part piece,Vector3 origin,Vector3 direction,float distance,SpellLoad load)
        {
            return piece!=null && piece.collider.Raycast(new Ray(origin,direction),out var h,distance) &&
                props.Focus(h.collider,h.point,direction,load);
        }
        void Restore()
        {
            ResetCourt();
            var bank=hub+forward*11;
            Travel(bank.x,bank.z,180);
            Physics.SyncTransforms();
            drive.ShowFlow();
        }
        void LiftView(string name)=>photo(name,P(6.3f,9.24f,-5.1f),P(0,6.94f,-1.14f));

        drive.ShowFlow();
        photo("Noria",P(11,-4.61f,21),P(0,2.6f,-4));
        int knocks=drive.Knocks,dips=drive.Dips;
        Physics.SyncTransforms();
        var reference=shaft.right;
        float started=Time.fixedTime;
        Ray Spoke()=>new(hub+shaft.right*2.71f+forward*3.7f,-forward);
        bool aligned=wheel.collider.Raycast(Spoke(),out _,5.2f);
        yield return new WaitForSeconds(.59f);
        Physics.SyncTransforms();
        drive.ShowFlow();
        float rotation=Vector3.SignedAngle(reference,shaft.right,forward);
        float expected=(Time.fixedTime-started)*NoriaDrive.Degrees;
        float phase=Vector3.SignedAngle(across,shaft.right,forward);
        var gear=drive.RotorData;
        var well=drive.WellData;
        float slip=Abs(DeltaAngle(phase,gear.x*Rad2Deg));
        check(aligned && wheel.collider.Raycast(Spoke(),out _,5.2f) && drive.axle.isKinematic &&
            rotation>2 && Abs(rotation-expected)<.38f && slip<.07f && gear.z>.99f && gear.w>.99f,
            $"noria turns toward the tray {rotation:F3} of {expected:F3} degrees, water slip {slip:F4}");
        float level=Marches.Height(hub.x,hub.z)+Eastreach.WaterDepth(hub.x,hub.z);
        float radius=NoriaDrive.Radius+.13f;
        float clearance=float.MaxValue;
        for(int i=-36;i<=36;i++)
        for(int j=-4;j<=4;j++)
        {
            float a=i*Deg2Rad;
            var lip=P(radius*Sin(a),-radius*Cos(a),.25f*j);
            clearance=Min(clearance,lip.y-Marches.Height(lip.x,lip.z));
        }
        float depth=level+radius-hub.y;
        check(Abs(hub.y+well.x-level)<.006f && clearance>.12f && depth>.10f && drive.Delivering,
            $"noria scoop clears the bed by {clearance:F3} m across its full width and dips {depth:F3} m");

        // Trace the whole angular interval during which buckets discharge.
        // Each unforced jet must hit the narrow, higher end of the trough.
        int caught=0;
        for(int j=-12;j<=11;j++)
        {
            float a=(90+j)*Deg2Rad,r=well.y-.049f;
            var x=Cos(a)*r;var y=Sin(a)*r;
            float v=well.w*x;
            float dt=(v+Sqrt(v*v+19.62f*(y-NoriaDrive.Head+.013f)))/9.81f;
            var end=P(x-well.w*y*dt,NoriaDrive.Head,-.963f-1.58f*dt);
            if(tray.collider.Raycast(new(end+up*.24f,-up),out var hit,.54f) && hit.normal.y>.98f &&
                hit.point.y<end.y-.028f)caught++;
        }
        bool outlet=tray.collider.Raycast(new(P(0,7,-18.92f),-up),out var low,1.14f);
        check(caught==24 && outlet && low.point.y<hub.y+NoriaDrive.Head-.42f,
            $"noria discharges into the tray at {caught}/24 angles and falls toward the windcatcher");
        LiftView("Lifting");
        photo("Rim",P(3.78f,-6.23f,6.37f),P(.8f,-7,0));
        yield return new WaitForSeconds(.76f);
        drive.ShowFlow();
        LiftView("Pour");
        int wood=drive.Knocks-knocks,water=drive.Dips-dips;
        float elapsed=Time.fixedTime-started;
        float beat=elapsed*NoriaDrive.Degrees/10;
        check(knock.clip && splash.clip && !knock.loop && !splash.loop && !knock.ignoreListenerPause &&
            !splash.ignoreListenerPause && knock.spatialBlend==1 && splash.spatialBlend==1 &&
            Abs(wood-beat)<1 && Abs(water-beat)<1 && Abs(splash.transform.position.y-level)<.02f,
            $"noria sounded {wood} knocks and {water} scoops through {beat:F2} buckets");
        float untilDip=Mathf.Repeat((Atan2(well.x,Vector3.Dot(splash.transform.position-hub,across))-well.z)
            *Rad2Deg-drive.Travelled,10);
        yield return new WaitForSeconds(untilDip/NoriaDrive.Degrees+.16f);
        drive.ShowFlow();
        photo("Scoop",P(-.56f,-6.37f,3.53f),P(-1.75f,-7.24f,.21f));
        knocks=drive.Knocks;dips=drive.Dips;
        var before=shaft.rotation;
        SpellClock.Pause();
        var scale=Time.timeScale;
        Time.timeScale=0;
        yield return null;
        yield return null;
        check(AudioListener.pause && drive.Knocks==knocks && drive.Dips==dips &&
            Quaternion.Angle(before,shaft.rotation)<.07f,"noria sound and movement pause together");
        Time.timeScale=scale;
        SpellClock.Resume();
        yield return new WaitForSeconds(.11f);
        check(!AudioListener.pause && Quaternion.Angle(before,shaft.rotation)>.3f,
            "wheel restarted on leaving the menu");

        var meteor=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2);
        var spring=new SpellLoad(Grimoire.Spring,SpellDamage.Spring);
        var lance=new SpellLoad(Grimoire.Lance,SpellDamage.Lance);
        check(Strike(wheel,P(0,0,5),-forward,6,spring) && wheel.wear>0 && drive.Delivering,
            "noria still pumping after an isolated springbolt");
        bool cut=Strike(wheel,P(0,0,5),-forward,6,lance);
        DamageTrace("impact");
        drive.ShowFlow();
        var stopped=shaft.right;
        float halt=drive.Travelled;
        yield return new WaitForSeconds(.21f);
        DamageTrace("settled");
        float drift=Vector3.SignedAngle(stopped,shaft.right,forward);
        check(cut && wheel.damage>0 && !wheel.Broken && !drive.Drawing && !drive.Turning &&
            !knock.isPlaying && !splash.isPlaying && drive.Travelled==halt && Abs(drift)<.07f,
            $"noria stopped axle hit={cut}, damage {wheel.damage}/{wheel.capacity}, drift {drift:F4}°, moving={drive.Turning}, delivery={drive.Drawing}, audio={knock.isPlaying}/{splash.isPlaying}");
        Restore();
        check(drive.Delivering && wheel.collider.sharedMesh==wheel.original,"noria axle repair resumes delivery");

        bool spill=Strike(tray,P(0,8,-12),-up,4,meteor);
        drive.ShowFlow();
        check(spill && tray.Broken && drive.Drawing && !drive.Delivering && drive.RotorData.z<.01f,
            "noria flume breach spills free water with the wheel intact");
        yield return new WaitForSeconds(.56f);
        photo("Spill",P(12,4.3f,-10),P(0,4,-1));
        Restore();
        bool lost=Strike(support,P(4,0,1.87f),-across,5,meteor);
        check(lost && support.Broken && wheel.Broken && !wheel.obj.activeSelf &&
            !drive.Drawing && !tray.Broken,"noria lost a bearing, not the independent channel");
        Restore();
        check(drive.Delivering && wheel.collider.enabled && !support.Broken && !tray.Broken &&
            drive.bearing==knock && drive.cup==splash && wheel.obj.GetComponents<AudioSource>().Length==1 &&
            wheel.collider.sharedMesh==wheel.original,"noria reset restores both supports, wheel and flume");
        yield return WheelApproach(false,check);
        Restore();
    }
}
