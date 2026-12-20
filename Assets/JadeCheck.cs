using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    // Measure the actual indexed triangle peaks. Both meshes share the
    // same vertex buffer layout but only a subset contributes at distance.
    internal static bool CheckDivide(bool lake)
    {
        bool ok=true;
        string sight=lake?"Glassmere":"Meadow";
        var summits=lake?new Vector2[]{new(490,-885),new(404,-1071),new(402,-1278)}:
            new Vector2[]{new(377,-445),new(398,-629),new(415,-784)};
        foreach(var centre in summits)
        {
            Vector3 peak=default,far=default,visible=default;
            foreach(var tile in groundTiles)
            {
                if(tile.step!=Pitch || !tile.Touches(centre.x-39,centre.y-39,centre.x+39,centre.y+39))continue;
                var vertices=tile.full.vertices;
                void Scan(Mesh m,ref Vector3 highest)
                {
                    foreach(var index in m.triangles)
                    {
                        var p=vertices[index];
                        if(p.y>highest.y && (new Vector2(p.x,p.z)-centre).sqrMagnitude<39*39)highest=p;
                    }
                }
                Scan(tile.full,ref peak);Scan(tile.far,ref far);
                Scan(tile.filter.sharedMesh,ref visible);
            }
            float projectedLine=52+9*Sin(far.x*.021f+far.z*.007f);
            float t=Max(InverseLerp(312,426,far.x),InverseLerp(694,838,-far.z));
            float snowline=31+SmoothStep(0,projectedLine,t);
            float cover=Eastreach.GlacierSaddle(far.x,far.z,far.y);
            bool cold=far.y>snowline+12 && far.y>=peak.y*.79f && visible.y>=far.y-.01f && cover>.56f;
            ok&=cold;
            Debug.Log($"Divide {cold} at {centre} close {peak:F1}, distant {far:F1}, from {sight} {visible:F1}, snow above {snowline:F1} m, alpine factor {cover:F2}");
        }
        return ok;
    }
}

internal sealed partial class Breakables
{
    internal Specimen BankSample(bool gravel)
    {
        float best=0;
        Tuft root=default;
        foreach(var patch in growth.Values)
        foreach(var tuft in patch)
        {
            var p=tuft.at;
            if(p.x<777 || p.x>900 || p.z< -334 || p.z> -247 || p.y<19.43f ||
                (gravel?tuft.owner is not Scree:tuft.owner!=null) || Eastreach.ShoreDistance(p.x,p.z)>1.125f)continue;
            float score=tuft.half+.24f*tuft.width;
            if(score<best || Physics.Raycast(p+Vector3.up*2,Vector3.down,1.853f,Solids,Ignore))continue;
            root=tuft;best=score;
        }
        if(best==0)return null;
        return new Specimen{
            name=gravel?"wet gravel":"reeds",at=root.at,height=root.half*2,
            gone=()=>gravel?((Scree)root.owner).removed[root.slot]:Scar(root.at)>.48f,
            indices=()=>gravel?((Scree)root.owner).mesh.GetIndexCount(0):0
        };
    }
}

public sealed partial class Courtyard
{
    // Stop at each entrance, inspect the spring at eye level, then strike
    // examples taken from the actual shore. No temporary scenery is added.
    IEnumerator JadeCheck()
    {
        yield return null;
        bool ok=true;
        void Check(bool pass,string detail)
        {
            ok&=pass;
            Debug.Log($"Jade {pass} {detail}");
        }
        var hunt=props.hunt;
        void ClearRoad()
        {
            for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
            Physics.SyncTransforms();
        }
        ClearRoad();
        void Road(int route,int start,int last)
        {
            var line=Eastreach.Trails[route];
            var path=new Vector3[last-start+1];
            for(int k=0;k<path.Length;k++)path[k]=OnPath(line[start+k]);
            Check(WalkRoute("Jade",path) && WalkRoute("Jade",path,true),"both ways on approach "+route);
        }
        Road(1,11,15);Road(2,5,8);Road(5,6,8);Road(8,0,2);
        Check(Marches.WaterDepth(839,-291)>.61f && Marches.WaterDepth(792,-342)==0,
            $"wet centre, dry fire, {routeMetres:F0} m walked");
        int outcrops=0;
        int boulders=0;
        Structures.Section talus=null;
        float burial=float.PositiveInfinity;
        var soles=new Dictionary<Mesh,Vector3[]>();
        foreach(var section in props.buildings.Originals)
        {
            var t=section.obj.transform;
            if(section.original.name=="Jade talus")
            {
                var shape=section.original.vertices;
                foreach(var stone in section.rocks)
                {
                    for(int i=0;i<11;i++)
                    {
                        var point=shape[stone.vertex+i];
                        burial=Min(burial,Marches.Height(point.x,point.z)-point.y);
                    }
                    boulders++;
                }
                if(talus==null || talus.rocks.Count<section.rocks.Count)talus=section;
            }
            if(t.position.z>=0 || t.name is not ("Ribbon sandstone" or "Wind pillar"))continue;
            if(!soles.TryGetValue(section.original,out var foot))
            {
                foot=System.Array.FindAll(section.original.vertices,p=>p.y<-.75f);
                soles.Add(section.original,foot);
            }
            foreach(var local in foot)
            {
                var edge=t.TransformPoint(local);
                burial=Min(burial,Marches.Height(edge.x,edge.z)-edge.y);
            }
            outcrops++;
        }
        Check(outcrops>0 && boulders>1 && burial>=.09f && !float.IsInfinity(burial),
            $"{outcrops} sandstone outcrops, {boulders} talus stones, minimum footing {burial:F3} m");
        int tufts=0,flowers=0;
        float gap=float.NegativeInfinity;
        bool rooted=true;
        var blades=new List<Vector3>();
        var anchors=new List<Vector2>();
        foreach(var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            if(f.name!="Dry rye" || f.gameObject.layer!=10 || !f.sharedMesh)continue;
            f.sharedMesh.GetVertices(blades);
            f.sharedMesh.GetUVs(1,anchors);
            if(anchors.Count!=blades.Count || blades.Count%32!=0){rooted=false;continue;}
            for(int i=0;i<blades.Count;i+=32)
            {
                for(int j=i;j<i+32;j++)rooted&=anchors[j]==anchors[i];
                for(int j=i;j<i+32;j+=4)
                {
                    var root=(blades[j]+blades[j+1])*.5f;
                    gap=Max(gap,root.y-Marches.Height(root.x,root.z));
                }
                tufts++;
            }
        }
        Check(tufts>0 && rooted && gap<0,$"{tufts} dry tufts, one anchor per eight shoots, highest root {gap:F3} m");
        rooted=true;
        foreach(var p in props.Originals)
        {
            if(p.obj.name!="Century flower" || p.obj.transform.position.z>0)continue;
            var root=p.obj.transform.position;
            float y=Marches.Height(root.x,root.z);
            rooted&=p.material==SpellLoad.Material.Leaves && y>=root.y && y-root.y<.13f;
            flowers++;
        }
        Check(flowers>0 && rooted,$"{flowers} rooted, breakable century flowers");
        Travel(792,-342,61);
        pitch=2;PositionCamera();Capture("JadeArrival",tick:false);
        var noria=props.buildings.Find(NoriaDrive.Wheel)?.obj.GetComponent<NoriaDrive>();
        if(noria)
        {
            int clear=0;
            var masks=new HashSet<string>();
            for(int i=-3;i<=3;i++)
            for(int j=-3;j<=3;j++)
            {
                if(i*i+j*j>10)continue;
                var aim=noria.transform.position+noria.Right*(i*1.98f)+Vector3.up*(j*1.98f);
                if(!Physics.Linecast(transform.position,aim,out var hit,TourScenery,QueryTriggerInteraction.Ignore)
                    || hit.collider==noria.rotor.collider || hit.collider.name==NoriaDrive.Bearing)clear++;
                else masks.Add(hit.collider.name+" "+hit.collider.transform.position.ToString("F1"));
            }
            Check(clear>=28,$"noria through the palms from the hearth {clear}/37 clear, masks {string.Join(", ",masks)}");
            clear=0;masks.Clear();
            for(int i=-2;i<=2;i++)
            for(int j=0;j<6;j++)
            {
                var aim=Eastreach.LiftPoint(1.71f*i,6+j*4.42f,0);
                if(!Physics.Linecast(transform.position,aim,out var hit,TourScenery,QueryTriggerInteraction.Ignore) ||
                    hit.collider.name is "Windcatcher" or "Windcatcher shutters" or NoriaDrive.Flume or NoriaDrive.Pier or
                        Eastreach.LiftSteps or Eastreach.LiftTurn)clear++;
                else masks.Add(hit.collider.name+" "+hit.collider.transform.position.ToString("F1"));
            }
            Check(clear>=22,$"Windcatcher from the hearth {clear}/30 clear, masks {string.Join(", ",masks)}");
        }
        void Photo(string title,Vector3 eye,Vector3 target)
        {
            eye.y=Max(eye.y,Marches.Height(eye.x,eye.z)+1.21f);
            var offset=Vector3.ProjectOnPlane(eye-target,Vector3.up).normalized*2.64f;
            Travel(eye.x+offset.x,eye.z+offset.z,Quaternion.LookRotation(target-eye).eulerAngles.y);
            ClearRoad();
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            Capture("Jade"+title,tick:false);
        }
        Photo("West",new(799,23,-308),new(865,26,-298));
        Photo("Shallows",new(839,20.88f,-305),new(807,23,-310));
        yield return NoriaCheck(Photo,Check);
        Photo("Ridge",new(783,59,-277),new(965,85,-274));
        Travel(163,-325,140);pitch=-12;PositionCamera();
        Capture("JadeMeadow",tick:false);
        Check(Marches.CheckDivide(false),"snow survives the distant terrain detail change");
        Photo("GlassDivide",new(-103,37,-1017),new(-49,34,-1040));
        Check(Marches.CheckDivide(true),"southern divide reflected across Glassmere");
        Photo("Border",new(441,59,-486),new(379,83,-443));
        Photo("Divide",new(514,79,-590),new(389,113,-639));
        if(talus!=null)
        {
            var sample=talus.rocks[0].bounds;
            foreach(var candidate in talus.rocks)
                if(candidate.bounds.size.y>sample.size.y)sample=candidate.bounds;
            var centre=sample.center;
            var inward=new Vector3(
                Marches.Height(centre.x-2,centre.z)-Marches.Height(centre.x+2,centre.z),0,
                Marches.Height(centre.x,centre.z-2)-Marches.Height(centre.x,centre.z+2)).normalized;
            Photo("Talus",centre+inward*Max(14,sample.size.y*1.62f)+Vector3.up*2,centre);
            var ray=new Ray(centre+Vector3.up*52,Vector3.down);
            bool hit=talus.collider.Raycast(ray,out var impact,66) &&
                props.Focus(impact.collider,impact.point,ray.direction,new(Grimoire.Meteor,SpellDamage.Meteor,2));
            Check(hit && talus.damage==1 && talus.rocks.Exists(s=>s.loose) &&
                talus.obj.activeInHierarchy && talus.collider.sharedMesh.GetIndexCount(0)<talus.original.GetIndexCount(0),
                "dislodged one boulder while its neighbours stayed fixed");
            ResetCourt();ClearRoad();
            Check(talus.collider.sharedMesh==talus.original && talus.rocks.TrueForAll(s=>!s.loose),"restored talus");
        }
        foreach(var type in new[]{"Date palm","Doum palm"})
        {
            Breakables.Part tree=null;
            int specimens=0,leaning=0;
            float rank=-1;
            bool lods=true;
            foreach(var p in props.Originals)
            {
                if(p.obj.name!=type || p.obj.transform.position.z< -416)continue;
                var stem=p.obj.transform;
                var lod=p.obj.GetComponent<LODGroup>();
                lods&=p.tree && p.crown && p.leaves && lod && lod.lodCount==2 &&
                    lod.GetLODs()[1].renderers.Length==2 && p.material==SpellLoad.Material.Wood;
                float tilt=Vector3.Angle(stem.up,Vector3.up);
                if(tilt>7)leaning++;
                specimens++;
                float score=tilt+stem.lossyScale.x*4;
                if(score>rank){rank=score;tree=p;}
            }
            Check(specimens>0 && lods,$"{specimens} {type}, {leaning} leaning, two crown resolutions");
            if(tree==null)continue;
            var t=tree.obj.transform;
            var mid=t.TransformPoint(Vector3.up*4.17f);
            var dot=Vector3.ProjectOnPlane(new Vector3(839,0,-291)-mid,Vector3.up).normalized;
            var eye=mid+(dot-Vector3.up*.214f)*11.68f*t.lossyScale.x;
            // Retain the shore view as a separate record. Move around a
            // crowded specimen to see its trunk, forks and frond shape.
            if(type=="Doum palm")Photo("Grove",eye,mid);
            float best=float.NegativeInfinity;
            for(int j=0;j<12;j++)
            {
                var sight=Quaternion.Euler(0,30*j,0)*dot-Vector3.up*.18f;
                var candidate=mid+sight*(11.68f*t.lossyScale.x);
                if(candidate.y<Marches.Height(candidate.x,candidate.z)+1.21f)continue;
                float view=0;
                foreach(var p in props.Originals)
                {
                    if(p==tree || p.obj.name is not ("Date palm" or "Doum palm"))continue;
                    var delta=p.crown.bounds.center-mid;
                    float f=Vector3.Dot(delta,sight)/sight.sqrMagnitude;
                    if(f<0 || f>11.68f*t.lossyScale.x)continue;
                    view=Min(view,(delta-sight*f).magnitude-p.crown.bounds.extents.x-2.81f);
                }
                view+=.173f*Vector3.Dot(sight,dot);
                if(view>best){best=view;eye=candidate;}
            }
            Photo(type.Split(' ')[0],eye,mid);
            var ray=new Ray(t.TransformPoint(Vector3.up*1.22f+Vector3.right*2),-t.right);
            Check(tree.shape.Raycast(ray,out var hit,6),"angled trunk collision "+type);
            if(!hit.collider)continue;
            props.HitTree(hit.collider,hit.point,ray.direction);
            var upper=props.Targets().Find(p=>p.obj.name==type && p.body && p.leaves);
            Check(!tree.obj.activeSelf && upper!=null && upper.crown && upper.leaves.activeInHierarchy &&
                !tree.leaves.activeInHierarchy,"falling fronds "+type);
            ResetCourt();ClearRoad();
            Check(tree.obj.activeSelf && tree.shape.Raycast(ray,out _,6) && tree.leaves.activeInHierarchy,
                "restored "+type);
        }
        foreach(bool gravel in new[]{false,true})
        {
            var specimen=props.BankSample(gravel);
            if(specimen==null){Check(false,gravel?"missing gravel":"missing reeds");continue;}
            long count=specimen.indices();
            var p=specimen.at+Vector3.up*Max(.23f,specimen.height*.48f);
            Photo(gravel?"Gravel":"Rushes",p+new Vector3(2.93f,1.32f,1.46f),p);
            props.CutGrowth(p,p,.53f,new(Grimoire.Meteor,SpellDamage.Meteor,2));
            Capture(gravel?"JadeChipped":"JadeCleared",tick:false);
            Check(specimen.gone() && (gravel?specimen.indices()<count:DrawnScar(specimen.at)>.48f),
                "spell removed "+specimen.name);
            ResetCourt();ClearRoad();
            Check(!specimen.gone() && count==specimen.indices(),"reset "+specimen.name);
        }
        RockShadowCheck(Check);
        yield return WindcatcherCheck(Check);
        Debug.Log($"Jade check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
