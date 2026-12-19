using UnityEngine;
using static UnityEngine.Mathf;
using static CreatureArt;

// Use the same bind points and renderer count at both levels of detail.
// A chitin leg ends in a point and only needs two bones. Hooves and the
// Keeper's heavy toes get a third bone so their sole can stay level.
internal static class BeastRig
{
    internal static Transform Mount(Shape limb,Transform root,Vector3 socket,Material material,
                                    string part,Species species,Vector3 knee=default,Vector3 foot=default,
                                    int rigidFrom=int.MaxValue)
    {
        Transform Bone(Transform parent,string name,Vector3 offset)
        {
            var bone=new GameObject(name).transform;
            bone.SetParent(parent,false);
            bone.localPosition=offset;
            return bone;
        }
        bool leg=part=="Leg",tail=part=="Tail";
        bool point=leg && (species==Species.Weaver || species==Species.Scourge);
        float side=Sign(socket.x);
        if(!leg && !tail && knee==default)
        {
            bool ghost=species==Species.Mourner;
            knee=ghost?new(.097f*side,-.416f,-.088f):new(.252f*side,-.452f,-.088f);
            foot=ghost?new(.187f*side,-.73f,.173f):new(.239f*side,-.884f,.213f);
        }
        else if(species==Species.Colossus)
        {
            knee=new(.116f*side,-.369f,.116f);
            foot=new(.108f*side,-.756f,.018f);
        }
        var upper=Bone(root,part,socket);
        var hinge=Bone(upper,tail?"Spine":leg?"Knee":"Elbow",knee);
        var end=Bone(hinge,tail?"Flower":leg?"Ankle":"Wrist",foot-knee);
        var bones=point?new[]{upper,hinge}:new[]{upper,hinge,end};
        var bind=new Matrix4x4[bones.Length];
        for(int j=0;j<bones.Length;j++)
            bind[j]=bones[j].worldToLocalMatrix*upper.localToWorldMatrix;
        limb.ShadeFolds();
        var mesh=limb.Bake(part);
        var points=mesh.vertices;
        mesh.SetUVs(1,points);
        var weights=new BoneWeight[points.Length];
        Vector3 axis=point?(knee.normalized+(foot-knee).normalized).normalized:tail?Vector3.up:Vector3.down;
        float radius=point?.051f:tail?.118f:species==Species.Colossus?.086f:.042f;
        for(int j=0;j<points.Length;j++)
        {
            // Hands and held equipment can extend back above the wrist.
            // Bind them by emission order so blades never fold at the elbow.
            if(j>=rigidFrom)
            {
                weights[j]=new BoneWeight{boneIndex0=2,weight0=1};
                continue;
            }
            var v=points[j];
            int a=0;
            float offset=Vector3.Dot(v-knee,axis);
            if(tail && v.y>(knee.y+foot.y)*.5f)
            {
                a=1;
                // Cut across the spine where it curls up over the shell.
                // Keep the flower and its hanging barbs rigidly together.
                offset=v.y-foot.y+.61f*(v.z-foot.z);
            }
            else if(!tail && !point && v.y<(knee.y+foot.y)*.5f)
            {
                a=1;
                offset=foot.y-v.y;
            }
            float t=SmoothStep(0,1,.5f+.5f*offset/radius);
            weights[j]=new BoneWeight{boneIndex0=a,weight0=1-t,boneIndex1=a+1,weight1=t};
        }
        mesh.bindposes=bind;
        mesh.boneWeights=weights;
        var skin=upper.gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh=mesh;
        skin.sharedMaterial=material;
        skin.quality=SkinQuality.Bone2;
        skin.bones=bones;
        skin.rootBone=upper;
        var bounds=mesh.bounds;
        bounds.Expand(point?1.34f:tail?2.52f:leg?.84f:1.57f);
        skin.localBounds=bounds;
        return end;
    }
}
