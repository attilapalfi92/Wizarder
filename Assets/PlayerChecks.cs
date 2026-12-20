using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// A single entry point for the standalone player's throwaway test sessions.
// Keep command-line switches and rendering budgets out of the gameplay loop.
public sealed partial class Courtyard
{
    // Measure real presentations with the live HUD. Readbacks and menu
    // screens are excluded. Keep the same sample method for both fights.
    sealed class FieldFrames
    {
        readonly System.Collections.Generic.List<float> times=new(4096);
        readonly System.Collections.Generic.List<(float ms,float when,int frame,int collections,
            Vector3 at,int releases,int kills,int spell,float field,float camera)> stalls=new(48);
        readonly Courtyard world;
        int lastCollection;
        // One interval runs from the end of the previous step through the
        // next player input. Capture the intervening frame's camera work
        // on the main thread. Pacing, GPU and driver waits may overlap it.
        double cameraBegan;
        FieldAllocations.Scope cameraAllocations;
        float cameraMs,stepMs;
        readonly System.Collections.Generic.List<float> fieldTimes=new(4096),cameraTimes=new(4096);
        void CameraStarts(ScriptableRenderContext context,Camera camera)
        {
            if(camera.transform!=world.transform)return;
            cameraAllocations=FieldAllocations.In(FieldAllocations.Area.Camera);
            cameraBegan=Time.realtimeSinceStartupAsDouble;
        }
        void CameraEnds(ScriptableRenderContext context,Camera camera)
        {
            if(cameraBegan==0 || camera.transform!=world.transform)return;
            cameraMs+=(float)((Time.realtimeSinceStartupAsDouble-cameraBegan)*1000);
            cameraAllocations.Dispose();
            cameraBegan=0;
        }
        internal void Drive(Keyboard keys,Mouse mouse)
        {
            double start=Time.realtimeSinceStartupAsDouble;
            using(world.Paused || world.journal.Open?default:FieldAllocations.In(FieldAllocations.Area.Input))
                world.HandleInput(keys,mouse);
            stepMs+=(float)((Time.realtimeSinceStartupAsDouble-start)*1000);
        }
        internal FieldFrames(Courtyard owner)
        {
            world=owner;
            FieldAllocations.Begin();
            RenderPipelineManager.beginCameraRendering+=CameraStarts;
            RenderPipelineManager.endCameraRendering+=CameraEnds;
            lastCollection=System.GC.CollectionCount(0);
        }
        double previous;
        int excluded;
        internal void Tick(bool paused=false)
        {
            FieldAllocations.Tick(paused);
            double now=Time.realtimeSinceStartupAsDouble;
            if(paused)excluded++;
            else if(previous>0)
            {
                float ms=(float)((now-previous)*1000);
                times.Add(ms);fieldTimes.Add(stepMs);cameraTimes.Add(cameraMs);
                if(ms>33.34f)
                    stalls.Add((ms,Time.time,Time.frameCount,System.GC.CollectionCount(0)-lastCollection,
                        world.Player,world.battle.Released,world.game.slain,world.game.selected,stepMs,cameraMs));
            }
            lastCollection=System.GC.CollectionCount(0);
            cameraMs=stepMs=0;
            previous=paused?0:now;
        }
        internal bool Report(int paints)
        {
            RenderPipelineManager.beginCameraRendering-=CameraStarts;
            RenderPipelineManager.endCameraRendering-=CameraEnds;
            FieldAllocations.Report();
            int n=times.Count,slow=0;
            if(n==0)return false;
            float ms=0;
            foreach(float f in times){ms+=f;if(f>33.34f)slow++;}
            times.Sort();
            // Defer formatting until after measurement, including when
            // the first effect of a family is the expensive frame.
            stalls.Sort((a,b)=>b.ms.CompareTo(a.ms));
            for(int i=0;i<stalls.Count && i<16;i++)
            {
                var s=stalls[i];
                Debug.Log($"Late {s.ms:F2} ms, t={s.when:F2} f={s.frame} GC={s.collections} at={s.at:F1} spell={s.spell} casts={s.releases} kills={s.kills} step={s.field:F2} camera={s.camera:F2} ms");
            }
            float Percentile(float p)=>times[Mathf.FloorToInt(n*p)];
            fieldTimes.Sort();cameraTimes.Sort();
            int high=Mathf.FloorToInt(n*.95f);
            Debug.Log($"Main thread step p95={fieldTimes[high]:F2} peak={fieldTimes[^1]:F2} ms, camera submission p95={cameraTimes[high]:F2} peak={cameraTimes[^1]:F2} ms");
            float scale=UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset.renderScale;
            Debug.Log($"Window {Screen.width}x{Screen.height} render={scale:F2}, {SystemInfo.graphicsDeviceType}, capped at {Application.targetFrameRate}, {n} field frames in {ms*.001:F2} s ({excluded} menu frames excluded), {n*1000/ms:F1} fps, mean={ms/n:F2}ms p95={Percentile(.95f):F2}ms p99={Percentile(.99f):F2}ms worst={times[n-1]:F2}ms, over 33ms={slow}, GUI paints={paints}");
            return paints>250 && n>250;
        }
    }

    bool RunPlayerCheck(Camera camera,string[] args)
    {
        bool Run(IEnumerator check,int fps=24,bool render=false)
        {
            testing=true;
            // A failed coroutine otherwise leaves a standalone player
            // drawing a broken HUD indefinitely. Only test runs opt in.
            Application.logMessageReceived+=EndFailedTest;
            camera.enabled=render;
            if(fps>0)Application.targetFrameRate=fps;
            StartCoroutine(check);
            return true;
        }

        bool low=System.Array.IndexOf(args,"-lowImpact")>=0;
        foreach(string option in args)
        {
            switch(option)
            {
                case "-grimoireCheck":return Run(GrimoireCheck());
                case "-spellCheck":return Run(SpellCheck());
                case "-physicsCheck":return Run(PhysicsCheck());
                case "-ruinCheck":return Run(RuinCheck());
                case "-runeCheck":return Run(RuneCheck(),60);
                case "-floorGuideCheck":
                    Application.runInBackground=true;
                    return Run(FloorGuideCheck(),60,!Application.isBatchMode);
                case "-routeCheck":
                    Application.runInBackground=true;
                    return Run(RouteCheck(),60,!Application.isBatchMode);
                case "-foundationCheck":return Run(FoundationCheck(),60);
                case "-stoneCheck":return Run(StoneCheck(),60);
                case "-resetCheck":return Run(ResetCheck());
                case "-tourCheck":return Run(TourCheck(),45);
                case "-ridgeCheck":return Run(TourCheck(true),45);
                case "-ascendCheck":return Run(AscendCheck(),60);
                case "-endCheck":
                    Application.runInBackground=true;
                    return Run(EndCheck(),60,!Application.isBatchMode);
                case "-bellCheck":return Run(BellCheck(),60);
                case "-signalCheck":return Run(SignalCheck(),60);
                case "-roadCheck":
                    Application.runInBackground=true;
                    return Run(RoadCheck(),0,!Application.isBatchMode);
                case "-fenCheck":return Run(TourCheck(kilns:true),60);
                case "-barrowWalk":return Run(TourCheck(expedition:Hunt.Barrow),60);
                case "-rookWalk":return Run(TourCheck(expedition:Hunt.Rook),60);
                case "-cisternWalk":return Run(TourCheck(expedition:Hunt.Measures),60);
                case "-controlCheck":return Run(ControlCheck(),60);
                case "-yardCheck":
                    Application.runInBackground=true;
                    return Run(YardCheck(),60,!Application.isBatchMode);
                case "-motionStudyCheck":
                    Application.runInBackground=true;
                    return Run(MotionStudyCheck(),60,!Application.isBatchMode);
                case "-interfaceCheck":return Run(InterfaceCheck(),0,true);
                case "-journeyCheck":return Run(JourneyCheck(),45);
                case "-reactionCheck":return Run(ReactionCheck(),60);
                case "-artsCheck":return Run(ArtsCheck(),45);
                case "-realmCheck":return Run(RealmCheck(),0);
                case "-westCheck":return Run(FrontierCheck(0),0);
                case "-eastCheck":return Run(FrontierCheck(1),0);
                case "-southCheck":return Run(FrontierCheck(2),0);
                case "-earthCheck":return Run(EarthCheck(),0);
                case "-supportCheck":return Run(SupportCheck(),0);
                case "-guideCheck":return Run(GuideCheck(),60);
                case "-aimCheck":return Run(AimCheck(),60);
                case "-jadeCheck":return Run(JadeCheck(),60);
                case "-linkCheck":return Run(LinkCheck(),60);
                case "-coverCheck":return Run(CoverCheck(),60);
                case "-breakAudit":return Run(BreakAudit(),0);
                case "-crownCheck":return Run(CrownCheck(),0);
                case "-abbeyCheck":return Run(AbbeyCheck(),0);
                case "-postCheck":return Run(PostCheck(),60);
                case "-hearthCheck":return Run(HearthCheck(),60);
                case "-dawnCheck":return Run(DawnCheck(),0);
                case "-kilnCheck":return Run(KilnCheck(),0);
                case "-barrowCheck":return Run(BarrowCheck(),0);
                case "-cisternCheck":return Run(CisternCheck(),0);
                case "-timberCheck":return Run(TimberCheck(),0);
                case "-faultCheck":return Run(FaultCheck(),0);
                case "-kiteCheck":return Run(KiteCheck(),0);
                case "-refugeCheck":
                    Application.runInBackground=true;
                    return Run(RefugeCheck(),60,!Application.isBatchMode);
                case "-convoyCheck":return Run(ConvoyCheck(),60);
                case "-rookCheck":return Run(RookCheck(),0);
                case "-liftCheck":return Run(LiftCheck(),0);
                case "-ridgeSurvey":return Run(RidgeSurvey(),0);
                case "-alpineCheck":return Run(AlpineCheck(),60);
                case "-caravanCheck":return Run(CaravanCheck(),60);
                case "-underfootCheck":return Run(UnderfootCheck(),60);
                case "-lampCheck":return Run(LampCheck(),60);
                case "-legacyCheck":return Run(LegacyCheck(),0);
                case "-abbeyDuel":return Run(LegacyDuel(0),60);
                case "-crownDuel":return Run(LegacyDuel(1),60);
                case "-dawnDuel":return Run(LegacyDuel(2),60);
                case "-kilnDuel":return Run(LegacyDuel(Hunt.Kiln),60);
                case "-barrowDuel":return Run(LegacyDuel(Hunt.Barrow),60);
                case "-cisternDuel":return Run(LegacyDuel(Hunt.Measures),60);
                case "-rookDuel":return Run(LegacyDuel(Hunt.Rook),60);
                case "-waterCheck":return Run(WaterCheck(),60);
                case "-weatheringCheck":return Run(WeatheringCheck(),0);
                case "-bearingCheck":return Run(BearingCheck(),0);
                case "-terraceCheck":return Run(TerraceCheck(),0);
                case "-valleyCheck":return Run(ValleyCheck(),0);
                case "-treasureCheck":return Run(TreasureCheck(),60);
                case "-planCheck":
                    Application.runInBackground=true;
                    return Run(PlanCheck(),60,!Application.isBatchMode);
                case "-detourCheck":
                    Application.runInBackground=true;
                    return Run(DetourCheck(),60,!Application.isBatchMode);
                case "-atlasCheck":
                    Application.runInBackground=true;
                    return Run(AtlasCheck(),60,!Application.isBatchMode);
                case "-wizardCheck":return Run(WizardCheck(camera));
                case "-motionCheck":return Run(MotionCheck(camera));
                case "-packBench":return Run(PackBenchmark(camera),0,true);
                case "-regionBench":return Run(RegionBench(camera,low),0);
                case "-veilBench":return Run(Benchmark(camera),0,true);
                case "-patrolCheck":return Run(PatrolCheck(),45);
                case "-combatCheck":return Run(CombatCheck());
                case "-beastCheck":return Run(BeastCheck());
                case "-nightCheck":return Run(NightCheck());
                case "-flightCheck":return Run(FlightCheck());
                case "-portraitCheck":return Run(PortraitCheck());
                case "-headCheck":return Run(HeadCheck());
                case "-lotusCheck":return Run(LotusCheck());
                case "-meditationCheck":
                    Application.runInBackground=true;
                    return Run(MeditationCheck(),60,!Application.isBatchMode);
                case "-artCheck":return Run(ArtCheck());
                case "-veilTest":return Run(Check(),low?30:0,!low);
            }
        }
        if(!Application.isBatchMode)return false;
        // An unrecognised check must never open a real player's saves.
        testing=true;
        Debug.LogError("No recognised Wizarder check supplied to the batch player.");
        Application.Quit(2);
        return true;
    }
    static void EndFailedTest(string message,string trace,LogType type)
    {
        if(type!=LogType.Exception)return;
        Application.logMessageReceived-=EndFailedTest;
        Application.Quit(3);
    }
}
