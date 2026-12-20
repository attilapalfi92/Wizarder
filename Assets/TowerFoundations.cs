using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

internal sealed partial class Structures
{
    internal static bool TallFoot(Section section)=>section.obj.name is
        "Tower" or "Watchtower" or Rookery.Drum;
    internal int TiltedBases {get;private set;}
    internal int Undermined {get;private set;}
    float splitMilliseconds;
    internal float SplitMilliseconds=>splitMilliseconds;

    // A blast can clip the bottom of a buried taper. A gap *below*
    // the entire surviving base is only a severance if the base is no
    // longer seated. Test the freshly cut mesh, before publishing its
    // collider. The earth phase then reevaluates the same actual faces.
    bool BuriedFoot(Section s,Mesh standing,Plane split)
    {
        if(!TallFoot(s) || split.normal.y<.99999f ||
            split.GetDistanceToPoint(standing.bounds.min)<0)return false;
        var b=s.collider.bounds;
        if(Hunt.InYard(b.center))return false;
        float ceiling=Breakables.BearingHeight(b)+.09f;
        if(b.min.y>ceiling)return false;
        bearingPoints.Clear();
        Geometry(standing,s.obj.transform.localToWorldMatrix)?.Bases(ceiling,bearingPoints,soleCells);
        foreach(var p in bearingPoints)
            if(p.y-Marches.Height(p.x,p.z)<.09f)return true;
        return false;
    }

    // The remaining earth acts as a fulcrum. Fall into the excavation,
    // even when the impact that removed the last support hit bare soil.
    internal void Undercut(Section foot,Vector3 basePoint,Vector3 impact,bool tilted)
    {
        if(!foot.obj.activeSelf)return;
        var toward=Vector3.ProjectOnPlane(impact-basePoint,Vector3.up);
        Revision++;
        Undermined++;
        if(tilted)TiltedBases++;
        Topple(foot,basePoint,toward);
    }

    // Courier towers can have holes in the drum, loft and roof. Keep the
    // struck geometry through the fall, then split that exact version as
    // each level is released. Never cache a one-off cut under the intact
    // tower's key, or let a model in the review yard borrow its damage.
    readonly List<Section> brokenFloors=new();
    readonly HashSet<Mesh> fallenPieces=new();
    void SplitFallenFloor(Section section)
    {
        float start=Time.realtimeSinceStartup;
        section.cells=Prepare(section.filter.sharedMesh,true);
        Weigh(section);
        brokenFloors.Add(section);
        foreach(var cell in section.cells)fallenPieces.Add(cell);
        splitMilliseconds=Mathf.Max(splitMilliseconds,(Time.realtimeSinceStartup-start)*1000);
    }

    void ClearFallenFloors()
    {
        if(fallenPieces.Count>0)
        {
            foreach(var block in blocks)
                if(block!=null && fallenPieces.Contains(block.filter.sharedMesh))block.filter.sharedMesh=null;
            foreach(var cell in fallenPieces)Object.Destroy(cell);
            fallenPieces.Clear();
        }
        foreach(var level in brokenFloors)
        {
            level.cells=null;
            level.mass=null;
        }
        brokenFloors.Clear();
        splitMilliseconds=0;
        TiltedBases=Undermined=0;
    }
}
