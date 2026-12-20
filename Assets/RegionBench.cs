using System.Collections;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Debug=UnityEngine.Debug;

// Local offscreen samples. Run with -batchmode -regionBench. The player,
// AI and scenery use the live field loop. Exclude transit, menu and readback
// setup. Groups of three frames bound the render queue on a headless player.
public sealed partial class Courtyard
{
    IEnumerator RegionBench(Camera cam,bool smaller)
    {
        yield return null;
        StartJourney(TestSlot("region-bench"),false);
        Application.targetFrameRate=-1;
        QualitySettings.vSyncCount=0;
        float scale=smaller?.667f:1f;
        UniversalRenderPipeline.asset.renderScale=scale;
        var rt=RenderTexture.GetTemporary(1920,1200,24);
        var sync=new Texture2D(1,1);
        cam.enabled=false;
        cam.targetTexture=rt;
        void Drain()
        {
            var previous=RenderTexture.active;
            RenderTexture.active=rt;
            sync.ReadPixels(new Rect(0,0,1,1),0,0,false);
            RenderTexture.active=previous;
        }
        var keys=InputSystem.AddDevice<Keyboard>("Expedition timings");
        var pointer=InputSystem.AddDevice<Mouse>("View timings");
        var hunt=props.hunt;
        game.level=hunt.PlayerLevel=38;
        const int samples=32,batch=3;
        var frame=new double[samples];
        var group=new Stopwatch();
        var sim=new Stopwatch();
        bool ok=true;
        Debug.Log($"Regions on {SystemInfo.graphicsDeviceName}, 1920x1200 offscreen, scale {scale:F3}, {samples} groups of {batch} frames per site");
        foreach(var scene in new (string name,Vector2 place,float bearing,float tilt)[]{
            ("Court",new(0,-5),180,2),("Graves",new(-23,-75),173,4),
            ("Rookery",new(23,-32),91,-12),("Vault",new(70,-27),90,-4),
            ("Registry",new(92,-30),91,-8),
            ("Fen",new(-174,-86),198,8),("Kilns",new(-194,-59),254,-4),
            ("Hartwood",Westreach.Fires[0],202,6),("Barrow",new(-720,-409),194,-11),
            ("Abbey",Westreach.Gate+Vector2.up*25,180,-14),
            ("Jade",Eastreach.Fires[1],61,2),("Cistern",new(712,-443),139,-8),("Crown",Eastreach.Gate+Vector2.up*31,180,-11),
            ("Glassmere",new(-99,-1021),111,2),("Dawnwatch",FarSouth.Fires[7],180,-12),
            ("Yard",default,180,4)})
        {
            if(scene.name=="Yard")
            {
                EnterYard();
                while(restoring)yield return null;
                SetPanel(Overlay.Field);YardArrival();
            }
            else Travel(scene.place.x,scene.place.y,scene.bearing);
            pitch=scene.tilt;
            combat.Reset();combat.Bless();
            int gc=System.GC.CollectionCount(0);
            for(int j=-6;j<samples;j++)
            {
                group.Restart();
                for(int i=0;i<batch;i++)
                {
                    yaw=scene.bearing+8*Mathf.Sin((j*batch+i)*.043f);
                    if(j>=0)sim.Start();
                    HandleInput(keys,pointer);
                    if(j>=0)sim.Stop();
                    cam.Render();
                    yield return null;
                }
                Drain();
                if(j>=0)frame[j]=group.Elapsed.TotalMilliseconds/batch;
            }
            bool playable=!combat.Dead && !Paused && !restoring;
            ok&=playable;
            int active=0;
            for(int j=0;j<hunt.Count;j++)if(hunt.At(j).root.gameObject.activeInHierarchy)active++;
            double total=0;
            foreach(double ms in frame)total+=ms;
            System.Array.Sort(frame);
            double cpu=sim.Elapsed.TotalMilliseconds/(samples*batch);
            sim.Reset();
            var used=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/(1024*1024);
            Debug.Log($"Region {scene.name} playable={playable} active={active} {1000*samples/total:F1} FPS p95={frame[30]:F2} ms max={frame[^1]:F2} ms field={cpu:F2} ms GC={System.GC.CollectionCount(0)-gc} allocated={used} MiB");
            cam.targetTexture=null;
            Capture("Region"+scene.name,tick:false);
            cam.targetTexture=rt;
        }
        InputSystem.RemoveDevice(pointer);InputSystem.RemoveDevice(keys);
        cam.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);
        Destroy(sync);
        Debug.Log($"Regions check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
