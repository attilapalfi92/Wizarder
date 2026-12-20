using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class Courtyard
{
    // Collapsed architecture has inset convex contact hulls so its blocks
    // can separate. A wizard should also fit between their rendered faces.
    // These query-only copies never push, support or damage anything in
    // the field. Refresh them after each cut and each settling interval.
    sealed class CanalFragments : System.IDisposable
    {
        readonly Scene scene;
        readonly PhysicsScene query;
        readonly Dictionary<Collider,MeshCollider> shell=new();
        readonly Dictionary<Collider,Collider> field=new();
        readonly Collider[] test=new Collider[1];

        internal CanalFragments()
        {
            scene=SceneManager.CreateScene("Canal clearance",new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            query=scene.GetPhysicsScene();
        }

        internal int Refresh(Structures world,Vector3 arch)
        {
            foreach(var pair in shell)
                if(!pair.Key || !pair.Key.enabled || !pair.Key.gameObject.activeInHierarchy || !world.IsLoose(pair.Key)
                    || pair.Key.bounds.SqrDistance(arch)>61*61)
                    pair.Value.enabled=false;
            int count=0;
            foreach(var c in Physics.OverlapSphere(arch,61,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                if(!world.IsLoose(c) || !c.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh)continue;
                if(!shell.TryGetValue(c,out var mirror))
                {
                    var go=new GameObject("Visible fragment");
                    SceneManager.MoveGameObjectToScene(go,scene);
                    mirror=go.AddComponent<MeshCollider>();
                    shell.Add(c,mirror);
                    field.Add(mirror,c);
                }
                var t=c.transform;
                mirror.transform.SetPositionAndRotation(t.position,t.rotation);
                mirror.transform.localScale=t.lossyScale;
                if(mirror.sharedMesh!=filter.sharedMesh)mirror.sharedMesh=filter.sharedMesh;
                mirror.enabled=true;
                count++;
            }
            Physics.SyncTransforms();
            return count;
        }
        internal bool Occupied(Vector3 a,Vector3 b,float radius)=>
            query.OverlapCapsule(a,b,radius,test,1,QueryTriggerInteraction.Ignore)>0;

        internal Collider InWay(Vector3 a,Vector3 b,float radius,Vector3 direction,float distance)
        {
            if(query.CapsuleCast(a,b,radius,direction,out var hit,distance,1,QueryTriggerInteraction.Ignore))
                return field[hit.collider];
            return null;
        }
        public void Dispose()
        {
            if(scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
        }
    }
}
