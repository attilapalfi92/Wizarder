using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

// Store the pristine pose and shared assets, not a second set of physics
// objects. The player can still inspect an exhibit after breaking it.
internal sealed class ReviewStudy
{
    readonly struct Part
    {
        readonly Mesh mesh;
        readonly string title;
        readonly Material finish;
        readonly Vector3 position,scale;
        readonly Quaternion orientation;
        internal Part(MeshFilter filter,MeshRenderer renderer)
        {
            var t=filter.transform;
            title=t.name;
            mesh=filter.sharedMesh;finish=renderer.sharedMaterial;
            position=t.position;orientation=t.rotation;scale=t.lossyScale;
        }
        internal void Place(Transform frame,Vector3 origin)
        {
            var copy=new GameObject(title);
            copy.transform.SetParent(frame,false);
            copy.transform.SetLocalPositionAndRotation(position-origin,orientation);
            copy.transform.localScale=scale;
            copy.AddComponent<MeshFilter>().sharedMesh=mesh;
            copy.AddComponent<MeshRenderer>().sharedMaterial=finish;
        }
    }
    readonly List<Part> parts=new();
    readonly Vector3 origin;
    internal readonly string name;
    internal readonly Vector3 size;
    internal ReviewStudy(ReviewObjects collection,int id)
    {
        name=collection.Name(id);
        var bounds=new Bounds();
        foreach(var piece in collection.Pieces(id))
        {
            foreach(var filter in piece.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=filter.GetComponent<MeshRenderer>();
                if(!filter.sharedMesh || !renderer || !renderer.enabled || !renderer.sharedMaterial)continue;
                if(filter.sharedMesh.name=="Lamplight")continue;
                // Ignore duplicate distant renderers of the same tree.
                var group=piece.GetComponent<LODGroup>();
                if(group && System.Array.IndexOf(group.GetLODs()[0].renderers,renderer)<0)continue;
                if(parts.Count==0)bounds=renderer.bounds;
                else bounds.Encapsulate(renderer.bounds);
                parts.Add(new Part(filter,renderer));
            }
        }
        size=bounds.size;
        origin=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
    }
    internal Transform Mount(Vector3 stage)
    {
        var root=new GameObject(name+" study").transform;
        root.position=stage;
        foreach(var part in parts)part.Place(root,origin);
        root.localScale=Vector3.one*(2.08f/Max(.05f,Max(size.x,size.y,size.z)));
        if(name is "Lantern" or "Gaslight")new Breakables.StudyLamp(root.GetComponentInChildren<MeshRenderer>());
        return root;
    }
}
internal sealed partial class Archive
{
    ReviewStudy[] catalogue;
    Transform model;
    int objectIndex;
    internal bool ObjectOpen=>catalogue!=null;
    float DisplayAngle=>catalogue[objectIndex].name=="Lantern"?-24:156;
    internal int ObjectIndex=>objectIndex;
    internal void ReviewCreature(Hunt.Mob m)
    {
        Show(1+(int)m.species);
        for(int i=0;i<hunt.Variants.Count;i++)
        {
            var item=hunt.Variants[i];
            if(item.kind!=m.species || item.title!=m.Title)continue;
            Dress(i);
            Pose(false);
            break;
        }
    }
    internal void ReviewObject(ReviewStudy[] items,int i)
    {
        if(!ObjectOpen)Hide();
        FramePortrait(false);
        ClearModel();
        catalogue=items;
        objectIndex=(i+items.Length)%items.Length;
        var item=items[objectIndex];
        model=item.Mount(stage);turn=DisplayAngle;height=0;zoom=1;
        category=(objectIndex+1).ToString("D2")+"    /    YARD OBJECTS";
        caption.text=item.name;
        var s=item.size;
        statistics=$"{s.x:F2} × {s.y:F2} × {s.z:F2} m";
        PlaceModel();
    }
    void PlaceModel()
    {
        model.rotation=Quaternion.Euler(0,turn,0);
        float displayHeight=catalogue[objectIndex].size.y*model.localScale.x;
        float tilt=Lerp(27,8,Clamp01(displayHeight*.5f));
        float span=Max(3.19f,4.43f/camera.aspect)/zoom;
        var target=stage+new Vector3(.095f*camera.aspect*span,displayHeight*.5f+height*span,0);
        target.y=Max(stage.y+.026f,target.y);
        var rotation=Quaternion.Euler(tilt,180,0);
        float distance=span/(2*Tan(camera.fieldOfView*Deg2Rad*.5f))+.29f;
        camera.transform.SetPositionAndRotation(target-rotation*Vector3.forward*distance,rotation);
    }
    void BrowseObjects(Keyboard keys,Mouse mouse)
    {
        if(keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame)ReviewObject(catalogue,objectIndex-1);
        if(keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)ReviewObject(catalogue,objectIndex+1);
        if(keys.rKey.wasPressedThisFrame){turn=DisplayAngle;height=0;zoom=1;}
        var motion=mouse.delta.ReadValue();
        turn+=motion.x*.21f+(mouse.leftButton.isPressed?Time.unscaledDeltaTime*32:0);
        height=Clamp(height+motion.y*.0012f,-1.29f,1.29f);
        zoom=Clamp(zoom*Pow(1.15f,Clamp(mouse.scroll.ReadValue().y,-1,1)),.7f,3.85f);
        PlaceModel();
    }
    void ClearModel()
    {
        if(model){model.gameObject.SetActive(false);Object.Destroy(model.gameObject);}
        model=null;catalogue=null;
    }
}
