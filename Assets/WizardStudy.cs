using UnityEngine;
using static UnityEngine.Mathf;

// The Archive plays only the character motion. No spell objects, resource
// costs, selection changes or hit queries are involved in a rehearsal.
internal sealed partial class Wizard
{
    int study,studyReleases;
    float studyTime=-1,studyLength;
    internal string StudyName=>Grimoire.Book[study].name;
    internal float StudyProgress=>studyTime<0?-1:Clamp01(studyTime/studyLength);
    internal int StudySpell { get=>study;set=>study=value; }
    internal float StudyLength=>studyLength;
    internal void EndStudy()=>ResetPose();
    internal void NextStudy()
    {
        EndStudy();
        study=(study+1)%Grimoire.Book.Length;
    }

    // A second tap shows the returning stroke. The blade plays all four
    // banks in sequence, including the return from the overhead stroke.
    const float BladePhrase=.34f+.31f+.32f+.44f;
    internal void PlayStudy()
    {
        EndStudy();
        studyTime=0;
        studyLength=study==Grimoire.Blade?BladePhrase+.21f:
            Grimoire.Book[study].seconds*(Grimoire.Automatic(study)?2:1)+.76f;
    }

    void StudyCut(int cut,float progress)
    {
        Cut=cut;
        CutProgress=progress;
        JoinedCut=cut>0;
        AttackWeight=(cut==0?Smooth(progress/.19f):1)*
            (cut==3?Smooth((1-progress)/.31f):1);
    }

    internal void PoseStudy(Vector3 at,float yaw,bool held,float dt=-1,float rate=.73f)
    {
        if(studyTime>=0 && (held || studyTime>=studyLength))EndStudy();
        Cut=-1;
        float charge=0,age=10;
        if(studyTime<0)
        {
            if(held)
            {
                if(study==Grimoire.Blade)StudyCut(0,.39f);
                else if(study==Grimoire.Moths)age=.073f;
                else charge=1;
            }
            Pose(at,yaw,charge,age,true,study,0);
            return;
        }
        float t=studyTime;
        // The world is paused. Slow the clip enough to read short wrist
        // changes while still responding to mouse rotation in real time.
        float step=rate*Min(.066f,dt<0?Time.unscaledDeltaTime:dt);
        gait.dt=step;
        if(study==Grimoire.Blade)
        {
            if(t<.34f)StudyCut(0,t/.34f);
            else if(t<.65f)StudyCut(1,(t-.34f)/.31f);
            else if(t<.97f)StudyCut(2,(t-.65f)/.32f);
            else if(t<BladePhrase)StudyCut(3,(t-.97f)/.44f);
        }
        else
        {
            float length=Grimoire.Book[study].seconds;
            int count=Grimoire.Automatic(study)?2:1;
            if(studyReleases<count && t>=(studyReleases+1)*length)
            {
                Release(study);
                studyReleases++;
            }
            float local=t-studyReleases*length;
            if(studyReleases>0)age=local;
            if(studyReleases<count && length>0)charge=Clamp01(local/length);
        }
        Pose(at,yaw,charge,age,true,study,0);
        studyTime=Min(studyTime+step,studyLength);
    }
}
