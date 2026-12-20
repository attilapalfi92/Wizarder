using UnityEngine;
using static UnityEngine.Mathf;

// A second, suspended instrument above the player's small summit dial.
// Before alignment its planes precess independently. Turning the Last Lens
// brings the sighting arms into register and uncovers the central star.
internal sealed class Orrery : MonoBehaviour
{
    static readonly int Aligned=Shader.PropertyToID("_LensAligned"),Iris=Shader.PropertyToID("_Iris");
    readonly Transform[] planes=new Transform[4];
    float aperture,precession;
    bool study;
    static readonly Color Brass=new(.75f,.37f,.093f),Inlay=new(.11f,.19f,.21f),
        Light=new(2.15f,2.15f,2.15f,0),Silver=new(.67f,.74f,.79f);
    static Vector3 Radial(float a)=>new(Cos(a),Sin(a),0);

    internal static void Build(Vector3 at,Material glass,Structures walls)
    {
        var obj=new GameObject("The suspended observatory");
        obj.transform.position=at;
        var lens=obj.AddComponent<Orrery>();
        var alloy=new Material(Resources.Load<Shader>("Orrery"));
        const float Tau=2*PI;
        for(int k=0;k<4;k++)
        {
            var dial=new Shape();
            float r=9.28f-k*1.79f;
            Color metal=k%2==0?Brass:Silver;
            dial.Seam(t=>Radial(Tau*t)*r,96,.23f,Inlay,8);
            for(int side=-1;side<=1;side+=2)
            {
                var edge=Vector3.forward*(side*.181f);
                dial.Seam(t=>Radial(Tau*t)*r+edge,96,.094f,metal,7);
                dial.Seam(t=>Radial(Tau*t)*(r-.37f)+edge*.5f,96,.034f,Light,5);
            }
            int ticks=72-12*k;
            var gleams=new LanternGlass();
            for(int j=0;j<ticks;j++)
            {
                var arm=Radial(j*Tau/ticks);
                bool cardinal=j%(ticks/4)==0;
                float length=cardinal?(k==0?2.58f:1.19f):j%3==0?.72f:.4f;
                dial.Spindle(arm*r,arm*(r+length),cardinal?.37f:.082f,.014f,metal);
                if(cardinal)
                {
                    for(int side=-1;side<=1;side+=2)
                    {
                        var link=Radial((j+side*1.4f)*Tau/ticks);
                        dial.Curve(arm*(r+length*.71f),link*(r+length*.23f),link*r,.075f,.15f,metal);
                    }
                    dial.Ball(arm*r,.35f*Vector3.one,Light,12);
                    gleams.Add(arm*r,2.83f,Color.white*.87f,LanternGlass.Kind.Lens);
                }
                else if(j%3==0)
                {
                    dial.Gem(arm*(r-.35f),.22f,metal);
                    dial.Spindle(arm*(r-.16f),arm*(r-.56f),.067f,.012f,metal);
                }
            }
            var ring=lens.planes[k]=dial.Mount(obj.transform,Vector3.zero,alloy,"Sighting rings");
            walls.Register(ring.gameObject,4);
            gleams.Attach(glass,ring);
        }
        var iris=new Shape();
        iris.Ball(Vector3.zero,Vector3.one*2.12f,new Color(.01f,.01f,.02f,-1),64);
        for(int j=0;j<2;j++)
        {
            float radius=2.29f+j*.25f;
            iris.Seam(t=>Radial(t*Tau)*radius,96,j==0?.089f:.042f,Light,7);
        }
        var pupil=iris.Mount(obj.transform,Vector3.zero,alloy,"The eclipsed star");
        walls.Register(pupil.gameObject,4);
        pupil.localRotation=Quaternion.Euler(18,0,0);
        var aura=new LanternGlass();
        aura.Add(Vector3.zero,15,Color.white*1.43f,LanternGlass.Kind.Lens);
        aura.Add(Vector3.zero,21,Color.white*.78f,LanternGlass.Kind.Lens,.023f);
        aura.Add(Vector3.up*32,1.43f,Color.white*.53f,LanternGlass.Kind.Lens,32);
        for(int j=0;j<85;j++)
        {
            float a=j*2.4f;
            var v=new Vector3(9*Cos(a),8*Sin(4.74f*a),9*Sin(a));
            aura.Add(v,.21f+.33f*Abs(v.y/8),Color.white,LanternGlass.Kind.Lens);
        }
        aura.Attach(glass,pupil);
        lens.Update();
    }

    // A developer model has its own rotating colliders. Its motion
    // must never read the quest flag or write to the summit sky.
    internal static void Study(Transform room,Transform[] rings)
    {
        if(rings.Length!=4)return;
        var model=room.gameObject.AddComponent<Orrery>();
        model.study=true;
        model.precession=17;
        rings.CopyTo(model.planes,0);
        model.Turn(0);
    }

    void Update()=>Turn(Time.deltaTime);

    internal void Turn(float elapsed)
    {
        if(!study)aperture=MoveTowards(aperture,Clamp01(Shader.GetGlobalFloat(Aligned)),elapsed*.39f);
        if(aperture==0)precession+=elapsed;
        float t=precession;
        float open=SmoothStep(0,1,aperture);
        if(!study)Shader.SetGlobalFloat(Iris,open);
        for(int k=0;k<planes.Length;k++)
        {
            float direction=k%2==0?1:-1;
            float x=17+(1-open)*(4+k*17)*Cos(t*.084f+k*1.49f);
            float y=(1-open)*(18+k*18)*Sin(k*2.4f-t*.093f);
            var tilt=Quaternion.Euler(x,y,0);
            var free=Quaternion.AngleAxis(t*(5+k*3)*direction,Vector3.forward);
            var fixedArms=Quaternion.AngleAxis(k*45,Vector3.forward);
            planes[k].localRotation=tilt*Quaternion.Slerp(free,fixedArms,open);
        }
    }
}
