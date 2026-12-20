using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

// The signed junctions alternate with small versions of Dawnwatch's
// sounding board. The tuning pin at the end of the beam points uphill.
internal static partial class PassHarp
{
    internal const string Title="Harp of the pass",Plinth="Basalt harp foot",
        Bow="Bronze harp bow",Vane="Summit pointer",Lamp="Amber chime";
    internal static readonly int[] Bends={2,3,6,7,8,9,11};
    internal static Vector3 Knot(int k)
    {
        var p=FarSouth.Roads[22][k];
        return new(p.x,Marches.Height(p.x,p.z),p.z);
    }
    internal static Quaternion Aim(int k)
    {
        var d=Knot(k+1)-Knot(k);
        return Quaternion.Euler(0,Atan2(-d.z,d.x)*Rad2Deg,0);
    }
    internal static Vector3 Approach(int k,int side,float distance)
    {
        var p=Vector3.MoveTowards(Knot(k),Knot(k+side),distance);
        return new(p.x,Marches.Height(p.x,p.z)+1.77f,p.z);
    }

    // Search after the scree, trees and hard shoulders have been placed.
    // At a hairpin, a clear socket can still hide the pointer edge-on to
    // an ascending traveller. Score that view and the reverse approach.
    static bool Edge(int bend,Quaternion turn,out Vector3 spot)
    {
        const int mask=Physics.DefaultRaycastLayers & ~(1<<12);
        float best=float.MaxValue;
        spot=default;
        var corner=Knot(bend);
        var across=turn*X;
        var face=turn*Z;
        var below=Approach(bend,-1,13);
        var above=Approach(bend,1,13);
        var far=Approach(bend,-1,38);
        for(int j=0;j<7;j++)
        for(int i=0;i<32;i++)
        {
            float a=i*PI/16+j*.157f;
            var p=corner+new Vector3(Cos(a),0,Sin(a))*(5.9f+j*.71f);
            float gap=Marches.RoadDistance(p.x,p.z);
            if(gap<5.2f || !Marches.SignClear(new(p.x,p.z)))continue;
            p.y=Marches.Height(p.x,p.z);
            var head=p+across*1.63f;
            if(Marches.RoadDistance(head.x,head.z)<4.12f)continue;
            var at=p+Y*Eye;
            float angle=Abs(Vector3.Dot(face,(below-at).normalized));
            float back=Abs(Vector3.Dot(face,(above-at).normalized));
            float score=.25f*j+Abs(p.y-corner.y-.25f)+3.6f*(1-angle)+1.89f*(1-back);
            if(score>=best)continue;
            bool level=true;
            for(int h=0;h<8;h++)
            {
                float u=h*PI/4;
                float rise=Marches.Height(p.x+.415f*Cos(u),p.z+.415f*Sin(u))-p.y;
                if(rise<-.394f || rise>.264f){level=false;break;}
            }
            if(!level || Physics.CheckCapsule(p+Y*.584f,p+Y*1.28f,.457f,mask,QueryTriggerInteraction.Ignore) ||
                Physics.CheckCapsule(p+Y*Eye,p+Y*2.716f,.948f,mask,QueryTriggerInteraction.Ignore) ||
                Physics.CheckCapsule(p+Y*Beam,p+Y*Beam+across*1.597f,.432f,mask,QueryTriggerInteraction.Ignore))continue;
            if(Physics.CheckCapsule(below,at,.152f,mask,QueryTriggerInteraction.Ignore) ||
               Physics.CheckCapsule(above,at,.152f,mask,QueryTriggerInteraction.Ignore))continue;
            if(Physics.Linecast(far,at,mask,QueryTriggerInteraction.Ignore))score+=1.4f;
            if(score>=best)continue;
            best=score;
            spot=p;
        }
        return best<float.MaxValue;
    }

    internal static void Place(Transform parent,Structures buildings)
    {
        var metal=new Material(Resources.Load<Shader>("EastreachStone")){name="Pass bronze"};
        metal.SetFloat("_North",1);
        var glow=new Material(Resources.Load<Shader>("SouthBeacon"));
        var foot=Foot();
        var west=Horn(-1);
        var east=Horn(1);
        var vane=Pointer();
        var lantern=Chime();
        foreach(int k in Bends)
        {
            var turn=Aim(k);
            if(!Edge(k,turn,out var spot))
            {
                Debug.LogWarning($"No safe shoulder for pass harp at {Knot(k)}");
                continue;
            }
            Section Part(Mesh shape,Fabric kind,Section lower=null,int strength=1)
            {
                var go=new GameObject(shape.name);
                go.transform.SetParent(parent,false);
                go.transform.SetPositionAndRotation(spot,turn);
                go.AddComponent<MeshFilter>().sharedMesh=shape;
                go.AddComponent<MeshRenderer>().sharedMaterial=metal;
                return buildings.Register(go,strength,lower,kind);
            }
            var leg=Part(foot,Fabric.Stone,strength:3);
            var left=Part(west,Fabric.Iron,leg);
            var right=Part(east,Fabric.Iron,leg);
            // The light swings from the beam. Lose either mortise and
            // both beam and lamp come down, leaving the other bow standing.
            var beam=Part(vane,Fabric.Iron,left);
            right.above.Add(beam);
            var bell=Part(lantern,Fabric.Glass,beam);
            var light=new LanternGlass();
            light.Add(Y*Eye,1.21f,new(1.72f,.683f,.143f),LanternGlass.Kind.Halo);
            light.Attach(glow,bell.obj.transform,bell.obj.layer);
        }
    }
}

internal sealed partial class ReviewObjects
{
    static void PassHarpAnnex(Annex a)
    {
        var p=PassHarp.Knot(7);
        a.Group(PassHarp.Title,33,300,new(p.x,p.z),PassHarp.Aim(7).eulerAngles.y+164,1,16,
            PassHarp.Plinth,PassHarp.Bow,PassHarp.Vane,PassHarp.Lamp);
    }
}
