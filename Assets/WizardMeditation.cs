using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Wizard
{
    // A reversible transition, independent of frame rate. Keep the walking rig
    // live underneath so rising ends in the current planted stance.
    internal float Meditation;
    bool lotusActive;
    SkinnedMeshRenderer restGlove,restCoat;

    void LeaveLotus()
    {
        if(!lotusActive)return;
        lotusActive=false;
        // The camera may be disabled after the rig during scene teardown.
        // There is no standing pose to restore when its bones are gone.
        if(!root || !focus || !restGlove || !restCoat)return;
        focus.localPosition=Vector3.down*Palm;
        restGlove.SetBlendShapeWeight(0,0);
        restCoat.SetBlendShapeWeight(0,0);
        InspectLids(0);
    }

    static void RestShape(Mesh mesh,Vector3[] target)
    {
        var original=mesh.vertices;
        var normals=mesh.normals;
        mesh.vertices=target;
        mesh.RecalculateNormals();
        var turned=mesh.normals;
        mesh.vertices=original;
        mesh.normals=normals;
        for(int i=0;i<target.Length;i++)
        {
            target[i]-=original[i];
            turned[i]-=normals[i];
        }
        mesh.AddBlendShapeFrame("Meditation",100,target,turned,null);
    }

    // Match the topology of the gripping fingers at the end of the right
    // glove. Uncurl the fingers and let the thumb touch the index finger.
    static void OpenGlove(Mesh mesh)
    {
        var hand=new Shape();
        for(int j=0;j<4;j++)
        {
            float z=.031f-.02f*j,y=-.326f+.004f*j;
            hand.Ball(new(.018f,y,z),new(.014f,.015f,.011f),pewter,10);
            var joint=new Vector3(.009f,y-.041f,z*1.24f);
            float tip=y-.079f+.008f*Abs(j-1);
            var end=j==0?new Vector3(-.044f,-.373f,.047f):new Vector3(-.023f-.004f*j,tip,z*1.37f);
            hand.Curve(new(.019f,y,z),new(.019f,y-.028f,z),joint,.012f,.009f,leather,10);
            hand.Curve(joint,new(-.003f,tip+.006f,z*1.36f),end,.009f,.007f,leather);
        }
        hand.Curve(new(-.02f,-.295f,.026f),new(-.058f,-.324f,.072f),new(-.044f,-.369f,.05f),.016f,.01f,leather);
        var fingers=hand.Bake("Relaxed grip");
        var target=mesh.vertices;
        fingers.vertices.CopyTo(target,target.Length-fingers.vertexCount);
        Object.Destroy(fingers);
        RestShape(mesh,target);
    }

    // Pool the long tails out behind the seat. The shorter, split fronts
    // spread over the upper thighs with the embroidered edges still attached.
    static void SeatedTrain(Mesh mesh)
    {
        var target=mesh.vertices;
        for(int i=0;i<target.Length;i++)
        {
            var p=target[i];
            float drop=-p.y;
            if(drop<.012f)continue;
            float fold=Smooth((drop-.012f)/.161f);
            float front=Smooth((p.z+.048f)/.151f);
            // Preserve the height of the piping and compass embroidery.
            // Flattening every layer onto one plane hides the gold thread.
            float t=Clamp01((drop+.009f)/.6f);
            float radius=new Vector2((Abs(p.x)-.037f*t*t+.009f*(1-t))/1.06f,
                p.z+.086f*t+.037f*Sin(PI*t)).magnitude;
            float raised=.68f*(radius-.143f-.072f*t-.024f*t*t);
            float relief=.016f*raised/Sqrt(raised*raised+.014f*.014f);
            float ripple=.004f*Sin(54*p.x+8*p.z)+.002f*Cos(19*drop-17*p.x);
            float panel=.041f+.017f*Sin(12*drop)-.049f*Smooth((Abs(p.x)-.116f)/.1f);
            p.y=Lerp(p.y,Lerp(-.154f+relief,panel,front)+ripple,fold);
            p.z+=Max(0,drop-.086f)*Lerp(-.80f,.40f,front);
            p.x+=fold*(p.x*.54f+front*(p.x*.36f+.078f*Clamp(48*p.x,-1,1)));
            target[i]=p;
        }
        RestShape(mesh,target);
    }

    // Analytic two-bone solve in root space. A continuous bend direction
    // keeps the joint on the same side of the limb throughout the fold.
    static void FoldLimb(Vector3 span,Vector3 pole,float a,float b,out Vector3 upper,out Vector3 lower)
    {
        var axis=span.normalized;
        float distance=Clamp(span.magnitude,Abs(a-b)+.0001f,a+b-.0001f);
        float along=(a*a-b*b+distance*distance)/(2*distance);
        var bend=Vector3.ProjectOnPlane(pole,axis).normalized;
        upper=axis*along+bend*Sqrt(Max(0,a*a-along*along));
        lower=axis*distance-upper;
    }

    void CrossLeg(int k,float p,float ready,Vector3 center,Vector3 floor,Quaternion grade)
    {
        float s=k*2-1;
        var hip=Vector3.Lerp(legs[k].localPosition,floor+grade*(center+Vector3.right*(.088f*s)),ready);
        float step=k==0?Smooth((p-.17f)/.31f):Smooth((p-.32f)/.28f);
        float tuck=k==0?Smooth((p-.39f)/.37f):Smooth((p-.565f)/.38f);
        var foot=Vector3.Lerp(feet[k].ankle,floor+grade*new Vector3(s*.189f,Sole,.245f),step);
        foot.y+=.045f*Sin(PI*step);
        // The left heel tucks inside the right calf. The right foot then
        // travels around and over it, never through the planted shin.
        var crossed=k==0?new Vector3(.076f,.105f,.196f):new Vector3(-.073f,.138f,.363f);
        foot=Vector3.Lerp(foot,floor+grade*(center+crossed),tuck);
        float swing=Sin(PI*tuck);
        foot+=grade*(k==0?
            new Vector3(0,.058f*swing+.124f*Bell((p-.733f)*12.91f),-.041f*swing):
            new Vector3(.086f*Bell((p-.634f)*18.26f),.128f*swing,.113f*swing));

        // Roll each knee out as its heel sweeps across the other thigh.
        // Guide the bend in a frame perpendicular to the hip-ankle line.
        var axis=(foot-hip).normalized;
        var up=grade*Vector3.up;
        var outward=Vector3.Cross(up,axis).normalized*s;
        var lift=Vector3.ProjectOnPlane(up,axis).normalized;
        float fall=k==0?Smooth((p-.445f)/.275f):Smooth((p-.545f)/.34f);
        float angle=Lerp(.973f,k==0?-.258f:-.308f,fall);
        var standing=Quaternion.Euler(0,gait.heading+s*(9+gait.brace*7),0)*Vector3.forward;
        var open=Vector3.Lerp(standing,
            grade*new Vector3(s*.646f,.93f*Smooth((p-.23f)/.32f),.407f),Smooth(p/.235f));
        var pole=Vector3.Lerp(Vector3.ProjectOnPlane(open,axis).normalized,
            outward*Cos(angle)+lift*Sin(angle),Smooth((p-.30f)/.15f));
        FoldLimb(foot-hip,pole,Thigh,Shin,out var upper,out var lower);
        var right=Vector3.Cross(pole,axis);
        legs[k].localPosition=hip;
        legs[k].localRotation=Quaternion.LookRotation(Vector3.Cross(right,-upper),-upper);
        boots[k].rotation=root.rotation*Quaternion.LookRotation(Vector3.Cross(right,-lower),-lower);
        var ankle=Quaternion.Euler(tuck*(k==0?13:35),s*Lerp(25,k==0?-93:-116,tuck),-s*(k==0?139:170)*tuck);
        shoes[k].rotation=root.rotation*Quaternion.Slerp(feet[k].rotation,grade*ankle,step);
    }

    void RestArm(int k,float p,Vector3 center,Vector3 floor,Quaternion grade)
    {
        float s=k*2-1;
        float reach=Smooth((p-.032f)/.30f);
        float settle=Smooth((p-.59f-k*.083f)/.32f);
        // Sweep forward first, then lift the elbows as the knees rise.
        float lift=Smooth((p-.22f)/.344f);
        var balance=Vector3.Lerp(new Vector3(.414f*s,.182f,.411f),new Vector3(.504f*s,.457f,.403f),lift);
        var knee=new Vector3(.333f*s,k==0?.066f:.078f,.276f);
        var target=floor+grade*(center+Vector3.Lerp(balance,knee,settle));
        var shoulder=root.InverseTransformPoint(arms[k].position);
        float bend=Lerp(-.34f+.39f*lift,-.77f,settle);
        FoldLimb(target-shoulder,grade*new Vector3(s*.78f,bend,-.89f),.304f,Forearm,
            out var upper,out var lower);
        var hand=Vector3.Lerp(new Vector3(-s*.39f,.19f,.88f),new Vector3(-s*.22f,-.115f,.97f),settle);
        var palm=grade*new Vector3(s*(1-settle)*.6f,1,0);
        var sleeve=Quaternion.FromToRotation(Vector3.down,upper);
        var cuff=Quaternion.LookRotation(Vector3.Cross(-s*palm,-lower),-lower);
        var finger=grade*hand;
        var wrist=Quaternion.LookRotation(Vector3.Cross(-s*palm,-finger),-finger);
        arms[k].localRotation=Quaternion.Slerp(arms[k].localRotation,Quaternion.Inverse(torso.localRotation)*sleeve,reach);
        elbows[k].localRotation=Quaternion.Slerp(elbows[k].localRotation,Quaternion.Inverse(sleeve)*cuff,reach);
        wrists[k].localRotation=Quaternion.Slerp(wrists[k].localRotation,Quaternion.Inverse(cuff)*wrist,reach);
    }

    void Lotus(bool near,bool terrain)
    {
        lotusActive=true;
        float p=Clamp01(Meditation);
        float ready=Smooth(p/.15f),sit=Smooth((p-.10f)/.53f),squat=Sin(PI*sit);
        float breath=Sin(Time.unscaledTime*1.19f);
        var handle=focus.position;
        var direction=focus.rotation;
        var floor=Vector3.zero;
        var grade=Quaternion.identity;
        const int groundMask=Physics.DefaultRaycastLayers & ~(1<<12);
        if(terrain && Physics.Raycast(root.position+Vector3.up*.35f,Vector3.down,out var hit,.78f,
            groundMask,QueryTriggerInteraction.Ignore) && hit.normal.y>.67f)
        {
            floor.y=Clamp(hit.point.y-root.position.y,-.21f,.205f);
            grade=Quaternion.FromToRotation(Vector3.up,root.InverseTransformDirection(hit.normal));
        }
        float shift=Sin(PI*Smooth((p-.10f)/.28f))-Sin(PI*Smooth((p-.38f)/.27f));
        // Enter from the actual planted hip height. Applying the full ground
        // normal at standing height would swing the pelvis downhill first.
        float align=Smooth((p-.065f)/.315f);
        var vertical=Quaternion.Inverse(grade)*Vector3.up;
        var center=Vector3.Slerp(vertical,Vector3.up,align)*Lerp(HipHeight-floor.y,.13f,sit);
        center+=new Vector3(.059f*shift,0,-.066f*sit-.134f*squat);
        for(int k=0;k<2;k++)CrossLeg(k,p,ready,center,floor,grade);
        for(int i=0;i<panels.Length;i++)
        {
            panels[i].localPosition=legs[i%2].localPosition;
            panels[i].localRotation=Quaternion.Slerp(panels[i].localRotation,grade,ready);
        }
        restCoat.SetBlendShapeWeight(0,100*Smooth((sit-.19f)/.77f));
        var hips=floor+grade*(center+Vector3.up*.039f);
        waist.localPosition=Vector3.Lerp(waist.localPosition,hips,ready);
        waist.localRotation=Quaternion.Slerp(waist.localRotation,grade,ready);
        torso.localPosition=Vector3.Lerp(torso.localPosition,hips+Vector3.up*(.005f*breath),ready);
        // Keep the downhill wrist within reach on a bank, while the head
        // stays upright and the eyes lower into the same resting gaze.
        var bank=Quaternion.Slerp(Quaternion.identity,Quaternion.RotateTowards(grade,Quaternion.identity,9),align);
        torso.localRotation=Quaternion.Slerp(torso.localRotation,
            bank*Quaternion.Euler(24*squat+2-.94f*breath,6*shift,-3*shift),ready);
        head.localRotation=Quaternion.Slerp(head.localRotation,Quaternion.Inverse(bank)*Quaternion.Euler(8-9*squat+.56f*breath,0,0),ready);
        head.localPosition=headRest+SkullBase-head.localRotation*SkullBase;
        if(likeness!=null)likeness.Detail(near,head);
        (likeness?.Skin??stockFace).SetMatrix(collarFrame,torso.worldToLocalMatrix);
        InspectLids(Lerp(Likeness.BlinkWeight(near),1,Smooth((p-.43f)/.40f)));

        for(int k=0;k<2;k++)RestArm(k,p,center,floor,grade);
        float uncurl=Smooth((p-.025f)/.205f);
        restGlove.SetBlendShapeWeight(0,100*uncurl);
        knuckles.localRotation=Quaternion.Slerp(knuckles.localRotation,Quaternion.identity,uncurl);
        fingertips.localRotation=Quaternion.Slerp(fingertips.localRotation,Quaternion.identity,uncurl);
        pointer.localRotation=Quaternion.Slerp(pointer.localRotation,Quaternion.Euler(0,0,28),uncurl);
        pointerTip.localRotation=Quaternion.Slerp(pointerTip.localRotation,Quaternion.Euler(0,0,22),uncurl);
        thumb.localRotation=Quaternion.Slerp(thumb.localRotation,Quaternion.Euler(9,0,0),uncurl);

        // Let go before lowering. The staff balances on its ferrule,
        // with a small rise to clear the ground on the way to its mark.
        float release=Smooth(p/.244f);
        var basePoint=floor+grade*new Vector3(.676f,0,-.185f);
        var upright=root.rotation*Quaternion.Euler(-90,0,0);
        var anchor=root.TransformPoint(basePoint);
        if(terrain && Physics.Raycast(anchor+Vector3.up*.22f,Vector3.down,out var support,.44f,
            groundMask,QueryTriggerInteraction.Ignore))anchor.y=support.point.y;
        var plant=anchor+Vector3.up*(WizardArt.Heel+.015f);
        focus.SetPositionAndRotation(Vector3.Lerp(handle,plant,release)+Vector3.up*(.095f*Sin(PI*release)),
            Quaternion.Slerp(direction,upright,release));
    }
}
