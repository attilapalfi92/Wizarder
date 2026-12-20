using UnityEngine;
using static UnityEngine.Mathf;

// Probe the live review exhibits with the same swept contacts and aim
// queries as the player. A reed has many strips but only one living root.
internal sealed partial class Breakables
{
    internal bool InspectPlant(string label,bool strike)
    {
        var bed=garden.Find(p=>p.display.name==label);
        if(bed==null || !bed.pot.obj.activeInHierarchy || !bed.display.gameObject.activeInHierarchy ||
            bed.foliage.Lost!=0 || bed.display.sharedMesh!=bed.source.original ||
            bed.display.GetComponent<Collider>() || bed.tips.Length==0 ||
            bed.tips[^1]!=bed.source.cards.Length || !bed.pot.collider.enabled)return false;
        if(!strike)return true;

        var t=bed.display.transform;
        var edge=Vector3.left*100;
        foreach(var card in bed.source.cards)
            if(card.centre.x>edge.x && card.centre.y>.024f)edge=card.centre;
        var point=t.TransformPoint(edge);
        var ray=new Ray(point+Vector3.up*1.43f,Vector3.down);
        if(SoftExhibit(ray,2,null)!=t || SoftExhibit(ray,.13f,null) ||
            Physics.Raycast(ray,1.42f,Solids,Ignore))return false;
        var end=point+Vector3.up*.001f;
        CutGrowth(ray.origin,end,.044f,new(Grimoire.Spring,5));
        if(bed.foliage.Lost!=0)return false;
        CutGrowth(ray.origin,end,.044f,new(Grimoire.Lance,SpellDamage.Lance));
        if(bed.foliage.Lost==0 || !bed.pot.obj.activeSelf ||
            bed.display.sharedMesh==bed.source.original)return false;
        int[] indices=bed.display.sharedMesh.triangles;
        var standing=new bool[bed.foliage.Count];
        for(int i=0;i<indices.Length;i+=6)standing[indices[i]/4]=true;
        int first=0,gone=0;
        foreach(int last in bed.tips)
        {
            for(int j=first+1;j<last;j++)if(standing[j]!=standing[first])return false;
            if(!standing[first])gone++;
            first=last;
        }
        Debug.Log($"Assay planting {label} lost {gone}/{bed.tips.Length} roots, {bed.foliage.Lost}/{bed.foliage.Count} strips");
        bool empty=gone==bed.tips.Length;
        return gone==1 && bed.display.gameObject.activeSelf!=empty &&
            indices.Length==6*(bed.foliage.Count-bed.foliage.Lost);
    }

    internal bool ClearPlanting(string label,bool smash)
    {
        var bed=garden.Find(p=>p.display.name==label);
        if(bed==null || !bed.display.gameObject.activeInHierarchy || bed.foliage.Lost==0)return false;
        if(smash)
        {
            var shape=bed.pot.collider;
            var ray=new Ray(shape.bounds.center-Vector3.forward*1.8f,Vector3.forward);
            if(!shape.Raycast(ray,out var hit,2) || SoftExhibit(ray,hit.distance,shape)!=bed.display.transform)return false;
            if(!Focus(shape,hit.point,ray.direction,new(Grimoire.Meteor,SpellDamage.Meteor,2)))return false;
        }
        else Burst(bed.bounds.center,Vector3.forward,1.73f,new(Grimoire.Spring,SpellDamage.Spring),ground:false);
        return !bed.display.gameObject.activeInHierarchy && bed.pot.obj.activeSelf!=smash &&
            (smash || bed.foliage.Lost==bed.foliage.Count);
    }
}
