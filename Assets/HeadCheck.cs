using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Wizard
{
    internal bool Fitted=>likeness!=null;
    internal void InspectCrop(bool visible)
    {
        if(likeness!=null)likeness.InspectCrop(visible);
    }
    // Sample the skinned positions that actually reach the renderer,
    // including a turned head and the ring following the rib cage.
    internal bool MeasureHead(Mesh baked,string pose)
    {
        var face=head.GetComponentInChildren<SkinnedMeshRenderer>();
        if(!face)return false;
        face.BakeMesh(baked,false);
        var vertices=baked.vertices;
        var original=face.sharedMesh.vertices;
        var atlas=face.sharedMesh.uv2;
        var mates=face.sharedMesh.uv4;
        var normals=baked.normals;
        int pairs=0;
        float gap=0,bend=1;
        for(int i=0;i<mates.Length;i++)
        {
            int mate=-RoundToInt(mates[i].y)-1;
            if(mate<0)continue;
            if(mate>=vertices.Length || atlas[mate].y<.184f || atlas[i].y>=.184f)return false;
            pairs++;
            gap=Max(gap,(vertices[i]-vertices[mate]).magnitude);
            bend=Min(bend,Vector3.Dot(normals[i].normalized,normals[mate].normalized));
        }
        Debug.Log($"Chin {pose} samples={pairs} max gap={gap*1000:F4} mm alignment={bend:F6}");
        float error=0,lip=0,upper=0,lower=0,front=-200,rear=200;
        float peak=-200,chin=200,top=0,temple=0,cheek=0,ears=0,nape=0;
        int count=0;
        // BakeMesh already includes scale at the root. Transform only
        // position and orientation from the renderer to world space.
        var local=head.worldToLocalMatrix*Matrix4x4.TRS(face.transform.position,face.transform.rotation,Vector3.one);
        for(int i=0;i<vertices.Length;i++)
        {
            var p=local.MultiplyPoint3x4(vertices[i]);
            float x=Abs(p.x),y=p.y,z=p.z;
            bool neck=atlas[i].y<.184f && atlas[i].x>.5f;
            if(neck)
            {
                if(original[i].y<-.05f)
                {
                    var anchor=torso.TransformPoint(headRest+original[i]*head.localScale.x);
                    lip=Max(lip,Vector3.Distance(anchor,head.TransformPoint(p)));
                    lower++;
                }
                if(original[i].y>.055f){upper++;error=Max(error,Vector3.Distance(p,original[i]));}
                if(Abs(original[i].y-.006f)<.012f)nape=Max(nape,Abs(original[i].x));
                continue;
            }
            error=Max(error,Vector3.Distance(p,original[i]));
            count++;
            if(atlas[i].y<.184f){ears=Max(ears,x);continue;}
            if(Abs(y-.131f)<.016f)temple=Max(temple,x);
            if(Abs(y-.103f)<.012f)cheek=Max(cheek,x);
            if(Abs(y-.18f)<.011f)top=Max(top,x);
            front=Max(front,z);rear=Min(rear,z);peak=Max(peak,y);chin=Min(chin,y);
        }
        float mm=1000*head.lossyScale.x;
        // Measure from one latitude to the next on the posed throat.
        // The original spacing was about 18 mm in world space, wide
        // enough to flatten the larynx or form a ledge in a tipped head.
        float segment=0,pinched=1,longest=0;
        int edges=0;
        var tri=baked.triangles;
        for(int i=0;i<tri.Length;i+=3)
        {
            int entry=tri[i];
            if(atlas[entry].y>=.184f || atlas[entry].x<=.5f)continue;
            for(int j=0;j<3;j++)
            {
                int a=tri[i+j],b=tri[i+(j+1)%3];
                if(atlas[a].x!=atlas[b].x || atlas[a].y>=atlas[b].y)continue;
                float length=Vector3.Distance(local.MultiplyPoint3x4(vertices[a]),local.MultiplyPoint3x4(vertices[b]));
                float strain=length/Vector3.Distance(original[a],original[b]);
                segment=Max(segment,length*mm);
                pinched=Min(pinched,strain);
                longest=Max(longest,strain);
                edges++;
            }
        }
        Debug.Log($"Throat {pose} edges={edges} max span={segment:F2} mm posed lengths={pinched:F2}..{longest:F2}");
        float height=(peak-chin)*mm,depth=(front-rear)*mm;
        bool ok=pairs>100 && gap<.00002f && bend>.9999f && count>8000 && upper>0 && lower>0 && edges>1900 && pinched>.1f && segment<12 &&
            error<.00035f && lip<.00038f &&
            height>226 && height<274 && depth>192 && depth<238 && height/depth<1.32f &&
            ears>cheek && top>temple*.97f && cheek>nape*1.23f;
        Debug.Log($"Head {pose} {ok} verts={count} neck={upper}+{lower} height={height:F1} depth={depth:F1} dome={2*mm*top:F1} temples={2*mm*temple:F1} ears={2*mm*ears:F1} cheek={2*mm*cheek:F1} nape={2*mm*nape:F1} skull error={error*mm:F3} collar error={lip*1000:F3} mm");
        return ok;
    }
}

public sealed partial class Courtyard
{
    IEnumerator HeadCheck()
    {
        yield return null;
        if(!mage.Fitted)
        {
            Debug.Log("Head check passed=True (stock head, local geometry absent)");
            Application.Quit(0);yield break;
        }
        var camera=GetComponent<Camera>();
        var lens=camera.fieldOfView;
        ToggleArchive();
        archive.Show(0);
        var baked=new Mesh();
        archive.Inspect(0);
        bool ok=mage.MeasureHead(baked,"portrait");
        mage.ResetPose();
        var stage=new Vector3(0,900,-91);
        void View(string label,float angle,float pitch=2)
        {
            var orbit=Quaternion.Euler(pitch,angle,0);
            var aim=mage.PortraitCenter-new Vector3(0,.038f,0);
            camera.fieldOfView=16;
            transform.SetPositionAndRotation(aim-orbit*Vector3.forward*1.77f,orbit);
            Capture("Head"+label,native:label=="Front" || label=="ThreeQuarter" || label=="RestProfile" || label=="RestLeft" || label=="Oblique",tick:false);
            ok &= mage.MeasureHead(baked,label);
        }
        transform.position=stage+Vector3.forward*3;
        mage.Pose(stage,0,0,10,true,0,0,transform);
        ok&=!mage.PortraitDetail;
        View("Field",0,10);
        View("FieldProfile",90);
        View("FieldFront",180);
        // The last position is farther from the camera than this one.
        // A one-frame delay would show the low detail crop on arrival.
        var jump=Vector3.left*38;
        transform.position=mage.PortraitCenter+jump+Vector3.forward*.91f;
        mage.Pose(stage+jump,0,0,10,true,0,0,transform);
        bool stable=mage.PortraitDetail;
        float[] cycle={1.35f,1.44f,1.37f,1.6f,1.42f,1.34f,1.39f,1.17f};
        for(int i=0;i<cycle.Length;i++)
        {
            transform.position=mage.PortraitCenter+Vector3.forward*cycle[i];
            mage.Pose(stage+jump,0,0,10,true,0,0,transform);
            stable&=mage.PortraitDetail==(i<3 || i==7);
        }
        Debug.Log($"Head detail {stable} after teleport and eight camera steps");
        ok&=stable;
        mage.Pose(stage,0,0,10,true,0,0);
        View("Groom",0,10);
        // Check the return of the occiput separately from the short strands
        // grown across it. Both images use the same pose, focus and light.
        var hairline=mage.PortraitCenter-Vector3.up*.062f;
        var rear=Quaternion.Euler(8,0,0);
        camera.fieldOfView=10;
        transform.SetPositionAndRotation(hairline-rear*Vector3.forward*1.02f,rear);
        Capture("HeadNapeDetail",tick:false);
        mage.InspectCrop(false);
        Capture("HeadNapeSkin",tick:false);
        mage.InspectCrop(true);
        View("Front",180);
        mage.InspectLids(.47f);
        View("Blink",180);
        mage.InspectLids(1);
        View("Closed",181,6);
        mage.InspectLids(0);
        View("RestProfile",90);
        View("RestLeft",-90);
        View("Oblique",-130,-11);
        View("Throat",-105,-16);
        View("ThreeQuarter",124,0);
        View("Collar",199,-12);
        View("Nape",-38,11);
        for(int i=0;i<42;i++)
        {
            var delta=Vector3.forward*.15f;
            stage+=delta;
            mage.Advance(delta,0,1/60f,true);
            mage.Pose(stage,0,0,10,true,0,-22);
        }
        View("Sprint",-12,8);
        View("Profile",90);
        for(int i=0;i<15;i++)
        {
            mage.Dash(i/19f,Vector3.right);
            mage.Evade=1;
            var delta=Vector3.right*.17f;
            stage+=delta;
            mage.Advance(delta,0,1/60f,true);
            mage.Pose(stage,0,0,10,true,0,28);
        }
        View("Evade",36,3);
        mage.ResetPose();
        for(int i=0;i<26;i++)
        {
            mage.Advance(Vector3.zero,0,1/60f,true);
            mage.Pose(stage,0,i/25f,10,true,Grimoire.Meteor,-48);
        }
        View("Meteor",150,1);
        View("Jaw",219,-22);
        View("Turned",141,-22);
        View("Raised",132,-14);
        View("Under",180,-48);
        Destroy(baked);
        ToggleArchive();
        ok &= Abs(camera.fieldOfView-lens)<.05f;
        Debug.Log($"Head check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
