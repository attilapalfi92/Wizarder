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
    // Index one complete example of each named part. Include any
    // foliage or attached ornaments in that part's own bounding box.
    readonly List<(string label,int first,int end,Bounds bounds)> components=new();
    readonly Bounds complete;
    internal readonly string name;
    internal readonly Vector3 size;
    internal int ComponentCount=>components.Count;
    internal string Label(int index)=>index<0?name:components[index].label;
    internal Vector3 Size(int index)=>index<0?size:components[index].bounds.size;
    internal int Find(string text)
    {
        if(string.IsNullOrWhiteSpace(text) || name.IndexOf(text,System.StringComparison.OrdinalIgnoreCase)>=0)return -1;
        for(int j=0;j<components.Count;j++)
            if(components[j].label.IndexOf(text,System.StringComparison.OrdinalIgnoreCase)>=0)return j;
        return -1;
    }
    internal ReviewStudy(ReviewObjects collection,int id)
    {
        name=collection.Name(id);
        var bounds=new Bounds();
        var named=new HashSet<string>();
        foreach(var piece in collection.Pieces(id))
        {
            int start=parts.Count;
            var local=new Bounds();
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
                if(start==parts.Count)local=renderer.bounds;
                else local.Encapsulate(renderer.bounds);
                parts.Add(new Part(filter,renderer));
            }
            if(parts.Count>start && named.Add(piece.name))
                components.Add((piece.name,start,parts.Count,local));
        }
        size=bounds.size;
        complete=bounds;
    }
    internal Transform Mount(Vector3 stage,int index=-1)
    {
        var root=new GameObject(name+" study").transform;
        root.position=stage;
        var (_,first,end,bounds)=index>=0?components[index]:(name,0,parts.Count,complete);
        var origin=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        for(int j=first;j<end;j++)parts[j].Place(root,origin);
        var d=bounds.size;
        root.localScale=Vector3.one*(2.08f/Max(.05f,Max(d.x,d.y,d.z)));
        if(name is "Lantern" or "Gaslight")new Breakables.StudyLamp(root.GetComponentInChildren<MeshRenderer>());
        return root;
    }
}
internal sealed partial class Archive
{
    ReviewStudy[] catalogue;
    Transform model;
    int objectIndex,partIndex=-1;
    int[] subset;
    string search;
    internal int PartIndex=>partIndex;
    float tiltOffset;
    internal float StudyTilt{get;private set;}
    internal string DisplayedPart=>catalogue[objectIndex].Label(partIndex);
    internal bool ObjectOpen=>catalogue!=null;
    float DisplayAngle=>catalogue[objectIndex].name=="Lantern"?-24:156;
    internal int ObjectIndex=>objectIndex;
    internal int CreatureIndex{get;private set;}=-1;
    internal void ReviewCreature(int id,int[] results=null)
    {
        CreatureIndex=id;
        subset=results;
        var m=hunt.At(id);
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
    void NextPage(int amount)
    {
        if(CreatureIndex<0){Show(index+amount);return;}
        int next=(CreatureIndex+amount+hunt.Count)%hunt.Count;
        if(subset is {Length:>0})
            next=subset[(System.Array.IndexOf(subset,CreatureIndex)+amount+subset.Length)%subset.Length];
        ReviewCreature(next,subset);
    }
    internal void ReviewObject(ReviewStudy[] items,int i,int[] results=null,string term=null)
    {
        if(!ObjectOpen)Hide();
        FramePortrait(false);
        ClearModel();
        catalogue=items;
        subset=results;search=term;
        objectIndex=(i+items.Length)%items.Length;
        var item=items[objectIndex];
        ShowPiece(item.ComponentCount>1?item.Find(term):-1);
    }
    void ShowPiece(int selected)
    {
        if(model){model.gameObject.SetActive(false);Object.Destroy(model.gameObject);}
        var item=catalogue[objectIndex];
        partIndex=selected;
        model=item.Mount(stage,selected);turn=DisplayAngle;height=tiltOffset=0;zoom=1;
        category=(objectIndex+1).ToString("D2")+"    /    "+(selected<0?"YARD OBJECTS":$"PART   {selected+1} / {item.ComponentCount}");
        caption.text=item.Label(selected);
        var s=item.Size(selected);
        statistics=$"{s.x:F2} × {s.y:F2} × {s.z:F2} m";
        PlaceModel();
    }
    void PlaceModel()
    {
        model.rotation=Quaternion.Euler(0,turn,0);
        float displayHeight=catalogue[objectIndex].Size(partIndex).y*model.localScale.x;
        // Set mosaics and individual floor tiles nearly face-on. A high
        // camera would hide the elevation of a tower or an arch.
        float raised=SmoothStep(0,1,InverseLerp(.55f,.12f,displayHeight));
        StudyTilt=Clamp(Lerp(27,8,Clamp01(displayHeight*.5f))+raised*29+tiltOffset,1,81);
        float span=Max(3.19f,4.43f/camera.aspect)/zoom;
        var target=stage+new Vector3(.095f*camera.aspect*span,displayHeight*.5f+height*span,0);
        target.y=Max(stage.y+.026f,target.y);
        var rotation=Quaternion.Euler(StudyTilt,180,0);
        float distance=span/(2*Tan(camera.fieldOfView*Deg2Rad*.5f))+.29f;
        camera.transform.SetPositionAndRotation(target-rotation*Vector3.forward*distance,rotation);
    }
    void BrowseObjects(Keyboard keys,Mouse mouse)
    {
        int step=keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame?-1:
            keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame?1:0;
        if(step!=0)
        {
            int id=objectIndex+step;
            if(subset is {Length:>0})
                id=subset[(System.Array.IndexOf(subset,objectIndex)+step+subset.Length)%subset.Length];
            ReviewObject(catalogue,id,subset,search);
        }
        int count=catalogue[objectIndex].ComponentCount;
        if(count>1)
        {
            if(keys.upArrowKey.wasPressedThisFrame)ShowPiece(partIndex<0?count-1:partIndex-1);
            else if(keys.downArrowKey.wasPressedThisFrame)ShowPiece(partIndex+1>=count?-1:partIndex+1);
            else if(keys.spaceKey.wasPressedThisFrame && partIndex>=0)ShowPiece(-1);
        }
        if(keys.rKey.wasPressedThisFrame){turn=DisplayAngle;height=tiltOffset=0;zoom=1;}
        var motion=mouse.delta.ReadValue();
        turn+=motion.x*.21f+(mouse.leftButton.isPressed?Time.unscaledDeltaTime*32:0);
        if(keys.shiftKey.isPressed)tiltOffset+=Clamp(StudyTilt+motion.y*.2f,1,81)-StudyTilt;
        else height=Clamp(height+motion.y*.0012f,-1.29f,1.29f);
        zoom=Clamp(zoom*Pow(1.15f,Clamp(mouse.scroll.ReadValue().y,-1,1)),.7f,3.85f);
        PlaceModel();
    }
    void ClearModel()
    {
        if(model){model.gameObject.SetActive(false);Object.Destroy(model.gameObject);}
        model=null;catalogue=null;subset=null;search=null;partIndex=-1;
        CreatureIndex=-1;
    }
}
