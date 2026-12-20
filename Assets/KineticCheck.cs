using UnityEngine;

// Use a real loose hull, including predictive collision detection and
// the same mass as a fallen Kite Stair deck. Nothing strikes the receiver
// except the fragment. Inspect the solver's queue before draining it.
internal sealed partial class Structures
{
    internal int traceEntries;
    internal float traceSolved;

    internal Rigidbody SendTestBlock(Section wall,Vector3 start,Vector3 velocity)
    {
        var block=new Masonry();
        block.Block(Vector3.zero,Vector3.one,Color.gray);
        Loose(wall,block.Geometry("Contact cube"),start,Vector3.zero,false,mass:15384.9f);
        var body=LastLoose.attachedRigidbody;
        body.useGravity=false;
        body.position=start;
        body.linearVelocity=velocity;
        return body;
    }
}

public sealed partial class Courtyard
{
    void CheckTransfers(Vector3 site,System.Action<bool,string> check)
    {
        var world=props.buildings;
        var root=new GameObject("Impact receivers");
        var saved=Physics.simulationMode;
        try
        {
            Physics.simulationMode=SimulationMode.Script;
            for(int i=0;i<4;i++)
            {
                bool skim=i==0;
                var at=site+Vector3.right*(22*i);
                var m=new Masonry();
                m.Block(Vector3.zero,skim?new(14,4,.5f):new(8,.5f,5),Color.gray);
                var obj=m.Build($"Test receiver {i}",stone);
                obj.transform.SetParent(root.transform,false);
                obj.transform.position=at;
                var part=world.Register(obj,6);
                world.traceContact=part;
                world.traceEntries=0;
                world.traceSolved=0;
                float gap=i switch {1=>.73f,2=>1.933f,_=>2.432f};
                var start=at+(skim?new Vector3(-3,0,-.756f):Vector3.up*(.75f+gap));
                var motion=skim?new Vector3(16.15f,0,.073f):Vector3.down*16.15f;
                var body=world.SendTestBlock(part,start,motion);
                Physics.SyncTransforms();
                for(int step=0;step<16 && part.queuedDamage==0;step++)Physics.Simulate(.02f);
                int queued=part.queuedDamage;
                float speed=body.linearVelocity.magnitude;
                world.traceContact=null;
                world.Tick();
                body.gameObject.SetActive(false);
                bool good=skim?queued==0 && !part.Broken && speed>14 && world.traceSolved<1.5f:
                    queued==part.capacity && part.Broken && world.traceSolved>6;
                check(world.traceEntries>0 && good,$"kinetic {(skim?"glance":"drop")} {i} solved "+
                    $"{world.traceSolved:F2} m/s, {world.traceEntries} contacts, queue {queued}/{part.capacity}, "+
                    $"remaining speed {speed:F2} m/s");
            }
        }
        finally
        {
            world.traceContact=null;
            Physics.simulationMode=saved;
        }
        ResetCourt();
        root.SetActive(false);
    }
}
