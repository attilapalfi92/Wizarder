using System.Collections;
using UnityEngine;

// A single entry point for the standalone player's throwaway test sessions.
// Keep command-line switches and rendering budgets out of the gameplay loop.
public sealed partial class Courtyard
{
    // Measure real presentations with the live HUD. Readbacks and menu
    // screens are excluded. Keep the same sample method for both fights.
    sealed class FieldFrames
    {
        readonly System.Collections.Generic.List<float> times=new(2304);
        double previous;
        int excluded;
        internal void Tick(bool paused=false)
        {
            double now=Time.realtimeSinceStartupAsDouble;
            if(paused)excluded++;
            else if(previous>0)times.Add((float)((now-previous)*1000));
            previous=paused?0:now;
        }
        internal bool Report(int paints)
        {
            int n=times.Count,slow=0;
            if(n==0)return false;
            float ms=0;
            foreach(float f in times){ms+=f;if(f>33.34f)slow++;}
            times.Sort();
            float Percentile(float p)=>times[Mathf.FloorToInt(n*p)];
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
                case "-controlCheck":return Run(ControlCheck(),60);
                case "-yardCheck":
                    Application.runInBackground=true;
                    return Run(YardCheck(),60,!Application.isBatchMode);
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
                case "-legacyCheck":return Run(LegacyCheck(),0);
                case "-abbeyDuel":return Run(LegacyDuel(0),60);
                case "-crownDuel":return Run(LegacyDuel(1),60);
                case "-dawnDuel":return Run(LegacyDuel(2),60);
                case "-treasureCheck":return Run(TreasureCheck(),60);
                case "-planCheck":
                    Application.runInBackground=true;
                    return Run(PlanCheck(),60,!Application.isBatchMode);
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
