using System.Collections;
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
    readonly Grimoire book=new();
    Tempest tempest;
    Abyss abyss;
    Votive votive;
    Vesper blade;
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
    string SpellLabel=>Grimoire.Book[Selected].name+"    /    "+
        (steering?"Steer with aim, release to end":Charge>=1?"Release to cast":
         Selected==Grimoire.Blade && blade.Busy?$"Cut {blade.Step+1} of 4":Grimoire.Mode(Selected));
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
    float Charge=>gathering>=0?Mathf.Clamp01((Time.unscaledTime-started)*rate/Grimoire.Book[gathering].seconds):
        quick>=2?0:quick>=0?elements.Charge:fire?pyre.Charge:spell.Charge;
    bool testing;
    GUIStyle label;

    void Awake()
    {
        // Unity can remember a window size from a previous run. Resolve
        // the current monitor each time the interactive player starts.
        if(Application.isEditor || Application.isBatchMode)return;
        var args=System.Environment.GetCommandLineArgs();
        if(System.Array.IndexOf(args,"-screen-fullscreen")>=0)return;
        var display=Screen.mainWindowDisplayInfo;
        Screen.SetResolution(display.width,display.height,FullScreenMode.FullScreenWindow);
    }

    void Start()
    {
        testing = System.Array.Exists(System.Environment.GetCommandLineArgs(), s => s == "-veilTest");
        var camera = GetComponent<Camera>();
        camera.GetUniversalAdditionalCameraData().requiresColorTexture=true;
        camera.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
        camera.fieldOfView=61;
        camera.nearClipPlane=.045f;
        camera.farClipPlane=480;
        var cull=new float[32];
        cull[8]=108; cull[9]=108; cull[10]=26;
        camera.layerCullDistances=cull;
        camera.clearFlags=CameraClearFlags.SolidColor;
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
        props=new Breakables{observer=transform};
        new Masonry().Construct(stone,props);
        props.RememberLayout();
        props.buildings.Warmup();
        paving=new Paving(stone);
        monument=Stone.Create(stone);
        var sky=GameObject.CreatePrimitive(PrimitiveType.Cube);
        sky.name="The night watch";
        Destroy(sky.GetComponent<Collider>());
        sky.transform.SetParent(transform,false);
        sky.transform.localScale=Vector3.one*500;
        var skyMat=Starlight.Create();
        skyRenderer=sky.GetComponent<MeshRenderer>();
        skyRenderer.sharedMaterial=skyMat;
        sky.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        walker=new GameObject("Walker").AddComponent<CharacterController>();
        walker.gameObject.layer=2; // Ignore the caster in camera and spell queries.
        walker.gameObject.AddComponent<WalkerContact>();
        walker.height=1.78f;
        walker.radius=.29f;
        walker.center=Vector3.up*.9f;
        walker.stepOffset=.22f;
        fixedStep=Time.fixedDeltaTime;
        maxStep=Time.maximumDeltaTime;
        mage=new Wizard();
        combat=new Combat();
        graves=new GraveBell(props,stone);
        journal=new Watchbook(transform);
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
        ResetCourt();
        if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-grimoireCheck"))
        {
            testing=true;camera.enabled=false;Application.targetFrameRate=24;
            StartCoroutine(GrimoireCheck());
        }
        else if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-spellCheck"))
        {
            testing=true;
            camera.enabled=false;
            Application.targetFrameRate=24;
            StartCoroutine(SpellCheck());
        }
        else if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-physicsCheck"))
        {
            testing=true;
            camera.enabled=false;
            Application.targetFrameRate=24;
            StartCoroutine(PhysicsCheck());
        }
        else if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-resetCheck"))
        {
            testing=true;
            camera.enabled=false;
            Application.targetFrameRate=24;
            StartCoroutine(ResetCheck());
        }
        else if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-motionCheck"))
        {
            testing=true;
            camera.enabled=false;
            Application.targetFrameRate=24;
            StartCoroutine(MotionCheck(camera));
        }
        else if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-packBench"))
        {
            testing=true;
            StartCoroutine(PackBenchmark(camera));
        }
        else if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-veilBench"))
        {
            testing=true;
            StartCoroutine(Benchmark(camera));
        }
        else if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-combatCheck"))
        {
            testing=true;
            camera.enabled=false;
            Application.targetFrameRate=24;
            StartCoroutine(CombatCheck());
        }
        else if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-beastCheck" || s=="-nightCheck"))
        {
            testing=true;
            camera.enabled=false;
            Application.targetFrameRate=24;
            StartCoroutine(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-beastCheck")>=0?BeastCheck():NightCheck());
        }
        else if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-flightCheck"))
        {
            testing=true;
            camera.enabled=false;
            Application.targetFrameRate=24;
            StartCoroutine(FlightCheck());
        }
        else if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-portraitCheck"))
        {
            testing=true;
            camera.enabled=false;
            Application.targetFrameRate=24;
            StartCoroutine(PortraitCheck());
        }
        else if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-artCheck"))
        {
            testing=true;
            camera.enabled=false;
            Application.targetFrameRate=24;
            StartCoroutine(ArtCheck());
        }
        else if(testing)
        {
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-lowImpact"))
            {
                camera.enabled=false;
                Application.targetFrameRate=30;
            }
            StartCoroutine(Check());
        }
        else Cursor.lockState=CursorLockMode.Locked;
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
        var pivot=walker.transform.position+Vector3.up*1.6f;
        transform.rotation=Quaternion.Euler(pitch-recoil,yaw,0);
        Vector3 offset=transform.rotation*new Vector3(1.04f,.12f,-3.24f);
        if(Physics.SphereCast(pivot,.18f,offset.normalized,out var hit,offset.magnitude))
            offset=offset.normalized*Mathf.Max(0,hit.distance-.08f);
        transform.position=pivot+offset;
        mage.Cut=blade.Busy?blade.Step:-1;
        mage.CutProgress=blade.Progress;
        mage.AttackWeight=blade.Weight;
        mage.JoinedCut=blade.Joined;
        mage.Pose(walker.transform.position,bodyYaw,Charge,(Time.unscaledTime-gesture)*releaseRate,
                  offset.sqrMagnitude>.78f*.78f,Charging?Selected:releasedSpell,bodyPitch,transform);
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
        if(!journal.Open)ClearEffects();
        journal.Open=!journal.Open;
        Time.timeScale=journal.Open?0:1;
        if(!journal.Open)PositionCamera();
    }

    void ToggleArchive()
    {
        archive??=new Archive(GetComponent<Camera>(),skyRenderer,mage,props.hunt);
        if(archive.Open)
        {
            archive.Leave();
            Time.timeScale=1;
            PositionCamera();
        }
        else
        {
            ClearEffects();
            archive.Enter();
            Time.timeScale=0;
        }
    }

    // In third person, sample camera yaw when the movement keys change.
    // Orbiting and switching speed leave a held direction alone.
    Vector3 TravelDirection(Vector3 keys)
    {
        if(keys!=heldMove)travelYaw=yaw;
        heldMove=keys;
        return Quaternion.Euler(0,travelYaw,0)*keys.normalized;
    }

    void AdvanceWizard(Vector3 previous,float dt,float turnTime)
    {
        if(Charging || blade.Busy || releasedSpell==Grimoire.Moths && (Time.unscaledTime-gesture)*releaseRate<.27f)
        {
            bodyYaw=Mathf.MoveTowardsAngle(bodyYaw,yaw,turnTime*1350);
            bodyPitch=Mathf.MoveTowardsAngle(bodyPitch,pitch,turnTime*630);
        }
        else if((Time.unscaledTime-gesture)*releaseRate>.32f)
        {
            if(heldMove!=Vector3.zero)bodyYaw=Mathf.MoveTowardsAngle(bodyYaw,travelYaw,turnTime*660);
            bodyPitch=Mathf.MoveTowardsAngle(bodyPitch,0,turnTime*340);
        }
        mage.Advance(walker.transform.position-previous,bodyYaw,dt,walker.isGrounded);
    }

    void Update()
    {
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
        var keys=Keyboard.current;
        var mouse=Mouse.current;
        if(keys==null || mouse==null) return;
        if(book.Open)
        {
            int choice=book.Browse(keys,mouse);
            if(choice>=0)Select(choice);
            if(!book.Open){Time.timeScale=1;PositionCamera();}
            return;
        }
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
            else if(Cursor.lockState==CursorLockMode.Locked)archive.Browse(keys,mouse);
            else if(mouse.leftButton.wasPressedThisFrame)Cursor.lockState=CursorLockMode.Locked;
            return;
        }
        if(keys.escapeKey.wasPressedThisFrame)
        {
            CancelHold();
            Cursor.lockState=CursorLockMode.None;
            if(!Application.isEditor) Application.Quit();
            return;
        }
        if(Cursor.lockState!=CursorLockMode.Locked)
        {
            if(mouse.leftButton.wasPressedThisFrame) Cursor.lockState=CursorLockMode.Locked;
            return;
        }
        if(keys.f8Key.wasPressedThisFrame) {ToggleArchive();return;}
        if(keys.rKey.wasPressedThisFrame){BeginReset();return;}
        if(keys.f9Key.wasPressedThisFrame)combat.Toggle();
        if(keys.f10Key.wasPressedThisFrame)
        {
            elements.Dim=!elements.Dim;
            flashNotice=Time.unscaledTime;
        }
        if(combat.Dead)return;
        if(keys.tabKey.wasPressedThisFrame){ToggleJournal();return;}
        if(keys.gKey.wasPressedThisFrame)
        {
            ClearEffects();book.Show(Selected);Time.timeScale=0;return;
        }
        combat.Step(Time.deltaTime);
        if(keys.f1Key.wasPressedThisFrame) UniversalRenderPipeline.asset.renderScale=.667f;
        if(keys.f2Key.wasPressedThisFrame) UniversalRenderPipeline.asset.renderScale=.8333f;
        if(keys.f3Key.wasPressedThisFrame) UniversalRenderPipeline.asset.renderScale=1;
        if(keys.f4Key.wasPressedThisFrame)
        {
            // The ridge gives a clear view. A second press visits the road
            // between the two towers directly below the disk.
            var here=walker.transform.position;
            bool ridge=Mathf.Abs(here.x+42)<15 && Mathf.Abs(here.z+186)<15;
            if(ridge)Travel(12,-193,200);
            else Travel(-42,-186,200);
            pitch=ridge?-6:-26;
        }
        if(keys.f5Key.wasPressedThisFrame) Travel(0,-17,180);
        if(keys.f6Key.wasPressedThisFrame) Travel(-38,-48,222);
        if(keys.f7Key.wasPressedThisFrame) Travel(0,-281,180);
        var delta=mouse.delta.ReadValue();
        yaw+=delta.x*.105f;
        pitch=Mathf.Clamp(pitch-delta.y*.105f,-89,89);
        var move=new Vector3((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0),0,
            (keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
        var previous=walker.transform.position;
        var course=TravelDirection(move);
        if(keys.spaceKey.wasPressedThisFrame && combat.Evade(course==Vector3.zero?
           Quaternion.Euler(0,yaw,0)*Vector3.back:course))CancelHold();
        walker.SimpleMove(combat.Move(course*(keys.leftShiftKey.isPressed?9f:3.9f)));
        props.hunt.Tick(walker.transform.position,combat);
        props.hunt.Witness.Tick(walker.transform.position,combat,Time.deltaTime);
        graves.Tick(walker.transform.position,combat,Time.deltaTime);
        mage.Evade=combat.Dodge;
        mage.Flinch=combat.Wince;
        AdvanceWizard(previous,Time.deltaTime,Time.unscaledDeltaTime);
        combat.audio.Step(mage.Footfall,walker.transform.position,keys.leftShiftKey.isPressed);
        PositionCamera();
        if(combat.Dead){CancelHold();return;}
        journal.Tick(walker.transform.position);
        if(keys.eKey.wasPressedThisFrame && journal.Collect(combat.audio)){ToggleJournal();return;}
        if(Ready)
        {
            if(!blade.Busy)
            {
                craft.Read(keys);
                Select(Grimoire.Shortcut(keys,Selected,mouse.scroll.y.ReadValue()));
            }
            if(mouse.leftButton.wasPressedThisFrame)BeginCast();
        }
        if(mouse.leftButton.wasReleasedThisFrame)
        {
            ReleaseCast();
        }
    }

    Pyre NewDisc()
    {
        var disc=new Pyre(transform,props,paving,pieces);
        discs.Add(disc);
        return disc;
    }

    void BeginCast()
    {
        if(!Ready) return;
        if(Selected==Grimoire.Blade)
        {
            blade.Press(craft);return;
        }
        if(Selected==Grimoire.Moths)
        {
            if(Time.unscaledTime<nextBrood)return;
            nextBrood=Time.unscaledTime+.7f/craft.Rate;
            InvokeArt(Selected,craft.Strength);return;
        }
        if(quick>=2)
        {
            gathering=Selected;started=Time.unscaledTime;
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

    Ray Aim()
    {
        var ray=new Ray(transform.position,transform.forward);
        Vector3 from=walker.transform.position+Vector3.up*1.6f;
        Vector3 target=Physics.Raycast(ray,out var hit,150)?hit.point:ray.GetPoint(150);
        // Cover between the shoulder and the reticle still blocks the shot.
        var direction=target-from;
        return new Ray(from,direction.sqrMagnitude>.0001f?direction.normalized:transform.forward);
    }

    void Gesture()
    {
        gesture=Time.unscaledTime;
        releasedSpell=Selected;
        releaseRate=craft.Rate;
    }

    // Local effect indices belong to the two renderers. Hotkeys live in Grimoire.
    static int Wind(int i)=>i switch {
        Grimoire.Jet=>0,Grimoire.Shear=>1,Grimoire.Funnel=>2,Grimoire.Wake=>3,Grimoire.Echo=>4,_=>-1};
    static int Depth(int i)=>i switch {
        Grimoire.Hole=>0,Grimoire.Crush=>1,Grimoire.Crown=>2,Grimoire.Reverse=>3,Grimoire.Magma=>4,_=>-1};
    void InvokeArt(int kind,float power)
    {
        Gesture();voices.Strike(kind);
        var ray=Aim();var feet=walker.transform.position;
        if(Wind(kind)>=0)tempest.Cast(Wind(kind),ray,feet,Palm,power);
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
        if(Charge>=1)Gesture();
        if(quick>=0)elements.Release(Aim(),Palm);
        else if(fire) pyre.Release(Aim());
        else spell.Release(Aim());
    }

    void ClearEffects(bool discarding=false)
    {
        mage?.ResetPose();
        elements?.Clear();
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
        if(restoring || book.Open || archive?.Open==true || journal.Open)return;
        props.buildings.Tick();
        props.TrackLanterns();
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
        blade.Tick(Palm,mage.Shaft,craft);
        float speed=1;
        recoil=elements.Kick+tempest.Kick+abyss.Kick+votive.Kick+blade.Kick;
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
    }
    void OnDisable() => ClearEffects();
    void OnApplicationFocus(bool focused)
    {
        if(!focused && !testing && spell!=null)CancelHold();
    }
    void CancelHold()
    {
        gathering=-1;steering=false;blade.Clear();
        if(elements.Charging)elements.Cancel();
        if(spell.Charging)spell.CancelHold();
        if(pyre.Charging)pyre.Clear();
    }

    void OnGUI()
    {
        float s=Mathf.Max(.8f, Screen.height/900f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float w=Screen.width/s, h=Screen.height/s;
        if(journal.Open){journal.Draw(w,h);return;}
        if(archive?.Open==true) {archive.Draw(w,h);return;}
        if(book.Open){book.Draw(w,h);return;}
        GUI.color=Selected==Grimoire.Moths && Time.unscaledTime<nextBrood ? new Color(.47f,.4f,.35f) : new Color(1,.94f,.83f);
        void Line(float x,float y,float width,float height) =>
            GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
        Line(w/2-12,h/2-1,8,2); Line(w/2+4,h/2-1,8,2);
        Line(w/2-1,h/2-1,2,2);
        label??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter};
        if(combat.Dead)
        {
            GUI.color=new Color(.072f,.01f,.012f,.59f);
            Line(0,0,w,h);
            GUI.color=new Color(.95f,.81f,.62f);
            label.fontSize=46;
            GUI.Label(new Rect(0,h*.44f,w,64),"Aurel has fallen",label);
            label.fontSize=18;
            GUI.Label(new Rect(0,h*.44f+72,w,35),"R    Return to the courtyard",label);
            return;
        }
        if(combat.Wince>0)
        {
            GUI.color=new Color(.69f,.035f,.01f,combat.Wince*.16f);
            Line(0,0,w,h);
        }
        GUI.color=new Color(.01f,.02f,.04f,.72f);
        Line(24,24,222,86);
        GUI.color=new Color(.96f,.86f,.69f);
        label.fontSize=15;
        GUI.Label(new Rect(24,26,222,25),combat.Sandbox?"Free casting    /    F9 Combat":"Aurel     /     "+combat.Health+" HP     /     F9 Free",label);
        GUI.color=new Color(.34f,.14f,.13f);
        Line(39,56,192,6);
        GUI.color=new Color(.92f,.35f,.21f);
        Line(39,56,1.92f*combat.Health,6);
        GUI.color=new Color(.47f,.83f,.88f);
        Line(39,71,192*combat.DodgeReady,3);
        GUI.color=new Color(.8f,.86f,.94f);
        label.fontSize=13;
        GUI.Label(new Rect(24,78,222,24),$"Power {craft.Power}%  - +     Cast {craft.Speed}%  [ ]",label);
        label.fontSize=15;
        var objective=graves.Objective(walker.transform.position);
        if(objective!=null)
        {
            GUI.color=new Color(.01f,.02f,.04f,.74f);
            Line(w-365,24,341,63);
            GUI.color=new Color(.95f,.78f,.52f);
            GUI.Label(new Rect(w-365,29,341,24),"T H E    W E S T E R N    G R A V E S",label);
            GUI.color=new Color(.95f,.9f,.81f);
            GUI.Label(new Rect(w-365,53,341,27),objective,label);
        }
        if(Time.unscaledTime-flashNotice<2.4f)
        {
            GUI.color=new Color(.95f,.88f,.73f);
            GUI.Label(new Rect(24,115,222,26),elements.Dim?"Reduced lightning flashes":"Full lightning flashes",label);
        }
        var watcher=props.hunt.Witness;
        if(watcher.Exposure>0)
        {
            GUI.color=new Color(.048f,.025f,.072f,.88f);
            Line(w/2-155,h*.74f,310,38);
            GUI.color=new Color(1,.74f,.39f);
            GUI.Label(new Rect(w/2-155,h*.74f,310,32),watcher.Seen?"The Witness   /   Break its sight":"The gaze recedes",label);
            Line(w/2-155,h*.74f+34,310*watcher.Exposure,4);
        }
        if(combat.Threat is {Alive:true} enemy && enemy.windup>0)
        {
            GUI.color=new Color(.06f,.02f,.014f,.85f);
            Line(w/2-142,h*.66f,284,36);
            GUI.color=new Color(1,.76f,.47f);
            GUI.Label(new Rect(w/2-142,h*.66f,284,32),enemy.data.Title+"   /   "+combat.Warning,label);
            Line(w/2-142,h*.66f+33,284*enemy.tell,3);
        }
        GUI.color=new Color(.01f,.02f,.04f,.64f);
        Line(w/2-394,h-82,788,64);
        GUI.color=new Color(.94f,.82f,.62f);
        if(Charging) Line(w/2-Charge*120,h-52,Charge*240,2);
        if(journal.Prompt!=null)
            GUI.Label(new Rect(0,h-124,w,32),"E    Collect    /    "+journal.Prompt,label);
        else if(transform.position.z>-8 && Time.time<15)
            GUI.Label(new Rect(0,h-113,w,28),"The Marches   /   Exit through the south gate behind you",label);
        label.fontSize=17;
        GUI.Label(new Rect(0,h-80,w,30),SpellLabel,label);
        label.fontSize=14;
        props.hunt.Readout(w,h,label);
        GUI.color=new Color(.89f,.88f,.81f);
        GUI.Label(new Rect(0,h-52,w,30),"G  Spells    |    Wheel  Cycle    |    Q  Blade    |    Shift  Run    |    Space  Dodge    |    R  Reset    |    Tab  Journal    |    F8  Archive",label);
    }
}
