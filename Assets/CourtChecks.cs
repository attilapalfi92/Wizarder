using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public sealed partial class Courtyard : MonoBehaviour
{
    // Delay PNG compression until after impact to avoid skipping the passing wave.
    Texture2D delayedFrame;
    string delayedPath;
    static readonly bool SmallCaptures=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-lowImpact")>=0;
    void Capture(string name,bool delay=false,bool native=false,bool tick=true)
    {
        if(tick)LateUpdate();
        var cam=GetComponent<Camera>();
        var rt=SmallCaptures?RenderTexture.GetTemporary(672,420,24):(cam.enabled||native)?RenderTexture.GetTemporary(1920,1200,24):RenderTexture.GetTemporary(960,600,24);
        var old=RenderTexture.active;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var frame=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
        frame.Apply();
        var folder=System.IO.Path.GetFullPath(Application.dataPath+"/../../../Logs");
        if(SmallCaptures)folder=System.IO.Path.Combine(folder,"Preview");
        System.IO.Directory.CreateDirectory(folder);
        string path=System.IO.Path.Combine(folder,name+".png");
        if(delay)
        {
            delayedFrame=frame;
            delayedPath=path;
        }
        else
        {
            System.IO.File.WriteAllBytes(path,frame.EncodeToPNG());
            Destroy(frame);
        }
        cam.targetTexture=null;
        RenderTexture.active=old;
        RenderTexture.ReleaseTemporary(rt);
    }

    // For same-frame comparisons suppress the changing blue noise in
    // SSAO. Always put it back before saving an actual gameplay image.
    Color32[] ReadFrame()
    {
        Capture("Sample",delay:true,tick:false);
        var data=delayedFrame.GetPixels32();
        Destroy(delayedFrame);delayedFrame=null;
        return data;
    }
    static ScriptableRendererFeature FindOcclusion()
    {
        foreach(var data in UniversalRenderPipeline.asset.rendererDataList)
            if(data)foreach(var feature in data.rendererFeatures)
                if(feature && feature.name=="ScreenSpaceAmbientOcclusion" && feature.isActive)return feature;
        return null;
    }

    // Batch players have no swap chain. Limit queued work to three frames and
    // drain at each boundary so a later scene never pays for earlier renders.
    // Independent of the standard benchmark so older results stay comparable.
    // Keep the seven subjects at fixed ranges and animate their actual rigs.
    IEnumerator PackBenchmark(Camera cam)
    {
        cam.enabled=false;
        QualitySettings.vSyncCount=0;
        UniversalRenderPipeline.asset.renderScale=1;
        Travel(0,-17,180);
        var hunt=props.hunt;
        cam.fieldOfView+=9;
        var at=walker.transform.position;
        float[] offsets={-5.9f,-3.82f,-1.21f,.35f,2.24f,4.59f,6.78f};
        for(int i=0;i<offsets.Length;i++)
        {
            var mob=hunt.At(i);
            float x=offsets[i],z=-25-(i%2)*1.61f;
            mob.root.position=new(x,Marches.Height(x,z)+(i==2?3.21f:i==6?.21f:0),z);
        }
        hunt.Tick(at);
        bool valid=true;
        for(int i=0;i<offsets.Length;i++)
        {
            var mob=hunt.At(i);
            mob.root.rotation=Quaternion.Euler(0,-offsets[i]*3,0);
            mob.attention=.74f;
            valid&=mob.Alive&&!mob.distant&&mob.root.gameObject.activeSelf;
        }
        transform.position=at+new Vector3(.4f,2.26f,-.55f);
        transform.LookAt(at+new Vector3(.4f,1.78f,-8));
        Physics.SyncTransforms();
        var drake=hunt.At((int)CreatureArt.Species.Drake).root;
        var perch=drake.position;
        var heading=drake.rotation;
        var planes=GeometryUtility.CalculateFrustumPlanes(cam);
        for(int i=0;i<offsets.Length;i++)
            valid&=GeometryUtility.TestPlanesAABB(planes,hunt.At(i).hitbox.bounds);
        var rt=RenderTexture.GetTemporary(1920,1200,24);
        var sync=new Texture2D(1,1);
        cam.targetTexture=rt;
        void Drain()
        {
            var prev=RenderTexture.active;
            RenderTexture.active=rt;
            sync.ReadPixels(new Rect(0,0,1,1),0,0,false);
            RenderTexture.active=prev;
        }
        const int batches=80;
        var samples=new double[batches];
        var timer=new System.Diagnostics.Stopwatch();
        for(int j=-8;j<batches;j++)
        {
            timer.Restart();
            for(int k=0;k<3;k++)
            {
                for(int i=0;i<offsets.Length;i++)
                {
                    var mob=hunt.At(i);
                    mob.stride+=.108f;
                    if(mob.flight!=null)
                    {
                        drake.SetPositionAndRotation(perch,heading);
                        mob.flight.Preview(mob,1f/60,true);
                    }
                    hunt.Animate(mob);
                }
                cam.Render();
                yield return null;
            }
            Drain();
            if(j>=0)samples[j]=timer.Elapsed.TotalMilliseconds/3;
        }
        double total=0;
        foreach(double t in samples)total+=t;
        System.Array.Sort(samples);
        Debug.Log($"Seven live creatures at 1920x1200, full detail={valid}, {1000*batches/total:F1} fps, three-frame mean p95={samples[75]:F2} ms/frame");
        cam.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);
        Destroy(sync);
        Capture("HuntLineup",native:true);
        Application.Quit(valid?0:1);
    }

    IEnumerator Benchmark(Camera cam)
    {
        var rt=RenderTexture.GetTemporary(1920,1200,24);
        var sync=new Texture2D(1,1);
        cam.enabled=false;
        cam.targetTexture=rt;
        QualitySettings.vSyncCount=0;
        void Drain()
        {
            var previous=RenderTexture.active;
            RenderTexture.active=rt;
            sync.ReadPixels(new Rect(0,0,1,1),0,0,false);
            RenderTexture.active=previous;
        }
        foreach(float scale in new[]{1f,.8333f,.667f})
        {
            Select(0);
            UniversalRenderPipeline.asset.renderScale=scale;
            ResetCourt();
            for(int i=0;i<16;i++){ cam.Render(); yield return null; }
            Drain();
            yield return null;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            int frames=0;
            int stressFrame=0;
            double stressStart=0,spawnMs=0;
            for(int cycle=0;cycle<5;cycle++)
            {
                int first=frames;
                if(cycle==1)
                {
                    ResetCourt();
                    walker.enabled=false;
                    walker.transform.position=new Vector3(3,Marches.Height(3,-44),-44);
                    walker.enabled=true;
                }
                if(cycle==2)
                {
                    fire=true;
                    ResetCourt();
                    BeginCast();
                }
                else if(cycle==3)
                {
                    Travel(0,-281,180);
                    Select(3); BeginCast();
                }
                else if(cycle==4)
                {
                    ResetCourt();
                    Travel(0,-17,180);
                    pitch=7;
                    stressFrame=frames;
                    stressStart=timer.Elapsed.TotalSeconds;
                    for(int j=0;j<CreatureArt.CommonSpecies;j++)
                    {
                        var mob=props.hunt.At(j);
                        float x=(j-3)*1.06f;
                        mob.root.position=new(x,Marches.Height(x,-23),-23);
                        props.hunt.Hit(mob.hitbox,mob.hp,Vector3.back);
                    }
                    spawnMs=(timer.Elapsed.TotalSeconds-stressStart)*1000;
                }
                else spell.Begin();
                float start=Time.unscaledTime;
                while(cycle>=2?Time.unscaledTime-start<(cycle==2?2.5f:1.5f):spell.Charging || spell.Age<.9f)
                {
                    if(spell.Charging && Time.unscaledTime-start>=.95f) spell.Release();
                    if(elements.Charging && Time.unscaledTime-start>=.42f) ReleaseCast();
                    if(pyre.Charging && Time.unscaledTime-start>=.95f) ReleaseCast();
                    props.hunt.Tick(walker.transform.position);
                    if(cycle<2) yaw=(cycle==0?4:148)+6*Mathf.Sin(frames*Mathf.PI/25);
                    PositionCamera();
                    yield return null;
                    cam.Render();
                    frames++;
                    if((frames-first)%3==0)Drain();
                }
                if((frames-first)%3!=0)Drain();
            }
            timer.Stop();
            double stressSeconds=timer.Elapsed.TotalSeconds-stressStart;
            Debug.Log($"Courtyard benchmark: seven deaths, scale {scale:F3}, {(frames-stressFrame)/stressSeconds:F1} fps, {frames-stressFrame} frames in {stressSeconds:F3} s, spawn {spawnMs:F2} ms");
            Debug.Log($"Courtyard benchmark: scale {scale:F3}, {frames / timer.Elapsed.TotalSeconds:F1} fps, {timer.Elapsed.TotalMilliseconds/frames:F2} ms/frame");
        }
        cam.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);
        Application.Quit();
    }

    // Short offscreen review. Only render the requested frames.
    // Render one complete stride from several angles in the archive. Advance
    // by fixed simulation steps so screenshot encoding cannot alter the gait.
    IEnumerator MotionCheck(Camera cam)
    {
        yield return null;
        ResetCourt();
        ToggleArchive();
        const int w=288,h=336;
        var stage=new Vector3(0,900,-91);
        var target=RenderTexture.GetTemporary(w,h,24);
        var sheet=new Texture2D(4*w,4*h,TextureFormat.RGB24,false);
        var old=RenderTexture.active;
        var folder=System.IO.Path.GetFullPath(Application.dataPath+"/../../../Logs");
        System.IO.Directory.CreateDirectory(folder);
        var names=new[]{"Walk","Sprint","Strafe","Backpedal","RunCast","RunRear"};
        bool ok=true;
        for(int n=0;n<names.Length;n++)
        {
            mage.ResetPose();
            float speed=n==1||n>=4?9:3.9f;
            var move=n==2?Vector3.right:n==3?Vector3.back:Vector3.forward;
            var view=Quaternion.Euler(4,n==0?-90:n==1?132:n==2?165:n==3?52:n==4?-18:14,0);
            float previous=0,slip=0,minY=2,maxY=0,staff=2;
            int frame=0,contacts=0;
            bool started=false;
            const float dt=1f/120;
            var delta=speed*dt*move;
            var at=stage-delta*115;
            for(int i=0;i<240 && frame<16;i++)
            {
                at+=delta;
                mage.Advance(delta,0,dt,true);
                mage.Pose(at,0,n==4?1:0,10,true,1,0,transform);
                float phase=mage.Phase;
                if(i>45 && phase<previous)started=true;
                previous=phase;
                if(!started)continue;
                minY=Mathf.Min(minY,mage.HipHeight);
                maxY=Mathf.Max(maxY,mage.HipHeight);
                staff=Mathf.Min(staff,mage.StaffClearance);
                if(mage.ContactError(out float error))
                {
                    slip=Mathf.Max(slip,error);
                    contacts++;
                }
                if(phase<frame/16f)continue;
                archive.CenterStage(at);
                var focus=at+Vector3.up*1.065f+(n==1?Vector3.forward*.21f:Vector3.zero);
                transform.SetPositionAndRotation(focus-view*Vector3.forward*(n==1?4.18f:3.77f),view);
                cam.targetTexture=target;
                cam.Render();
                RenderTexture.active=target;
                sheet.ReadPixels(new Rect(0,0,w,h),w*(frame%4),h*(3-frame/4),false);
                cam.targetTexture=null;
                RenderTexture.active=old;
                frame++;
                yield return null;
            }
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,names[n]+".png"),sheet.EncodeToPNG());
            bool passed=frame==16 && contacts>8 && slip<.012f && minY>.72f && maxY-minY<.116f && staff>0;
            Debug.Log($"Motion {names[n]} passed={passed}, contacts={contacts}, ankle error={slip:F4}, hips={minY:F3}..{maxY:F3}, staff={staff:F3}");
            ok &= passed;
        }
        Destroy(sheet);
        RenderTexture.ReleaseTemporary(target);
        ToggleArchive();
        ResetCourt();
        // Exercise the actual controller and the floor probes outside the studio.
        for(int i=0;i<60;i++)
        {
            var at=walker.transform.position;
            walker.Move(new Vector3(0,-.05f,.05f));
            mage.Advance(walker.transform.position-at,0,1f/78,walker.isGrounded);
            PositionCamera();
        }
        Capture("Moving");
        ok &= walker.transform.position.z>-3.6f;
        for(int i=0;i<24;i++)mage.Advance(Vector3.zero,0,1f/60,true);
        PositionCamera();
        ok &= mage.AtRest;
        // The feet should each lift in turn during a 90 degree pivot.
        bool left=false,right=false;
        for(int i=1;i<=54;i++)
        {
            bodyYaw=Mathf.Min(90,i*4);
            mage.Advance(Vector3.zero,bodyYaw,1f/60,true);
            PositionCamera();
            left |= mage.PivotLift(0)>.04f;
            right |= mage.PivotLift(1)>.04f;
            ok &= Mathf.Min(mage.PivotLift(0),mage.PivotLift(1))<.002f;
        }
        ok &= left && right;
        // Turn the camera from behind to in front without rotating a
        // stationary wizard. Then orbit halfway around a held forward run.
        ResetCourt();
        const float step=1f/60;
        yaw=180;pitch=6;
        TravelDirection(Vector3.zero);
        AdvanceWizard(walker.transform.position,step,step);
        PositionCamera();
        bool orbit=mage.Visible && Vector3.Dot(mage.Forward,Vector3.forward)>.9999f &&
            Vector3.Dot(transform.forward,Vector3.back)>.98f;
        Capture("OrbitIdle");
        var start=walker.transform.position;
        for(int i=0;i<=36;i++)
        {
            yaw=i*4;
            pitch=5;
            var before=walker.transform.position;
            float speed=i<24?3.9f:9;
            walker.Move((TravelDirection(Vector3.forward)*speed+Vector3.down*3)*step);
            AdvanceWizard(before,step,step);
            PositionCamera();
            orbit &= Vector3.Dot(mage.Forward,Vector3.forward)>.9999f;
            if(i==25)Capture("OrbitRun");
        }
        var moved=walker.transform.position-start;
        orbit &= Mathf.Abs(moved.x)<.005f && moved.z>3.4f;
        // Turning into a cast should leave travel alone. The reticle is
        // authoritative even when firing at right angles to a run.
        yaw=90;pitch=-24;
        Select(1);
        BeginCast();
        for(int i=0;i<12;i++)
        {
            var before=walker.transform.position;
            var travel=TravelDirection(Vector3.forward);
            orbit &= Vector3.Dot(travel,Vector3.forward)>.9999f;
            walker.Move((travel*3.9f+Vector3.down*3)*step);
            AdvanceWizard(before,step,step);
            PositionCamera();
        }
        yield return new WaitForSecondsRealtime(.7f);
        PositionCamera();
        var ray=Aim();
        var aimPoint=Physics.Raycast(ray,out var contact,150)?contact.point:ray.GetPoint(150);
        ReleaseCast();
        bool aim=pyre.Flying && Vector3.Dot(mage.Forward,Vector3.right)>.9999f &&
            Vector3.Dot(pyre.Direction,(aimPoint-pyre.LaunchPoint).normalized)>.9999f;
        TravelDirection(Vector3.zero);
        orbit &= Vector3.Dot(TravelDirection(Vector3.forward),Vector3.right)>.9999f;
        yaw=180;
        orbit &= Vector3.Dot(TravelDirection(Vector3.forward),Vector3.right)>.9999f;
        Debug.Log($"Free orbit={orbit}, run displacement={moved}, sideways cast={aim}");
        ok &= orbit && aim;
        // Switch from diagonal sprint to reverse travel while sustaining
        // a cast. Test a stopped controller against the monument.
        ResetCourt();
        for(int i=0;i<156;i++)
        {
            var at=walker.transform.position;
            walker.Move(new Vector3(0,-.04f,.072f));
            mage.Advance(walker.transform.position-at,0,1f/60,walker.isGrounded);
            PositionCamera();
        }
        bool blocked=mage.AtRest && walker.transform.position.z<0;
        ok &= blocked;
        Travel(0,-17,180);
        float jump=0;
        var last=walker.transform.position;
        float hips=mage.HipHeight+last.y;
        for(int i=0;i<110;i++)
        {
            var dir=i<38?new Vector3(.707f,0,-.707f):i<76?Vector3.forward:Vector3.zero;
            walker.Move(dir*.15f-Vector3.up*.12f);
            var at=walker.transform.position;
            mage.Advance(at-last,yaw,1f/60,walker.isGrounded);
            last=at;
            mage.Pose(at,yaw,Mathf.Clamp01((i-28)/22f),10,true,1,0,transform);
            // Account for the controller descending onto the ground at spawn.
            // Hip height relative to the capsule can jump as the foot IK settles.
            float next=mage.HipHeight+at.y;
            jump=Mathf.Max(jump,Mathf.Abs(next-hips));
            hips=next;
            if(i==28)
            {
                PositionCamera();
                Capture("ShoulderRun");
            }
        }
        ok &= jump<.04f && mage.AtRest;
        Debug.Log($"Motion turns left={left}, right={right}, blocked={blocked}, largest hip change={jump:F4}");
        Debug.Log($"Motion check passed={ok}");
        Application.Quit(ok?0:1);
    }

    IEnumerator SpellCheck()
    {
        yield return null;
        Capture("Staff");
        PositionCamera();Capture("Raven");
        ToggleArchive();
        Capture("Aurel");
        transform.SetPositionAndRotation(new Vector3(.22f,901.65f,-90.32f),Quaternion.Euler(1,198,0));
        Capture("Beard");
        ToggleArchive();
        bool ok=mage.StaffClearance>.01f && mage.StaffClearance<.13f;
        Debug.Log($"Staff clearance {mage.StaffClearance} m");
        ResetCourt();
        Select(1);
        yield return null; // Account for the archive captures before timing cancellation.
        BeginCast();
        yield return new WaitForSecondsRealtime(.19f);
        ReleaseCast();
        ok &= !pyre.RingVisible && !pyre.Flying;
        Debug.Log($"Fire cancel: ring={pyre.RingVisible}, flying={pyre.Flying}");
        BeginCast();
        yield return new WaitForSecondsRealtime(.32f);
        PositionCamera();LateUpdate();Capture("FireGather");
        yield return new WaitForSecondsRealtime(.38f);
        PositionCamera();LateUpdate();Capture("FireHeld");
        yaw+=42;PositionCamera();LateUpdate();Capture("FireCircle");
        LookAtTarget(new Vector3(0,2,0));LateUpdate();
        ok &= pyre.RingVisible && pyre.Charge==1;
        Debug.Log($"Fire ready: ring={pyre.RingVisible}, charge={pyre.Charge}");
        yield return null;
        ReleaseCast();
        yield return new WaitForSecondsRealtime(.074f);
        PositionCamera();LateUpdate();Capture("FireMerge");
        ok &= Vector3.Distance(pyre.DiscCenter,pyre.LaunchPoint)<.001f;
        float deadline=Time.unscaledTime+1;
        while(pyre.Flying && Time.unscaledTime<deadline)yield return null;
        yield return new WaitForSecondsRealtime(.08f);
        PositionCamera();Capture("FireImpact");
        var loose=pieces.Find(p=>!p.body.isKinematic);
        float impulse=loose==null?0:Vector3.Dot(loose.body.linearVelocity,pyre.Direction);
        Debug.Log($"Halo monument forward speed={impulse}");
        ok &= !pyre.RingVisible && !pyre.Flying && pieces.Count==2 && pyre.Burning && impulse>0;
        yield return new WaitForSecondsRealtime(.33f);
        Capture("FireAftershock");
        yield return new WaitForSecondsRealtime(.44f);
        Capture("FireSmoke");
        Debug.Log($"Fire check passed={ok}, pieces={pieces.Count}");
        ResetCourt();
        Travel(0,-17,180);
        BeginCast();
        yield return new WaitForSecondsRealtime(.71f);
        PositionCamera();LateUpdate();Capture("FireField");
        yield return null;
        ReleaseCast();
        yield return new WaitForSecondsRealtime(.081f);
        PositionCamera();LateUpdate();Capture("FireSouth");
        ok &= pyre.Flying;
        ResetCourt();
        ok &= !pyre.RingVisible && !pyre.Flying && !pyre.Burning;
        // View a grazing hit from the side. Smoke and sparks should sweep
        // along the road even when the camera leaves the launch position.
        Travel(0,-17,180);
        // Isolate the ground response from the creature normally on the trail.
        props.hunt.At(0).root.gameObject.SetActive(false);
        pitch=14;PositionCamera();
        yield return null;
        BeginCast();
        yield return new WaitForSecondsRealtime(.71f);
        ReleaseCast();
        deadline=Time.unscaledTime+1.4f;
        while(pyre.Flying && Time.unscaledTime<deadline)yield return null;
        mage.Pose(walker.transform.position,yaw,0,10,false,0,0);
        var impact=pyre.Position;
        var along=Vector3.ProjectOnPlane(pyre.Direction,Vector3.up).normalized;
        transform.position=impact+new Vector3(-6.7f,2.3f,3);
        transform.LookAt(impact+along*1.45f+Vector3.up*.95f);
        yield return new WaitForSecondsRealtime(.131f);
        Capture("FireSweep");
        float carried=Vector3.Dot(pyre.PlumeCenter-impact,along);
        Debug.Log($"Halo grazing plume moved forward={carried}");
        ok &= carried>1 && pyre.Burning && props.hunt.Kills==0;
        yield return new WaitForSecondsRealtime(.42f);
        Capture("FireRolling");
        ResetCourt();
        ok &= !pyre.Burning;
        // Aim at the near face of the monument from inside the normal projection distance.
        PositionCamera();
        bool near=Physics.Raycast(Aim(),out var face,10) && face.rigidbody==pieces[0].body;
        walker.enabled=false;
        walker.transform.position+=Aim().direction*(face.distance-1.12f);
        walker.enabled=true;
        LookAtTarget(face.point);
        var closeRay=Aim();
        near &= Physics.Raycast(closeRay,out var close,2) && close.rigidbody==pieces[0].body;
        BeginCast();
        yield return new WaitForSecondsRealtime(.71f);
        LateUpdate();
        var held=pyre.DiscCenter;
        ReleaseCast();
        near &= Vector3.Dot(pyre.Direction,closeRay.direction)>.99f && Vector3.Distance(pyre.LaunchPoint,held)<.001f;
        yield return new WaitForSecondsRealtime(.5f);
        near &= !pyre.Flying && pieces.Count==2;
        Debug.Log($"Halo close shot passed={near}");
        ok &= near;
        ResetCourt();
        // Track actual rendered and physical centres while looking away after release.
        for(int mode=0;mode<2;mode++)
        {
            Travel(0,-17,180);
            pitch=mode==0?-23:-38;PositionCamera();
            yield return null;
            BeginCast();
            yield return new WaitForSecondsRealtime(.7f);
            PositionCamera();LateUpdate();
            var start=pyre.DiscCenter;
            ReleaseCast();
            var line=pyre.Direction;
            float deviation=0,last=0;
            int samples=0;
            var launchUp=Vector3.Cross(line,transform.right).normalized;
            float bank=0;
            var previousNormal=launchUp;
            bool left=true;
            float normalError=0,edgeAlignment=1;
            while(pyre.Flying && last<22)
            {
                yield return null;
                yaw+=mode==0?.12f:-.31f;
                PositionCamera();LateUpdate();
                var delta=pyre.DiscCenter-start;
                float distance=Vector3.Dot(delta,line);
                deviation=Mathf.Max(deviation,Vector3.Cross(delta,line).magnitude);
                ok &= distance>=last-.001f && Vector3.Distance(pyre.DiscCenter,pyre.Position)<.001f;
                if(distance>0)
                {
                    samples++;
                    // The normal must stay perpendicular to the ray, even
                    // on the first frame after the stationary gather.
                    float turn=Vector3.SignedAngle(previousNormal,pyre.DiscNormal,line);
                    previousNormal=pyre.DiscNormal;
                    bank+=turn;
                    left &= turn>=-.001f && Mathf.Abs(bank-(54+9*distance))<.1f;
                    normalError=Mathf.Max(normalError,Mathf.Abs(Vector3.Dot(pyre.DiscNormal,line)));
                    edgeAlignment=Mathf.Min(edgeAlignment,Vector3.Dot(pyre.LeadingEdge,line));
                }
                if(last<4 && distance>=4)Capture("FireFlight"+mode);
                last=distance;
                if(Time.unscaledTime-gesture>2)break;
            }
            Debug.Log($"Halo mode {mode}: {samples} flight samples, deviation={deviation}, distance={last}, normal error={normalError}, leading edge={edgeAlignment}, bank={bank:F1}, continuous left={left}");
            ok &= left && bank>240;
            ok &= samples>1 && last>=22 && deviation<.001f && normalError<.0001f && edgeAlignment>.9999f;
            ResetCourt();
        }
        for(int k=0;k<Elements.Book.Length;k++)
        {
            ResetCourt();
            Travel(0,-17,180);
            var prey=props.hunt.At(0);
            var other=props.hunt.At(1);
            other.root.position=prey.root.position+Vector3.right*2.3f;
            Physics.SyncTransforms();
            LookAtTarget(prey.Center);
            bodyYaw=yaw;bodyPitch=pitch;
            Select(2+k);
            BeginCast();ReleaseCast();
            ok &= !Charging && prey.hp==prey.data.Health;
            BeginCast();
            yield return new WaitForSecondsRealtime(.46f);
            PositionCamera();
            string name=Elements.Book[k].sound;
            Capture(name+"Ready");
            if(k==0)
            {
                yaw+=30;PositionCamera();Capture(name+"Raised");
                LookAtTarget(prey.Center);
            }
            // Exclude the cost of compressing the charge frame from flight time.
            yield return null;
            ReleaseCast();
            yield return null;
            PositionCamera();
            Capture(name+"Launch");
            yield return new WaitForSecondsRealtime(k==0?.19f:.064f);
            PositionCamera();
            Capture(name+"Contact");
            if(k==0)
            {
                yield return new WaitForSecondsRealtime(1.31f);
                PositionCamera();Capture("RimeTrail");
            }
            ok &= prey.hp==prey.data.Health-Elements.Book[k].damage;
            ok &= k==0?prey.ice>0:other.hp==other.data.Health-24;
            Debug.Log($"Spell check {name}: hp={prey.hp}, neighbor={other.hp}, slow={prey.ice}");
        }
        ResetCourt();
        ok &= !Charging && Shader.GetGlobalVector("_Element")==Vector4.zero && Shader.GetGlobalFloat("_Thunder")==0;
        foreach(var tree in new[]{props.Find("Tree"),props.Targets().Find(p=>p.tree && p.obj.layer==8),props.Find("Amber ash")})
        {
            var b=tree.shape.bounds;
            var cut=b.center;
            cut.y=tree.obj.transform.position.y+1.19f;
            transform.position=cut+new Vector3(4,2,7);
            transform.LookAt(cut+Vector3.up*1.4f);
            if(tree.leaves)Capture("AshBefore");
            var ray=new Ray(cut+Vector3.right*3,Vector3.left);
            ok &= tree.shape.Raycast(ray,out var trunkHit,5);
            props.HitTree(trunkHit.collider,trunkHit.point,ray.direction);
            yield return new WaitForSecondsRealtime(.7f);
            bool fell=!tree.obj.activeSelf && tree.shape.bounds.size==Vector3.zero && !tree.shape.Raycast(ray,out _,5);
            if(tree.leaves)
            {
                var moving=props.Targets().Find(p=>p.body && p.leaves);
                fell &= moving!=null && moving.leaves.activeInHierarchy && !tree.leaves.activeInHierarchy;
                Capture("AshFallen");
            }
            ResetCourt();
            bool restored=tree.obj.activeSelf && tree.shape.bounds.size==b.size && tree.shape.Raycast(ray,out _,5);
            if(tree.leaves)
            {
                restored &= tree.leaves.activeInHierarchy;
                props.Blast(trunkHit.point);
                ok &= !tree.obj.activeSelf;
                ResetCourt();
                props.Strike(ray.origin,ray.direction,Vector3.forward,cut.y,Vector3.left*4,
                    new List<Breakables.Part>{tree},sliceNormal:Vector3.up);
                ok &= !tree.obj.activeSelf;
                ResetCourt();
                ok &= tree.leaves.activeInHierarchy && tree.shape.Raycast(ray,out _,5);
            }
            Debug.Log($"Tree {tree.obj.name} layer {tree.obj.layer}: fell={fell} restored={restored}");
            ok &= fell && restored;
        }
        Debug.Log($"Spell check passed={ok}");
        Application.Quit(ok?0:1);
    }

    IEnumerator FlightCheck()
    {
        var hunt=props.hunt;
        var m=hunt.At(2);
        // Travel immediately advances the whole pack by one live frame.
        var start=m.root.position;
        Travel(0,-17,180);
        mage.Pose(walker.transform.position,0,0,10,false,0,0);
        float high=0,low=100,bank=0,glide=1,stroke=0,distance=0,worst=0;
        for(int i=0;i<500;i++)
        {
            var from=m.root.position;
            m.flight.Fly(m,walker.transform.position,.02f,false);
            hunt.Animate(m);
            float d=Vector3.Distance(from,m.root.position);
            distance+=d;worst=Mathf.Max(worst,d);
            bank=Mathf.Max(bank,Mathf.Abs(m.flight.Bank));
            glide=Mathf.Min(glide,m.flight.Effort);
            stroke=Mathf.Max(stroke,m.flight.Effort);
            var p=m.root.position;
            float above=p.y-Marches.Height(p.x,p.z);
            low=Mathf.Min(low,above);high=Mathf.Max(high,above);
            if(i%50==0 || (i>=50 && i<=90 && i%5==0))
            {
                transform.position=m.Center+Quaternion.Euler(0,24,0)*new Vector3(0,.65f,5.7f);
                transform.LookAt(m.Center);
                Capture("DrakeFlight"+i);
                yield return null;
            }
        }
        bool ok=distance>24 && worst<.15f && low>.2f && high-low>.5f && bank>14 && glide<.3f && stroke>.8f;
        Debug.Log($"Flight path={distance:F2} m, peak step={worst:F3}, bank={bank:F1}, height={low:F2}..{high:F2}, stroke={glide:F2}..{stroke:F2}");
        hunt.Hit(m.hitbox,m.hp,Vector3.back);
        ok &= !m.Alive && hunt.ActiveRemains>0;
        ResetCourt();
        ok &= m.Alive && (start-m.root.position).sqrMagnitude<.0001f;
        Debug.Log($"Flight check passed={ok}");
        Application.Quit(ok?0:1);
    }

    IEnumerator PortraitCheck()
    {
        yield return null;
        PositionCamera();
        Capture("FieldHair");
        ToggleArchive();
        archive.Show(0);
        Capture("FullFigure");
        foreach(int angle in new[]{0,36,90,145,180,-90,-42})
        {
            archive.Inspect(angle);
            Capture("Sitting"+angle);
        }
        bool ok=!mage.StaffVisible;
        archive.Inspect(0);
        Capture("Likeness",native:true);
        mage.InspectLids(.58f);Capture("LidsPartial");
        mage.InspectLids(1);Capture("LidsClosed");
        mage.InspectLids(0);
        archive.Inspect(39,true);
        Capture("Gesture");
        ToggleArchive();
        ok &= mage.StaffVisible;
        Debug.Log($"Portrait check staff restoration={ok}");
        Application.Quit(ok?0:1);
    }

    IEnumerator ArtCheck()
    {
        yield return null;
        PositionCamera(); Capture("Shoulder");
        ToggleArchive();
        Capture("CourtSorcerer");
        var front=transform.position;
        transform.SetPositionAndRotation(new Vector3(.22f,901.65f,-90.32f),Quaternion.Euler(1,198,0));
        Capture("Portrait");
        transform.position=front;
        for(int i=0;i<CreatureArt.Catalog.Length;i++)
        {
            archive.Show(i+1);
            Capture("Study"+(CreatureArt.Species)i);
            // Retain a close inspection of the same model without changing the archive UI.
            var species=(CreatureArt.Species)i;
            var model=archive.Subject;
            int head=System.Array.IndexOf(model.parts,"Head");
            var joint=model.joints[head];
            Vector3 focus=joint.position+joint.forward*.16f*model.data.Size;
            if(species==CreatureArt.Species.Weaver)focus=model.root.TransformPoint(new Vector3(0,1.14f,-.19f));
            if(species==CreatureArt.Species.Scourge)focus=model.mouth.transform.TransformPoint(model.mouth.center);
            float range=(species==CreatureArt.Species.Drake?2.12f:species==CreatureArt.Species.Mourner?1.15f:1.64f)*model.data.Size;
            transform.position=focus+model.root.rotation*new Vector3(.21f,.145f,1)*range;
            transform.LookAt(focus);
            Capture("Detail"+species,native:true);
            int triangles=0;
            foreach(var r in model.render)
            {
                Mesh mesh=r is SkinnedMeshRenderer skin?skin.sharedMesh:r.GetComponent<MeshFilter>().sharedMesh;
                triangles+=(int)mesh.GetIndexCount(0)/3;
            }
            Debug.Log($"Archive {species} renderers={model.render.Length} triangles={triangles}");
        }
        ToggleArchive();
        Travel(0,-17,180);
        for(int i=0;i<CreatureArt.Catalog.Length;i++)
        {
            var mob=props.hunt.At(i);
            if(i>=CreatureArt.CommonSpecies)Travel(mob.home.x,mob.home.z+5,180);
            transform.position=mob.Center+mob.root.rotation*new Vector3(1.76f,1.02f,3.8f)*mob.data.Size;
            transform.LookAt(mob.Center+Vector3.up*.15f);
            Capture(mob.species.ToString());
            mob.attention=1;
            props.hunt.Animate(mob);
            Capture("Stalk"+mob.species);
            yield return null;
        }
        Debug.Log("Rendered archive and field studies");
        Application.Quit();
    }

    IEnumerator Check()
    {
        yield return new WaitForSeconds(1);
        Capture("Before");
        yield return new WaitForSeconds(.3f);
        spell.Begin();
        spell.Release();
        bool gate=spell.Ready;
        spell.Begin();
        yield return new WaitForSecondsRealtime(.28f);
        spell.Release();
        gate &= spell.Ready;
        yield return new WaitForSecondsRealtime(.85f);
        gate &= pieces.Count==1;
        spell.Begin();
        yield return new WaitForSecondsRealtime(.72f);
        Capture("Charge");
        yield return new WaitForSecondsRealtime(.72f);
        gate &= spell.Charge==1 && pieces.Count==1;
        Capture("Held");
        spell.Release();
        gate &= pieces.Count==1 && !spell.Ready;
        while(spell.Age<.21f) yield return null;
        Capture("RealityFracture",true);
        while(pieces.Count==1 && spell.Age<1) yield return null;
        gate &= pieces.Count==2 && pieces[1].body.isKinematic;
        yield return new WaitForSecondsRealtime(.085f);
        Capture("Slice");
        System.IO.File.WriteAllBytes(delayedPath,delayedFrame.EncodeToPNG());
        Destroy(delayedFrame);
        yield return new WaitForSecondsRealtime(.5f);
        gate &= pieces.Count==2 && !pieces[1].body.isKinematic && Time.timeScale==1;
        yield return new WaitForSeconds(2);
        bool split=pieces.Count==2 && pieces[1].body.worldCenterOfMass.x>1;
        Capture("After");
        yield return new WaitForSeconds(.4f);
        transform.LookAt(pieces[pieces.Count-1].body.worldCenterOfMass);
        spell.Begin();
        yield return new WaitForSecondsRealtime(.7f);
        spell.Release();
        yield return new WaitForSeconds(.75f);
        bool recut=pieces.Count>=3;
        ResetCourt();
        bool restored=pieces.Count==1 && Physics.Raycast(transform.position,transform.forward,out var hit,9)
            && hit.rigidbody==pieces[0].body;
        bool objects=true;
        foreach(string name in new[]{"Gaslight","Sentinel","Plinth","Lion","Tree","Moss","Lantern","Barrel"})
        {
            ResetCourt();
            var target=props.Find(name);
            var sentinel=props.Find("Sentinel");
            var center=target.shape.bounds.center;
            if(name=="Tree") center.y=1.22f;
            var start=center-Vector3.forward*5;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            int hits=props.Strike(start,Vector3.forward,Vector3.right,center.y,Vector3.right*3+Vector3.up*1.5f);
            timer.Stop();
            bool ok=hits>0 && !target.obj.activeSelf;
            if(name=="Gaslight") ok &= props.Gas[0].w==0;
            if(name=="Plinth") ok &= !sentinel.obj.activeSelf;
            objects &= ok;
            Debug.Log($"Courtyard check {name}: {ok}, {hits} hits in {timer.Elapsed.TotalMilliseconds:F1} ms");
            yield return new WaitForSeconds(.23f);
            if(name=="Sentinel" || name=="Gaslight" || name=="Tree") Capture("Broken"+name);
        }
        ResetCourt();
        int ground=paving.Break(new Vector3(0,0,-3),Vector3.forward);
        yield return new WaitForSeconds(.25f);
        transform.LookAt(new Vector3(0,0,-3));
        Capture("Ground");
        bool pavingOk=ground>0 && props.Gas[0].w>0;
        ResetCourt();
        spell.Begin();
        yield return new WaitForSecondsRealtime(.7f);
        spell.Release();
        yield return new WaitForSecondsRealtime(.12f);
        ResetCourt();
        yield return new WaitForSecondsRealtime(.88f);
        restored &= pieces.Count==1 && spell.Ready && Time.timeScale==1;
        bool corridor=Breakables.InPath(new Vector3(0,0,29),Vector3.zero,Vector3.forward,Vector3.right)
            && !Breakables.InPath(new Vector3(2.1f,0,8),Vector3.zero,Vector3.forward,Vector3.right);
        for(int i=0;i<110;i++) walker.Move(new Vector3(0,-.04f,-.13f));
        bool fields=walker.transform.position.z< -20 && walker.transform.position.y> -1;
        Debug.Log($"Marches exit {walker.transform.position} {fields}");
        yaw=180; pitch=2; PositionCamera(); Capture("Road");
        void View(string name,float x,float z,float angle,float tilt)
        {
            transform.SetPositionAndRotation(new Vector3(x,Marches.Height(x,z)+1.65f,z),Quaternion.Euler(tilt,angle,0));
            Capture(name);
        }
        View("Ash",3,-44,148,2);
        View("Hollow",-33,-49,180,4);
        View("Bark",43,-89,180,0);
        View("Arcades",43,-79-Mathf.Sin(43*.07f)*7,175,-4);
        View("Camp",1,-12,145,12);
        ResetCourt();
        pyre.Begin(); pyre.Release();
        bool fireOk=pyre.Ready && !pyre.Flying;
        pyre.Begin();
        yield return new WaitForSecondsRealtime(.7f);
        Capture("Kindle");
        yield return null;
        yield return null;
        pyre.Release();
        fireOk &= pyre.Flying && pieces.Count==1;
        yield return new WaitForSecondsRealtime(.31f);
        Capture("Disc",true);
        yield return new WaitForSecondsRealtime(.3f);
        Capture("Burst");
        System.IO.File.WriteAllBytes(delayedPath,delayedFrame.EncodeToPNG());
        Destroy(delayedFrame);
        fireOk &= !pyre.Flying && pieces.Count==2;
        ResetCourt();
        var coffer=props.Find("Coffer");
        transform.position=new Vector3(0,1.6f,-13);
        transform.LookAt(coffer.shape.bounds.center);
        pyre.Begin();
        yield return new WaitForSecondsRealtime(.7f);
        pyre.Release();
        yield return new WaitForSecondsRealtime(.79f);
        Capture("CampFire");
        fireOk &= !coffer.obj.activeSelf;
        ResetCourt();
        fireOk &= coffer.obj.activeSelf && pyre.Ready;
        View("Daylight",3,-44,148,-4);
        pyre.Begin();
        yield return new WaitForSecondsRealtime(.74f);
        pyre.Release();
        yield return new WaitForSecondsRealtime(.42f);
        Capture("Flight");
        fireOk &= pyre.Flying;
        ResetCourt();
        fireOk &= !pyre.Flying && pyre.Ready;
        fire=true;
        ResetCourt();
        Capture("Shoulder");
        transform.position=walker.transform.position+new Vector3(0,1.11f,2.65f);
        transform.LookAt(walker.transform.position+Vector3.up*.94f);
        Capture("Human");
        PositionCamera();
        var line=Aim();
        bool shoulder=Physics.Raycast(line,out var locked,20) && locked.rigidbody==pieces[0].body;
        BeginCast();
        yield return new WaitForSecondsRealtime(.7f);
        PositionCamera();
        Capture("Conjure");
        yield return null; yield return null;
        ReleaseCast();
        yield return new WaitForSecondsRealtime(.12f);
        PositionCamera();
        Capture("ShoulderFire");
        yield return new WaitForSecondsRealtime(.63f);
        shoulder &= pieces.Count==2;
        ResetCourt();
        pitch=-65;
        PositionCamera();
        BeginCast();
        yield return new WaitForSecondsRealtime(.68f);
        ReleaseCast();
        var first=pyre;
        BeginCast();
        yield return new WaitForSecondsRealtime(.68f);
        ReleaseCast();
        bool overlap=first!=pyre && first.Flying && pyre.Flying;
        Select(2);BeginCast();CancelHold();
        overlap &= !Charging && first.Flying && pyre.Flying;
        Select(0);
        fire=false;
        BeginCast();
        yield return new WaitForSecondsRealtime(.68f);
        ReleaseCast();
        overlap &= spell.Direction.y>.88f && first.Flying && pyre.Flying;
        var previousWave=spell;
        BeginCast();
        pitch=35; PositionCamera();
        yield return new WaitForSecondsRealtime(.69f);
        ReleaseCast();
        overlap &= spell.Direction.y<-.5f && previousWave!=spell && previousWave.Age<.83f;
        for(int i=0;i<2;i++)
        {
            var last=spell;
            BeginCast();
            overlap &= Charging && spell!=last;
            yield return new WaitForSecondsRealtime(.67f);
            overlap &= Charge==1;
            ReleaseCast();
            overlap &= spell.Age<.01f;
        }
        Select(2);BeginCast();CancelHold();
        overlap &= !Charging && spell.Age<.02f;
        Select(0);
        ResetCourt();
        var structures=props.buildings;
        var floor=structures.Find("Tower");
        var bounds=floor.collider.bounds;
        Vector3 face=bounds.center-Vector3.forward*bounds.extents.z;
        structures.Damage(floor,face,Vector3.forward,Vector3.zero);
        bool collapse=floor.damage==1 && floor.obj.activeSelf && floor.collider.sharedMesh!=floor.original;
        for(int hitIndex=1;hitIndex<floor.capacity;hitIndex++)
        {
            structures.Damage(floor,face+Vector3.up*(hitIndex%2),Vector3.forward,Vector3.zero);
            yield return null;
        }
        collapse &= !floor.obj.activeSelf && !floor.above[0].obj.activeSelf;
        ResetCourt();
        collapse &= floor.obj.activeSelf && floor.above[0].obj.activeSelf && floor.collider.sharedMesh==floor.original;
        var pier=structures.Find("Aqueduct pier");
        var targetPoint=pier.collider.bounds.center+Vector3.up*1.1f;
        Travel(targetPoint.x,targetPoint.z+12,180);
        LookAtTarget(targetPoint);
        Capture("PierBefore");
        BeginCast();
        yield return new WaitForSecondsRealtime(.7f);
        ReleaseCast();
        yield return new WaitForSecondsRealtime(.91f);
        collapse &= pier.damage>0;
        yield return new WaitForSecondsRealtime(.85f);
        Capture("PierAfter");
        Debug.Log($"Marches exit checks: shoulder={shoulder}, overlap={overlap}, collapse={collapse}, sections={structures.Count}");
        ResetCourt();
        var hunt=props.hunt;
        var prey=hunt.At(0);
        var before=prey.Center;
        for(int i=0;i<18;i++) {hunt.Tick(new Vector3(1,1,-20)); yield return null;}
        bool wildlife=Vector3.Distance(prey.Center,before)>.01f;
        for(int i=0;i<CreatureArt.Catalog.Length;i++)
        {
            var mob=hunt.At(i);
            if(i>=CreatureArt.CommonSpecies)Travel(mob.home.x,mob.home.z+5,180);
            transform.position=mob.Center+mob.root.rotation*new Vector3(1.76f,1.02f,3.8f)*mob.data.Size;
            transform.LookAt(mob.Center+Vector3.up*.15f);
            Capture(mob.species.ToString());
        }
        Travel(prey.Center.x,prey.Center.z+5,180);
        LookAtTarget(prey.Center);
        fire=false;
        BeginCast();
        yield return new WaitForSecondsRealtime(.72f);
        ReleaseCast();
        yield return new WaitForSecondsRealtime(.56f);
        Capture("Rupture");
        wildlife &= !prey.Alive && hunt.Kills>0;
        ResetCourt();
        wildlife &= prey.Alive && hunt.Kills==0;
        Debug.Log($"Bestiary: motion, kills, reset={wildlife}");
        bool magic=true;
        for(int k=0;k<Elements.Book.Length;k++)
        {
            ResetCourt();
            hunt.Tick(new Vector3(0,0,-21));
            var other=hunt.At(1);
            other.root.position=prey.root.position+Vector3.right*1.62f;
            Physics.SyncTransforms();
            Travel(prey.Center.x,prey.Center.z+5,180);
            LookAtTarget(prey.Center);
            Select(k+2); BeginCast();ReleaseCast();
            magic &= !Charging && prey.hp==prey.data.Health;
            BeginCast();
            yield return new WaitForSecondsRealtime(Elements.Book[k].time+.023f);
            ReleaseCast();
            yield return new WaitForSecondsRealtime(k==0?.23f:.05f);
            Capture(Elements.Book[k].sound);
            magic &= prey.hp==prey.data.Health-Elements.Book[k].damage;
            magic &= k==0?prey.ice>0:other.hp<other.data.Health;
            Debug.Log($"Bestiary: {Elements.Book[k].name}, remaining {prey.hp}, neighbor {other.hp}");
        }
        ResetCourt();Select(0);
        Travel(0,-239,180);
        for(int i=0;i<186;i++)walker.Move(new Vector3(0,-.04f,-.13f));
        var south=walker.transform.position;
        // The capsule can sit one contact skin from the mesh. Measure the
        // terrain and the controller separately, including on a slope.
        float roadHeight=Marches.Height(south.x,south.z);
        float foot=south.y+walker.center.y-walker.height*.5f;
        bool basin=south.z< -259 && walker.isGrounded && Mathf.Abs(foot-roadHeight)<=walker.skinWidth+.025f &&
            Physics.Raycast(south+Vector3.up*.4f,Vector3.down,out var road,1,1,QueryTriggerInteraction.Ignore) &&
            Mathf.Abs(road.point.y-roadHeight)<.008f;
        Debug.Log($"Marches exit south {south}, grounded={walker.isGrounded}, foot={foot:F4}, terrain={roadHeight:F4}, skin={walker.skinWidth:F4}, path={basin}");
        Travel(0,-281,180);
        View("Observatory",0,-281,180,-9);
        View("Fossils",57,-271,180,-7);
        View("Sunstone",0,-302,180,-21);
        var hub=structures.Find("Sunstone");
        basin &= hub!=null && hub.above.Count==3;
        if(hub!=null)
        {
            for(int i=0;i<hub.capacity;i++)structures.Damage(hub,hub.obj.transform.position+Vector3.up*3,Vector3.back,Vector3.right);
            basin &= !hub.obj.activeSelf && hub.above.TrueForAll(r=>!r.obj.activeSelf);
            ResetCourt();
            basin &= hub.obj.activeSelf && hub.above.TrueForAll(r=>r.obj.activeSelf);
        }
        Travel(0,-16,180);
        for(int i=0;i<CreatureArt.Catalog.Length;i++)
        {
            var target=hunt.At(i);
            hunt.Hit(target.hitbox,target.hp,Vector3.back);
        }
        wildlife &= hunt.Kills==CreatureArt.Catalog.Length && hunt.ActiveRemains==88;
        var oldView=transform.position;
        var oldFov=GetComponent<Camera>().fieldOfView;
        ToggleArchive();
        Capture("CourtSorcerer");
        for(int index=1;index<=CreatureArt.Catalog.Length;index++)
        {
            archive.Show(index);
            Capture("Study"+((CreatureArt.Species)(index-1)).ToString());
        }
        ToggleArchive();
        bool gallery=GetComponent<Camera>().fieldOfView==oldFov && Vector3.Distance(transform.position,oldView)<.01f && !archive.Open && hunt.Kills==CreatureArt.Catalog.Length && !prey.Alive;
        ResetCourt();
        gallery &= prey.Alive && hunt.ActiveRemains==0 && hunt.Kills==0;
        Debug.Log($"Bestiary: {CreatureArt.Catalog.Length} deaths, remains budget and reset={wildlife}");
        Debug.Log($"Veil test: archive={gallery}, basin={basin}, elements={magic}, pyre={fireOk}, fields={fields}, gate={gate}, split={split}, recut={recut}, reset={restored}, objects={objects}, paving={pavingOk}, corridor={corridor}");
        Application.Quit(gallery && basin && magic && wildlife && shoulder && overlap && collapse && fireOk && fields && gate && split && recut && restored && objects && pavingOk && corridor ? 0 : 1);
    }
}
