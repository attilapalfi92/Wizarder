using System;
using System.IO;
using UnityEngine;

// Campaign saves live outside the build so that replacing the player never
// replaces the wizard. Tests inject an isolated directory under Logs.
internal sealed class JourneyFiles
{
    internal const int Count=3;
    readonly string folder;
    int lastSlot=-1;
    internal int Slot {get;private set;}
    internal string Problem {get;private set;}
    internal JourneyFiles(string directory)
    {
        folder=directory;
        try
        {
            Directory.CreateDirectory(folder);
            if(File.Exists(Current) && int.TryParse(File.ReadAllText(Current),out int index))
                Slot=lastSlot=Mathf.Clamp(index,0,Count-1);
        }
        catch(Exception e){Report(e);}
    }
    string Current=>Path.Combine(folder,"current");
    string FileName(int index)=>Path.Combine(folder,$"journey-{index+1}.json");
    internal bool Exists(int index)
    {
        string file=FileName(index);
        return File.Exists(file) || File.Exists(file+".bak");
    }
    internal Journey Read(int slot)
    {
        if(slot<0 || slot>=Count)return null;
        string file=FileName(slot);
        var primary=ReadOne(file,out bool preserve);
        if(primary!=null || preserve)return primary;
        return ReadOne(file+".bak",out _);
    }
    static Journey ReadOne(string file,out bool preserve)
    {
        preserve=false;
        if(!File.Exists(file))return null;
        try
        {
            var data=JsonUtility.FromJson<Journey>(File.ReadAllText(file));
            if(data?.Valid()==true)return data;
            // A newer player may have upgraded this slot while the backup
            // still uses our format. Never silently resume and save over it.
            preserve=data!=null && data.version>Journey.Format;
            Debug.LogWarning("Invalid journey record in "+file);
        }
        catch(Exception e)
        {
            preserve=e is IOException or UnauthorizedAccessException;
            Debug.LogWarning("Cannot read "+file+"  "+e.Message);
        }
        return null;
    }
    internal Journey Resume()
    {
        var data=Read(Slot);
        if(data!=null || !Exists(Slot))return data??new Journey();
        // Leave damaged or newer records untouched. A different slot is safe.
        for(int i=0;i<Count;i++)if(!Exists(i))
        {
            Slot=i;
            Problem="Unreadable save. Switched to an empty slot.";
            return new Journey();
        }
        Slot=-1;
        Problem="No readable slot. Saving is disabled.";
        return new Journey();
    }
    void Report(Exception e)
    {
        Problem="Save failed. Check disk space and permissions.";
        Debug.LogWarning("Wizarder save failed  "+e.Message);
    }
    internal bool Write(Journey data,int slot=-1)
    {
        using var save=FieldAllocations.In(FieldAllocations.Area.Save);
        if(slot<0)slot=Slot;
        if(slot<0 || slot>=Count || data==null || data.practice || !data.Valid())return false;
        string file=FileName(slot);
        try
        {
            bool exists=File.Exists(file);
            bool healthy,preserve;
            using(FieldAllocations.In(FieldAllocations.Area.ReadBack))
                healthy=ReadOne(exists?file:file+".bak",out preserve)!=null;
            if(preserve)
            {
                Problem="Cannot replace a newer or inaccessible save.";
                return false;
            }
            using var commit=FieldAllocations.In(FieldAllocations.Area.Commit);
            File.WriteAllText(file+".next",JsonUtility.ToJson(data,true));
            if(exists)
            {
                // Don't rotate a corrupt primary over its last good backup.
                File.Replace(file+".next",file,healthy?file+".bak":null);
            }
            else File.Move(file+".next",file);
            // A recovered journey may have moved to a new empty slot. Persist
            // that selection atomically so the next launch finds the same wizard.
            if(slot!=lastSlot || !File.Exists(Current))
            {
                File.WriteAllText(Current+".next",slot.ToString());
                if(File.Exists(Current))File.Replace(Current+".next",Current,null);
                else File.Move(Current+".next",Current);
            }
            Slot=lastSlot=slot;
            Problem=null;
            return true;
        }
        catch(Exception e){Report(e);return false;}
    }
}
