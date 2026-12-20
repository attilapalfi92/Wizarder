using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // A new expedition begins at the nearest known fire. Follow the
    // actual trail survey in from the north and walk out on a different
    // road. The ground controller, not the route, determines elevation.
    static (Vector3[] enter,Vector3[] exit) LegacyRoad(int id)
    {
        List<Vector3> enter=new(),exit=new();
        static void Trail(List<Vector3> path,Vector2[] road,int start,int end)
        {
            for(int i=start;;i+=start>end?-1:1)
            {
                var q=road[i];
                path.Add(new(q.x,Marches.Height(q.x,q.y),q.y));
                if(i==end)break;
            }
        }
        if(id==Hunt.Rook)
        {
            Trail(enter,Rookery.GateRoad,0,Rookery.GateRoad.Length-1);
            Trail(exit,Rookery.Retreat,0,Rookery.Retreat.Length-1);
        }
        else if(id==Hunt.Barrow)
        {
            var w=Westreach.Trails;
            Trail(enter,w[0],16,19);
            Trail(enter,w[2],5,4);
            Trail(enter,w[16],1,w[16].Length-1);
            Trail(exit,w[17],w[17].Length-2,0);
            Trail(exit,w[3],7,7);
        }
        else
        {
            var e=Eastreach.Trails;
            Trail(enter,e[5],8,6);
            enter.Add(Cistern.Approaches[0][1]);
            enter.Add(Cistern.Gate);
            exit.Add(Cistern.Approaches[1][1]);
            Trail(exit,e[9],3,0);
        }
        // Fight along each leg, not just when reaching a distant bend.
        static Vector3[] Stops(List<Vector3> nodes)
        {
            var path=new List<Vector3>{nodes[0]};
            for(int j=1;j<nodes.Count;j++)
            {
                var a=nodes[j-1];var b=nodes[j];
                int steps=Max(1,CeilToInt((a-b).magnitude/19));
                for(int i=1;i<steps;i++)
                {
                    var q=Vector3.Lerp(a,b,i/(float)steps);
                    q.y=Marches.Height(q.x,q.z);
                    path.Add(q);
                }
                path.Add(b);
            }
            return path.ToArray();
        }
        return (Stops(enter),Stops(exit));
    }
}
