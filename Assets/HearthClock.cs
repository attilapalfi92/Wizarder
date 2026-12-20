using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

// A sighting instrument stands off the trail at every ordinary hearth.
// The same two cooked meshes are shared by all the sockets and dials.
internal sealed partial class Hearthfires
{
    internal const string Pedestal="Hearth alidade stand",Wheel="Hearth astrolabe";
    internal const float Axis=1.963f;
    readonly Section[] stands=new Section[LensStop+1],wheels=new Section[LensStop+1];
    readonly bool[] flame=new bool[LensStop+1];
    internal Section Stand(int index)=>stands[index];
    internal Section Dial(int index)=>wheels[index];
    internal bool Beacon(int index)=>flame[index];
    static readonly Color blue=new(.035f,.182f,.243f,.628f),
        enamel=new(.118f,.45f,.373f,.718f),ruby=new(.451f,.103f,.046f,.65f);

    static void ForgeStand(Shape m)
    {
        m.Band(iron,20,0,(.15f,.21f,.21f,0),(.39f,.191f,.191f,0),
            (.63f,.101f,.101f,0),(1.07f,.153f,.153f,0),(1.23f,.246f,.246f,0));
        m.Band(blue,28,.067f,(.298f,.166f,.166f,0),(.461f,.222f,.222f,0),
            (.552f,.167f,.167f,0),(.82f,.113f,.113f,0),(1.063f,.164f,.164f,0));
        foreach(float y in new[]{.332f,.49f,1.045f,1.154f,1.213f})
        {
            float r=y<.4f?.216f:y<.6f?.236f:y<1.1f?.184f:.25f;
            m.Band(gold,20,.015f,(y-.034f,r*.84f,r*.84f,0),(y-.011f,r,r,0),
                (y+.026f,r,r,0),(y+.051f,r*.818f,r*.818f,0));
        }
        for(int i=0;i<6;i++)
        {
            var foot=Arm(i*Tau/6+.24f);
            m.Curve(foot*.358f+Up*.151f,foot*.326f+Up*.61f,foot*.144f+Up*.962f,.061f,.012f,brass);
            m.Gem(foot*.225f+Up*.462f,.039f,i%2==0?enamel:ruby);
            m.Spindle(foot*.148f+Up*.97f,foot*.391f+Up*1.34f,.043f,.009f,gold);
        }
        var hub=Up*Axis;
        foreach(int sign in new[]{-1,1})
        {
            var side=Vector3.right*sign;
            var axle=hub+side*.717f;
            m.Curve(Up*1.145f,side*.614f+Up*1.215f,axle,.136f,.047f,brass,13,8);
            m.Curve(Up*1.106f,side*.728f+Up*1.236f,axle,.045f,.017f,gold,11);
            m.Spindle(axle-side*.192f,axle+side*.123f,.041f,.063f,iron,10);
            m.Ball(axle,new(.108f,.112f,.094f),gold,10);
            m.Gem(axle+side*.117f,.068f,ruby);
            for(int i=0;i<4;i++)
            {
                float u=i/4f;
                var p=side*(.513f+.178f*u)+Up*(1.433f+.47f*u);
                var end=p+side*(.216f-.128f*u)+Up*.167f;
                m.Curve(p,end-Up*.22f,end,.047f,.003f,i%2==0?enamel:gold,5);
            }
        }
    }
    static void ForgeWheel(Shape m)
    {
        var f=Vector3.forward;
        // The outer ecliptic and the inner, tipped meridian are held by
        // two capped trunnions. The pointer has a counterweight below.
        m.Seam(t=>Arch(t*Tau)*.566f,48,.029f,brass,8);
        m.Seam(t=>new Vector3(.517f*Cos(t*Tau),.421f*Sin(t*Tau),-.292f*Sin(t*Tau)),44,.023f,blue,6);
        m.Seam(t=>Arch(t*Tau)*.279f,36,.022f,gold,6);
        for(int i=0;i<12;i++)
        {
            var v=Arch(i*Tau/12);
            m.Gem(v*.517f,.047f,i%3==0?ruby:enamel);
            m.Spindle(v*.27f,v*.46f,.017f,.006f,i%2==0?brass:gold,5);
            if(i%3!=0)continue;
            m.Curve(v*.316f,v*.677f+f*.187f,v*.807f,.045f,.002f,gold,6,5);
        }
        m.Spindle(-f*.172f,f*.226f,.08f,.077f,iron,12);
        m.Ball(Vector3.zero,new(.159f,.159f,.126f),brass,14);
        m.Ball(f*.103f,new(.106f,.106f,.116f),enamel,14);
        var bearing=Arch(1.207f);
        m.Spindle(f*.139f-bearing*.292f,f*.139f+bearing*.767f,.048f,.007f,gold,8);
        m.Gem(f*.139f-bearing*.269f,.073f,ruby);
        for(int k=0;k<5;k++)
        {
            float a=.988f+k*.282f;
            var pin=Arch(a);
            m.Spindle(pin*.569f-f*.041f,pin*(k==2?.944f:.833f)-f*.041f,.035f,.007f,brass);
            m.Gem(pin*.668f-f*.049f,.04f,enamel);
        }
    }

    static Vector3 Site(int index)
    {
        var centre=At(index);
        Vector3 choice=centre+Vector3.right*2.91f;
        float score=float.NegativeInfinity;
        // Leave the northern arrival and the centre completely free. Seek
        // a shoulder with little cross-slope, away from the surveyed track.
        for(int ring=0;ring<3;ring++)
        for(int j=0;j<16;j++)
        {
            var radial=Arm(j*Tau/16);
            if(radial.z>.46f)continue;
            var p=centre+radial*(2.57f+ring*.344f);
            float x=p.x,z=p.z;
            p.y=Marches.Height(x,z);
            float rough=Max(Abs(p.y-Marches.Height(x+.62f,z)),Abs(p.y-Marches.Height(x-.62f,z)));
            rough=Max(rough,Max(Abs(p.y-Marches.Height(x,z+.62f)),Abs(p.y-Marches.Height(x,z-.62f))));
            float grade=Min(3.55f,Marches.RoadDistance(x,z))+.77f*Abs(radial.x)-4*rough
                -.54f*Abs(p.y-centre.y)-.109f*ring+.041f*Sin(index*11+j*17);
            if(grade<=score || Physics.CheckCapsule(p+Up*.925f,p+Up*2.237f,.851f,
                Physics.DefaultRaycastLayers & ~(1<<12),QueryTriggerInteraction.Ignore))continue;
            score=grade;choice=p;
        }
        choice.y=Marches.Height(choice.x,choice.z);
        return choice;
    }

    void Ordinary(Breakables world,Material metal,Shape foot,Shape head)
    {
        ForgeStand(foot);
        ForgeWheel(head);
        var stand=foot.Bake(Pedestal);
        var circle=head.Bake(Wheel);
        Physics.SyncTransforms();
        for(int i=0;i<LensStop;i++)
        {
            var parent=bases[i]=new GameObject(Name(i)+" instrument").transform;
            var spot=Site(i);
            var facing=At(i)+Vector3.forward*3.32f-spot;
            facing.y=0;
            parent.SetPositionAndRotation(spot,Quaternion.LookRotation(facing));
            GameObject Part(Mesh mesh,float h)
            {
                var obj=new GameObject(mesh.name);
                obj.transform.SetParent(parent,false);
                obj.transform.localPosition=Up*h;
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial=metal;
                return obj;
            }
            var basePlate=Part(stand,0);
            var astrolabe=Part(circle,Axis);
            rings[i]=astrolabe.transform;
            // The slender shaft is one iron bearing. A full-width cut must
            // release the dial at once instead of leaving it over empty air.
            var bearing=stands[i]=world.buildings.Register(basePlate,1,material:SpellLoad.Material.Iron);
            wheels[i]=world.buildings.Register(astrolabe,1,bearing,SpellLoad.Material.Iron);
            bearing.kgPerMetre=34;
            wheels[i].kgPerMetre=12;
        }
    }
}

internal sealed partial class ReviewObjects
{
    static partial void HearthAnnex(Annex a)
    {
        a.Group("Hearth astrolabe",-38,168,Marches.Hearths[0],0,1.28f,6,
            Hearthfires.Pedestal,Hearthfires.Wheel);
    }
}
