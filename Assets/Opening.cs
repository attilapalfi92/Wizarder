using UnityEngine;
using System.Collections.Generic;
using static InkUI;
using static UnityEngine.TextAnchor;

// Progress advances at actual scene construction boundaries. Only a
// visible player yields frames between them. Batch runs build in one go.
public sealed partial class Courtyard
{
    string loading;
    double stageAt;
    int stageNumber;
    const int StageCount=19;

    void Loading(string title)
    {
        double now=Time.realtimeSinceStartupAsDouble;
        if(loading!=null)Debug.Log($"Arrival {stageNumber} / {loading} {(now-stageAt)*1000:F0} ms");
        loading=title;
        stageAt=now;
        stageNumber++;
    }

    void DrawOpening(float w,float h)
    {
        ui??=new InkUI();
        float x=w*.5f,y=h*.575f;
        Box(0,0,w,h,A(Void,.23f));
        Image(new(-w*.18f,y-h*.24f,w*1.36f,h*.99f),ui.pen.band,A(Void,.85f));
        Box(0,0,w,3,A(Copper,.67f));Box(0,h-3,w,3,A(Copper,.67f));
        ui.Rule(new(x,y-76),384,A(Gold,.86f));
        ui.Type(0,y-60,w,"W I Z A R D E R",78,Paper,MiddleCenter,true,true);
        ui.Type(0,y+45,w,"T H E    M A R C H E S    O F    O R R A",15,Gold,MiddleCenter,false,true);
        for(int school=0;school<4;school++)
        {
            Vector2 p=new(x+(school-1.5f)*54,y+115);
            Color tint=Studies.Ink[school];
            ui.Halo(p,62,A(tint,.084f));
            ui.Icon(p,27,Studies.Paths[school][0],tint);
        }
        float progress=Mathf.Clamp01((float)stageNumber/StageCount);
        float lower=h-89;
        Box(x-181,lower,362,1,A(Copper,.38f));
        Box(x-181,lower,362*progress,1,A(Gold,.84f));
        Diamond(new(x-181+362*progress,lower),5,Gold);
        ui.Type(0,lower+15,w,"Loading     ·     "+loading,15,Paper,MiddleCenter);
        GUI.color=Color.white;
    }
}

// Scene generation owns its own deterministic random sequence. Return
// Unity's global state to the engine before rendering each progress frame.
internal static class WorldStages
{
    internal static IEnumerable<string> Run(IEnumerator<string> work,Random.State sequence)
    {
        using(work)
        while(true)
        {
            var saved=Random.state;
            try
            {
                Random.state=sequence;
                if(!work.MoveNext())yield break;
                sequence=Random.state;
            }
            finally{Random.state=saved;}
            yield return work.Current;
        }
    }
}
