using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // Exercise actual bones on a straight three-metre track. Contact error
    // is measured at the ankle transform after the joint solve.
    IEnumerator BeastCheck()
    {
        yield return null;
        bool ok=true;
        var hunt=props.hunt;
        ok &= hunt.Count==73;
        const float dt=1f/60;
        ToggleArchive();
        for(int i=0;i<CreatureArt.Catalog.Length;i++)
        {
            archive.Show(i+1);
            var m=archive.Subject;
            var stage=m.root.position;
            ok &= m.species==(CreatureArt.Species)i && hunt.At(i).species==m.species;
            m.attention=1;
            if(m.motion!=null)
            {
                m.motion.Reset(0);
                var previous=new Vector3[m.joints.Length];
                var planted=new bool[m.joints.Length];
                float slip=0,clearance=0;
                int samples=0,legs=0;
                var step=Vector3.forward*(dt*m.data.Pace);
                for(int frame=0;frame<3/step.z;frame++)
                {
                    var p=new Vector3(0,0,-18+frame*step.z);
                    p.y=Marches.Height(p.x,p.z);
                    m.root.SetPositionAndRotation(p,Quaternion.identity);
                    m.motion.Advance(m,step,Vector3.forward,dt);
                    m.motion.Pose(m,true,true,dt);
                    for(int k=0;k<m.joints.Length;k++)
                    {
                        if(m.parts[k]!="Leg")continue;
                        if(frame==0)legs++;
                        var foot=m.joints[k].GetChild(0).GetChild(0);
                        var point=foot.position;
                        bool down=m.motion.Planted(k);
                        if(frame>15 && down && planted[k])
                        {
                            samples++;
                            slip=Max(slip,Vector3.Distance(point,previous[k]));
                        }
                        float sole=m.bind[k].y+foot.parent.localPosition.y+foot.localPosition.y;
                        clearance=Max(clearance,point.y-p.y-sole*m.data.Size);
                        previous[k]=point;
                        planted[k]=down;
                    }
                }
                if(legs>0)
                {
                    ok &= samples>legs*10 && slip<.025f && clearance>.06f;
                    Debug.Log($"Gait {m.species} feet={legs} support frames={samples} peak slip={slip:F4} m lift={clearance:F3} m");
                }
            }
            var facing=Quaternion.Euler(0,m.flight==null?53:18,0);
            void Pose()
            {
                m.root.SetPositionAndRotation(stage,facing);
                if(m.flight!=null)
                {
                    m.flight.Preview(m,dt,true);
                    hunt.Animate(m);
                }
                else
                {
                    bool walking=m.windup<=0 && (m.attack<=0 || m.strikePhase>0);
                    if(walking)m.stride+=dt*m.data.Pace*BeastMotion.Cadence(m.species);
                    if(m.species==CreatureArt.Species.Weaver)m.root.position+=Vector3.up*(.68f*Sin(PI*m.strikePhase));
                    m.motion.Pose(m,walking,false,dt);
                }
            }
            var head=m.root.Find("Head");
            if(m.flight!=null)for(int j=0;j<36;j++)Pose();
            bool rare=i>=CreatureArt.CommonSpecies;
            if(rare)
            {
                // Turn the actual study, keeping the Archive camera and the
                // same full mesh. Allow skinning to advance between captures.
                facing=Quaternion.Euler(0,9,0);
                Pose();
                yield return null;
                Capture("Front"+m.species);
                var field=hunt.At(i);
                Mesh Geometry(Renderer r)=>r is SkinnedMeshRenderer skin?skin.sharedMesh:r.GetComponent<MeshFilter>().sharedMesh;
                int triangles=0;
                for(int j=0;j<m.render.Length;j++)
                {
                    var mesh=Geometry(m.render[j]);
                    triangles+=(int)mesh.GetIndexCount(0)/3;
                    ok &= mesh==Geometry(field.render[j]);
                }
                Debug.Log($"Archive {m.species} renderers={m.render.Length} triangles={triangles}");
                var cameraPose=new Pose(transform.position,transform.rotation);
                var focus=head.position+head.forward*(m.species==CreatureArt.Species.Maw?.64f:.34f);
                transform.position=focus+new Vector3(.37f,.23f,1.98f);
                transform.LookAt(focus);
                Capture("Detail"+m.species,native:true);
                transform.SetPositionAndRotation(cameraPose.position,cameraPose.rotation);
                facing=Quaternion.Euler(0,151,0);
                Pose();
                yield return null;
                Capture("Rear"+m.species);
                facing=Quaternion.Euler(0,53,0);
            }
            Pose();
            // Let the player evaluate skinned meshes between poses. Multiple
            // Camera.Render calls in a frame reuse the first deformation.
            yield return null;
            Capture("Walk"+m.species);
            m.windup=.001f;m.tell=1;
            if(m.flight!=null)for(int j=0;j<32;j++)Pose();
            Pose();
            yield return null;
            Capture("Brace"+m.species);
            var before=head.localRotation;
            m.windup=m.tell=0;m.attack=.5f;m.strikePhase=0;
            Pose();
            float jump=Quaternion.Angle(before,head.localRotation);
            ok &= jump<4;
            m.strikePhase=m.flight==null?.35f:.5f;
            if(m.flight!=null)for(int j=0;j<36;j++)Pose();
            if(m.species==CreatureArt.Species.Maw)
            {
                // A full lash is longer than the standard turntable view.
                facing=Quaternion.Euler(0,95,0);
                var focus=stage+new Vector3(2.53f,.64f,0);
                transform.position=focus+new Vector3(0,1.89f,7.53f);
                transform.LookAt(focus);
            }
            Pose();
            yield return null;
            Capture("Strike"+m.species);
            if(m.species==CreatureArt.Species.Maw)
            {
                var tongue=m.root.Find("Tongue");
                ok &= Abs(tongue.localScale.z-Combat.TongueLength)<.001f;
            }
            if(m.species==CreatureArt.Species.Augur)
            {
                var tide=m.root.Find("Brine");
                ok &= tide.GetComponent<Renderer>().enabled && Abs(tide.localScale.x-Combat.Tide(.35f))<.001f;
            }
            if(m.species==CreatureArt.Species.Witness)
                ok &= m.watcher!=hunt.Witness && m.mouth.transform==head && !m.mouth.enabled &&
                      Vector3.Distance(m.watcher.Focus,head.TransformPoint(m.mouth.center))<=m.mouth.radius;
            if(m.species==CreatureArt.Species.Scourge)
            {
                var flower=m.mouth.transform;
                var tip=m.root.InverseTransformPoint(flower.TransformPoint(m.mouth.center));
                var skin=m.root.Find("Tail").GetComponent<SkinnedMeshRenderer>();
                var original=skin.sharedMesh.vertices;
                var pose=new Mesh();
                skin.BakeMesh(pose);
                var deformed=pose.vertices;
                Destroy(pose);
                var offset=flower.parent.localPosition+flower.localPosition;
                // The CPU skin bake contains the root's uniform species
                // scale already. Apply only the tail's position and rotation.
                var toWorld=Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
                float error=0;
                int samples=0;
                for(int k=0;k<original.Length;k++)
                {
                    var local=original[k]-offset;
                    if((local-m.mouth.center).sqrMagnitude>.17f*.17f)continue;
                    error=Max(error,Vector3.Distance(toWorld.MultiplyPoint3x4(deformed[k]),flower.TransformPoint(local)));
                    samples++;
                }
                Debug.Log($"Sting contact at local {tip}, {samples} mouth vertices, peak offset={error:F4} m");
                ok &= tip.z>1 && tip.y>.4f && samples>0 && error<.002f;
            }
            Debug.Log($"Release {m.species} head discontinuity={jump:F2} degrees");
            yield return null;
        }
        ToggleArchive();
        // Check both sides of the detail transition and inspect the same
        // individual in regional light, with all field neighbours present.
        for(int i=CreatureArt.CommonSpecies;i<CreatureArt.Catalog.Length;i++)
        {
            var m=hunt.At(i);
            Travel(m.home.x,m.home.z+30,180);
            bool far=m.distant && m.root.gameObject.activeSelf;
            Travel(m.home.x,m.home.z+7,180);
            ok &= far && !m.distant && m.root.gameObject.activeSelf;
            transform.position=m.Center+new Vector3(.86f,1.16f,5.41f);
            transform.LookAt(m.Center+Vector3.up*(m.watcher!=null?.45f:.043f));
            yield return null;
            Capture("Wild"+m.species);
        }
        Debug.Log($"Beast check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
