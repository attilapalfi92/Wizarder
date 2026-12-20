using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using static Rookery;

// A flight belongs to the physical loft it left. Duplicating a loft in
// the yard creates its own flock. Its wing hinges share the field meshes.
internal static partial class Rookery
{
    internal static CourierFlock Couriers {get; private set;}
    internal static CourierFlock StudyCouriers {get; private set;}
    internal static void CopyCouriers(Dictionary<Part,Part> map)
    {
        if(Couriers && map!=null)StudyCouriers=Couriers.Copy(map);
    }
    internal sealed partial class Works
    {
        void Keepers(Part home)
        {
            var perches=new Part[4];
            var body=MessengerBody();
            var feathers=new Mesh[4];
            for(int i=0;i<4;i++)
            {
                int s=i%2==0?-1:1;
                feathers[i]=WingMesh(s,i>=2);
                var obj=new GameObject(Messenger);
                obj.transform.SetParent(parent,false);
                var x=1.951f*s;
                var drop=i<2?.67f:2.218f;
                obj.transform.SetPositionAndRotation(home.obj.transform.position+new Vector3(x,drop,-2.656f),
                    Quaternion.Euler(0,180+s*9,0));
                obj.AddComponent<MeshFilter>().sharedMesh=body;
                obj.AddComponent<MeshRenderer>().sharedMaterial=surface;
                perches[i]=props.buildings.Register(obj,1,home,SpellLoad.Material.Wood);
            }
            Couriers=CourierFlock.Install(props,home,perches,feathers);
        }
    }
}

internal sealed class CourierFlock : MonoBehaviour
{
    sealed class Bird
    {
        internal Part part;
        internal Transform body;
        internal Vector3 home;
        internal Quaternion face;
        internal readonly Transform[] bones=new Transform[4];
        internal Vector3[] path;
        internal float age,span;
        internal bool moving;
        internal int beat;
        internal Vector3 At(float fraction)
        {
            float f=Clamp01(fraction)*(path.Length-1);
            int i=Min(FloorToInt(f),path.Length-2);
            float t=f-i;
            var a=path[Max(0,i-1)];var b=path[i];
            var c=path[i+1];var d=path[Min(i+2,path.Length-1)];
            return b+.5f*t*((c-a)+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
        }
        internal void Fold()
        {
            body.SetPositionAndRotation(home,face);
            moving=false;
            foreach(var bone in bones)bone.gameObject.SetActive(false);
        }

        // The leading edge pushes down first. The primaries trail the
        // elbow into the downstroke, then sweep back on the upstroke.
        internal void Soar(float t)
        {
            const float tau=2*PI;
            float turn=SmoothStep(0,1,InverseLerp(.884f,.998f,t));
            float open=SmoothStep(0,1,Min(t*14,(1-t)*10.5f));
            float wing=SmoothStep(0,1,Clamp01((open-.27f)*1.49f));
            float glide=SmoothStep(0,1,Clamp01((t-.35f)*15))*SmoothStep(0,1,Clamp01((.62f-t)*14));
            float k=t*24*tau-.88f;
            float stroke=Sin(k),flex=Sin(k-.86f);
            var q=At(t);var old=q-At(t-.018f);var next=At(t+.018f)-q;
            var dir=old+next;
            dir.y*=.59f;
            float bank=Clamp(Vector3.SignedAngle(old,next,Vector3.up)*-1.8f,-47,47);
            var faceTo=Quaternion.LookRotation(dir,Vector3.up)*
                Quaternion.Euler(3.1f*stroke*open,0,bank*wing);
            float mix=SmoothStep(0,1,Min(t*48,1))*(1-turn);
            float heave=(1-glide)*.029f*stroke*open;
            body.SetPositionAndRotation(q-Vector3.up*heave*body.lossyScale.x,Quaternion.Slerp(face,faceTo,mix));
            float main=Lerp(13+48*stroke,12,glide);
            float outer=Lerp(-8+26*flex,-13,glide);
            for(int i=0;i<4;i++)
            {
                int side=i%2==0?-1:1;
                if(i<2)
                {
                    float a=Lerp(67,9-9*flex,wing);
                    bones[i].localRotation=Quaternion.Euler(0,a*side,side*Lerp(-14,main,wing));
                    bones[i].localScale=new Vector3(.08f+.92f*wing,.51f+.49f*open,.16f+.84f*wing);
                }
                else bones[i].localRotation=Quaternion.Euler(0,side*Lerp(19,4-12*Cos(k),wing),side*outer);
            }
        }
    }
    Part loft;
    Mesh[] wings;
    Breakables world;
    Bird[] flock;
    float last=-30,clock;
    bool queue,close,study;
    internal int Flights {get;private set;}
    internal int Aloft
    {
        get
        {
            int n=0;
            foreach(var bird in flock)if(bird.moving && bird.age>0 && !bird.part.Broken)n++;
            return n;
        }
    }
    internal Part Courier(int n)=>flock[n].part;
    internal Vector3 Nest(int n)=>flock[n].home;
    internal static CourierFlock Install(Breakables props,Part cote,Part[] parts,Mesh[] feathers,bool yard=false)
    {
        var driver=cote.obj.transform.parent.gameObject.AddComponent<CourierFlock>();
        driver.world=props;
        driver.wings=feathers;
        driver.loft=cote;
        driver.study=yard;
        driver.flock=new Bird[parts.Length];
        for(int i=0;i<parts.Length;i++)driver.Build(i,parts[i]);
        driver.ResetFlight();
        props.BeforeReset+=driver.ResetFlight;
        props.Disturbed+=driver.Alert;
        return driver;
    }
    internal CourierFlock Copy(Dictionary<Part,Part> map)
    {
        var parts=new Part[flock.Length];
        for(int i=0;i<parts.Length;i++)parts[i]=map[flock[i].part];
        return Install(world,map[loft],parts,wings,true);
    }
    void OnDestroy()
    {
        if(world==null)return;
        world.BeforeReset-=ResetFlight;
        world.Disturbed-=Alert;
    }

    void Build(int index,Part section)
    {
        var root=section.obj.transform;
        var bird=flock[index]=new Bird
        {
            part=section,body=root,home=root.position,face=root.rotation,span=5.7f+.203f*index
        };
        var mat=section.obj.GetComponent<MeshRenderer>().sharedMaterial;
        for(int i=0;i<4;i++)
        {
            var mesh=wings[i];
            var bone=bird.bones[i]=new GameObject(mesh.name).transform;
            bone.SetParent(i<2?root:bird.bones[i-2],false);
            var p=i<2?Works.Shoulder:Works.Wrist;
            if(i%2==0)p.x=-p.x;
            bone.localPosition=p;
            bone.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            bone.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        var perch=loft.obj.transform;
        var start=perch.InverseTransformPoint(root.position);
        int s=index%2==0?-1:1;
        float z=index<2?0:1.636f;
        Vector3 Leg(float side,float y,float forward)
        {
            // Keep the yard flight inside the aisle of its own exhibit.
            float lateral=study?Lerp(1.951f,side,.384f):side;
            float along=study?Lerp(2.656f,forward,.47f):forward;
            return perch.TransformPoint(new Vector3(s*lateral,y+z,-along));
        }
        var a=Leg(1.951f,start.y-z+.046f,3.263f);
        var b=Leg(1.954f,start.y-z+.106f,3.21f);
        bird.path=new[]{root.position,a,Leg(2.116f,1.723f,5.929f),Leg(2.93f,3.592f,8.886f),
            Leg(4.605f,5.734f,10.616f),Leg(7.173f,7.468f,10.749f),
            Leg(9.041f,8.876f,9.548f),Leg(10.241f,9.649f,7.429f),
            Leg(9.901f,9.671f,4.9f),Leg(8.237f,8.81f,2.841f),
            Leg(6.129f,7.211f,2.476f),Leg(4.38f,5.612f,3.593f),
            Leg(3.63f,4.441f,5.289f),Leg(3.076f,3.115f,6.697f),
            Leg(2.325f,1.681f,5.601f),b,root.position};
    }

    void ResetFlight()
    {
        foreach(var bird in flock)bird.Fold();
        close=queue=false;last=-30;
        Flights=0;
        clock=0;
    }
    void Alert(Vector3 point,float radius)
    {
        if(queue || !loft.obj.activeInHierarchy || loft.Broken)return;
        float reach=radius+1.55f;
        if((loft.obj.transform.position-point).sqrMagnitude<reach*reach)queue=true;
    }

    internal void Step(float dt,Vector3 player,WorldAudio sound)
    {
        if(dt<=0)return;
        clock+=dt;
        if(loft.Broken || !loft.obj.activeInHierarchy)return;
        var t=loft.obj.transform;
        var offset=player-t.position;
        if(offset.sqrMagnitude>90*90 && !queue && clock-last>8)
        {
            close=false;
            return;
        }
        var ground=t.InverseTransformPoint(player);
        bool near=ground.y>-.402f && ground.z<=-2.5f && ground.sqrMagnitude<(study?24:75);
        bool flush=(queue || near && !close) && clock-last>10;
        queue=false;close=near;
        if(flush)
        {
            last=clock;
            for(int i=0;i<flock.Length;i++)
            {
                var bird=flock[i];
                if(bird.part.Broken)continue;
                bird.beat=-1;
                bird.age=i switch {0=>-.33f,1=>-.56f,2=>0,_=>-.119f};
                bird.moving=true;
                Flights++;
            }
        }
        foreach(var bird in flock)
        {
            if(!bird.moving || bird.part.Broken)continue;
            bird.age+=dt;
            if(bird.age<0)continue;
            if(bird.age>=bird.span){bird.Fold();continue;}
            float f=bird.age/bird.span;
            int stroke=(int)(f*24);
            if(stroke!=bird.beat)
            {
                if(bird.beat<0)foreach(var bone in bird.bones)bone.gameObject.SetActive(true);
                if(stroke==0 || stroke==21)
                    sound?.Play(WorldAudio.Cue.WingAir,bird.body.position,stroke==0?.215f:.113f,2.069f-.047f*bird.span);
                bird.beat=stroke;
            }
            bird.Soar(f);
        }
    }
}
