using UnityEngine;

// Cinematic slow motion does not slow a charge. Paused reading time must
// not advance it either, or a travelling spell would jump past its target.
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
internal static partial class SpellClock
{
    static double offset,start;
    static bool paused;
    internal static float Now=>(float)((paused?start:Time.unscaledTimeAsDouble)-offset);
    internal static void Reset(){offset=0;paused=false;AudioListener.pause=false;}
    internal static void Pause()
    {
        if(paused)return;
        paused=true;start=Time.unscaledTimeAsDouble;
        AudioListener.pause=true;
    }
    internal static void Resume()
    {
        if(!paused)return;
        offset+=Time.unscaledTimeAsDouble-start;
        paused=false;AudioListener.pause=false;
    }
}
