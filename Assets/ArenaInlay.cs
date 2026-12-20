using UnityEngine;
using static UnityEngine.Mathf;

// Each stone contains its own part of the pattern. Scars and a severed
// edge stay attached to the stone and the real terrain lies just below.
internal static class ArenaInlay
{
    internal const string Rose="Choir marquetry",Dial="Frost astrolabe";
    internal const float Lip=.016f;
    internal static void Lay(Breakables props,Transform parent,Vector3 centre,bool polar)
    {
        string title=polar?Dial:Rose;
        float radius=polar?13.19f:10.84f;
        var stone=new Material(Resources.Load<Shader>("ArenaInlay")){name=title};
        stone.SetFloat("_Dial",polar?1:0);
        stone.SetFloat("_Radius",radius);
        const int arc=8;
        int slabs=polar?12:8;
        for(int i=0;i<slabs;i++)
        {
            // Each wedge is a capped solid. Keep the top below the
            // smallest projected warning and bevel only the outer edge.
            var floor=new Masonry();
            var top=new Vector3[arc+2];
            var bottom=new Vector3[arc+2];
            top[0]=Vector3.up*Lip;
            bottom[0]=Vector3.down*.176f;
            for(int j=0;j<=arc;j++)
            {
                float a=(i-.5f+j/(float)arc)*2*PI/slabs;
                var unit=new Vector3(Sin(a),0,Cos(a));
                top[j+1]=unit*radius+top[0];
                bottom[j+1]=unit*(radius+.099f)+bottom[0];
            }
            Vector3 inside=(top[0]+bottom[arc/2+1])*.5f;
            floor.Polygon(top,inside,Color.white,-2);
            floor.Polygon(bottom,inside,Color.white,-2);
            for(int j=0;j<top.Length;j++)
            {
                int next=(j+1)%top.Length;
                floor.Polygon(new[]{bottom[j],bottom[next],top[next],top[j]},inside,Color.white,-2);
            }
            var go=floor.Build(title,stone);
            go.transform.SetParent(parent,false);
            go.transform.position=centre;
            props.buildings.Register(go,2,material:SpellLoad.Material.Stone);
        }
    }
}

// Check the exposed terrain separately from transient debris and make
// sure the next sector still has its own walkable, solid surface.
public sealed partial class Courtyard
{
    bool TestInlay(Vector3 centre,string title,bool shatter)
    {
        int count=0;
        foreach(var part in props.buildings.Originals)
            if(part.obj.name==title && part.obj.activeInHierarchy && !part.Broken &&
                Vector3.SqrMagnitude(part.obj.transform.position-centre)<.001f &&
                part.collider.enabled && part.collider.bounds.max.y<=centre.y+ArenaInlay.Lip+.012f &&
                part.collider.bounds.min.y<centre.y)count++;
        if(count!=(title==ArenaInlay.Dial?12:8))return false;
        var ray=new Ray(centre+new Vector3(.64f,.69f,6.83f),Vector3.down);
        if(!Physics.Raycast(ray,out var hit,.9f,1<<11) || hit.collider.name!=title ||
            !props.buildings.Resolve(hit.collider,out var tile))return false;
        if(!shatter)return tile.collider.sharedMesh==tile.original && tile.wear==0;
        if(!props.Focus(hit.collider,hit.point,ray.direction,new(Grimoire.Spring,SpellDamage.Spring)) ||
           tile.Broken || tile.wear<=0)return false;
        props.Focus(hit.collider,hit.point,ray.direction,new(Grimoire.Meteor,SpellDamage.Meteor,3));
        Physics.SyncTransforms();
        return tile.Broken && !tile.obj.activeSelf &&
            Physics.Raycast(ray,out var ground,.9f,1<<0,QueryTriggerInteraction.Ignore) &&
            Abs(ground.point.y-centre.y)<.013f &&
            Physics.Raycast(ray.origin+Vector3.right*4.8f,Vector3.down,out var next,.9f,1<<11) &&
            next.collider.name==title;
    }
}
