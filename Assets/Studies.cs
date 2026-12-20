using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static Grimoire;
using static Studies;
using static UnityEngine.Mathf;

// A spell's place in the tree never determines its save ID or hotkey.
// Left and right paths may be learned independently. Both lead into a master art.
internal static class Studies
{
    internal const int Water=0, Fire=1, Wind=2, Gravity=3, Staff=4;
    internal static readonly string[] Names={"Water","Fire","Wind","Gravity","Staff"};
    internal static readonly Color[] Ink={
        new(.41f,.84f,.98f),new(1,.53f,.31f),new(.59f,.91f,.74f),new(.82f,.69f,1),new(.98f,.79f,.44f)
    };
    internal static readonly int[][] Paths={
        new[]{Spring,Rime,Jet,Wake,Rain,Bell},
        new[]{Lance,Halo,Brand,Magma,Moths,Crown},
        new[]{Razor,Shear,Sky,Echo,Thunder,Funnel},
        new[]{Orbit,Reverse,Fracture,Hole,Crush,Meteor}
    };
    static readonly int[] CostByTier={1,1,1,2,2,3};
    internal static readonly int[] PowerCosts={1,1,2,2,3,3,4,4}, SpeedCosts={1,1,2,2,3,4};
    internal const int Power=100, Speed=101;
    internal static readonly int MaxLevel;
    internal static readonly int[] School=new int[Book.Length], Cost=new int[Book.Length], Needs=new int[Book.Length];
    static Studies()
    {
        for(int i=0;i<Paths.Length;i++)
        {
            var path=Paths[i];
            for(int j=0;j<path.Length;j++)
            {
                int id=path[j];
                School[id]=i;
                Cost[id]=id==Spring?0:CostByTier[j];
                Needs[id]=j switch {
                    0=>0,1 or 2=>1<<path[0],3 or 4=>1<<path[j-2],_=>1<<path[3] | 1<<path[4]};
            }
        }
        School[Blade]=Staff;Cost[Blade]=2;
        MaxLevel=1;
        foreach(int value in Cost)MaxLevel+=value;
        foreach(int value in PowerCosts)MaxLevel+=value;
        foreach(int value in SpeedCosts)MaxLevel+=value;
    }
    internal static int Attunement(int id)=>id==Blade?Gravity:School[id];
    internal static int Digit(Keyboard keys)
    {
        // The Input System stores the top number row as Digit1 .. Digit9, Digit0.
        for(int i=0;i<10;i++)
            if(keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)return i;
        return -1;
    }
    static readonly string[] digitLabels={"1","2","3","4","5","6","7","8","9","0"};
    internal static string KeyLabel(int slot)=>digitLabels[slot];
    internal static string Title(int id)=>id switch {Power=>"Spell power",Speed=>"Casting speed",_=>Book[id].name};
    internal static int PowerValue(int rank)=>100+(rank*25+1)/2;
    internal static int SpeedValue(int rank)=>100+10*rank;
    // Roughly eight at-level opponents at the start and ten to twelve
    // later. Exploring and pursuing a guardian shorten that journey.
    internal static int Threshold(int level)=>360+52*(level-1)+Max(0,level-38)*22;
    internal static int CostBetween(int level,int target)
    {
        int sum=0;
        for(int i=level;i<Min(MaxLevel,target);i++)sum+=Threshold(i);
        return sum;
    }
    internal static int Reward(int enemyLevel,int playerLevel,bool elite)
    {
        // Over-levelled players still earn something for returning to a region.
        float scale=Max(.12f,1-.105f*Max(0,playerLevel-enemyLevel-2));
        return RoundToInt((40+5*enemyLevel)*(elite?4.5f:scale));
    }
}

// The total number of points is derived from level and purchases. A saved
// balance cannot accidentally double-credit a level when the player returns.
[Serializable]
internal sealed class Journey
{
    internal const int Format=1;
    public int version=Format,level=1,xp,power,speed,known=1<<Spring,selected=Spring;
    public int[] slots={Spring,-1,-1,-1,-1,-1,-1,-1,-1,-1};
    // Optional cycle subset in number-row order. The flags belong to slots
    // so replacing a spell updates the combo without changing its length.
    public int loop;
    // Use metre bins at the original post, well below the minimum
    // spacing between patrols. New spawns may renumber subsequent IDs.
    // Keep the two skies distinct. Zero is a slot with no opponent.
    internal const int Memory=10;
    public int[] recentFoes;
    internal int PostKey(Vector3 home)
    {
        int x=RoundToInt(home.x)+2048,z=RoundToInt(home.z)+2048;
        int tile=x+(z<<12)+1;
        return ascended?-tile:tile;
    }
    internal int DefeatXP(Hunt.Mob mob,out int percent)
    {
        percent=100;
        if(practice || Mastered)return 0;
        int reward=Reward(mob.Level,Potential,mob.Elite);
        if(mob.Elite)return reward;
        if(recentFoes==null || recentFoes.Length!=Memory)recentFoes=new int[Memory];
        int key=PostKey(mob.home);
        for(int i=Memory-1;i>=0;i--)
        {
            if(recentFoes[i]==key && percent>25)percent-=25;
            if(i>0)recentFoes[i]=recentFoes[i-1];
        }
        recentFoes[0]=key;
        return Max(1,(reward*percent+50)/100);
    }

    public int camp=-1,kindled,victories,reactions,slain;
    // Positive pins track a guardian or the Lens. Negative pins track bells.
    // Zero is the original automatic compass, including on older saves.
    internal const int Waypoint=100;
    // Zero preserves the ground-level behaviour of older compass pins.
    public int chimes,pin,pinX,pinZ,pinFloor;
    // The pass lights remember a school, even across a refund. Zero is
    // the original unlit state in both new and older journey files.
    public int eastSignal,westSignal;
    // Revisit the map at higher levels after the Lens is aligned. Keep the
    // two records of guardian kills separate. Zero means the starting court
    // for a save that has not visited the other version of the world.
    public int ascendedVictories,otherHearth;
    // Optional sealed chambers can be claimed once on each difficulty.
    public int finds,highFinds;
    public bool ascended,crowned;
    public int[] relics=Array.Empty<int>();
    public bool restored,finished,boundCycle,followView,dimLightning;
    [NonSerialized] internal bool practice;

    internal int PowerPercent=>PowerValue(power);
    internal int SpeedPercent=>SpeedValue(speed);
    internal int ToNext=>Threshold(level);
    internal bool Mastered=>level>=MaxLevel;
    internal int Potential
    {
        get
        {
            int l=level,bank=xp;
            while(l<MaxLevel && bank>=Threshold(l)){bank-=Threshold(l);l++;}
            return l;
        }
    }
    internal int Free
    {
        get
        {
            int value=level-1;
            for(int i=0;i<power;i++)value-=PowerCosts[i];
            for(int i=0;i<speed;i++)value-=SpeedCosts[i];
            for(int i=0;i<Book.Length;i++)if(Knows(i))value-=Cost[i];
            return Max(0,value);
        }
    }
    internal bool Knows(int id)=>id>=0 && id<Book.Length && (known&(1<<id))!=0;
    internal int Roots
    {
        get
        {
            int roots=0;
            foreach(var path in Paths)if(Knows(path[0]))roots++;
            return roots;
        }
    }
    internal bool Available(int id)
    {
        if(id==Power)return power<PowerCosts.Length;
        if(id==Speed)return speed<SpeedCosts.Length;
        if(id<0 || id>=Book.Length || Knows(id))return false;
        return id==Blade?Roots>=2:(known&Needs[id])==Needs[id];
    }
    internal int Price(int id)=>id switch {
        Power=>power<PowerCosts.Length?PowerCosts[power]:0,
        Speed=>speed<SpeedCosts.Length?SpeedCosts[speed]:0,
        _=>Cost[id]
    };
    internal string Prerequisites(int id)
    {
        if(id==Blade)return "Learn the roots of any two schools";
        if(id==Power || id==Speed)return "Highest rank reached";
        string list="";
        for(int j=0;j<Book.Length;j++)
            if((Needs[id]&(1<<j))!=0 && !Knows(j))list+=(list.Length==0?"Requires ":" and ")+Title(j);
        return list;
    }
    internal int PathCost(int id)
    {
        if(id==Blade)return Cost[id]+Max(0,2-Roots);
        // Both paths require the same root. Count it exactly once.
        int path=1<<id,previous;
        do
        {
            previous=path;
            for(int i=0;i<Book.Length;i++)if((path&(1<<i))!=0)path|=Needs[i];
        }while(previous!=path);
        int sum=0;
        for(int i=0;i<Book.Length;i++)if((path&(1<<i))!=0 && !Knows(i))sum+=Cost[i];
        return sum;
    }
    internal bool Learn(int id)
    {
        if(practice || !Available(id) || Free<Price(id))return false;
        if(id==Power)power++;
        else if(id==Speed)speed++;
        else
        {
            known|=1<<id;
            int first=Array.IndexOf(slots,-1);
            if(first>=0)slots[first]=id;
        }
        return true;
    }
    internal void ClearStudies()
    {
        known=1<<Spring;selected=Spring;power=speed=loop=0;boundCycle=false;
        for(int j=0;j<slots.Length;j++)slots[j]=j==0?Spring:-1;
    }
    internal int Earn(int amount)
    {
        if(amount<=0 || Mastered || practice)return 0;
        // Keep XP on the journey even across death or a save/load. Only
        // completing the seated transition converts it into levels.
        int credit=Min(amount,CostBetween(level,MaxLevel)-xp);
        xp+=credit;
        return credit;
    }
    internal int Meditate()
    {
        if(practice)return 0;
        int before=level;
        while(!Mastered && xp>=ToNext){xp-=ToNext;level++;}
        if(Mastered)xp=0;
        return level-before;
    }
    internal static Journey Practice()
    {
        var game=new Journey {known=(1<<Book.Length)-1,practice=true,selected=Fracture};
        for(int i=0;i<game.slots.Length;i++)game.slots[i]=i;
        return game;
    }

    // Binding an already slotted spell swaps it with the displaced spell.
    // An unbound spell remains available via the second ring and cycling.
    internal bool Bind(int id,int slot)
    {
        if(!Knows(id) || slot<0 || slot>=slots.Length)return false;
        int original=Array.IndexOf(slots,id);
        if(original>=0)
        {
            slots[original]=slots[slot];
            if(slots[original]<0 && InLoop(original))
                loop=(loop&~(1<<original))|(1<<slot);
        }
        slots[slot]=id;
        return true;
    }
    internal int SlotOf(int id)=>Array.IndexOf(slots,id);
    internal bool InLoop(int slot)=>(loop&(1<<slot))!=0;
    internal bool MarkSlot(int slot)
    {
        if(slot<0 || slot>=slots.Length || !Knows(slots[slot]))return false;
        loop^=1<<slot;
        boundCycle=loop!=0;
        return true;
    }
    internal void Unbind(int slot)
    {
        if(slot<0 || slot>=slots.Length)return;
        slots[slot]=-1;
        if(InLoop(slot))
        {
            loop&=~(1<<slot);
            if(loop==0)boundCycle=false;
        }
    }
    internal int Order(int[] result,bool boundOnly=false)
    {
        int count=0;
        if(boundOnly && loop!=0)
        {
            for(int i=0;i<slots.Length;i++)if(InLoop(i) && Knows(slots[i]))result[count++]=slots[i];
            if(count>0)return count;
        }
        for(int i=0;i<slots.Length;i++)if(Knows(slots[i]))result[count++]=slots[i];
        if(boundOnly && count>0)return count;
        foreach(var path in Paths)
            foreach(int id in path)
                if(Knows(id) && SlotOf(id)<0)result[count++]=id;
        if(Knows(Blade) && SlotOf(Blade)<0)result[count++]=Blade;
        return count;
    }
    internal int Cycle(int after,int delta,int[] buffer)
    {
        int count=Order(buffer,boundCycle);
        int i=Array.IndexOf(buffer,after,0,count);
        if(count==0)return Spring;
        if(i<0)return buffer[delta>0?0:count-1];
        return buffer[(i+count+delta)%count];
    }
    internal bool Aligned=>ascended?crowned:finished;
    internal bool Victory(int index)=>((ascended?ascendedVictories:victories)&(1<<index))!=0;
    internal bool SwitchHunts()
    {
        if(practice || !finished)return false;
        int next=otherHearth-1;
        otherHearth=camp+1;camp=next;
        pin=pinFloor=0;ascended=!ascended;
        return true;
    }
    internal bool Rung(int index)=>(chimes&(1<<index))!=0;
    internal int Signal(int i)=>(i==0?eastSignal:westSignal)-1;
    internal bool Lit(int index)=>index==-1 || (kindled&(1<<index))!=0;

    internal bool Valid()
    {
        if(version!=Format || level<1 || level>MaxLevel || xp<0 || xp>CostBetween(level,MaxLevel) ||
            power<0 || power>PowerCosts.Length || speed<0 || speed>SpeedCosts.Length ||
            !Knows(Spring) || !Knows(selected) || (known>>Book.Length)!=0 ||
            slots==null || slots.Length!=10 || (loop>>10)!=0 || camp< -1 || camp>=Marches.Hearths.Length ||
            !Lit(camp) || relics==null || relics.Length>64 ||
            eastSignal<0 || westSignal<0 || eastSignal>Paths.Length || westSignal>Paths.Length ||
            (ascended || crowned || ascendedVictories!=0 || highFinds!=0) && !finished ||
            ((finds|highFinds)&~HiddenTreasures.Mask)!=0 ||
            recentFoes is {Length: >0 and not Memory} ||
            slain<0 || ((ascendedVictories|victories)>>(Hearthfires.Summit+Hunt.LegacyCount))!=0 ||
            (kindled>>Hearthfires.LensStop)!=0 ||
            finished && (victories&(1<<(Hearthfires.Summit-1)))==0 ||
            crowned && (ascendedVictories&(1<<(Hearthfires.Summit-1)))==0 ||
            (reactions>>Reactions.Pairs.Length)!=0 || (chimes&~reactions)!=0 ||
            otherHearth<0 || otherHearth>Hearthfires.LensStop || !Lit(otherHearth-1) ||
            (chimes>>WaysideBells.Count)!=0 || pin< -WaysideBells.Count || pinFloor<0 || pinFloor>4 ||
            (pin==Waypoint?pinX<Marches.West || pinX>Marches.East || pinZ<Marches.South || pinZ>Marches.North:
                pin>Hearthfires.Summit+1))return false;
        int budget=level-1;
        for(int j=0;j<power;j++)budget-=PowerCosts[j];
        for(int j=0;j<speed;j++)budget-=SpeedCosts[j];
        for(int j=0;j<Book.Length;j++)
        {
            if(!Knows(j))continue;
            if((known&Needs[j])!=Needs[j] || j==Blade && Roots<2)return false;
            budget-=Cost[j];
        }
        for(int j=0;j<slots.Length;j++)
            if(slots[j]==-1?InLoop(j):!Knows(slots[j]) || SlotOf(slots[j])!=j)return false;
        return budget>=0;
    }
}
