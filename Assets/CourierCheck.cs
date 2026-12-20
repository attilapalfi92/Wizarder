using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Grimoire;

public sealed partial class Courtyard
{
    // Flight uses the public pressure callback and the body's ordinary
    // structural collider, including an exact scaled copy in the yard.
    IEnumerator CourierCheck()
    {
        yield return null;
        StartJourney(TestSlot("birds"),false);
        bool ok=true;
        void Test(bool pass,string why)
        {
            ok&=pass;
            Debug.Log($"Courier {pass} {why}");
        }
        void Picture(string name,Vector3 eye,Vector3 target)
        {
            if(!Reviewing)Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            Capture("Courier"+name,tick:false);
        }
        void Quiet()
        {
            for(int j=0;j<props.hunt.Count;j++)props.hunt.At(j).root.gameObject.SetActive(false);
            Physics.SyncTransforms();
        }
        Quiet();
        var c=Rookery.Couriers;
        var spring=new SpellLoad(Spring,SpellDamage.Spring);
        const int mask=1<<11;
        Vector3 high=Rookery.RoofApproach;
        void Aim(CourierFlock flock,int id,string name)
        {
            var bird=flock.Courier(id);
            var p=bird.obj.transform.position;
            var dir=bird.obj.transform.forward;
            var eye=p+dir*.593f+bird.obj.transform.right*.629f+Vector3.up*.159f;
            Picture(name,eye,p);
        }
        bool Roost(CourierFlock flock)
        {
            if(!flock || flock.Aloft!=0)return false;
            for(int i=0;i<4;i++)
            {
                var bird=flock.Courier(i);
                if(bird.Broken || !bird.obj.activeInHierarchy ||
                    Vector3.Distance(bird.obj.transform.position,flock.Nest(i))>.0005f ||
                    !Physics.Raycast(flock.Nest(i)+bird.obj.transform.forward*.654f,
                        -bird.obj.transform.forward,out var touch,.739f,mask) || touch.collider!=bird.collider)
                    return false;
            }
            return true;
        }
        bool Knock(CourierFlock flock,int id)
        {
            var carrier=flock.Courier(id);
            var bird=carrier.obj.transform;
            var dir=-bird.forward;
            if(!Physics.Raycast(bird.position-.616f*dir,dir,out var touch,.655f,mask) ||
                touch.collider!=carrier.collider)return false;
            props.Focus(touch.collider,touch.point,dir,spring);
            Physics.SyncTransforms();
            if(carrier.Broken)return true;
            props.Focus(touch.collider,touch.point,dir,spring);
            Physics.SyncTransforms();
            return carrier.Broken;
        }
        Test(Roost(c),"four mechanical couriers have independent bodies on the shelves");
        Aim(c,1,"Perch");
        c.Step(.034f,Rookery.Prize,null);
        Test(c.Flights==0,"walking below the loft leaves the couriers at rest");
        var first=new Vector3[4];
        var near=new Collider[8];
        void Tour(CourierFlock flock,int hz,Vector3 visitor)
        {
            float dt=1f/hz,highest=-100,apart=100;
            int contacts=0,peak=0,lit=0;
            for(int j=1;j<=hz*8;j++)
            {
                flock.Step(dt,visitor,null);
                peak=Max(peak,flock.Aloft);
                if(j>7*hz)continue;
                if(j%3==0)Physics.SyncTransforms();
                for(int i=0;i<4;i++)
                {
                    var part=flock.Courier(i);
                    Vector3 p=part.obj.transform.position;
                    if(j==hz*2 && hz==30)first[i]=p;
                    if(j==hz*2 && hz==60)Test((first[i]-p).sqrMagnitude<.0001f,$"bird {i} follows the same arc at both rates");
                    highest=Max(highest,p.y-flock.Nest(i).y);
                    for(int n=0;n<i;n++)
                        apart=Min(apart,Vector3.Distance(p,flock.Courier(n).obj.transform.position));
                    if(j%3!=0 || (p-flock.Nest(i)).sqrMagnitude<.42f)continue;
                    int touched=Physics.OverlapSphereNonAlloc(p,.113f,near,mask,QueryTriggerInteraction.Ignore);
                    for(int k=0;k<touched;k++)
                        if(near[k]!=part.collider)
                        {
                            contacts++;
                            if(contacts<=4)Debug.Log($"Courier contact with {near[k].name} at {p:F2}");
                        }
                }
                if(j==hz && hz==30)
                {
                    Picture("Rise",Rookery.P(70,-32,3.39f),Rookery.P(69,-29,4.89f));
                    Aim(flock,0,"Wing");
                }
                if(j==hz*2 && hz==30)
                    Picture("InFlight",Rookery.P(69,-38.4f,5.71f),Rookery.P(70,-30,7.68f));
                if(j==hz*2 && hz==45)Aim(flock,3,"Yard");
                if(j==hz*2)
                    foreach(Transform wing in flock.Courier(0).obj.transform)
                        if(wing.gameObject.activeInHierarchy)lit++;
            }
            Physics.SyncTransforms();
            Test(peak==4 && lit==2 && highest>4 && apart>.236f && contacts==0 &&
                flock.Flights==4 && Roost(flock),
                $"flight and landing at {hz} Hz, launches {flock.Flights}, peak {peak}, height {highest:F2}, closest {apart:F3} m, contacts {contacts}");
        }
        Tour(c,30,high);
        ResetCourt();Quiet();
        var shutter=props.buildings.Find(Rookery.RoofDoor);
        var bolt=shutter.obj.transform.position+Vector3.up*1.438f-Vector3.forward*.158f;
        props.Focus(shutter.collider,bolt,Vector3.forward,spring);
        Tour(c,60,Vector3.zero);
        ResetCourt();Quiet();
        c.Step(.89f,high,null);
        Physics.SyncTransforms();
        Test(Knock(c,2) && c.Aloft==3 && !shutter.Broken,"a flying bird can be hit without harming the door");
        EnterYard();
        do yield return null;while(restoring);
        if(Paused)SetPanel(Overlay.Field);
        Physics.SyncTransforms();
        var model=Rookery.StudyCouriers;
        Test(Roost(c) && Roost(model) && !ReferenceEquals(c,model),"reset parks the flight before copying the exhibit");
        if(model)
        {
            var target=model.Courier(1).obj.transform;
            Tour(model,45,target.position+target.forward*1.35f);
            Test(Knock(model,0) && !c.Courier(0).Broken && c.Flights==0,"the model takes damage independently");
        }
        LeaveYard();
        do yield return null;while(restoring);
        if(Paused)SetPanel(Overlay.Field);
        Physics.SyncTransforms();
        Test(Roost(c) && c.Flights==0,"F12 returns to an undisturbed roost");
        Debug.Log($"Courier check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
