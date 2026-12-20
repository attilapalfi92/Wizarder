using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // Photograph the actual field specimens before their first canopy
    // strike. Keep their LOD, wind, lighting, terrain and neighbours.
    void PortraitTrees(Breakables.Part tree)
    {
        string name=tree.obj.name;
        if(name is not ("Amber ash" or "Hartwood ash" or "Silver fir" or "Fen cypress"))return;
        string key="Grove"+name.Split(' ')[0];
        var t=tree.obj.transform;
        var body=t.position;
        var bounds=tree.leaves.GetComponent<Renderer>().bounds;
        float height=bounds.max.y-body.y;
        float scale=tree.ashSize*t.lossyScale.y;
        var eye=transform.position;
        var turn=transform.rotation;
        // A crown collider covers only the dense heart of the sprays.
        // Test against the visual cover too, as a lens starting inside a
        // neighbouring tree sees no collider in the initial ray.
        var cover=new System.Collections.Generic.List<Bounds>();
        foreach(var other in props.Originals)
            if(other!=tree && other.leaves && (other.obj.transform.position-body).sqrMagnitude<44*44)
                cover.Add(other.leaves.GetComponent<Renderer>().bounds);
        void Take(string what,Vector3 centre,float distance,float angle,float tilt)
        {
            Vector3 from=eye;
            float best=float.MaxValue;
            for(int k=0;k<32;k++)
            {
                float bearing=angle+k*2.39996f;
                var at=centre+distance*new Vector3(Cos(bearing),tilt+.057f*(k/8),Sin(bearing));
                if(at.y<Marches.Height(at.x,at.z)+.37f)continue;
                float score=0;
                if(Physics.Linecast(at,centre,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && hit.collider!=tree.shape && hit.collider!=tree.crown)score=4;
                foreach(var b in cover)
                    for(int j=0;j<5;j++)if(b.SqrDistance(Vector3.Lerp(at,centre,j*.173f))<.69f)score+=1-.17f*j;
                if(score>=best)continue;
                from=at;best=score;
                if(best==0)break;
            }
            transform.SetPositionAndRotation(from,Quaternion.LookRotation(centre-from));
            Capture(key+what,tick:false);
        }
        Take("Grain",body+Vector3.up*(1.693f*scale),3.177f*scale,1.045f,.009f);
        Take("Habit",body+Vector3.up*(.491f*height),Max(1.18f*height,bounds.extents.magnitude*1.36f),1.839f,-.123f);
        transform.SetPositionAndRotation(eye,turn);
    }
}
