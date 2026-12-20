using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Wizard
{
    internal Vector3 FreeWrist=>wrists[0].position;
    internal Vector3 Grip=>wrists[1].TransformPoint(Vector3.down*Palm);
    internal float GripAngle=>Acos(Clamp01(Abs(Vector3.Dot(wrists[1].forward,Shaft))))*Rad2Deg;
    internal float CuffSpace=>Vector3.Cross(elbows[1].TransformPoint(Vector3.down*.239f)-Grip,Shaft).magnitude;
    internal Vector3 BackFoot=>shoes[0].position;
    internal Vector3 OtherFoot=>shoes[1].position;
    internal float AnkleSpacing=>Vector3.Dot(shoes[1].position-shoes[0].position,root.right);
    internal bool Counter=>counterStroke;
    internal float ConductWeight=>previousStroke.weight;
    internal bool FingerLit=>threadCount>0;
    internal float Falling=>gait.fall;
    internal float SupportLift=>Min(feet[0].stride.lift,feet[1].stride.lift);
    internal float KneeGap=>Vector3.Distance(boots[0].position,boots[1].position);
    internal float LegGap()
    {
        // Compare corresponding points along the two thighs and shins.
        // Ankle distance alone misses a collision halfway down the leg.
        float Gap(Vector3 a,Vector3 b)
        {
            var v=b-a;
            return (a+v*Clamp01(-Vector3.Dot(a,v)/Max(.000001f,v.sqrMagnitude))).magnitude;
        }
        var knees=boots[1].position-boots[0].position;
        return Min(Gap(knees,legs[1].position-legs[0].position),Gap(knees,shoes[1].position-shoes[0].position));
    }
    internal float RigError()
    {
        float error=Vector3.Distance(Grip,focus.position);
        for(int i=0;i<2;i++)
        {
            float upper=Vector3.Distance(arms[i].position,elbows[i].position);
            float lower=Vector3.Distance(elbows[i].position,wrists[i].position);
            error=Max(error,Abs(upper-.304f));
            error=Max(error,Abs(lower-Forearm));
        }
        return error;
    }
    internal float ShaftSpace()
    {
        float Distance(Vector3 p)
        {
            var delta=p-focus.position;
            return (delta-Shaft*Clamp(Vector3.Dot(delta,Shaft),-WizardArt.Heel,WizardArt.Core)).magnitude;
        }
        float gap=Distance(PortraitCenter)-.122f;
        for(int j=0;j<6;j++)
            gap=Min(gap,Distance(torso.TransformPoint(0,.15f+.054f*j,0))-.145f);
        return gap;
    }
}

// Fixed simulation steps keep the motion independent of PNG encoding and
// let a batch player compare the exact same dodge at disparate render rates.
public sealed partial class Courtyard
{
    IEnumerator WizardCheck(Camera camera)
    {
        yield return null;
        ResetCourt();
        ToggleArchive();
        var stage=new Vector3(0,900,-91);
        bool ok=true;
        var folder=Path.GetFullPath(Application.dataPath+"/../../../Logs");
        if(SmallCaptures)folder=Path.Combine(folder,"Preview");
        Directory.CreateDirectory(folder);
        int w=SmallCaptures?224:320,h=SmallCaptures?243:348;
        var target=RenderTexture.GetTemporary(w,h,24);
        var sheet=new Texture2D(4*w,4*h,TextureFormat.RGB24,false);
        void Frame(int tile,Vector3 at,float yaw,float range=4.13f,bool grip=false)
        {
            archive.CenterStage(at);
            var view=Quaternion.Euler(7,yaw,0);
            var aim=grip?mage.Grip:range<1.5f?mage.PortraitCenter-Vector3.up*.055f:
                at+Vector3.up*(range>4.2f?1.24f:1.065f);
            transform.SetPositionAndRotation(aim-view*Vector3.forward*range,view);
            var old=RenderTexture.active;
            camera.targetTexture=target;
            camera.Render();
            RenderTexture.active=target;
            sheet.ReadPixels(new Rect(0,0,w,h),w*(tile%4),h*(3-tile/4),false);
            camera.targetTexture=null;
            RenderTexture.active=old;
        }
        void Save(string name)=>File.WriteAllBytes(Path.Combine(folder,name+".png"),sheet.EncodeToPNG());

        foreach(int hz in new[]{24,30,60,120})
        {
            float dt=1f/hz;
            float travelError=0,step=0,lowest=2,staff=2,secondHop=0,gap=2;
            bool passed=true;
            for(int d=0;d<8;d++)
            {
                mage.ResetPose();
                combat.Reset();
                var at=stage;
                var direction=Quaternion.Euler(0,45*d,0)*Vector3.forward;
                var normal=d%2==0?Vector3.zero:Vector3.forward*9;
                for(int i=0;i<hz/2;i++)
                {
                    var delta=normal*dt;
                    at+=delta;
                    mage.Advance(delta,0,dt,true);
                    mage.Pose(at,0,0,10,true,0,0,transform);
                    passed&=!mage.FingerLit;
                }
                var start=at;
                float before=mage.HipHeight;
                int tile=0;
                for(int i=0;i<hz;i++)
                {
                    combat.Step(dt);
                    if(i==0)passed&=combat.Evade(direction);
                    var delta=combat.Move(Vector3.zero)*dt;
                    at+=delta;
                    mage.Dash(combat.DodgePhase,combat.DashDirection);
                    mage.Evade=combat.Dodge;
                    mage.Advance(delta,0,dt,true);
                    mage.Pose(at,0,0,10,true,0,0,transform);
                    step=Max(step,Abs(mage.HipHeight-before));
                    before=mage.HipHeight;
                    lowest=Min(lowest,before);
                    staff=Min(staff,mage.StaffClearance);
                    gap=Min(gap,mage.ShaftSpace());
                    if(i*dt>=.39f)secondHop=Max(secondHop,mage.SupportLift);
                    if(hz==60 && d%2==0 && i%2==0 && tile<16)
                    {
                        Frame(tile++,at,d==0?114:d==2?155:d==4?64:-15);
                        yield return null;
                    }
                }
                if(tile==16)Save("Dodge"+d*45);
                travelError=Max(travelError,Vector3.Distance(at-start,direction*(.32f*(5.1f+19.6f/PI))));
                passed&=mage.AtRest;
            }
            passed&=step<2.12f*dt && lowest<.82f && lowest>.6f && staff>-.015f && gap>0 && travelError<.005f && secondHop<.003f;
            Debug.Log($"Bound at {hz} Hz passed={passed}, travel error={travelError:F5}, hip step={step:F4}, lowest hip={lowest:F3}, ferrule={staff:F3}, second hop={secondHop:F4}, staff gap={gap:F3}");
            ok&=passed;
        }
        // Changing keys mid-bound can turn the body over a fixed dodge
        // direction. The original leading boot must not cross its partner.
        float spacing=2,turnGap=2;
        for(int sign=-1;sign<=1;sign+=2)
        {
            mage.ResetPose();
            combat.Reset();
            var at=stage;
            mage.Pose(at,0,0,10,true,0,0,transform);
            for(int i=0;i<48;i++)
            {
                const float dt=1f/60;
                combat.Step(dt);
                if(i==0)ok&=combat.Evade(Vector3.forward);
                float face=sign*Min(165,i*660*dt);
                var delta=combat.Move(Vector3.zero)*dt;
                at+=delta;
                mage.Dash(combat.DodgePhase,combat.DashDirection);
                mage.Evade=combat.Dodge;
                mage.Advance(delta,face,dt,true);
                mage.Pose(at,face,0,10,true,0,0,transform);
                turnGap=Min(turnGap,mage.ShaftSpace());
                if(combat.DodgePhase>=.36f)spacing=Min(spacing,mage.AnkleSpacing);
            }
        }
        Debug.Log($"Turning dodge minimum ankle spacing={spacing:F3}, staff gap={turnGap:F3}");
        ok&=spacing>.073f && spacing<.3f && turnGap>0;
        // A descending, irregular surface can report alternating grounded
        // and airborne frames even while both shoes remain near the ground.
        mage.ResetPose();
        int cycles=0,footfalls=0,contact=-1;
        float last=0,stampHeight=0;
        for(int i=0;i<180;i++)
        {
            var delta=Vector3.forward*.15f;
            mage.Advance(delta,0,1f/60,i%6==0);
            mage.Pose(stage+delta*i,0,0,10,true,0,0,transform);
            if(mage.Phase<last)cycles++;
            if(mage.Footfall>=0 && contact!=mage.Footfall)
            {
                footfalls++;
                stampHeight=Max(stampHeight,mage.SupportLift);
            }
            contact=mage.Footfall;
            last=mage.Phase;
        }
        ok&=cycles==6 && footfalls==12 && stampHeight<.002f;
        Debug.Log($"Sprinting 27 m with broken ground contacts completed {cycles} cycles, {footfalls} footfalls, maximum stamping lift={stampHeight:F4}");

        // Hold a forward sprint while turning ninety degrees into a cast,
        // then change direction, dodge, sprint out and brake. The review
        // follows one continuous controller timeline, including the joins.
        {
            mage.ResetPose();
            combat.Reset();
            var at=stage;
            const float dt=1f/60;
            float face=0,peak=0,step=0;
            Vector3 lastHead=default;
            for(int i=-36;i<=96;i++)
            {
                combat.Step(dt);
                if(i==22)mage.Release(Grimoire.Spring);
                if(i==34)ok&=combat.Evade(Vector3.right);
                var courseNow=i<34?Vector3.forward:i<76?Vector3.right:Vector3.zero;
                var delta=combat.Move(courseNow*9)*dt;
                at+=delta;
                face=MoveTowardsAngle(face,i<6?0:90,1350*dt);
                mage.Dash(combat.DodgePhase,combat.DashDirection);
                mage.Evade=combat.Dodge;
                mage.Advance(delta,face,dt,true);
                mage.Pose(at,face,i>0 && i<22?i/22f:0,i<22?10:(i-22)*dt,true,Grimoire.Spring,0,transform);
                var next=mage.PortraitCenter-at;
                if(i>=0)step=Max(step,Vector3.Distance(next,lastHead));
                lastHead=next;
                peak=Max(peak,mage.RigError());
                if(i<0 || i>=96 || i%6!=0)continue;
                Frame(i/6,at,136,4.6f);
                yield return null;
            }
            Save("RunningTurn");
            bool smooth=peak<.0005f && step<.24f && mage.AtRest;
            Debug.Log($"Running cast into dodge passed={smooth}, head step={step:F3}, rig error={peak:F5}, rested={mage.AtRest}");
            ok&=smooth;
        }
        // Keep the original movement key depressed while swinging the
        // reticle across the transition from a strafe to a backward run.
        // Use the controller, camera and live charge path on a flat stage.
        {
            var platform=new GameObject("Footwork stage").AddComponent<BoxCollider>();
            platform.size=new Vector3(24,.4f,44);
            platform.transform.position=stage-Vector3.up*.2f;
            var oldPosition=walker.transform.position;
            bool follow=game.followView;
            int book=Selected;
            game.followView=false;
            const float dt=1f/60;
            void StartSprint(Vector3 at)
            {
                mage.ResetPose();
                combat.Reset();
                walker.enabled=false;
                walker.transform.position=at+Vector3.up*.12f;
                walker.enabled=true;
                Physics.SyncTransforms();
                walker.Move(Vector3.down*.34f);
                yaw=travelYaw=bodyYaw=pitch=bodyPitch=0;
                heldMove=Vector3.zero;
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                StartSprint(stage-Vector3.forward*12);
                float knees=2,legs=2,staff=2,slip=0;
                float turns=0;
                bool aimed=true;
                for(int i=-24;i<94;i++)
                {
                    if(i==0)
                    {
                        yaw=112.5f*sign;
                        pitch=52*sign;
                        Select(Grimoire.Meteor);
                        BeginCast();
                    }
                    if(i==46)yaw=179*sign;
                    if(i>=0)started=SpellClock.Now-(i+1)*dt;
                    var before=walker.transform.position;
                    if(i==77)TravelDirection(Vector3.zero);
                    var headingNow=TravelDirection(Vector3.forward);
                    walker.Move((headingNow*9-Vector3.up*2)*dt);
                    float phase=mage.Phase;
                    AdvanceWizard(before,dt,dt);
                    PositionCamera();
                    if(i<0)continue;
                    aimed&=Charging && (i<6 || i>=46 && i<51 || Abs(DeltaAngle(bodyYaw,yaw))<.1f);
                    var at=walker.transform.position;
                    if(i<77)slip=Max(slip,Abs(at.x-stage.x));
                    turns+=Repeat(mage.Phase-phase,1);
                    knees=Min(knees,mage.KneeGap);
                    legs=Min(legs,mage.LegGap());
                    staff=Min(staff,mage.ShaftSpace());
                    if(sign==1 && i<48 && i%3==0)
                    {
                        Frame(i/3,at,143,4.48f);
                        yield return null;
                    }
                }
                CancelHold();
                bool clear=aimed && slip<.015f && turns>3 && knees>.125f && legs>.095f && staff>0;
                Debug.Log($"Off-axis sprint {sign} passed={clear}, aimed={aimed}, drift={slip:F4}, strides={turns:F2}, knee gap={knees:F3}, leg gap={legs:F3}, staff gap={staff:F3}");
                ok&=clear;
            }
            Save("OffAxisSprint");
            // Hit a solid wall during a sprint out of a dodge. Hold forward
            // until the feet settle, then bound away on the next cooldown.
            var wall=new GameObject("Footwork obstruction").AddComponent<BoxCollider>();
            wall.size=new Vector3(9,3,.4f);
            wall.transform.position=stage+new Vector3(0,1.5f,8.6f);
            StartSprint(stage);
            bool evades=true,blocked=false;
            float gap=2,barrier=0;
            for(int i=0;i<134;i++)
            {
                combat.Step(dt);
                if(i==21)evades&=combat.Evade(Vector3.forward);
                if(i==43)evades&=!combat.Evade(Vector3.back);
                if(i==81)evades&=combat.Evade(Vector3.back);
                var before=walker.transform.position;
                var headingNow=TravelDirection(i<81?Vector3.forward:Vector3.zero);
                walker.Move((combat.Move(headingNow*9)-Vector3.up*2)*dt);
                mage.Evade=combat.Dodge;
                AdvanceWizard(before,dt,dt);
                PositionCamera();
                gap=Min(gap,mage.ShaftSpace());
                if(i==80)
                {
                    barrier=walker.transform.position.z-stage.z;
                    blocked=mage.AtRest && mage.Footfall<0 && barrier>7.5f && barrier<8.4f;
                }
            }
            float retreat=barrier-(walker.transform.position.z-stage.z);
            bool recovered=blocked && evades && gap>0 && Abs(retreat-3.63f)<.04f && mage.AtRest;
            Debug.Log($"Blocked sprint and second bound passed={recovered}, settled={blocked}, cooldown={evades}, retreat={retreat:F3}, staff gap={gap:F3}");
            ok&=recovered;
            wall.enabled=platform.enabled=false;
            Destroy(wall.gameObject);Destroy(platform.gameObject);
            game.followView=follow;
            Select(book);
            walker.enabled=false;
            walker.transform.position=oldPosition;
            walker.enabled=true;
            mage.ResetPose();
            combat.Reset();
        }
        // Six studies, four spells each, in persistent ID order with the
        // four-cut blade omitted. Render the approach, hold, strike and
        // shoulder view of the release from the very same simulated clip.
        int row=0;
        var stamps=new Vector3[Grimoire.Book.Length];
        for(int spell=0;spell<Grimoire.Book.Length;spell++)
        {
            if(spell==Grimoire.Blade)continue;
            mage.ResetPose();
            var art=Grimoire.Book[spell];
            float delay=spell==Grimoire.Halo?Pyre.MergeTime-.11f:0;
            float length=Max(.01f,art.seconds);
            float rig=0,gap=2,heel=2,step=0,worstGrip=0,minCuff=2;
            Vector3 prev=default;
            int warm=CeilToInt(length*60);
            for(int frame=0;frame<warm+49;frame++)
            {
                float charge=frame<warm?frame/(float)warm:0;
                float time=frame<warm?10:(frame-warm)/60f;
                if(frame==warm)mage.Release(spell);
                mage.Advance(Vector3.zero,0,1f/60,true);
                mage.Pose(stage,0,charge,time,true,spell,0,transform);
                if(frame>0)step=Max(step,Vector3.Distance(prev,mage.Grip));
                prev=mage.Grip;
                rig=Max(rig,mage.RigError());
                worstGrip=Max(worstGrip,mage.GripAngle);
                minCuff=Min(minCuff,mage.CuffSpace);
                gap=Min(gap,mage.ShaftSpace());
                heel=Min(heel,mage.StaffClearance);
                if(frame==warm+6)stamps[spell]=mage.Hand+mage.FreeWrist;
            }
            float separation=100;
            for(int i=0;i<spell;i++)if(i!=Grimoire.Blade)
                separation=Min(separation,Vector3.Distance(stamps[i],stamps[spell]));
            bool passed=separation>.015f && rig<.0005f && heel>0 && gap>0 && step<.53f &&
                minCuff>.059f && worstGrip<16;
            Debug.Log($"Gesture {spell} {art.name} passed={passed}, rig error={rig:F5}, heel={heel:F3}, staff gap={gap:F3}, wrist step={step:F3}, separation={separation:F3}, grip angle={worstGrip:F1}, cuff={minCuff:F3}");
            ok&=passed;
            for(int column=0;column<4;column++)
            {
                float hold=column==0?.59f:column==1?1:0;
                float time=column<2?10:delay+.123f;
                if(column==2)mage.Release(spell);
                if(spell==Grimoire.Moths){hold=0;time=.031f+column*.046f;}
                mage.Advance(Vector3.zero,0,1f/30,true);
                mage.Pose(stage,0,hold,time,true,spell,0,transform);
                Frame((row%4)*4+column,stage,column==3?-18:156,4.88f);
                yield return null;
            }
            if(++row%4==0)Save("Gestures"+(row/4));
        }
        int[] grips={Grimoire.Spring,Grimoire.Lance,Grimoire.Meteor,Grimoire.Razor};
        for(int i=0;i<16;i++)
        {
            int column=i%4;
            mage.ResetPose();
            mage.Pose(stage,0,column%2==0?1:0,column%2==1?.16f:10,true,grips[i/4],0);
            Frame(i,stage,column<2?-101:-144,.44f,true);
            yield return null;
        }
        Save("StaffGrip");
        transform.SetPositionAndRotation(stage+new Vector3(1.04f,1.72f,-3.24f),Quaternion.identity);
        // A held stance must survive a buffered four-cut sequence. Keep
        // the rear heel down through each change of direction and bank.
        {
            mage.ResetPose();
            float slip=0,rig=0,heel=2,shaft=2,step=0;
            bool dark=true;
            Vector3 anchor=default,previous=default;
            for(int cut=0;cut<4;cut++)
            {
                int ticks=cut==3?27:cut==0?21:19;
                int column=0;
                for(int i=0;i<ticks;i++)
                {
                    float u=i/(float)ticks;
                    mage.Cut=cut;
                    mage.CutProgress=u;
                    mage.JoinedCut=cut!=0;
                    mage.AttackWeight=(cut==0?SmoothStep(0,1,u/.19f):1)*
                        (cut==3?SmoothStep(0,1,(1-u)/.31f):1);
                    mage.Advance(Vector3.zero,0,1f/60,true);
                    mage.Pose(stage,0,0,10,true,Grimoire.Blade,0,transform);
                    if(cut==0 && i==0)anchor=mage.BackFoot;
                    else step=Max(step,Vector3.Distance(previous,mage.Grip));
                    previous=mage.Grip;
                    slip=Max(slip,Vector3.Distance(anchor,mage.BackFoot));
                    rig=Max(rig,mage.RigError());
                    heel=Min(heel,mage.StaffClearance);
                    shaft=Min(shaft,mage.ShaftSpace());
                    dark&=!mage.FingerLit;
                    if(column>=4 || u<.155f+.207f*column)continue;
                    Frame(4*cut+column++,stage,cut<2?141:-27,4.71f);
                    yield return null;
                }
            }
            Save("BladePhrase");
            float contactGap=2;
            for(int elevation=-1;elevation<=1;elevation++)
            for(int cut=0;cut<4;cut++)
            {
                mage.ResetPose();
                mage.Cut=cut;
                mage.JoinedCut=cut>0;
                mage.AttackWeight=1;
                for(int i=0;i<=28;i++)
                {
                    mage.CutProgress=Lerp(.19f,.68f,i/28f);
                    mage.Advance(Vector3.zero,0,1f/120,true);
                    mage.Pose(stage,0,0,10,true,Grimoire.Blade,65*elevation,transform);
                    contactGap=Min(contactGap,mage.ShaftSpace());
                }
            }
            bool balanced=dark && rig<.0005f && heel>0 && slip<.003f && step<.53f && contactGap>0;
            Debug.Log($"Blade stance passed={balanced}, back heel slip={slip:F4}, rig error={rig:F5}, heel={heel:F3}, shaft gap={shaft:F3}, active gap={contactGap:F3}, grip step={step:F3}, fingertip dark={dark}");
            ok&=balanced;
        }
        // Exercise the actual release notification. On the second and
        // fourth stroke the same spell should take a different path.
        for(int kind=0;kind<Grimoire.Book.Length;kind++)
        {
            if(!Grimoire.Automatic(kind))continue;
            bool review=kind==Grimoire.Spring || kind==Grimoire.Lance;
            int ticks=CeilToInt(Grimoire.Book[kind].seconds*60);
            mage.ResetPose();
            var anchor=Vector3.zero;
            var wrist=Vector3.zero;
            float slip=0,separation=10,gap=10;
            bool pair=true,lit=true;
            for(int cast=0;cast<4;cast++)
            {
                int column=0;
                for(int i=1;i<=ticks;i++)
                {
                    float charge=i/(float)ticks;
                    mage.Advance(Vector3.zero,0,1f/60,true);
                    mage.Pose(stage,0,charge,cast==0?10:i/60f,true,kind,0,transform,kind);
                    pair&=mage.Counter==(cast%2==1);
                    if(cast==0 && i==1)anchor=mage.BackFoot;
                    slip=Max(slip,Vector3.Distance(anchor,mage.BackFoot));
                    gap=Min(gap,mage.ShaftSpace());
                    if(review && column<4 && charge>=.13f+column*.272f)
                    {
                        Frame(cast*4+column++,stage,cast<2?137:-22,4.88f);
                        yield return null;
                    }
                }
                var pose=mage.FreeWrist+mage.Grip;
                lit&=mage.FingerLit;
                if(cast>0)separation=Min(separation,Vector3.Distance(pose,wrist));
                wrist=pose;
                mage.Release(kind);
            }
            if(review)Save(kind==Grimoire.Spring?"SpringCadence":"LanceCadence");
            bool passed=pair && lit && slip<.002f && separation>.032f && gap>0;
            Debug.Log($"Repeated {Grimoire.Book[kind].name} passed={passed}, alternating={pair}, back foot slip={slip:F4}, separation={separation:F3}, staff gap={gap:F3}, fingertip lit={lit}");
            ok&=passed;
        }

        // Check the moving staff at high and low aim, then project the
        // active crystal into the shoulder camera at the gathering pose.
        // If the crystal is behind the head, the player cannot see it.
        float separationAtHead=10,aimGap=10;
        int closest=-1,worstPitch=0,worstFrame=0;
        for(int kind=0;kind<Grimoire.Book.Length;kind++)
        {
            if(kind==Grimoire.Blade)continue;
            for(int elevation=-1;elevation<=1;elevation+=2)
            {
                mage.ResetPose();
                for(int i=0;i<39;i++)
                {
                    if(i==18)mage.Release(kind);
                    mage.Advance(Vector3.zero,0,1f/30,true);
                    mage.Pose(stage,0,i<18?i/18f:0,i<18?10:(i-18)/30f,true,kind,65*elevation,transform);
                    float gap=mage.ShaftSpace();
                    if(gap<aimGap){aimGap=gap;closest=kind;worstPitch=65*elevation;worstFrame=i;}
                }
            }
            if(kind is Grimoire.Spring or Grimoire.Lance or Grimoire.Orbit or Grimoire.Razor)
            {
                mage.ResetPose();
                mage.Advance(Vector3.zero,0,1f/30,true);
                mage.Pose(stage,0,.67f,10,true,kind,0,transform);
                var cameraAt=stage+new Vector3(1.04f,1.72f,-3.24f);
                var crystal=mage.Hand-cameraAt;
                var head=mage.PortraitCenter-cameraAt;
                float gap=(crystal*(head.z/crystal.z)-head).magnitude;
                separationAtHead=Min(separationAtHead,gap);
            }
        }
        Debug.Log($"High and low aim minimum staff gap={aimGap:F3} on spell {closest}, pitch={worstPitch}, frame={worstFrame}, shoulder view crystal clearance={separationAtHead:F3}");
        ok&=separationAtHead>.18f && aimGap>.01f;

        // Under load the jaw and the base of the neck rotate by different
        // amounts. Inspect those joins from four sides at both pitch limits.
        int[] cues={Grimoire.Meteor,Grimoire.Crush,Grimoire.Shear,Grimoire.Reverse};
        for(int i=0;i<16;i++)
        {
            int column=i%4;
            mage.ResetPose();
            float charge=column==0 || column==2?1:0;
            mage.Pose(stage,0,charge,charge==0?.16f:10,true,cues[column],column<2?-65:65);
            Frame(i,stage,159-i/4*90,.88f);
            yield return null;
        }
        Save("NeckAngles");
        transform.SetPositionAndRotation(stage+new Vector3(1.04f,1.72f,-3.24f),Quaternion.identity);
        // Back-to-back clicks at the highest ordinary cast rate exercise
        // transitions while the previous spell still has a visible tail.
        mage.ResetPose();
        float since=10,worst=0,elbowError=0;
        int released=-1;
        Vector3 oldGrip=default,oldLeft=default,course=stage;
        foreach(int kind in new[]{Grimoire.Spring,Grimoire.Spring,Grimoire.Lance,Grimoire.Razor,Grimoire.Orbit,
            Grimoire.Sky,Grimoire.Rime,Grimoire.Rime,Grimoire.Jet,Grimoire.Brand})
        {
            float seconds=Grimoire.Book[kind].seconds;
            for(float tick=0;tick<seconds;tick+=1.6f/60,since+=1.6f/60)
            {
                var travel=Vector3.forward*.15f;
                course+=travel;
                mage.Advance(travel,0,1f/60,true);
                mage.Pose(course,0,tick/seconds,since,true,kind,0,transform,released);
                if(oldGrip!=default)worst=Max(worst,Max(Vector3.Distance(oldGrip,mage.Grip-course),
                    Vector3.Distance(oldLeft,mage.FreeWrist-course)));
                elbowError=Max(elbowError,mage.RigError());
                oldGrip=mage.Grip-course;
                oldLeft=mage.FreeWrist-course;
            }
            mage.Release(kind);
            released=kind;
            since=0;
        }
        Debug.Log($"Repeated cast wrist step={worst:F3}, rig error={elbowError:F5}");
        ok&=worst<.53f && elbowError<.0005f;

        // Cancel mid-windup and interrupt a previous heavy release with
        // a dodge or a cut. Re-aim a second time at each simulation step.
        for(int mode=0;mode<3;mode++)
        {
            mage.ResetPose();
            const int heavy=Grimoire.Meteor;
            const float dt=1f/60;
            for(int i=1;i<=44;i++)
            {
                mage.Advance(Vector3.zero,0,dt,true);
                mage.Pose(stage,0,i/44f,10,true,heavy,0,transform);
            }
            if(mode!=0)mage.Release(heavy);
            float residual=0,doubleStep=0;
            bool dark=true;
            for(int i=0;i<36;i++)
            {
                float t=i*dt;
                mage.Dash(mode==1 && t<.32f?t/.32f:-1,Vector3.right);
                mage.Cut=mode==2 && t<.31f?0:-1;
                mage.CutProgress=Clamp01(t/.31f);
                mage.AttackWeight=SmoothStep(0,1,t/.063f)*SmoothStep(0,1,(.31f-t)/.095f);
                mage.Advance(Vector3.zero,0,dt,true);
                float age=mode==0?10:t+.04f;
                mage.Pose(stage,0,0,age,true,heavy,0,transform);
                float before=mage.ConductWeight;
                mage.Pose(stage,0,0,age,true,heavy,0,transform);
                doubleStep=Max(doubleStep,Abs(before-mage.ConductWeight));
                dark&=!mage.FingerLit;
                if(t>=.15f)residual=Max(residual,mage.ConductWeight);
            }
            mage.Advance(Vector3.zero,0,dt,true);
            mage.Pose(stage,0,.73f,.66f,true,Grimoire.Spring,0,transform,heavy);
            bool clean=residual<=.001f && doubleStep<=.0001f && dark && mage.FingerLit;
            Debug.Log($"Cast interruption {mode} passed={clean}, lingering influence={residual:F4}, duplicate step={doubleStep:F4}, trace extinguished={dark}, new charge lit={mage.FingerLit}");
            ok&=clean;
        }
        // Rehearse every entry while the world is paused. Include taps,
        // long holds and four buffered cuts, then wrap to the first title.
        int beforeSelection=game.selected,rehearsals=0,cutMask=0;
        string firstStudy=mage.StudyName;
        for(int kind=0;kind<Grimoire.Book.Length;kind++)
        {
            mage.PlayStudy();
            bool played=false,second=!Grimoire.Automatic(kind);
            bool steady=mage.StudyName==Grimoire.Book[kind].name;
            float progress=0;
            for(int i=0;i<180 && mage.StudyProgress>=0;i++)
            {
                mage.PoseStudy(stage,0,false,1f/60);
                float current=mage.StudyProgress;
                steady&=current<0 || current>=progress;
                progress=current;
                played|=mage.ConductWeight>.85f || mage.Cut>=0;
                if(mage.Cut>=0)cutMask|=1<<mage.Cut;
                second|=mage.Counter;
                steady&=!mage.FingerLit && mage.RigError()<.0005f;
            }
            if(steady && played && second && progress<0 && mage.AtRest)rehearsals++;
            else Debug.LogError($"Gesture study failed for {mage.StudyName}, played={played}, returning={second}, progress={progress}, stable={steady}");
            mage.NextStudy();
        }
        mage.PlayStudy();
        for(int i=0;i<25;i++)mage.PoseStudy(stage,45,false,1f/30);
        bool stoppedMidCast=mage.ConductWeight>.7f;
        mage.EndStudy();
        bool isolated=rehearsals==Grimoire.Book.Length && cutMask==15 && mage.StudyName==firstStudy &&
            stoppedMidCast && mage.StudyProgress<0 && mage.ConductWeight==0 && game.selected==beforeSelection;
        Debug.Log($"Archive rehearsals passed={isolated}, completed={rehearsals}, all four cuts={cutMask==15}, interrupted={stoppedMidCast}, selected art unchanged={game.selected==beforeSelection}");
        ok&=isolated;
        Destroy(sheet);
        RenderTexture.ReleaseTemporary(target);
        ToggleArchive();
        ResetCourt();
        // Run the game's real controller and solvers over a measured incline
        // and decline. Physics receives the same dt as the locomotion code.
        var ramp=new GameObject("Grade test").AddComponent<BoxCollider>();
        ramp.size=new Vector3(6,.4f,32);
        ramp.center=Vector3.down*.2f;
        var previousTimeStep=Time.captureDeltaTime;
        Time.captureDeltaTime=1f/30;
        foreach(float angle in new[]{-17f,17f})
        {
            yield return null;
            ramp.transform.SetPositionAndRotation(Vector3.up*770,Quaternion.Euler(angle,0,0));
            Vector3 origin=ramp.transform.position;
            float slope=Tan(angle*Deg2Rad);
            walker.enabled=false;
            walker.transform.position=origin+new Vector3(0,.2f+9*slope,-9);
            walker.enabled=true;
            Physics.SyncTransforms();
            walker.Move(Vector3.down*.34f);
            mage.ResetPose();
            yaw=travelYaw=bodyYaw=0;
            float air=0,minY=2,maxY=0,largest=0,distance=0,priorHeight=0,turns=0;
            int lost=0;
            for(int i=0;i<60;i++)
            {
                yield return null;
                var old=walker.transform.position;
                float phase=mage.Phase;
                MoveWizard(TravelDirection(Vector3.forward)*9);
                AdvanceWizard(old,Time.deltaTime,Time.unscaledDeltaTime);
                PositionCamera();
                var at=walker.transform.position;
                float height=mage.HipHeight+at.y-origin.y+slope*at.z;
                air=Max(air,mage.Falling);
                minY=Min(minY,height);maxY=Max(maxY,height);
                if(i>0)largest=Max(largest,Abs(priorHeight-height));
                priorHeight=height;
                if(!walker.isGrounded)lost++;
                turns+=Repeat(mage.Phase-phase,1);
                distance+=at.z-old.z;
            }
            bool passed=distance>13 && turns>3 && air<.5f && minY>.68f && maxY<1.08f && largest<.115f;
            Debug.Log($"Sprint grade {angle} passed={passed}, distance={distance:F2}, strides={turns:F2}, lost contact={lost}, falling={air:F2}, hip over ramp={minY:F3}..{maxY:F3}, fastest step={largest:F3}");
            ok&=passed;

            combat.Reset();
            var start=walker.transform.position;
            int airborne=0;
            for(int i=0;i<20;i++)
            {
                yield return null;
                var old=walker.transform.position;
                combat.Step(Time.deltaTime);
                if(i==0)ok&=combat.Evade(Vector3.forward);
                MoveWizard(combat.Move(Vector3.zero));
                mage.Evade=combat.Dodge;
                AdvanceWizard(old,Time.deltaTime,Time.unscaledDeltaTime);
                PositionCamera();
                if(!walker.isGrounded)airborne++;
            }
            float travel=walker.transform.position.z-start.z;
            bool landed=travel>3.4f && travel<3.9f && airborne<2 && mage.AtRest;
            Debug.Log($"Sprint into dodge on grade {angle} passed={landed}, distance={travel:F2}, lost contact={airborne}, recovered={mage.AtRest}");
            ok&=landed;
        }
        // Leave a ledge at speed. Ground following must let go of a real
        // drop, play the falling pose and then return to a moving stride.
        ramp.transform.rotation=Quaternion.identity;
        var floor=new GameObject("Landing plane").AddComponent<BoxCollider>();
        floor.size=new Vector3(6,.4f,25);
        floor.transform.position=ramp.transform.position+new Vector3(0,-3.2f,24);
        walker.enabled=false;
        walker.transform.position=ramp.transform.position+new Vector3(0,.15f,14.7f);
        walker.enabled=true;
        Physics.SyncTransforms();
        walker.Move(Vector3.down*.34f);
        mage.ResetPose();
        float falling=0,airTime=0;
        for(int i=0;i<52;i++)
        {
            yield return null;
            var old=walker.transform.position;
            MoveWizard(Vector3.forward*9);
            AdvanceWizard(old,Time.deltaTime,Time.unscaledDeltaTime);
            PositionCamera();
            falling=Max(falling,mage.Falling);
            if(!walker.isGrounded)airTime+=Time.deltaTime;
        }
        float descent=ramp.transform.position.y-walker.transform.position.y;
        bool ledge=Abs(descent-3)<.12f && airTime>.51f && walker.isGrounded && falling>.9f && mage.Falling<.1f;
        Debug.Log($"Ledge fall passed={ledge}, drop={descent:F2}, airborne={airTime:F2}s, peak fall blend={falling:F2}, recovery={mage.Falling:F2}");
        ok&=ledge;
        Time.captureDeltaTime=previousTimeStep;
        Destroy(floor.gameObject);
        Destroy(ramp.gameObject);
        ResetCourt();
        Debug.Log($"Wizard check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
