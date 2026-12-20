using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // Run with -batchmode -realmCheck. Test the actual controller on the same
    // centre lines that appear on the chart, without a roaming mob blocking
    // the fixture. Deliberately leave all physical props and structures live.
    IEnumerator RealmCheck()
    {
        yield return null;
        var hunt=props.hunt;
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        bool passed=true;
        int visits=0;
        float walked=0,peakGrade=0,largestError=0;
        void Verify(bool valid,string title)
        {
            if(!valid)Debug.LogError("Realm: "+title);
            passed&=valid;
        }
        Vector3 Ground(Vector2 p)=>new(p.x,Marches.Height(p.x,p.y),p.y);
        void StartAt(Vector2 p)
        {
            walker.enabled=false;
            walker.transform.position=Ground(p)+Vector3.up*.22f;
            walker.enabled=true;
            walker.Move(Vector3.down*.4f);
        }
        string Blocking(Vector3 at)
        {
            string names="";
            foreach(var c in Physics.OverlapCapsule(at+Vector3.up*.46f,at+Vector3.up*1.36f,.83f))
                if(c!=walker && c.name!="Downland")names+=" "+c.name+" @ "+c.bounds.center;
            return names;
        }
        foreach(var camp in Marches.Hearths)
        {
            var p=camp+Vector2.up*2;
            StartAt(p);
            Verify(Vector3.Distance(walker.transform.position,Ground(p))<.23f && walker.isGrounded &&
                Marches.WaterDepth(p.x,p.y)==0,"camp approach "+camp+" "+Blocking(Ground(p)));
        }
        void OpenRing(Vector2 glade,float radius)
        {
            var centre=Ground(glade);
            for(int k=0;k<16;k++)
            {
                float a=k*PI/8;
                var at=glade+new Vector2(Sin(a),Cos(a))*radius;
                StartAt(at);
                Verify((walker.transform.position-Ground(at)).magnitude<.24f && Abs(centre.y-Ground(at).y)<.63f,
                    "blocked arena "+at+" "+Blocking(Ground(at)));
            }
        }
        foreach(var glade in Marches.Glades)OpenRing(glade,7.92f);
        foreach(var station in Marches.Signals)OpenRing(station,2.74f);
        OpenRing(Marches.Glades[^1],15.8f);
        OpenRing(Hearthfires.Lens,12.4f);
        // The four high sills have a continuous outer boundary. The clear
        // centre of the northern edge leads into the original courtyard.
        void Rim(Vector2 p,Vector3 outward)
        {
            var at=Ground(p)-outward*1.43f;
            at.y=493;
            Verify(Physics.Raycast(at,outward,out var hit,2.6f) && hit.collider.name=="Mountain pass limits",
                "missing mountain boundary "+p);
        }
        for(int i=0;i<21;i++)
        {
            float t=(i+.5f)/21;
            float x=Lerp(Marches.West,Marches.East,t),z=Lerp(Marches.South,Marches.North,t);
            Rim(new(Marches.West,z),Vector3.left);Rim(new(Marches.East,z),Vector3.right);
            Rim(new(x,Marches.South),Vector3.back);
            if(Abs(x)>18.2f)Rim(new(x,Marches.North),Vector3.forward);
        }
        // Check the render seam separately from the high collision fence.
        // Every playable metre, including the four corners, must be shared.
        var joins=new System.Collections.Generic.HashSet<Vector2Int>();
        int sections=0,folds=0;
        foreach(Transform part in GameObject.Find("The Crown Range").transform)
        {
            if(part.name!="Escarpment")continue;
            sections++;
            var face=part.GetComponent<MeshFilter>().sharedMesh;
            var v=face.vertices;
            var t=face.triangles;
            for(int i=0;i<t.Length;i+=3)
            {
                var a=v[t[i]];
                if(Vector3.Cross(v[t[i+1]]-a,v[t[i+2]]-a).y<=0)folds++;
            }
            foreach(var p in v)
            {
                if(p.x<Marches.West || p.x>Marches.East || p.z<Marches.South || p.z>Marches.North)continue;
                if(p.x==Round(p.x) && p.z==Round(p.z) && p.y==Marches.Height(p.x,p.z))
                    joins.Add(new((int)p.x,(int)p.z));
            }
            Verify(!part.GetComponent<Collider>(),"scenic rim changed collision");
        }
        Verify(sections==4 && joins.Count==2*(Marches.East-Marches.West+Marches.North-Marches.South) &&
            folds==0,$"terrain seam has {joins.Count} joints and {folds} inverted faces on {sections} sides");
        // Walk into all four boundaries at boot level. On steep stretches
        // the slope itself can stop the walker just before the outer wall.
        void Approach(Vector2 edge,Vector3 outward)
        {
            StartAt(edge-new Vector2(outward.x,outward.z)*1.43f);
            var end=Ground(edge);
            for(int j=0;j<28;j++)walker.Move(outward*.15f+Vector3.down*.137f);
            var p=walker.transform.position;
            Verify(Vector3.Dot(p-end,outward)<0 && p.y>Marches.Height(p.x,p.z)-.23f,
                "walked through the rim at "+p);
        }
        Approach(new(24,Marches.North),Vector3.forward);
        Approach(new(-12,Marches.South),Vector3.back);
        Approach(new(Marches.East,-311),Vector3.right);
        Approach(new(Marches.West,-311),Vector3.left);
        Debug.Log($"Realm: {joins.Count} shared perimeter vertices, {folds} reversed faces");
        // A hunter coming up from the north can stop below this steep spur.
        // Report local grade and actual cover alongside the pilot's ridge run.
        var spur=Ground(new(166.1f,-494.4f));
        var toward=Ground(new(154,-522))-spur;
        toward.y=0;toward.Normalize();
        float grade=0;
        for(int i=1;i<=16;i++)
        {
            var p=spur+toward*(i*.25f);
            grade=Max(grade,(Marches.Height(p.x,p.z)-Marches.Height(p.x-toward.x*.25f,p.z-toward.z*.25f))*4);
        }
        Debug.Log($"Realm: eastern spur foot {spur:F2}, steepest 4 m approach {grade:F2}, nearby {Blocking(spur)}");
        // Paths also cross seams between terrain chunks. Raycasts catch a hole
        // and a height mismatch independently of the walker's contact skin.
        for(float x=Marches.West+.39f;x<Marches.East;x+=13.23f)
        for(float z=Marches.South+.75f;z<Marches.North;z+=13.57f)
        {
            Vector3 p=Ground(new(x,z));
            float delta=float.PositiveInfinity;
            foreach(var hit in Physics.RaycastAll(p+Vector3.up,Vector3.down,2,1))
                if(hit.collider.name is "Downland" or "Mountain ways")delta=Min(delta,Abs(p.y-hit.point.y));
            Verify(delta<.008f,"terrain and contact disagree "+p+" by "+delta);
            largestError=Max(largestError,delta);
            visits++;
        }
        int index=0;
        foreach(var route in Marches.Trails)
        for(int leg=0;leg<2;leg++)
        {
            var road=(Vector2[])route.Clone();
            if(leg==1)System.Array.Reverse(road);
            StartAt(road[0]);
            for(int j=1;j<road.Length;j++)
            {
                var from=road[j-1];
                float distance=(road[j]-from).magnitude;
                int steps=CeilToInt(distance/.15f);
                float old=Ground(from).y;
                for(int k=1;k<=steps;k++)
                {
                    var at=Vector2.Lerp(from,road[j],k/(float)steps);
                    var target=Ground(at);
                    peakGrade=Max(peakGrade,Abs(target.y-old)*steps/distance);
                    old=target.y;
                    var change=target-walker.transform.position;
                    change.y=0;
                    walker.Move(Vector3.ClampMagnitude(change,.16f)+Vector3.down*.113f);
                    walked+=distance/steps;
                    if((walker.transform.position-target).sqrMagnitude<1.04f*1.04f)continue;
                    Verify(false,$"road {index} leg {leg} segment {j} at {walker.transform.position}, expected {target}, {Blocking(walker.transform.position)}");
                    StartAt(road[j]);
                    break;
                }
            }
            if(leg==1)index++;
        }
        var pool=new Vector2(-188,-117);
        StartAt(pool);
        Verify(Marches.WaterDepth(pool.x,pool.y)>.28f && walker.isGrounded,"missing flooded inlet");
        Debug.Log($"Realm: {walked:F0} m by controller on {index} routes both ways, steepest grade {peakGrade:F2}, {visits} contacts, max floor error {largestError*1000:F2} mm");
        var logs=props.Targets().FindAll(p=>p.original && p.obj.name=="Log");
        Mesh distantLog=null;
        foreach(var log in logs)
        {
            var lod=log.obj.GetComponent<LODGroup>();
            Verify(lod && lod.lodCount==2,"missing road prop LOD");
            if(!lod || lod.lodCount!=2)continue;
            var pair=lod.GetLODs();
            var proxy=pair[1].renderers[0];
            var mesh=proxy.GetComponent<MeshFilter>().sharedMesh;
            Verify(pair[0].renderers[0].GetComponent<MeshFilter>().sharedMesh==log.mesh &&
                !proxy.GetComponent<Collider>() && proxy.gameObject.layer==log.obj.layer &&
                mesh.GetIndexCount(0)<log.mesh.GetIndexCount(0)*.16f && (!distantLog || distantLog==mesh),
                "road prop detail, sharing or collision changed");
            distantLog=mesh;
        }
        if(distantLog)Debug.Log($"Realm: {logs.Count} logs share a {distantLog.GetIndexCount(0)/3} triangle silhouette");
        Verify(logs.Count>1 && distantLog,"missing roadside logs");
        var censer=props.Find("Censer");
        var fire=censer?.obj.transform.Find("Lamplight");
        Verify(fire && fire.gameObject.activeInHierarchy,"unlit Sun Court brazier");
        if(fire)
        {
            var at=censer.shape.bounds.center;
            props.Strike(at+Vector3.forward*2,Vector3.back,Vector3.left,at.y,Vector3.back*4,new(){censer});
            Verify(!censer.obj.activeSelf && !fire.gameObject.activeInHierarchy,"fire survived lost bowl");
            ResetCourt();
            Verify(censer.shape.enabled && fire.gameObject.activeInHierarchy,"restore brazier");
        }
        foreach(var type in new[]{"Fen cypress","Silver fir","Amber ash"})
        {
            var tree=props.Find(type);
            Verify(tree!=null && tree.crown && tree.leaves,"missing cuttable "+type);
            if(tree==null)continue;
            var cut=tree.obj.transform.position+Vector3.up*1.27f;
            var ray=new Ray(cut+Vector3.right*3,Vector3.left);
            Verify(tree.shape.Raycast(ray,out var hit,5),"missed trunk "+type);
            if(!hit.collider)continue;
            props.HitTree(hit.collider,hit.point,ray.direction);
            var upper=props.Targets().Find(p=>p.obj.name==type && p.body && p.leaves);
            Verify(!tree.obj.activeSelf && upper!=null && upper.leaves.activeInHierarchy &&
                upper.crown && !tree.leaves.activeInHierarchy,"falling crown "+type);
            ResetCourt();
            Verify(tree.obj.activeSelf && tree.shape.Raycast(ray,out _,5) && tree.leaves.activeInHierarchy,"restore "+type);
        }
        var gate=props.buildings.Find("Forester gate");
        var lintel=props.buildings.Find("The copper branches");
        Verify(gate!=null && lintel!=null,"missing Forester gate");
        if(gate!=null && lintel!=null)
        {
            props.buildings.Damage(gate,gate.obj.transform.position+Vector3.up,Vector3.back,Vector3.zero,gate.capacity);
            Verify(!gate.obj.activeSelf && !lintel.obj.activeSelf,"arch survived lost support");
        }
        ResetCourt();
        if(gate!=null && lintel!=null)Verify(gate.obj.activeSelf && lintel.obj.activeSelf,"arch restoration");
        hunt.SetCampaign(true,1);
        var camps=new Hearthfires(transform,props);
        var study=new Journey();
        IEnumerator View(string name,float x,float z,float heading,float angle)
        {
            bool ridge=name is "Spur" or "Shoulder";
            if(ridge)Verify(SafeShoulder(x,z,heading,angle),"clear landing for "+name);
            else Travel(x,z,heading);
            pitch=-angle;
            walker.Move(Vector3.down*.42f);
            PositionCamera();
            if(ridge)Verify(TraceShoulder(name+" placement",true),"camera on "+name);
            camps.Tick(walker.transform.position,study);
            if(name=="Pool")combat.audio.Play(WorldAudio.Cue.Splash,walker.transform.position,.68f);
            if(name=="Scald")
            {
                // The same ember must leave a simple mark on a raised bank
                // but react with the standing water in the flooded inlet.
                var reactions=props.reactions;
                reactions.Enabled=true;
                reactions.Touch(Grimoire.Lance,Ground(Marches.Hearths[2])+Vector3.up*.08f,1);
                Verify(reactions.Events==0,"a dry bank caused a water reaction");
                reactions.Clear();
                combat.audio.Reset();
                int reaction=-1;
                reactions.OnReaction=(id,_)=>reaction=id;
                battle.Cast(Grimoire.Lance,new Ray(Palm,Ground(pool)-Palm),Palm,1);
                for(float end=Time.time+.76f;Time.time<end;)yield return null;
                var hit=battle.Contact;
                Verify(Marches.WaterDepth(hit.x,hit.z)>.13f && reactions.Events==1 &&
                    reaction==Reactions.Steam,"missing Scald at "+hit);
                var ripples=Shader.GetGlobalVectorArray("_ReedStep");
                Verify(ripples is {Length:>1} && ripples[0].w>0 && ripples[1].w==0,
                    "duplicate or missing ripple on an elemental impact");
                reactions.OnReaction=null;
            }
            if(name=="Chime")
            {
                // Aim a real water projectile into the room. The roof
                // should retain its colour when the impact has faded.
                var target=Ground(Marches.Signals[0]);
                battle.Cast(Grimoire.Spring,new Ray(Palm,target-Palm),Palm,1);
                for(float end=Time.time+.82f;Time.time<end;)yield return null;
                var light=Shader.GetGlobalVector("_EastChime");
                Verify(light.w>.36f && light.z>light.x && Shader.GetGlobalVector("_WestChime").w==0,
                    "water echo at the east signal "+light);
            }
            yield return null;
            Capture("Realm"+name,native:true);
            if(name=="Scald")props.reactions.Enabled=false;
        }
        // A new camera view can switch a creature to a different skinned
        // mesh. Give the renderer one frame per view to retire its old skin.
        CaptureRelief();
        yield return View("Downs",1,-24,187,4);
        yield return View("Graves",-38,-51,225,11);
        yield return View("Vale",51,-89,176,9);
        yield return View("Fen",-179,-94,234,4);
        yield return View("FenWater",-205,-116,262,1);
        yield return View("Pool",-187,-110,211,-7);
        yield return View("Scald",-187,-110,188,-6);
        yield return View("Grove",171,-89,126,4);
        yield return View("Firwood",201,-108,109,8);
        yield return View("Abyss",-42,-186,200,24);
        yield return View("Censers",-4.1f,-276,197,8);
        yield return View("Court",0,-281,166,14);
        yield return View("Desert",-169,-341,236,5);
        yield return View("Dunes",-232,-380,221,27);
        yield return View("Meadow",163,-325,140,12);
        yield return View("Alps",205,-379,138,12);
        yield return View("WestSignal",-233,-448,207,22);
        yield return View("EastSignal",212,-488,120,23);
        yield return View("Chime",237,-508,135,14);
        yield return View("Ascent",132,-474,202,11);
        yield return View("Pass",100,-519,232,15);
        yield return View("Starfall",5,-565,192,16);
        yield return View("Table",-10,-640,195,-12);
        yield return View("Lens",-12,-618,180,23);
        yield return View("RimLens",-12,-679,181,-26);
        yield return View("RimCourt",12,-9,7,-7);
        yield return View("RimEast",333,-311,98,6);
        yield return View("RimWest",-333,-311,266,6);
        yield return View("DryVerge",-8,-242,206,-20);
        yield return View("HighVerge",24,-420,18,-23);
        yield return View("Spur",166.1f,-494.4f,204,11);
        yield return View("Lookout",-11,-677,2,11);
        yield return View("Shoulder",283,-437,211,15);
        yield return ShoulderChecks(Verify);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-realmTiming")>=0)
            yield return RealmTiming(camps,study);
        var observatory=Object.FindAnyObjectByType<Orrery>();
        Verify(observatory && Shader.GetGlobalFloat("_Iris")==0,"unlit observatory");
        if(observatory)
        {
            Shader.SetGlobalFloat("_LensAligned",1);
            study.finished=true;
            observatory.Turn(3);
            Verify(Shader.GetGlobalFloat("_Iris")==1,"alignment of the four sighting rings");
            yield return View("Aligned",-12,-618,180,23);
            Shader.SetGlobalFloat("_LensAligned",0);
            observatory.Turn(3);
        }
        // Follow the posed feet through a walk-to-sprint transition. Verify
        // that several separate prints stayed on the same snow surface.
        Travel(-12,-623,180);
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        walker.Move(Vector3.down*.54f);
        TravelDirection(Vector3.zero);
        for(int i=0;i<93;i++)
        {
            var before=Player;
            var direction=TravelDirection(Vector3.forward);
            walker.Move((direction*(i<60?3.9f:9)+Vector3.down*3)/60);
            AdvanceWizard(before,1f/60,1f/60);
            PositionCamera();
            combat.audio.Step(mage.Footfall,Player,i>=60,mage.FootContact);
        }
        var tracks=GameObject.Find("Snow and sand bootprints").GetComponent<MeshFilter>().sharedMesh;
        Verify(tracks.bounds.size.z>3 && tracks.bounds.size.y<1,"placement of snow prints "+tracks.bounds);
        yaw=-26;pitch=44;
        PositionCamera();
        yield return null;
        Capture("RealmTracks",native:true);
        combat.audio.Reset();
        Verify(!GameObject.Find("Snow and sand bootprints").GetComponent<Renderer>().enabled,"clear prints");
        // Each signal has its own supports and roof. Removing a corner
        // extinguishes the instrument and leaves its counterpart standing.
        for(int i=0;i<2;i++)
        {
            var station=Ground(Marches.Signals[i]);
            var chamber=props.buildings.Find("Sounding chamber",station);
            var west=props.buildings.Find("West signal");
            var east=props.buildings.Find("East signal");
            Verify(chamber!=null && west!=null && east!=null,"missing signal "+i);
            if(chamber==null || west==null || east==null)continue;
            var corner=station+chamber.obj.transform.rotation*new Vector3(-4.8f,0,4.8f);
            var pier=props.buildings.Find("Signal foundation",corner);
            Verify(pier!=null,"missing corner "+i);
            if(pier==null)continue;
            props.buildings.Damage(pier,corner+Vector3.up,Vector3.forward,Vector3.zero,pier.capacity);
            Verify(!chamber.obj.activeSelf && west.obj.activeSelf==(i==0) && east.obj.activeSelf==(i!=0),
                "signal support "+i);
            ResetCourt();
            Verify(chamber.obj.activeSelf && chamber.obj.GetComponent<SignalEcho>().Strength==0 &&
                west.obj.activeSelf && east.obj.activeSelf && pier.collider.enabled,"signal reset "+i);
        }
        Debug.Log($"Realm check passed={passed}");
        Application.Quit(passed?0:1);
    }

    // The field guide uses the live chart, including any changes to roads,
    // contours or the flooded area. The chart itself stays GPU-only in play.
    static void CaptureRelief()
    {
        var map=MakeChart();
        var old=RenderTexture.active;
        var page=RenderTexture.GetTemporary(map.width,map.height,0,RenderTextureFormat.ARGB32);
        Graphics.Blit(map,page);
        RenderTexture.active=page;
        var copy=new Texture2D(map.width,map.height,TextureFormat.RGB24,false);
        copy.ReadPixels(new(0,0,map.width,map.height),0,0,false);
        var folder=System.IO.Path.GetFullPath(Application.dataPath+"/../../../Logs");
        if(SmallCaptures)folder=System.IO.Path.Combine(folder,"Preview");
        System.IO.Directory.CreateDirectory(folder);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"RealmChart.png"),copy.EncodeToPNG());
        RenderTexture.active=old;
        RenderTexture.ReleaseTemporary(page);
        Destroy(copy);Destroy(map);
    }

    // Use -realmCheck -realmTiming to include active patrols, the shoulder
    // camera, world effects, skinning and presentation at native resolution.
    IEnumerator RealmTiming(Hearthfires camps,Journey study)
    {
        var camera=GetComponent<Camera>();
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=-1;
        UniversalRenderPipeline.asset.renderScale=1;
        var rt=RenderTexture.GetTemporary(1920,1200,24);
        var sync=new Texture2D(1,1);
        camera.targetTexture=rt;
        const int batches=20;
        var timer=new System.Diagnostics.Stopwatch();
        var ms=new double[batches];
        bool profile=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-realmProfile")>=0;
        bool freezeHunt=false,render=true;
        IEnumerator Visit(string name,float x,float z,float heading,float angle)
        {
            Travel(x,z,heading);
            pitch=-angle;
            walker.Move(Vector3.down*.43f);
            yield return null;
            double sum=0;
            long hunt=0,pose=0,effects=0,submit=0,frame=0,drain=0;
            for(int j=-4;j<batches;j++)
            {
                bool measure=profile && j>=0;
                long previousTicks=0;
                void Split(ref long count)
                {
                    long next=timer.ElapsedTicks;
                    count+=next-previousTicks;
                    previousTicks=next;
                }
                timer.Restart();
                for(int k=0;k<3;k++)
                {
                    if(!freezeHunt)props.hunt.Tick(Player);
                    if(measure)Split(ref hunt);
                    camps.Tick(Player,study);
                    PositionCamera();
                    if(measure)Split(ref pose);
                    LateUpdate();
                    if(measure)Split(ref effects);
                    if(render)camera.Render();
                    if(measure)Split(ref submit);
                    yield return null;
                    if(measure)Split(ref frame);
                }
                if(render)
                {
                    var previous=RenderTexture.active;
                    RenderTexture.active=rt;
                    sync.ReadPixels(new Rect(0,0,1,1),0,0,false);
                    RenderTexture.active=previous;
                }
                if(measure)Split(ref drain);
                if(j>=0)sum+=ms[j]=timer.Elapsed.TotalMilliseconds/3;
            }
            System.Array.Sort(ms);
            Debug.Log($"Realm timing {name} 1920x1200 {1000*batches/sum:F1} fps, mean {sum/batches:F2} ms, p95 {ms[18]:F2} ms");
            if(profile)
            {
                // Wall clock on the main thread. Submit can include driver
                // waits and frame includes Unity's own update and physics.
                double Ms(long ticks)=>ticks*1000d/System.Diagnostics.Stopwatch.Frequency/(batches*3);
                Debug.Log($"Realm split {name} ms hunt={Ms(hunt):F2} camera={Ms(pose):F2} spells={Ms(effects):F2} submit={Ms(submit):F2} frame={Ms(frame):F2} drain={Ms(drain):F2}");
            }
        }
        yield return Visit("Downs",1,-24,187,4);
        yield return Visit("Fen",-187,-110,211,-7);
        yield return Visit("Firwood",200,-110,118,8);
        yield return Visit("Dunes",-169,-341,236,5);
        yield return Visit("Meadow",163,-325,140,12);
        yield return Visit("Pass",100,-519,232,10);
        yield return Visit("Lens",-12,-618,180,23);
        if(profile)
        {
            // Isolate whole rendering groups at the south gate. Keep the
            // simulation, camera and resolution identical between passes.
            // Repeat the reference to expose thermal and background variance.
            int normal=camera.cullingMask;
            var distance=camera.layerCullDistances;
            IEnumerator Trial(string label,int hidden=0)
            {
                camera.cullingMask=normal&~hidden;
                yield return Visit("profile/"+label,1,-24,187,4);
            }
            yield return Trial("reference");
            yield return Trial("no-grass",1<<16);
            yield return Trial("no-grove",1<<14);
            yield return Trial("no-structures",1<<11);
            yield return Trial("no-creatures",1<<12);
            yield return Trial("no-scenery",(1<<8)|(1<<9)|(1<<10)|(1<<15));
            var near=(float[])distance.Clone();
            near[11]=near[14]=near[15]=216;
            camera.layerCullDistances=near;
            yield return Trial("near-216");
            camera.layerCullDistances=distance;
            freezeHunt=true;
            yield return Trial("frozen-hunt");
            freezeHunt=false;render=false;
            yield return Trial("simulation-only");
            render=true;
            yield return Trial("repeat");
            camera.cullingMask=normal;
        }
        camera.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);
        Destroy(sync);
    }
}
