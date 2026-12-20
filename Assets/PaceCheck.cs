using System;
using System.Collections.Generic;
using UnityEngine;
using static Studies;

// Use the actual generated encounter levels, including their regional
// variations. This is a budget test. Movement and damage run separately.
public sealed partial class Courtyard
{
    static void PaceCheck(Hunt hunt,Action<bool,string> check)
    {
        int[] enemies=new int[MaxLevel+1],guardians=new int[MaxLevel+1];
        for(int i=0;i<hunt.Count;i++)
        {
            var m=hunt.At(i);
            if(m.Elite)guardians[m.Level]++;else enemies[m.Level]++;
        }
        Debug.Log($"Pace population per level {string.Join(",",Array.ConvertAll(enemies,n=>n.ToString()),1,38)}");
        Debug.Log($"Pace guardians per level {string.Join(",",Array.ConvertAll(guardians,n=>n.ToString()),1,38)}");
        check(7*Reward(1,1,false)<Threshold(1) && 8*Reward(1,1,false)>=Threshold(1),
            "first point costs eight ordinary level-one opponents");
        bool curve=true;
        for(int i=1;i<MaxLevel;i++)
        {
            int award=Reward(i,i,false);
            curve&=Threshold(i)>=award*7 && Threshold(i)<=award*14 &&
                Threshold(i+1)>Threshold(i) && Reward(1,i,false)<=Reward(1,1,false);
        }
        check(curve,"a single ordinary kill never pays for a rank, even at the end of a hunt");

        var roster=new List<Hunt.Mob>();
        for(int i=0;i<hunt.Count;i++)roster.Add(hunt.At(i));
        roster.Sort((a,b)=>a.Level!=b.Level?a.Level.CompareTo(b.Level):a.Id.CompareTo(b.Id));
        // Explore at most two levels ahead, without respawn farming,
        // bonus collectibles, cleared bells or first hearth bonuses.
        var run=new Journey();
        int kills=0,elites=0,last=0;
        int firstBlock=0;
        bool seated=true;
        foreach(var m in roster)
        {
            if(run.level>=38)break;
            if(m.Level>run.level+2){firstBlock=m.Level;break;}
            if(m.Level<run.level-4)continue;
            int start=run.level;
            run.Earn(Reward(m.Level,run.Potential,m.Elite));
            kills++;
            if(m.Elite)elites++;
            seated&=start==run.level && run.Valid();
            if(run.Potential==start)continue;
            run.Meditate();
            if(run.level<=8 || run.level%4==0 || run.level>=38)
                Debug.Log($"Pace level {run.level} after {kills} different enemies ({elites} guardians), {kills-last} since previous level, {run.xp} banked");
            last=kills;
        }
        check(seated && run.level>=38 && kills>205 && kills<480 && run.Free==run.level-1,
            $"without repeat kills, reaches level {run.level} in {kills} encounters, first blocked band {firstBlock}");
        // A player who skips named fights can still progress by resting.
        var reclear=new Journey();
        int total=0,max=0;
        for(int i=1;i<38;i++)
        {
            int matches=0;
            for(int j=Math.Max(1,i-2);j<=i+2;j++)matches+=enemies[j];
            if(matches==0)break;
            int count=0;
            while(reclear.Potential==i && count<22)
            {
                int rank=0,choice=count%matches;
                for(int j=Math.Max(1,i-2);j<=i+2;j++)
                    if((choice-=enemies[j])<0){rank=j;break;}
                reclear.Earn(Reward(rank,i,false));
                count++;
            }
            reclear.Meditate();
            total+=count;
            max=Math.Max(max,count);
        }
        check(reclear.level==38 && total>280 && max<=13,
            $"common foes only, level {reclear.level} after {total} kills, most for one point {max}");
    }
}
