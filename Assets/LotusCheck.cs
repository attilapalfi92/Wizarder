using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;

internal sealed partial class Wizard
{
    // Sample the actual garment and shoe vertices. Joint heights alone can
    // hide buried heels, a floating seat, or a tail trapped under the floor.
    static float Above(Transform bone,Mesh mesh,Plane ground)
    {
        var frame=bone.localToWorldMatrix;
        float result=float.PositiveInfinity;
        foreach(var v in mesh.vertices)result=Min(result,ground.GetDistanceToPoint(frame.MultiplyPoint3x4(v)));
        return result;
    }

    static float LimbGap(Vector3 point,Transform start,Transform end)
    {
        var span=end.position-start.position;
        var offset=point-start.position;
        return (offset-span*Clamp01(Vector3.Dot(span,offset)/span.sqrMagnitude)).magnitude;
    }

    internal bool CheckLotus(int hz,Vector3 at,float yaw,Transform eye,Vector3 normal)
    {
        ResetPose();
        int count=RoundToInt(hz*2.3f);
        var ground=new Plane(normal,at);
        var across=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0,yaw,0)*Vector3.right;
        float standing=0;
        var joints=new[]{legs[0],legs[1],boots[0],boots[1],shoes[0],shoes[1],torso,head,
            arms[0],arms[1],elbows[0],elbows[1],wrists[0],wrists[1],focus};
        var previous=new Vector3[joints.Length];
        var rotations=new Quaternion[joints.Length];
        float speed=0,angular=0,error=0,staff=2,gap=2,sole=2,seat=2,hem=2,contact=0;
        float knees=2,shins=2,crossing=2;
        string fastest="",turn="";
        bool valid=true;
        var coat=new Mesh();
        for(int frame=0;frame<=count*2;frame++)
        {
            Meditation=1-Abs(frame-count)/(float)count;
            Advance(Vector3.zero,yaw,1f/hz,true);
            Pose(at,yaw,0,10,true,0,0,eye);
            if(frame==0)standing=HipHeight;
            for(int i=0;i<joints.Length;i++)
            {
                var joint=joints[i];
                if(frame>0)
                {
                    float v=Vector3.Distance(joint.position,previous[i])*hz;
                    float a=Quaternion.Angle(joint.rotation,rotations[i])*hz;
                    if(v>speed){speed=v;fastest=$"{joint.name}@{Meditation:F2}";}
                    if(a>angular){angular=a;turn=$"{joint.name}@{Meditation:F2}";}
                }
                previous[i]=joint.position;
                rotations[i]=joint.rotation;
            }
            for(int k=0;k<2;k++)
            {
                void Length(Transform a,Transform b,float length)=>
                    error=Max(error,Abs(Vector3.Distance(a.position,b.position)-length));
                Length(legs[k],boots[k],Thigh);
                Length(boots[k],shoes[k],Shin);
                Length(arms[k],elbows[k],.304f);
                Length(elbows[k],wrists[k],Forearm);
                // During a crossing, both ankles can be clear while the
                // middle of one shin passes through the other. Also watch
                // the forearms as each knee rises and then rolls outward.
                var knee=boots[k].position;
                knees=Min(knees,LimbGap(knee,arms[k],elbows[k]));
                knees=Min(knees,LimbGap(knee,elbows[k],wrists[k]));
                float Other(Vector3 point)=>LimbGap(point,boots[1-k],shoes[1-k]);
                for(int i=0;i<=10;i++)
                    shins=Min(shins,Other(Vector3.Lerp(knee,shoes[k].position,i*.1f)));
                crossing=Min(crossing,Other(shoes[k].TransformPoint(0,-.015f,.055f)));
                crossing=Min(crossing,Other(shoes[k].TransformPoint(0,-.052f,.172f)));
            }
            staff=Min(staff,ground.GetDistanceToPoint(focus.TransformPoint(Vector3.back*WizardArt.Heel)));
            gap=Min(gap,ShaftSpace());
            if(frame==count || hz==60 && frame<count && frame%6==0)
            {
                for(int k=0;k<6;k++)
                {
                    var bone=joints[k];
                    float low=Above(bone,bone.GetComponent<MeshFilter>().sharedMesh,ground);
                    sole=Min(sole,low);
                    if(frame==count)seat=Min(seat,low);
                }
                restCoat.BakeMesh(coat);
                float train=Above(restCoat.transform,coat,ground);
                hem=Min(hem,train);
                if(frame==count)
                {
                    valid&=train<.028f && KneeGap>.53f && AnkleSpacing<-.1f && HipHeight<.19f;
                    valid&=(likeness?.Skin??stockFace).GetFloat("_Blink")>.99f;
                    valid&=restGlove.GetBlendShapeWeight(0)>99 && restCoat.GetBlendShapeWeight(0)>99;
                    valid&=Vector3.Dot(focus.forward,Vector3.up)>.99f;
                    for(int k=0;k<2;k++)
                    {
                        float side=k*2-1;
                        var palm=wrists[k].TransformPoint(Vector3.down*Palm);
                        contact=Max(contact,Vector3.Distance(palm,boots[k].position));
                        valid&=Vector3.Dot(wrists[k].right*(-side),normal)>.94f;
                        valid&=Vector3.Dot(shoes[k].up,normal)<-.63f;
                        valid&=Vector3.Dot(shoes[k].forward,across)*side<-.7f;
                    }
                }
            }
        }
        Object.Destroy(coat);
        bool restored=!lotusActive && restCoat.GetBlendShapeWeight(0)==0 && restGlove.GetBlendShapeWeight(0)==0
            && Abs(HipHeight-standing)<.002f && AnkleSpacing>.18f && RigError()<.001f;
        valid&=restored && speed<3.5f && angular<830 && error<.001f && gap>.025f && staff>-.004f
            && knees>.119f && shins>.098f && crossing>.088f
            && sole>-.009f && hem>-.009f && seat<.015f && contact<.135f;
        Debug.Log($"Lotus {hz}Hz passed={valid} restored={restored} speed={speed:F2} {fastest} rotation={angular:F1} {turn} "+
            $"kneeArm={knees:F3} shinGap={shins:F3} toeGap={crossing:F3} "+
            $"lengthError={error:F5} palm={contact:F3} seat={seat:F4} limbs={sole:F4} hem={hem:F4} staff={staff:F4} clearance={gap:F3}");
        return valid;
    }
}

public sealed partial class Courtyard
{
    IEnumerator LotusCheck()
    {
        yield return null;
        ResetCourt();
        ToggleArchive();
        var stage=new Vector3(0,900,-91);
        archive.CenterStage(stage);
        bool ok=true;
        foreach(int hz in new[]{24,60,120})
            ok&=mage.CheckLotus(hz,stage,hz==60?0:137,transform,Vector3.up);
        var ramp=new GameObject("Lotus slope").AddComponent<BoxCollider>();
        ramp.size=new Vector3(5,.2f,5);
        ramp.transform.rotation=Quaternion.Euler(-6,0,4);
        ramp.transform.position=stage-ramp.transform.up*.1f;
        Physics.SyncTransforms();
        ok&=mage.CheckLotus(30,stage,37,transform,ramp.transform.up);
        ramp.transform.rotation=Quaternion.Euler(-18,0,-16);
        ramp.transform.position=stage-ramp.transform.up*.1f;
        Physics.SyncTransforms();
        ok&=mage.CheckLotus(48,stage,37,transform,ramp.transform.up);
        ramp.enabled=false;
        Destroy(ramp.gameObject);

        mage.ResetPose();
        void Frame(string name,float p,float yaw,float angle,float range,float height)
        {
            var view=Quaternion.Euler(angle,yaw,0);
            transform.SetPositionAndRotation(stage+Vector3.up*height-view*Vector3.forward*range,view);
            mage.Meditation=p;
            mage.Advance(Vector3.zero,0,1f/60,true);
            mage.Pose(stage,0,0,10,true,0,0,transform);
            Capture("Lotus"+name,tick:false);
        }
        Frame("Release",.21f,157,7,3.51f,.99f);
        Frame("Descent",.39f,131,10,3.08f,.84f);
        Frame("Fold",.57f,180,18,2.52f,.5f);
        Frame("Cross",.775f,-139,24,2.38f,.5f);
        Frame("Front",1,180,9,2.08f,.478f);
        Frame("Side",1,92,9,2.17f,.456f);
        Frame("Back",1,24,16,2.72f,.398f);
        Frame("Hands",1,-157,42,1.52f,.225f);
        Frame("Eyes",1,-165,6,.87f,.835f);
        Frame("Stand",0,165,6,3.51f,.99f);
        Debug.Log($"Lotus check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
