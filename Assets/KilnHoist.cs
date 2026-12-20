using System.Collections.Generic;
using UnityEngine;
using Part=Structures.Section;

// Once the brake chain gives way, the iron weight runs down its guide.
// The shutter is still an ordinary destructible structure, including while
// it moves. Taking out the weight first leaves a direct breach as a fallback.
internal sealed class KilnHoist:MonoBehaviour
{
    internal const string Frame="Annealing crane",Ballast="Furnace counterweight",Sheave="Casting drum";
    internal const float Travel=4.05f;
    Part chain,shutter,weight,wheel;
    float elapsed;
    internal float Raised {get;private set;}

    internal static KilnHoist Mount(Part frame,Part chain,Part shutter,Part weight,Part wheel)
    {
        var lift=frame.obj.AddComponent<KilnHoist>();
        lift.chain=chain;
        lift.shutter=shutter;
        lift.weight=weight;
        lift.wheel=wheel;
        chain.obj.AddComponent<KilnLatch>().arm=lift;
        lift.Close();
        return lift;
    }
    internal static void Replica(Dictionary<Part,Part> sample)
    {
        if(sample==null)return;
        Part Find(string name)
        {
            foreach(var copy in sample.Values)if(copy.obj.name==name)return copy;
            return null;
        }
        var frame=Find(Frame);var trigger=Find(LanternKilns.Chain);var shutter=Find(LanternKilns.Lift);
        var ballast=Find(Ballast);var wheel=Find(Sheave);
        if(frame!=null && trigger!=null && shutter!=null && ballast!=null && wheel!=null)
            Mount(frame,trigger,shutter,ballast,wheel);
    }

    void Pose(float up)
    {
        Raised=up;
        var travel=transform.TransformVector(Vector3.up*up);
        shutter.obj.transform.position=transform.position+travel;
        weight.obj.transform.position=transform.position-travel;
        wheel.obj.transform.SetPositionAndRotation(transform.TransformPoint(new(1.094f,8.94f,0)),
            transform.rotation*Quaternion.AngleAxis(-up*53.4f,Vector3.right));
    }
    internal void Close()
    {
        elapsed=0;
        Pose(0);
    }
    internal void Advance(float dt)
    {
        if(!chain.Broken || Raised>=Travel || weight.Broken || wheel.Broken)return;
        elapsed+=dt;
        Pose(Mathf.Min(Travel,4.52f*elapsed*elapsed));
    }
    void Update()=>Advance(Time.deltaTime);
}
