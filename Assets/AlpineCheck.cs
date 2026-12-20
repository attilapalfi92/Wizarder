using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // The ordinary province survey walks every centreline. Cross the
    // switchbacks from bank to bank as well, stepping around the bends
    // and approaching the last hearth from three different directions.
    IEnumerator AlpineCheck()
    {
        yield return null;
        var hunt=props.hunt;
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        bool ok=true;
        void Check(bool success,string detail)
        {
            ok&=success;
            Debug.Log($"Alpine {success} {detail}");
        }
        void Photo(string name,Vector3 from,Vector3 to)
        {
            Marches.GroundView(from);
            transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
            Capture("Alpine"+name,tick:false);
        }
        routeMetres=0;
        int bends=0;
        var paths=FarSouth.Roads;
        foreach(int id in new[]{22,27,28,26})
        {
            var line=paths[id];
            var walk=new List<Vector3>();
            void Mark(Vector3 p)
            {
                p.y=Marches.Height(p.x,p.z);
                walk.Add(p);
            }
            for(int i=0;i<line.Length-1;i++)
            {
                var delta=line[i+1]-line[i];
                var side=Vector3.Cross(Vector3.up,delta).normalized;
                int sections=CeilToInt(delta.magnitude/17);
                Mark(line[i]);
                for(int j=0;j<sections;j++)
                {
                    float across=(++bends%2==0?-1:1)*3.46f;
                    Mark(line[i]+delta*((j+.5f)/sections)+side*across);
                }
            }
            Mark(line[^1]);
            var points=walk.ToArray();
            Check(WalkRoute("Pass shoulder "+id,points),"ascent "+id);
            Check(WalkRoute("Pass shoulder "+id,points,true),"descent "+id);
            yield return null;
        }
        Check(bends>80 && routeMetres>3500,$"{bends} crossings, {routeMetres:F0} m");
        var spine=paths[22];
        int close=0;
        var shapes=new HashSet<Mesh>();
        int triangles=0,open=0,wrong=0,models=0;
        void Stone(Structures.Section s)
        {
            var mesh=s.filter.sharedMesh;
            models++;
            var material=s.obj.GetComponent<MeshRenderer>().sharedMaterial;
            string expected=s.obj.name=="Glacier serac"?"Wizarder/Glacier":"Wizarder/Outcrop";
            if(mesh!=s.collider.sharedMesh || !material || material.shader.name!=expected ||
                s.obj.name=="Ivory flute" && material.GetFloat("_Chalk")!=1)wrong++;
            if(!shapes.Add(mesh))return;
            var edges=new Dictionary<(int,int),int>();
            void Edge(int i,int j)
            {
                var key=i<j?(i,j):(j,i);
                edges.TryGetValue(key,out int count);
                edges[key]=count+1;
            }
            var face=mesh.triangles;
            for(int i=0;i<face.Length;i+=3)
            {
                int a=face[i],b=face[i+1],c=face[i+2];
                Edge(a,b);Edge(b,c);Edge(c,a);triangles++;
            }
            foreach(var pair in edges)if(pair.Value!=2)open++;
        }
        foreach(var s in props.buildings.Originals)
        {
            if(s.obj.name is "Storm granite" or "Glacier serac" or "Ivory flute" or "Glassmere boulder")Stone(s);
            if(s.obj.name is not ("Storm granite" or "Glacier serac"))continue;
            var p=s.obj.transform.position;
            if(Abs(p.x)>228 || p.z> -1540 || p.z< -1915)continue;
            float dist=Marches.RoadDistance(p.x,p.z);
            if(dist<30)close++;
        }
        Check(wrong==0 && open==0 && shapes.Count==20 && models>=550,
            $"{models} exposures, {shapes.Count} shapes, {triangles} faces, {wrong} mismatches, {open} open edges");
        Check(close>=42,$"{close} rock groups near the central route");
        foreach(var (id,leg,name) in new[]{(22,3,"Trees"),(22,5,"Saddle"),(22,6,"Spine"),
            (22,7,"Bend"),(22,9,"Ridge"),(22,11,"Gateway"),(27,1,"Glacier"),(28,2,"Choir")})
        {
            var line=paths[id];
            var a=line[leg];var b=line[leg+1];
            Photo(name,a+Vector3.up*1.86f,b+Vector3.up*5.1f);
            yield return null;
        }
        Photo("Lookout",spine[10]+Vector3.up*2.4f,spine[8]+Vector3.up*24);

        void Air(string title,Vector3 feet,Vector3 direction,int limit)
        {
            var eye=feet+Vector3.up*1.8f;
            Marches.GroundView(feet);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(direction));
            var weather=Marches.Atmosphere;
            var noise=FindOcclusion();
            if(noise)noise.SetActive(false);
            weather.enabled=false;
            ReadFrame();
            var off=ReadFrame();
            var control=ReadFrame();
            float saved=Shader.GetGlobalFloat("_WeatherCover");
            weather.enabled=true;
            Shader.SetGlobalFloat("_WeatherCover",1);
            var distant=ReadFrame();
            Shader.SetGlobalFloat("_WeatherCover",0);
            var on=ReadFrame();
            if(noise)noise.SetActive(true);
            int Changed(Color32[] a,Color32[] b)
            {
                int n=0;
                for(int i=0;i<a.Length;i++)if(Abs(a[i].g-b[i].g)>3 || Abs(a[i].r-b[i].r)>4)n++;
                return n;
            }
            int motes=Changed(on,distant),banks=Changed(distant,off),jitter=Changed(control,off);
            Check(motes>limit && jitter<24 && (title!="Drift" || banks>240),
                $"{title} nearby {motes} px, distant {banks} px, noise {jitter} px");
            Capture("Alpine"+title,tick:false);
            Shader.SetGlobalFloat("_WeatherCover",saved);
        }
        Air("Drift",spine[6],spine[7]-spine[6]+Vector3.up*7,42);
        Air("Dune",OnPath(Eastreach.Fires[0])+Vector3.right*3,new(1,.06f,-2),8);
        Air("Wood",OnPath(Westreach.Fires[0])+Vector3.right*3,new(-1,.08f,-2),1);
        yield return null;
        // Cut a roof above a snowy stretch and measure the same shelter
        // probes as the live camera, including the edge and the reset.
        var basePoint=spine[7];
        Marches.GroundView(basePoint);
        var roof=new Masonry();
        roof.Block(Vector3.zero,new Vector3(7,.5f,7),Color.gray);
        var gallery=roof.Build("Weather station",stone);
        gallery.transform.position=basePoint+Vector3.up*4;
        var tile=props.buildings.Register(gallery,3);
        Physics.SyncTransforms();
        float centre=Marches.SkyCover(basePoint);
        float edge=Marches.SkyCover(basePoint+Vector3.right*3);
        for(int i=0;i<4 && !tile.Broken;i++)
            props.Focus(tile.collider,basePoint+Vector3.up*3.75f,Vector3.up,new(Grimoire.Meteor,SpellDamage.Meteor,2));
        props.buildings.ClearDebris();
        Physics.SyncTransforms();
        float hole=Marches.SkyCover(basePoint);
        props.buildings.Restore();Physics.SyncTransforms();
        float rebuilt=Marches.SkyCover(basePoint);
        Check(centre==1 && edge>0 && edge<1 && hole==0 && rebuilt==1,
            $"roof cover {centre} centre, {edge} edge, {hole} broken, {rebuilt} restored");
        gallery.SetActive(false);
        foreach(string name in new[]{"Storm granite","Glacier serac","Ivory flute"})
        {
            Structures.Section chosen=null;
            RaycastHit surface=default;
            float best=float.PositiveInfinity;
            foreach(var s in props.buildings.Originals)
            {
                if(s.obj.name!=name || !s.obj.activeInHierarchy || s.capacity>7 || s.capacity<3)continue;
                var b=s.collider.bounds;
                var p=s.obj.transform.position;
                if(p.z> -1560 || b.extents.y<.68f)continue;
                float distance=Marches.RoadDistance(p.x,p.z)+Abs(p.x)*.051f;
                if(distance>=best)continue;
                var ray=new Ray(new Vector3(p.x,b.max.y+1,p.z),Vector3.down);
                if(!s.collider.Raycast(ray,out var hit,b.size.y+2) || hit.point.y<Marches.Height(p.x,p.z)+.35f)continue;
                best=distance;chosen=s;surface=hit;
            }
            if(chosen==null){Check(false,"no exposed "+name);continue;}
            var point=surface.point;
            var foot=chosen.obj.transform.position;
            var eye=point+new Vector3(3.3f,3.61f,6.72f);
            eye.y=Max(eye.y,Marches.Height(eye.x,eye.z)+1.82f);
            string tag=name=="Storm granite"?"Granite":name=="Ivory flute"?"Chalk":"Ice";
            Photo(tag,eye,point);
            props.Focus(chosen.collider,point,Vector3.down,new(Grimoire.Spring,SpellDamage.Spring,1));
            Check(!chosen.Broken && chosen.wear>0 && chosen.collider.enabled,name+" resists a new wizard");
            int blasts=0;
            while(!chosen.Broken && blasts<7)
            {
                props.Focus(chosen.collider,point,Vector3.down,new(Grimoire.Meteor,SpellDamage.Meteor,2));
                blasts++;
            }
            Physics.SyncTransforms();
            Check(chosen.Broken && !chosen.obj.activeSelf,$"{name} at {foot:F1} broke after {blasts} powerful casts");
            for(int j=0;j<33;j++)yield return null;
            Photo(tag+"Fall",eye,point);
            props.buildings.ClearDebris();
            props.buildings.Restore();
            Physics.SyncTransforms();
            Check(!chosen.Broken && chosen.obj.activeSelf && chosen.collider.enabled,name+" restored");
        }
        Debug.Log("Alpine check passed="+ok);
        Application.Quit(ok?0:1);
    }
}
