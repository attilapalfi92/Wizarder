using System;
using System.Collections.Generic;
using UnityEngine;

// The magic survives the case. Check the actual generated jewel and its
// finish so a new prop cannot slip through by reusing a protected name.
internal static partial class TreasureArt
{
    internal static int PrizeIndex(GameObject obj)
    {
        int k=Array.IndexOf(PrizeNames,obj.name);
        if(k<0 || !obj.TryGetComponent<MeshFilter>(out var model) ||
            model.sharedMesh!=meshes[k+CaseNames.Length] ||
            !obj.TryGetComponent<MeshRenderer>(out var renderer) || renderer.sharedMaterial!=jewel ||
            obj.GetComponentInChildren<Collider>(true))return -1;
        return k;
    }
}

// Match the original pieces of a model. An exhibit's display title does
// not necessarily name every part inside it.
internal sealed partial class Breakables
{
    sealed class FieldType
    {
        internal int props,sections;
        internal Vector3 first;
        internal readonly HashSet<Mesh> meshes=new();
        internal readonly SortedSet<string> supports=new(StringComparer.Ordinal);
        internal readonly SortedSet<string> materials=new(StringComparer.Ordinal);
    }
    sealed class YardMatch
    {
        internal bool individual;
        internal readonly SortedSet<string> titles=new(StringComparer.Ordinal);
        internal readonly SortedSet<string> materials=new(StringComparer.Ordinal);
    }

    internal int AuditYardCoverage(ReviewObjects roster,Transform yard)
    {
        var field=new SortedDictionary<string,FieldType>(StringComparer.Ordinal);
        var inYard=new Dictionary<GameObject,string>();
        var byName=new Dictionary<string,YardMatch>(StringComparer.Ordinal);
        var byMesh=new Dictionary<Mesh,YardMatch>();
        var pending=new List<string>();
        int pieces=0,props=0,sections=0,groups=0,defects=0;
        var prizes=new HashSet<int>();
        var belfries=new HashSet<string>(StringComparer.Ordinal);
        for(int i=0;i<WaysideBells.Count;i++)belfries.Add(WaysideBells.Name(i));
        FieldType Type(GameObject obj)
        {
            if(!field.TryGetValue(obj.name,out var info))
                field.Add(obj.name,info=new(){first=obj.transform.position});
            return info;
        }
        foreach(var p in originals)
        {
            var entry=Type(p.obj);
            entry.props++;props++;
            entry.meshes.Add(p.mesh);
            entry.materials.Add(p.material.ToString());
            if(p.support!=null)entry.supports.Add(p.support.obj.name);
        }
        foreach(var p in exhibits)inYard[p.obj]=p.material.ToString();
        foreach(var bed in garden)
            if(bed.display.transform.IsChildOf(yard))inYard[bed.display.gameObject]=SpellLoad.Material.Leaves.ToString();
        if(studyGravel?.study && studyGravel.study.transform.IsChildOf(yard))
            inYard[studyGravel.study.gameObject]=SpellLoad.Material.Rock.ToString();
        foreach(var s in buildings.Originals)
        {
            if(s.obj.transform.IsChildOf(yard))
            {
                inYard[s.obj]=s.material.ToString();
                continue;
            }
            var entry=Type(s.obj);
            entry.sections++;sections++;
            entry.meshes.Add(s.original);
            entry.materials.Add(s.material.ToString());
            foreach(var upper in s.above)
                if(!upper.obj.transform.IsChildOf(yard))Type(upper.obj).supports.Add(s.obj.name);
        }

        // Yard-only display stands do not count as samples. Consider all
        // listed pieces even when several share one Archive entry.
        static void Track<T>(Dictionary<T,YardMatch> index,T key,string title,string material,bool single)
        {
            if(!index.TryGetValue(key,out var entry))index.Add(key,entry=new());
            entry.individual|=single;
            entry.titles.Add(title);
            entry.materials.Add(material);
        }
        for(int i=0;i<roster.Count;i++)
        {
            string title=$"{i+1:D3} {roster.Name(i)}";
            var parts=roster.Pieces(i);
            bool single=parts.Count==1;
            if(!single)groups++;
            foreach(var piece in parts)
            {
                if(!piece || !piece.activeInHierarchy || !piece.TryGetComponent<MeshFilter>(out var model) ||
                    !model.sharedMesh || model.sharedMesh.vertexCount==0 ||
                    !piece.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled)
                {
                    Debug.Log($"Coverage missing model in {title}");
                    defects++;
                    continue;
                }
                if(!inYard.TryGetValue(piece,out var surface))
                {
                    // Only a magical prize may appear without a damage
                    // receiver. Its matching case must have one, and may
                    // not parent the prize it is meant to release.
                    int k=TreasureArt.PrizeIndex(piece);
                    bool paired=false;
                    if(k>=0 && roster.Name(i)==TreasureArt.CaseNames[k])
                        foreach(var box in parts)
                            if(box && box.name==TreasureArt.CaseNames[k] && inYard.ContainsKey(box) &&
                                !piece.transform.IsChildOf(box.transform))paired=true;
                    if(!paired || !prizes.Add(k))
                    {
                        Debug.Log($"Coverage unregistered {piece.name} in {title}");
                        defects++;
                    }
                    else Debug.Log($"Coverage protected prize {piece.name} in {title}");
                    continue;
                }
                Track(byName,piece.name,title,surface,single);
                Track(byMesh,model.sharedMesh,title,surface,single);
                pieces++;
            }
        }

        int individual=0,assembly=0,shared=0,representative=0;
        foreach(var (name,entry) in field)
        {
            string status;
            int same=0;
            var art=new YardMatch();
            foreach(var mesh in entry.meshes)
                if(mesh && byMesh.TryGetValue(mesh,out var match))
                {
                    art.titles.UnionWith(match.titles);
                    art.materials.UnionWith(match.materials);
                    same++;
                }
            // The central rail and screens span both sides of the nave.
            // Their exhibits are cropped to a single representative panel.
            if(byName.TryGetValue(name,out var display) &&
               (same>0 || name is "Choir screens" or "Court railing"))
            {
                if(display.individual){individual++;status="single";}
                else {assembly++;status="assembly";}
            }
            else if(belfries.Contains(name) && same==entry.meshes.Count && same>0 &&
                art.materials.IsSupersetOf(entry.materials))
            {
                // Bell frames have individual encounter names but all six
                // use exactly the same bronze and belfry geometry.
                display=art;status="shared mesh";shared++;
            }
            else if(name=="Bedrock" && byName.TryGetValue("Granite",out var granite) &&
                    byName.TryGetValue("Sandstone",out var sandstone))
            {
                // Procedural outcrop beds are split into the two hand-sized
                // samples built by Marches.YardRock with the same builder.
                display=new();
                display.titles.UnionWith(granite.titles);
                display.titles.UnionWith(sandstone.titles);
                display.materials.UnionWith(granite.materials);
                display.materials.UnionWith(sandstone.materials);
                status="representative";representative++;
            }
            else
            {
                // A displayed parent is a useful clue, never sufficient
                // evidence that an unlisted dependent is also represented.
                status="unmatched";pending.Add(name);
                display=art;
            }
            string linked=entry.supports.Count==0?"":" on "+string.Join(", ",entry.supports);
            string target=display.titles.Count==0?"none":string.Join(" | ",display.titles);
            string mismatch=display.materials.Count>0 && !display.materials.IsSupersetOf(entry.materials)?
                " yard materials="+string.Join(",",display.materials):"";
            if(mismatch.Length>0)defects++;
            Debug.Log($"Coverage {status} [{name}] props={entry.props} sections={entry.sections} "+
                $"models={same}/{entry.meshes.Count} material={string.Join(",",entry.materials)} "+
                $"at {entry.first:F1}{linked} => {target}{mismatch}");
        }
        defects+=pending.Count+TreasureArt.PrizeNames.Length-prizes.Count;
        Debug.Log($"Coverage unique field types={field.Count} props={props} sections={sections} "+
            $"exhibits={roster.Count} assemblies={groups} exhibited pieces={pieces} "+
            $"individual={individual} assembled={assembly} shared={shared} representative={representative} "+
            $"represented={field.Count-pending.Count} unmatched={pending.Count} "+
            $"protected prizes={prizes.Count}/{TreasureArt.PrizeNames.Length}");
        if(pending.Count>0)Debug.Log("Coverage review "+string.Join(" | ",pending));

        // These use separate destruction systems. Keep them outside the
        // totals for the Part and Section registries above.
        var secondary=new SortedSet<string>(StringComparer.Ordinal);
        if(paving!=null)secondary.Add("Cobbles");
        if(monuments!=null)
            foreach(var stone in monuments)if(stone.obj)secondary.Add(stone.obj.name);
        foreach(var patch in growth.Values)
        foreach(var tuft in patch)
        {
            if(tuft.owner is GameObject shrub && shrub)secondary.Add(shrub.name);
            else if(tuft.owner is Scree)secondary.Add("Scree");
        }
        foreach(var name in secondary)
        {
            string target="missing";
            if(byName.TryGetValue(name,out var entry))target=string.Join(" | ",entry.titles);
            else defects++;
            Debug.Log($"Coverage auxiliary [{name}] => {target}");
        }
        Debug.Log($"Coverage defects={defects}");
        return defects;
    }
}
