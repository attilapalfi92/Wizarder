using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public sealed partial class Courtyard : MonoBehaviour
{
    readonly List<Stone> pieces = new();
    Breakables props;
    Paving paving;
    Stone monument;
    bool restoring;
    Material stone;
    CharacterController walker;
    Veil veil;
    float yaw,pitch; // View angles, independent of the wizard in third person.
    float bodyYaw,bodyPitch,travelYaw;
    Vector3 heldMove;
    readonly Spellcraft craft=new();
    Cleave spell;
    Pyre pyre;
    bool fire;
    Elements elements;
    Tempest tempest;
    Abyss abyss;
    Votive votive;
    Vesper blade;
    BattleSpells battle;
    SpellVoices voices;
    int gathering=-1;
    bool steering;
    float started,rate,strength,nextBrood;
    float releaseRate=1;
    int quick=-1;
    void Select(int index)
    {
        quick=index-2;
        fire=index==1;
    }
    int Selected=>quick>=0?quick+2:fire?1:0;
    Vector3 Palm=>mage.Hand;
    Wizard mage;
    Combat combat;
    GraveBell graves;
    Watchbook journal;
    Archive archive;
    Renderer skyRenderer;
    readonly List<Pyre> discs=new();
    readonly List<Cleave> waves=new();
    readonly List<Veil> veils=new();
    float fixedStep,maxStep,gesture=-10;
    int releasedSpell;
    float recoil,flashNotice=-10;
    bool Charging=>gathering>=0 || elements.Charging || pyre.Charging || spell.Charging;
    bool Ready=>!Charging;
    float Charge=>gathering>=0?Mathf.Clamp01((SpellClock.Now-started)*rate/Grimoire.Book[gathering].seconds):
        quick>=2?0:quick>=0?elements.Charge:fire?pyre.Charge:spell.Charge;
    bool testing;

    void Awake()
    {
        SpellClock.Reset();
        // Unity can remember a window size from a previous run. Resolve
        // the current monitor each time the interactive player starts.
        if(Application.isEditor || Application.isBatchMode)return;
        var args=System.Environment.GetCommandLineArgs();
        if(System.Array.IndexOf(args,"-screen-fullscreen")>=0)return;
        var display=Screen.mainWindowDisplayInfo;
        Screen.SetResolution(display.width,display.height,FullScreenMode.FullScreenWindow);
    }

    System.Collections.IEnumerator Start()
    {
        var args=System.Environment.GetCommandLineArgs();
        bool show=!Application.isBatchMode;
        double began=Time.realtimeSinceStartupAsDouble;
        var camera = GetComponent<Camera>();
        camera.GetUniversalAdditionalCameraData().requiresColorTexture=true;
        camera.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
        camera.fieldOfView=61;
        camera.nearClipPlane=.045f;
        camera.farClipPlane=2450;
        var cull=new float[32];
        cull[8]=108; cull[9]=108; cull[10]=26;
        cull[14]=235; cull[15]=620; cull[16]=52;
        camera.layerCullDistances=cull;
        camera.clearFlags=CameraClearFlags.SolidColor;
        int previousMask=camera.cullingMask;
        var sky=GameObject.CreatePrimitive(PrimitiveType.Cube);
        sky.name="The night watch";
        // Placement probes can run before the first end-of-frame cleanup
        // during batch loading. The sky must never take part in physics.
        var skyCollider=sky.GetComponent<Collider>();
        skyCollider.enabled=false;
        Destroy(skyCollider);
        sky.transform.SetParent(transform,false);
        sky.transform.localScale=Vector3.one*500;
        skyRenderer=sky.GetComponent<MeshRenderer>();
        skyRenderer.sharedMaterial=Starlight.Create();
        skyRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        if(show)
        {
            // Only the real night sky is visible while the land is built.
            // There is no timed splash or input prompt between here and play.
            sky.layer=31;camera.cullingMask=1<<31;
            transform.SetPositionAndRotation(new(0,60,-186),Quaternion.Euler(-16,200,0));
            Time.timeScale=0;
            Loading("The northern sky",0);
            yield return null;
        }
        stone=new Material(Resources.Load<Shader>("Close"));
        void Surface(string slot,string id)
        {
            foreach(string map in new[]{"diff","nor_gl","arm"})
                Shader.SetGlobalTexture("_"+slot+"_"+map, Resources.Load<Texture2D>($"Stonework/{id}_{map}_2k"));
        }
        Surface("Road","cobblestone_pavement");
        Surface("Wall","medieval_blocks_02");
        Surface("Rock","dark_rock");
        var moon=FindAnyObjectByType<Light>();
        moon.transform.rotation=Quaternion.LookRotation(new Vector3(-.38f,-.77f,-1));
        moon.shadows=LightShadows.Soft;
        moon.shadowBias=.3f;
        moon.shadowNormalBias=.45f;
        // The creatures and height fields each take several seconds. The
        // regions yield more often to keep the loading view responsive.
        if(show){Loading("The hunt",.04f);yield return null;}
        props=new Breakables{observer=transform};
        int groups=0;
        foreach(var band in props.hunt.Gather())
        {
            if(!show)continue;
            Loading(band,.06f+.049f*Mathf.Min(4,groups++));
            yield return null;
        }
        if(show){Loading("High Court of Orra",.3f);yield return null;}
        int regions=0;
        foreach(var region in new Masonry().Construct(stone,props))
        {
            if(!show)continue;
            float built=regions switch {0=>.34f,1=>.38f,_=>Mathf.Min(.77f,.51f+(regions-2)*.0063f)};
            Loading(region,built);
            regions++;
            yield return null;
            if(region=="The low roads" && System.Array.IndexOf(args,"-interfaceCheck")>=0)
            {
                yield return new WaitForEndOfFrame();
                CaptureInterface("Opening");
            }
        }
        if(show){Loading("The old stonework",.78f);yield return null;}
        props.RememberLayout();
        props.buildings.Warmup();
        paving=new Paving(stone);
        monument=Stone.Create(stone);
        walker=new GameObject("Walker").AddComponent<CharacterController>();
        walker.gameObject.layer=2; // Ignore the caster in camera and spell queries.
        walker.gameObject.AddComponent<WalkerContact>();
        walker.height=1.78f;
        walker.radius=.29f;
        walker.center=Vector3.up*.9f;
        walker.stepOffset=.22f;
        fixedStep=Time.fixedDeltaTime;
        maxStep=Time.maximumDeltaTime;
        if(show){Loading("Aurel",.8f);yield return null;}
        mage=new Wizard();
        combat=new Combat();
        if(show){Loading("The Grimoire",.86f);yield return null;}
        props.reactions=new Reactions(transform,props.hunt,combat.audio){world=props};
        props.paving=paving;
        props.monuments=pieces;
        battle=new BattleSpells(transform,props,paving,pieces,combat.audio);
        graves=new GraveBell(props,stone);
        journal=new Watchbook(transform,props);
        elements=new Elements(transform,props);
        voices=new SpellVoices(transform);
        tempest=new Tempest(transform,props,combat.audio);
        abyss=new Abyss(transform,props,combat.audio);
        abyss.Bind(paving,pieces);
        votive=new Votive(transform,props,combat.audio);
        blade=new Vesper(transform,props,pieces,combat.audio,voices);
        for(int i=0;i<3;i++)
        {
            var fx=new Veil(transform,props,i==0);
            veils.Add(fx);
            waves.Add(new Cleave(props,paving,pieces,fx,transform));
        }
        spell=waves[0]; veil=veils[0];
        pyre=NewDisc();
        if(show)
        {
            Loading("The map",.88f);
            yield return null;
            chart=MakeChart();
            Loading("The road south",.94f);
            yield return null;
            camera.cullingMask=previousMask;sky.layer=0;
            Loading(null,1);
        }
        ResetCourt();
        Debug.Log($"World assembled in {Time.realtimeSinceStartupAsDouble-began:F2} s");
        if(RunPlayerCheck(camera,args))yield break;
        playtest=System.Array.IndexOf(args,"-playtest")>=0;
        StartJourney(playtest?TestSlot("interactive"):System.IO.Path.Combine(Application.persistentDataPath,"Journeys"),
            System.Array.IndexOf(args,"-practice")>=0);
        if(System.Array.IndexOf(args,"-developer")>=0)EnterYard();
    }

    // Bootstrap and fixed-step fixtures need an immediate world. A player
    // reset crosses a frame boundary so Unity can retire destroyed bodies
    // and their native meshes before we reactivate the original colliders.
    void ResetCourt()
    {
        ClearCourt();
        RestoreCourt();
    }

    void BeginReset()
    {
        if(restoring)return;
        Debug.Log($"Court reset requested at frame {Time.frameCount}, blocks={props.buildings.ReleasedBlocks}, stones={pieces.Count}, kills={props.hunt.Kills}");
        ClearCourt();
        restoring=true;
        Time.timeScale=0;
        Debug.Log("Court reset cleared effects and debris");
    }

    void ClearCourt()
    {
        walker.enabled=false;
        ClearEffects(discarding:true);
        Marches.ApplyCraters(true);
        props.ClearDebris();
        paving.ClearRubble();
        foreach(var part in pieces) if(part!=monument)part.Remove();
        pieces.Clear();
    }

    void RestoreCourt()
    {
        props.Restore();
        journal.Reset();
        graves.Reset();combat.Reset();mage.Evade=mage.Flinch=0;
        paving.Restore();
        if(!monument.obj.activeSelf)monument.obj.SetActive(true);
        pieces.Add(monument);
        walker.transform.position=new Vector3(0,.02f,-6.35f);
        walker.enabled=true;
        yaw=travelYaw=bodyYaw=bodyPitch=0; pitch=-3.6f;
        Physics.SyncTransforms();
        journal.Tick(walker.transform.position);
        LookAtTarget(new Vector3(0,2,0));
        RestoreJourney();
    }

    void Travel(float x,float z,float facing)
    {
        ClearEffects();
        walker.enabled=false;
        walker.transform.position=new(x,Marches.Height(x,z)+.15f,z);
        walker.enabled=true;
        yaw=travelYaw=bodyYaw=facing; pitch=bodyPitch=0;
        props.hunt.Tick(walker.transform.position);
        Physics.SyncTransforms();
        PositionCamera();
    }

    void PositionCamera()
    {
        Marches.GroundView(walker.transform.position);
        var pivot=walker.transform.position+Vector3.up*1.6f;
        transform.rotation=Quaternion.Euler(pitch-recoil,yaw,0);
        Vector3 offset=transform.rotation*new Vector3(1.04f,.12f,-3.24f);
        if(Physics.SphereCast(pivot,.18f,offset.normalized,out var hit,offset.magnitude))
            offset=offset.normalized*Mathf.Max(0,hit.distance-.08f);
        // The reticle follows a parallel line beside the diagonal camera
        // boom. A post behind the caster can obstruct only that line. Stay
        // on the already clear boom and move in front of each obstruction.
        Vector3 forward=transform.forward;
        for(int i=0;i<4;i++)
        {
            float toShoulder=-Vector3.Dot(offset,forward);
            if(toShoulder<.01f || !Physics.Raycast(pivot+offset,forward,out var rear,toShoulder,
                Physics.DefaultRaycastLayers & ~(1<<12),QueryTriggerInteraction.Ignore))break;
            offset*=Mathf.Max(0,(toShoulder-rear.distance-.22f)/toShoulder);
        }
        transform.position=pivot+offset;
        mage.Cut=blade.Busy?blade.Step:-1;
        mage.CutProgress=blade.Progress;
        mage.AttackWeight=blade.Weight;
        mage.JoinedCut=blade.Joined;
        mage.Pose(walker.transform.position,bodyYaw,Charge,(SpellClock.Now-gesture)*releaseRate,
                  offset.sqrMagnitude>.78f*.78f,Charging?Selected:releasedSpell,bodyPitch,transform,releasedSpell);
    }

    // Converge the offset shoulder camera on a world point at spawn and in scene checks.
    void LookAtTarget(Vector3 target)
    {
        for(int i=0;i<4;i++)
        {
            PositionCamera();
            var delta=target-transform.position;
            if(delta.sqrMagnitude<.01f) break;
            var angles=Quaternion.LookRotation(delta).eulerAngles;
            yaw=angles.y;
            pitch=Mathf.Clamp(Mathf.DeltaAngle(0,angles.x)+recoil,-89,89);
        }
        PositionCamera();
    }

    void ToggleJournal()
    {
        if(!journal.Open)CancelHold();
        journal.Open=!journal.Open;
        if(journal.Open)SpellClock.Pause();else SpellClock.Resume();
        Time.timeScale=journal.Open?0:1;
        if(!journal.Open)PositionCamera();
    }

    void ToggleArchive()
    {
        archive??=new Archive(GetComponent<Camera>(),skyRenderer,mage,props.hunt);
        if(archive.Open)
        {
            if(motionStudy!=null)CloseMotionStudy();
            if(yardStudy && archive.ObjectOpen)ReviewAt(2,archive.ObjectIndex);
            if(yardStudy && archive.CreatureIndex>=0)ReviewAt(1,archive.CreatureIndex);
            archive.Leave();
            Time.timeScale=1;
            PositionCamera();
            if(yardStudy){yardStudy=false;SetPanel(Overlay.Review);}
        }
        else
        {
            ClearEffects();
            archive.Enter();
            Time.timeScale=0;
        }
    }

    // Preserve the original free orbit by default. Mouse steering updates
    // a held course every frame, leaving committed dodges independent.
    Vector3 TravelDirection(Vector3 keys)
    {
        if(game.followView || keys!=heldMove)travelYaw=yaw;
        heldMove=keys;
        return Quaternion.Euler(0,travelYaw,0)*keys.normalized;
    }

    void AdvanceWizard(Vector3 previous,float dt,float turnTime)
    {
        if(Charging || blade.Busy || releasedSpell==Grimoire.Moths && (SpellClock.Now-gesture)*releaseRate<.27f)
        {
            bodyYaw=Mathf.MoveTowardsAngle(bodyYaw,yaw,turnTime*1350);
            bodyPitch=Mathf.MoveTowardsAngle(bodyPitch,pitch,turnTime*630);
        }
        else if((SpellClock.Now-gesture)*releaseRate>.32f)
        {
            if(heldMove!=Vector3.zero)bodyYaw=Mathf.MoveTowardsAngle(bodyYaw,travelYaw,turnTime*660);
            bodyPitch=Mathf.MoveTowardsAngle(bodyPitch,0,turnTime*340);
        }
        mage.Dash(combat.DodgePhase,combat.DashDirection);
        mage.Advance(walker.transform.position-previous,bodyYaw,dt,walker.isGrounded);
    }

    void Update()
    {
        if(loading!=null)return;
        if(restoring)
        {
            try
            {
                RestoreCourt();
                Debug.Log($"Court reset restored at frame {Time.frameCount}");
            }
            finally
            {
                restoring=false;
                Time.timeScale=1;
            }
            return;
        }
        if(testing) return;
        HandleInput(Keyboard.current,Mouse.current);
    }
    void HandleInput(Keyboard keys,Mouse mouse)
    {
        if(keys==null || mouse==null) return;
        if(playtest && keys.ctrlKey.isPressed && keys.f12Key.wasPressedThisFrame)
        {
            testing=true;
            StartCoroutine(InterfaceCheck());
            return;
        }
        if(Paused){ReadPanel(keys,mouse);return;}
        if(journal.Open)
        {
            if(keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame)ToggleJournal();
            else if(keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame)journal.Turn(-1);
            else if(keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame)journal.Turn(1);
            return;
        }
        if(archive?.Open==true)
        {
            if(keys.escapeKey.wasPressedThisFrame || keys.f8Key.wasPressedThisFrame)ToggleArchive();
            else if(motionStudy!=null)
            {
                if(!motionStudy.Input(keys,mouse,Point(mouse)-PageOffset))ToggleArchive();
            }
            else if(testing || Cursor.lockState==CursorLockMode.Locked)archive.Browse(keys,mouse);
            else if(mouse.leftButton.wasPressedThisFrame)Cursor.lockState=CursorLockMode.Locked;
            return;
        }
        if(keys.escapeKey.wasPressedThisFrame)
        {
            if(wheel.Held)wheel.Close();
            else SetPanel(Overlay.Menu);
            return;
        }
        if(!testing && Cursor.lockState!=CursorLockMode.Locked)
        {
            if(mouse.leftButton.wasPressedThisFrame) Cursor.lockState=CursorLockMode.Locked;
            return;
        }
        if(YardControls(keys))return;
        if(!combat.Dead && keys.f8Key.wasPressedThisFrame) {ToggleArchive();return;}
        if(keys.f9Key.wasPressedThisFrame){ChangeMode();return;}
        if(game.practice && keys.f11Key.wasPressedThisFrame)combat.Toggle();
        if(keys.rKey.wasPressedThisFrame && (game.practice || combat.Dead))
        {
            BeginReset();return;
        }
        returnHeld=!game.practice && keys.rKey.isPressed?returnHeld+Time.unscaledDeltaTime:0;
        if(returnHeld>=1.2f){Rest(game.camp);return;}
        if(keys.f10Key.wasPressedThisFrame)Lightning();
        if(combat.Dead)return;
        if(!game.practice && keys.xKey.wasPressedThisFrame){BeginMeditation();return;}
        if(keys.tKey.wasPressedThisFrame)Steering();
        if(keys.tabKey.wasPressedThisFrame){ToggleJournal();return;}
        if(keys.gKey.wasPressedThisFrame){SetPanel(Overlay.Studies);return;}
        if(!game.practice && keys.mKey.wasPressedThisFrame){SetPanel(Overlay.Chart);return;}
        if(!game.practice && keys.lKey.wasPressedThisFrame){OpenFieldPlan();return;}
        if(keys.f1Key.wasPressedThisFrame) UniversalRenderPipeline.asset.renderScale=.667f;
        combat.Step(Time.deltaTime);
        if(keys.f2Key.wasPressedThisFrame) UniversalRenderPipeline.asset.renderScale=.8333f;
        if(keys.f3Key.wasPressedThisFrame) UniversalRenderPipeline.asset.renderScale=1;
        if(game.practice && !Reviewing && keys.f4Key.wasPressedThisFrame)
        {
            // The ridge gives a clear view. A second press visits the road
            // between the two towers directly below the disk.
            var here=walker.transform.position;
            bool ridge=Mathf.Abs(here.x+42)<15 && Mathf.Abs(here.z+186)<15;
            if(ridge)Travel(12,-193,200);
            else Travel(-42,-186,200);
            pitch=ridge?-6:-26;
        }
        if(game.practice && !Reviewing && keys.f5Key.wasPressedThisFrame) Travel(0,-17,180);
        if(game.practice && !Reviewing && keys.f6Key.wasPressedThisFrame) Travel(-38,-48,222);
        if(game.practice && !Reviewing && keys.f7Key.wasPressedThisFrame) Travel(0,-281,180);
        var delta=mouse.delta.ReadValue();
        if(ReadSelection(keys,mouse,delta))delta=Vector2.zero;
        yaw+=delta.x*.105f;
        pitch=Mathf.Clamp(pitch-delta.y*.105f,-89,89);
        var move=new Vector3((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0),0,
            (keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
        var previous=walker.transform.position;
        var course=TravelDirection(move);
        if(keys.spaceKey.wasPressedThisFrame && combat.Evade(course==Vector3.zero?
           Quaternion.Euler(0,yaw,0)*Vector3.back:course))CancelHold();
        using(FieldAllocations.In(FieldAllocations.Area.Movement))
            MoveWizard(combat.Move(course*(keys.leftShiftKey.isPressed?9f:3.9f)));
        if(Reviewing && (Player.y< -4 || AbsOutsideYard())){YardArrival();return;}
        using(FieldAllocations.In(FieldAllocations.Area.Hunt))
        {
            props.hunt.Tick(walker.transform.position,combat);
            props.hunt.Witness.Tick(walker.transform.position,combat,Time.deltaTime);
            graves.Tick(walker.transform.position,combat,Time.deltaTime);
        }
        mage.Evade=combat.Dodge;
        mage.Flinch=combat.Wince;
        using(FieldAllocations.In(FieldAllocations.Area.Motion))
        {
            AdvanceWizard(previous,Time.deltaTime,Time.unscaledDeltaTime);
            PositionCamera();
            combat.audio.Step(mage.Footfall,walker.transform.position,keys.leftShiftKey.isPressed,mage.FootContact);
        }
        if(combat.Dead){CancelHold();Died();return;}
        using(FieldAllocations.In(FieldAllocations.Area.Field))
        {
            journal.Tick(walker.transform.position);
            FieldTick();
        }
        if(restoring)return;
        if(keys.eKey.wasPressedThisFrame)
        {
            Interact();
            if(journal.Open || Paused || restoring)return;
        }
        if(game.practice && Ready && !blade.Busy)craft.Read(keys);
        var left=mouse.leftButton;
        using(FieldAllocations.In(FieldAllocations.Area.Controls))
            CastInput(left.wasPressedThisFrame && !wheel.Visible,left.isPressed,left.wasReleasedThisFrame);
    }

    Pyre NewDisc()
    {
        var disc=new Pyre(transform,props,paving,pieces);
        discs.Add(disc);
        return disc;
    }

    const float BroodDelay=.7f;
    void BeginCast()
    {
        if(!Ready) return;
        if(Selected==Grimoire.Blade)
        {
            using var swing=FieldAllocations.Cast(Selected);
            blade.Press(craft);LightSignal(Selected);return;
        }
        if(Selected==Grimoire.Moths)
        {
            if(SpellClock.Now<nextBrood)return;
            nextBrood=SpellClock.Now+BroodDelay/craft.Rate;
            InvokeArt(Selected,craft.Strength);return;
        }
        if(quick>=2)
        {
            gathering=Selected;started=SpellClock.Now;
            strength=craft.Strength;rate=craft.Rate;return;
        }
        if(quick>=0) {elements.Begin(quick,craft.Strength,craft.Rate);return;}
        if(fire)
        {
            pyre=discs.Find(d=>d.Ready && d.SinceImpact>1.8f)??NewDisc();
            pyre.Begin(craft.Strength,craft.Rate);
        }
        else
        {
            int index=0;
            for(int i=1;i<waves.Count;i++)if(waves[i].Age>waves[index].Age)index=i;
            spell=waves[index]; veil=veils[index];
            spell.Begin(craft.Strength,craft.Rate);
        }
    }

    Ray Sightline(Vector3 from)
    {
        var ray=new Ray(transform.position,transform.forward);
        // A body can cross the camera between positioning and release.
        // Acquire targets ahead of the caster, even for a high or low aim.
        float behind=Mathf.Max(0,Vector3.Dot(from-ray.origin,ray.direction));
        ray.origin=ray.GetPoint(behind);
        return ray;
    }
    Ray Aim()
    {
        Vector3 from=walker.transform.position+Vector3.up*1.6f;
        var ray=Sightline(from);
        Vector3 target=Physics.Raycast(ray,out var hit,150,Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore)?hit.point:ray.GetPoint(150);
        // Cover between the shoulder and the reticle still blocks the shot.
        var direction=target-from;
        return new Ray(from,direction.sqrMagnitude>.0001f?direction.normalized:transform.forward);
    }

    void Gesture()
    {
        gesture=SpellClock.Now;
        releasedSpell=Selected;
        mage.Release(releasedSpell);
        LightSignal(releasedSpell);
        releaseRate=craft.Rate;
    }

    // Local effect indices belong to the two renderers. Hotkeys live in Grimoire.
    static int Wind(int i)=>i switch {
        Grimoire.Jet=>0,Grimoire.Shear=>1,Grimoire.Funnel=>2,Grimoire.Wake=>3,Grimoire.Echo=>4,_=>-1};
    static int Depth(int i)=>i switch {
        Grimoire.Hole=>0,Grimoire.Crush=>1,Grimoire.Crown=>2,Grimoire.Reverse=>3,Grimoire.Magma=>4,_=>-1};
    void InvokeArt(int kind,float power)
    {
        using var cast=FieldAllocations.Cast(kind);
        Gesture();voices.Strike(kind);
        var ray=Aim();var feet=walker.transform.position;
        if(kind>=Grimoire.Lance)battle.Cast(kind,ray,Palm,power);
        else if(Wind(kind)>=0)tempest.Cast(Wind(kind),ray,feet,Palm,power);
        else if(Depth(kind)>=0)abyss.Cast(Depth(kind),ray,feet,Palm,power);
        else votive.Cast(kind,ray,feet,Palm,power);
    }
    void ReleaseCast()
    {
        if(!Charging) return;
        if(gathering>=0)
        {
            if(Charge>=1 && gathering!=Grimoire.Funnel)InvokeArt(gathering,strength);
            gathering=-1;steering=false;return;
        }
        using var cast=Charge>=1?FieldAllocations.Cast(Selected):default;
        if(Charge>=1)Gesture();
        if(quick>=0)elements.Release(Aim(),Palm);
        else if(fire) pyre.Release(Aim());
        else spell.Release(Aim());
    }

    void ClearEffects(bool discarding=false)
    {
        FlushControls();
        mage?.ResetPose();
        elements?.Clear();
        battle?.Clear();
        props?.reactions?.Clear();
        gathering=-1;steering=false;nextBrood=0;
        abyss?.Clear();tempest?.Clear();votive?.Clear();blade?.Clear();voices?.Clear();
        foreach(var wave in waves) wave.Clear(discarding);
        foreach(var disc in discs) disc.Clear();
        Shader.SetGlobalVector("_Bonfire",Vector4.zero);
        Shader.SetGlobalVector("_Ember",Vector4.zero);
        recoil=0; gesture=-10; heldMove=Vector3.zero;
        Time.timeScale=1;
        if(fixedStep>0){Time.fixedDeltaTime=fixedStep;Time.maximumDeltaTime=maxStep;}
    }

    void LateUpdate()
    {
        if(loading!=null || restoring || Paused || archive?.Open==true || journal.Open || playing && combat.Dead)return;
        using var late=FieldAllocations.In(FieldAllocations.Area.Late);
        using(FieldAllocations.In(FieldAllocations.Area.Buildings))
        {
            props.buildings.Tick();
            props.TrackLanterns();
            var flock=Reviewing?Rookery.StudyCouriers:Rookery.Couriers;
            if(flock)flock.Step(Time.deltaTime,Player,combat.audio);
        }
        using var visuals=FieldAllocations.In(FieldAllocations.Area.Visuals);
        elements.Tick(Palm);
        if(gathering==Grimoire.Funnel && !steering && Charge>=1)
        {
            steering=true;
            InvokeArt(gathering,strength);
        }
        var ray=gathering>=0?Aim():new Ray(transform.position,transform.forward);
        var feet=walker.transform.position;
        voices.Fade(gathering,Charge);
        tempest.Tick(Wind(gathering),Charge,ray,feet,Palm);
        abyss.Tick(Depth(gathering),Charge,ray,feet,Palm);
        votive.Tick(gathering,Charge,ray,feet,Palm);
        using(FieldAllocations.In(FieldAllocations.Area.Battle))
            battle.Tick(gathering,Charge,ray,Palm);
        blade.Tick(Palm,mage.Shaft,craft);
        float speed=1;
        recoil=elements.Kick+tempest.Kick+abyss.Kick+votive.Kick+blade.Kick+battle.Kick;
        for(int i=0;i<waves.Count;i++)
        {
            veils[i].Dominant=waves[i]==spell;
            waves[i].Tick();
            speed=Mathf.Min(speed,waves[i].Dilation);
            recoil+=waves[i].Kick;
        }
        Time.timeScale=speed;
        Time.fixedDeltaTime=fixedStep*speed;
        // Bound catch-up after a slow frame while a tower is breaking apart.
        // Fracture also scales the fixed step during its brief time dilation.
        Time.maximumDeltaTime=props.buildings.CollapseActive?3*Time.fixedDeltaTime:maxStep;
        Vector4 light=Vector4.zero,ring=Vector4.zero;
        foreach(var disc in discs)
        {
            disc.Tick(disc.Charging?Aim():null);
            recoil+=disc.Kick;
            if(disc.Glow.w>light.w) light=disc.Glow;
            if(disc.RingLight.w>ring.w)ring=disc.RingLight;
        }
        Shader.SetGlobalVector("_Ember",light);
        Shader.SetGlobalVector("_Bonfire",ring);
        using(FieldAllocations.In(FieldAllocations.Area.Reactions))
            props.reactions.Tick();
        using(FieldAllocations.In(FieldAllocations.Area.Terrain))
            Marches.ApplyCraters();
    }
    void OnDisable()
    {
        StopSearch();
        SpellClock.Resume();
        ClearEffects();
    }
    void OnApplicationFocus(bool focused)
    {
        if(!focused && !testing && spell!=null)
        {
            CancelHold();
            if(playing && !Paused && !journal.Open && archive?.Open!=true)SetPanel(Overlay.Menu);
            if(dirty)SaveNow();
        }
    }
    void CancelHold()
    {
        FlushControls();
        gathering=-1;steering=false;blade.Clear();
        if(elements.Charging)elements.Cancel();
        if(spell.Charging)spell.CancelHold();
        if(pyre.Charging)pyre.Clear();
    }

    void OnGUI()
    {
        if(restoring || Event.current.type!=EventType.Repaint || !playing && loading==null)return;
        float scale=UIScale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Width,h=Height;
        if(loading!=null){DrawOpening(w,h);return;}
        if(journal.Open){journal.Draw(w,h);return;}
        if(motionStudy!=null)
        {
            GUI.matrix*=Matrix4x4.Translate(PageOffset);
            ui??=new InkUI();
            motionStudy.Draw(ui);
            return;
        }
        if(archive?.Open==true){archive.Draw(w,h);return;}
        using(Paused?default:FieldAllocations.In(FieldAllocations.Area.Hud))
            DrawInterface(w,h);
        if(testing)painted++;
    }
}
