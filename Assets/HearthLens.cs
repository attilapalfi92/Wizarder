using UnityEngine;
using static UnityEngine.Mathf;

// The Last Lens stands beyond the compass point. Its physical cradle and
// rotating rim can fall, while the projection still accepts alignment.
internal sealed partial class Hearthfires
{
    internal const string LensPlinth="The Last Lens brazier",LensRim="The Last Lens dial";
    const float LensScale=2.18f;
    internal bool Projected=>wheels[LensStop].Broken && bases[LensStop].gameObject.activeInHierarchy;

    void MountLens(Breakables world,Material alloy,Shape seat,Shape dial)
    {
        int i=LensStop;
        var spot=At(i)+Vector3.back*2.65f;
        spot.y=Marches.Height(spot.x,spot.z);
        var root=bases[i]=new GameObject("The Last Lens").transform;
        root.position=spot;
        var basis=seat.Mount(root,Vector3.zero,alloy,LensPlinth);
        var ring=rings[i]=dial.Mount(root,Up*(1.34f*LensScale),alloy,LensRim);
        basis.localScale=ring.localScale=Vector3.one*LensScale;
        // Moving concave geometry uses a kinematic body. The ring alone
        // turns, so the stand remains a stationary static collider.
        var axle=ring.gameObject.AddComponent<Rigidbody>();
        axle.isKinematic=true;
        axle.useGravity=false;
        var bearing=stands[i]=world.buildings.Register(basis.gameObject,2,material:SpellLoad.Material.Iron);
        var wheel=wheels[i]=world.buildings.Register(ring.gameObject,1,bearing,SpellLoad.Material.Iron);
        bearing.kgPerMetre=76;
        wheel.kgPerMetre=19;
    }
    Vector3 LensSite()
    {
        var p=bases[LensStop].position;
        if(stands[LensStop].Broken)p.y=Marches.Height(p.x,p.z);
        return p;
    }
    void TurnLens(Vector3 focus,Color color,float time)
    {
        var spin=Quaternion.Euler(13*Cos(time+LensStop),time*27+LensStop*61,14*Sin(time*.61f));
        if(!Projected)
        {
            rings[LensStop].SetPositionAndRotation(focus,spin);
            return;
        }
        // A broken astrolabe leaves only light in the original orbit.
        Vector3 Point(float a)=>focus+spin*(Arch(a)*1.116f);
        Vector3 Cross(float a)=>focus+spin*new Vector3(.997f*Cos(a),.527f*Sin(a),.792f*Sin(a));
        for(int j=0;j<48;j++)
        {
            float a=Tau*j/48,b=Tau*(j+1)/48;
            glints.Line(Point(a),Point(b),.033f,color*1.21f);
            if(j%6!=5)glints.Line(Cross(a),Cross(b),.026f,color*.84f);
            if(j%2!=0)continue;
            var p=Point(a);
            glints.Line(p,p+(p-focus)*(j%12==0?.38f:.114f),.052f,color*1.49f,.04f);
            if(j%12==0)glints.Glow(p,.261f,color*.86f);
        }
    }
}
