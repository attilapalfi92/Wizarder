using System;
using UnityEngine;
using UnityEngine.Profiling;
using Clock=System.Diagnostics.Stopwatch;

// Enabled only by the real-player timing tests. Scope totals are inclusive:
// the main-thread interval includes input injection and Unity work between
// our callbacks. The narrower samples isolate the parts owned by the game.
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
internal static partial class FieldAllocations
{
    internal enum Area
    {
        Frame,Camera,Input,Hunt,Motion,Field,Controls,Late,Buildings,Visuals,
        Battle,Reactions,Hud,Vitals,Route,Aim,Messages,Bar,
        Save,ReadBack,Commit,Movement,Sweep,Impact,Terrain,
        Contact,Focus,Prop,Stone,Loose,Ground,Scars,Splitting,Carving,Hull,Audio,
        AimRay,Forecast,DamageLabel,ChainLabel,CoreTint,Chips,RimCombine,StoneCollider,Fragment,Count
    }
    struct Sample
    {
        internal long bytes,highest,first,ticks,interval,cold,peak;
        internal int visits,positive,peakFrame;
        internal void Add(long allocated,long elapsed)
        {
            if(visits++==0){first=allocated;cold=elapsed;}
            interval+=elapsed;ticks+=elapsed;
            if(elapsed>peak){peak=elapsed;peakFrame=Time.frameCount;}
            if(allocated<=0)return;
            positive++;bytes+=allocated;
            if(allocated>highest)highest=allocated;
        }
    }
    internal readonly struct Scope : IDisposable
    {
        readonly int index;
        readonly long before,start;
        internal Scope(int slot)
        {
            index=slot+1;
            before=Read();
            start=Clock.GetTimestamp();
        }
        public void Dispose()
        {
            if(index<=0)return;
            long elapsed=Clock.GetTimestamp()-start;
            samples[index-1].Add(Read()-before,elapsed);
        }
    }
    static Sample[] samples;
    static long previous,started;
    static int slow;
    static long[,] trace;
    static double Ms(long ticks)=>ticks*1000.0/Clock.Frequency;

    // A final bolt after a kill often reaches a different surface. Keep
    // only expensive contacts, including those from a secondary shockwave.
    // Format after measurement so diagnostics cannot trigger a frame stall.
    static (int frame,string name,int vertices,Vector3 point,bool area,long ticks,long growth)[] hits;
    static int hitCount;
    internal readonly struct Hit : IDisposable
    {
        readonly Collider surface;
        readonly Vector3 point;
        readonly bool area;
        readonly int vertices;
        readonly long start,before;
        internal Hit(Collider target,Vector3 at,bool secondary)
        {
            surface=target;
            area=secondary;
            point=at;
            Mesh mesh=target is MeshCollider shape?shape.sharedMesh:
                target.TryGetComponent<MeshFilter>(out var filter)?filter.sharedMesh:null;
            vertices=mesh?mesh.vertexCount:0;
            before=Read();start=Clock.GetTimestamp();
        }
        public void Dispose()
        {
            if(start==0)return;
            long length=Clock.GetTimestamp()-start,growth=Read()-before;
            samples[(int)Area.Focus].Add(growth,length);
            if(hitCount<hits.Length && (Ms(length)>.72 || growth>=32768))
                hits[hitCount++]=(Time.frameCount,surface?surface.name:"retired",vertices,point,area,length,growth);
        }
    }
    internal static Hit Focus(Collider target,Vector3 point,bool area)=>samples==null?default:new(target,point,area);

    // Unity's non-development Mono player can expose a thread counter
    // that always returns 0. Calibrate on the actual sample buffers.
    // Heap deltas are process-wide growth, not precise allocation counts.
    enum Source { Unavailable,ThreadBytes,MonoHeap,ManagedHeap }
    static Source source;
    static long Read()=>source switch
    {
        Source.ThreadBytes=>GC.GetAllocatedBytesForCurrentThread(),
        Source.MonoHeap=>Profiler.GetMonoUsedSizeLong(),
        Source.ManagedHeap=>GC.GetTotalMemory(false),
        _=>0
    };
    const int cast=(int)Area.Count;
    static int shot,draw,pulse,burst;
    internal static Scope In(Area area)=>samples==null?default:new((int)area);
    internal static Scope Cast(int art)=>samples==null?default:new(cast+art);
    internal static Scope Shot(int art)=>samples==null?default:new(shot+art);
    internal static Scope Draw(int art)=>samples==null?default:new(draw+art);
    internal static Scope Pulse(int id)=>samples==null?default:new(pulse+id);
    internal static Scope Burst(int id)=>samples==null?default:new(burst+id);
    internal static void Begin()
    {
        int spells=Grimoire.Book.Length,pairs=Reactions.Pairs.Length;
        shot=cast+spells;draw=shot+spells;pulse=draw+spells;burst=pulse+pairs;
        long thread=GC.GetAllocatedBytesForCurrentThread();
        long mono=Profiler.GetMonoUsedSizeLong();
        long heap=GC.GetTotalMemory(false);
        samples=new Sample[burst+pairs];
        trace=new long[48,cast+1];
        hits=new (int,string,int,Vector3,bool,long,long)[64];
        hitCount=0;
        slow=0;
        thread=GC.GetAllocatedBytesForCurrentThread()-thread;
        mono=Profiler.GetMonoUsedSizeLong()-mono;
        heap=GC.GetTotalMemory(false)-heap;
        source=thread>=4096?Source.ThreadBytes:mono>=4096?Source.MonoHeap:heap>=4096?Source.ManagedHeap:Source.Unavailable;
        long begin=Clock.GetTimestamp();
        for(int i=0;i<64;i++)Read();
        Debug.Log($"Managed counter {source}, calibration thread={thread} mono={mono} heap={heap}, 64 reads={Ms(Clock.GetTimestamp()-begin):F3}ms");
        started=0;
    }
    internal static void Tick(bool paused)
    {
        long now=Read(),stamp=Clock.GetTimestamp();
        if(!paused && started!=0)
        {
            long duration=stamp-started;
            samples[(int)Area.Frame].Add(now-previous,duration);
            if(Ms(duration)>=30 && slow<trace.GetLength(0))
            {
                for(int i=0;i<cast;i++)trace[slow,i]=samples[i].interval;
                trace[slow++,cast]=Time.frameCount;
            }
        }
        for(int i=0;i<cast;i++)samples[i].interval=0;
        started=paused?0:stamp;
        previous=now;
    }
    static string Name(int slot)
    {
        if(slot<cast)return ((Area)slot).ToString();
        if(slot<shot)return "release "+Grimoire.Book[slot-cast].name;
        if(slot<draw)return "projectile "+Grimoire.Book[slot-shot].name;
        if(slot<pulse)return "draw "+Grimoire.Book[slot-draw].name;
        if(slot<burst)return "pulse "+Reactions.Pairs[slot-pulse].title;
        return "draw "+Reactions.Pairs[slot-burst].title;
    }
    internal static void Report()
    {
        var report=samples;
        samples=null;
        string basis=source==Source.ThreadBytes?"thread":"heap growth";
        for(int i=0;i<report.Length;i++)
        {
            var s=report[i];
            if(s.visits==0)continue;
            string memory=source==Source.Unavailable?"memory unavailable":
                $"{s.bytes} bytes {basis}, mean={s.bytes/(double)s.visits:F1}, positive={s.positive}/{s.visits}, first={s.first}, peak={s.highest}";
            Debug.Log($"Managed {Name(i)}: {memory}, wall mean={Ms(s.ticks)/s.visits:F3} first={Ms(s.cold):F3} peak={Ms(s.peak):F3}ms f={s.peakFrame}");
        }
        for(int i=0;i<slow;i++)
        {
            var line=new System.Text.StringBuilder($"Budget f={trace[i,cast]}");
            for(int j=0;j<cast;j++)
                if(trace[i,j]>0)line.Append($" {(Area)j}={Ms(trace[i,j]):F2}");
            Debug.Log(line.ToString());
        }
        for(int i=0;i<hitCount;i++)
        {
            var h=hits[i];
            Debug.Log($"Surface f={h.frame} {h.name} ({h.vertices} vertices) at {h.point:F2} "+
                $"area={h.area} wall={Ms(h.ticks):F3}ms growth={h.growth}");
        }
        hits=null;
        trace=null;
    }
}
