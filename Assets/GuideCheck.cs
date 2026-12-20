using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using Section=Structures.Section;

public sealed partial class Courtyard
{
    // Each side must be a physical, readable surface. Compare the reading
    // direction of the two pieces of lettering and their shared atlas row.
    static bool FingerFaces(Section finger,Marches.GuideArm arm,bool abbey)
    {
        var mesh=finger.original;
        var uv=mesh.uv;
        var points=mesh.vertices;
        var paints=mesh.colors;
        var t=finger.obj.transform;
        int count=0,wax=0;
        float row=-1;
        bool arch=false,towers=false;
        for(int i=0;i<uv.Length;i++)
        {
            if(paints[i].g>1.4f && paints[i].r<.4f && points[i].x<.64f)arch=true;
            if(paints[i].r>2 && points[i].x<.64f)towers=true;
            if(paints[i].r>1.5f && paints[i].r<1.6f && paints[i].g<.1f && points[i].x<.64f)
                wax|=points[i].z<0?1:2;
            if(uv[i].x<2 || i+3>=uv.Length)continue;
            var left=points[i];
            var right=points[i+3];
            int side=count==0?-1:1;
            if(left.z*side<=0 || (left.x-right.x)*side<=0 || uv[i].x>=uv[i+3].x ||
                uv[i].y>=uv[i+1].y || paints[i]!=arm.Enamel || count!=0 && row!=uv[i].y)return false;
            var centre=t.TransformPoint((left+points[i+2])*.5f);
            var outwards=t.forward*side;
            if(!finger.collider.Raycast(new(centre+outwards*2,-outwards),out var hit,2.1f) ||
                Vector3.Dot(hit.normal,outwards)<.99f)return false;
            row=uv[i].y;count++;i+=3;
        }
        return count==2 && arch==arm.bypass && towers==abbey && wax==(arm.label==Rookery.Title?3:0);
    }

    // Pan one rendered pixel across the inscription in quarter steps.
    // A moving edge should change monotonically. Excess travel measures
    // shimmer separately from the contrast that makes the words legible.
    void EnamelProof(Section hand,string name)
    {
        var body=hand.obj.transform;
        var ink=hand.obj.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_Letters");
        var camera=GetComponent<Camera>();
        int h=SmallCaptures?420:camera.enabled?1200:600,w=h*8/5;
        float focal=.5f*h/Tan(camera.fieldOfView*Deg2Rad*.5f);
        int face=System.Array.FindIndex(hand.original.uv,q=>q.x>=2);
        if(face<0 || !ink)return;
        var v=hand.original.vertices;
        var a=transform.InverseTransformPoint(body.TransformPoint(v[face]));
        var b=transform.InverseTransformPoint(body.TransformPoint(v[face+2]));
        var m=(a+b)*.5f;
        int left=CeilToInt(w*.5f+focal*Min(a.x/a.z,b.x/b.z))+2;
        int right=FloorToInt(w*.5f+focal*Max(a.x/a.z,b.x/b.z))-2;
        int y0=RoundToInt(h*.5f+m.y*focal/m.z);
        int radius=Max(1,FloorToInt(.096f*focal/Max(a.z,b.z)));
        if(left<0 || right>=w || right-left<9 || y0-radius<0 || y0+radius>=h)return;
        var eye=transform.position;
        var step=transform.right*(.25f*m.z/focal);
        var quality=QualitySettings.anisotropicFiltering;
        var weather=Marches.Atmosphere;
        bool sky=weather && weather.enabled;
        var ssao=FindOcclusion();
        int level=ink.anisoLevel;
        int pixels=(right-left+1)*(2*radius+1);
        var first=new float[pixels];
        var prior=new float[pixels];
        void Probe(int aniso)
        {
            ink.anisoLevel=aniso;
            float energy=0,motion=0;
            for(int i=0;i<=4;i++)
            {
                transform.position=eye+i*step;
                var frame=ReadFrame();
                int p=0;
                for(int y=y0-radius;y<=y0+radius;y++)
                for(int x=left;x<=right;x++,p++)
                {
                    var c=frame[y*w+x];
                    float l=.299f*c.r+.587f*c.g+.114f*c.b;
                    if(i==0)first[p]=l;
                    else motion+=Abs(l-prior[p]);
                    if(i==4)energy+=Abs(l-first[p]);
                    prior[p]=l;
                }
            }
            Debug.Log($"Enamel {name} {aniso}x, {pixels} samples, edge {energy/pixels:F3}, "+
                $"excess {(motion-energy)/pixels:F3}, relative {(motion-energy)/Max(1,energy):P1}");
        }
        try
        {
            QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
            if(sky)weather.enabled=false;
            if(ssao)ssao.SetActive(false);
            Probe(0);
            Probe(2);
            Probe(4);
        }
        finally
        {
            transform.position=eye;
            ink.anisoLevel=level;
            QualitySettings.anisotropicFiltering=quality;
            if(sky)weather.enabled=true;
            if(ssao)ssao.SetActive(true);
        }
    }

    // Exercise the signed junctions and walk the entire detour with a
    // physical break in the high bridge. The remaining long legs and the
    // interiors of the dungeons have their own regional runs.
    IEnumerator GuideCheck()
    {
        yield return null;
        bool ok=true;
        void Check(bool condition,string detail)
        {
            Debug.Log($"Guide {condition} {detail}");
            ok&=condition;
        }
        var hunt=props.hunt;
        hunt.SetCampaign(true,1);
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        var plans=Marches.Survey();
        var towards=Westreach.AbbeyRoute(out _);
        var shared=new HashSet<Vector2>();
        var posts=new List<Section>();
        foreach(var s in props.buildings.Originals)
            if(s.obj.name==GuideCarver.Upright && s.obj.transform.position.z<0)posts.Add(s);
        Check(posts.Count==plans.Length,$"{posts.Count} of {plans.Length} signed junctions");
        int arms=0,walks=0,faces=0;
        float compassError=0;
        var green=new List<(Vector2 origin,Section finger)>();
        var seen=new HashSet<Section>();
        Section first=null;
        Vector3 up=Vector3.up;
        void Photo(string title,Vector3 eye,Vector3 target)
        {
            eye.y=Max(eye.y,Marches.Height(eye.x,eye.z)+1.6f);
            // Keep the wizard a step behind the lens on rising ground.
            var operatorSpot=eye+Vector3.ProjectOnPlane(eye-target,up).normalized*2.6f;
            Travel(operatorSpot.x,operatorSpot.z,Quaternion.LookRotation(target-eye).eulerAngles.y);
            // A patrol close to the lens can cover a whole arm. Keep
            // the encounters in the distance for the approach views.
            for(int i=0;i<hunt.Count;i++)
            {
                var root=hunt.At(i).root;
                if((root.position-eye).sqrMagnitude<4.6f*4.6f)root.gameObject.SetActive(false);
            }
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            Capture("Guide"+title,tick:false);
            // Travel wakes local patrols. Keep their home positions for
            // spacing checks without letting a wanderer block the next leg.
            for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        }
        for(int j=0;j<plans.Length;j++)
        {
            var plan=plans[j];
            var place=plan[0].origin;
            Section post=posts.Find(s=>{
                var p=s.obj.transform.position;
                return (place-new Vector2(p.x,p.z)).sqrMagnitude<15*15;
            });
            if(post==null || !seen.Add(post) || post.above.Count!=plan.Length)
            {
                Check(false,$"missing post or arm at {place}");
                continue;
            }
            var at=post.obj.transform.position;
            Marches.GroundView(at);
            var spot=new Vector2(at.x,at.z);
            float verge=Marches.RoadDistance(at.x,at.z);
            float patrol=100;
            for(int i=0;i<hunt.Count;i++)
            {
                var m=hunt.At(i);
                patrol=Min(patrol,(m.home-at).magnitude);
            }
            bool intact=Marches.SignClear(spot) && post.obj.activeInHierarchy &&
                Abs(at.y-Marches.Height(at.x,at.z))<.01f && post.collider.enabled &&
                !post.obj.GetComponent<MeshRenderer>().forceRenderingOff && patrol>1.26f;
            for(int i=0;i<plan.Length;i++)
            {
                var arm=plan[i];
                var part=post.above[i];
                var t=part.obj.transform;
                var d=arm.bend-arm.origin;
                float bearing=Atan2(d.x,d.y)*Rad2Deg;
                var error=Abs(DeltaAngle(bearing,t.eulerAngles.y+90));
                compassError=Max(compassError,error);
                bool aimed=d.sqrMagnitude>.1f && error<.02f;
                bool abbey=towards.TryGetValue(arm.origin,out var next) && next==arm.bend;
                if(abbey)shared.Add(arm.origin);
                bool marked=part.original.name==GuideCarver.Finger+" / "+arm.label && FingerFaces(part,arm,abbey);
                if(marked)faces+=2;
                if(arm.bypass)green.Add((arm.origin,part));
                bool clear=true;
                for(int k=0;k<11;k++)
                {
                    var end=t.position+t.right*(part.original.bounds.max.x*k*.1f);
                    clear&=Marches.RoadDistance(end.x,end.z)>1.55f;
                }
                intact&=aimed && marked && clear && part.collider.enabled &&
                    (place-arm.origin).sqrMagnitude<4 && part.material==SpellLoad.Material.Wood;
                if(!aimed || !marked || !clear)
                    Debug.Log($"Sign {j} {arm.label}, bearing error {error:F4}, faces {marked}, verge {clear}");
                arms++;
                var endPoint=Vector2.MoveTowards(arm.origin,arm.bend,11);
                var points=new[]{OnPath(arm.origin),OnPath(endPoint)};
                string label=$"Sign {j} {arm.label}";
                if(WalkRoute(label,points) && WalkRoute(label,points,true))walks++;
                else ok=false;
            }
            Check(intact,$"{j} {plan[0].label} at {at:F2}, shoulder {verge:F1} m, nearest patrol {patrol:F1} m");
            var target=at+up*2.05f;
            if(j==0)
            {
                first=post;
                var front=target+new Vector3(1.9f,-.17f,5.22f);
                var back=target+new Vector3(-2.3f,.18f,-5.24f);
                bool Visible(Vector3 eye,Section hand)
                {
                    var end=hand.obj.transform.TransformPoint(Vector3.right*(hand.original.bounds.max.x*.5f));
                    return Physics.Linecast(eye,end,out var hit,Physics.DefaultRaycastLayers & ~(1<<12),
                        QueryTriggerInteraction.Ignore) && hit.collider==hand.collider;
                }
                Check(Visible(front,post.above[0]) && Visible(front,post.above[1]) &&
                    Visible(back,post.above[0]) && Visible(back,post.above[1]),"first crossing visible in both directions");
                Photo("First",front,target);
                Photo("Reverse",back,target);
                Photo("Approach",OnPath(Marches.Trails[0][17])+up*2.16f,target);
            }
            if(j==4)
            {
                Photo("HartwoodFire",OnPath(Westreach.Fires[0])+up*1.84f,target);
                EnamelProof(post.above[1],"High Timber");
                var offset=Quaternion.Euler(0,33,0)*Vector3.forward*5.84f;
                Photo("Hartwood",target+offset,target);
                Photo("HartwoodBack",target-offset,target);
            }
            if(j is 1 or 2 or 7 or 12 or 17 or 26 or 27 or 29)
            {
                var face=post.above[0].obj.transform;
                string title=j switch {1=>"Fen",2=>"East",7=>"Abbey",12=>"Crown",26=>"Kilns",27=>"Barrow",29=>"Cistern",_=>"Dawn"};
                var offset=j==17?new Vector3(1.12f,.17f,5.74f):face.forward*5.4f+face.right*1.75f;
                Photo(title,target+offset,target+face.right*.54f);
            }
            if(j>=31)
            {
                // Each pair uses opposite sides of one post. Choose the
                // bisector that keeps even the shortest arm in silhouette.
                (string title,float turn)=j switch {
                    31=>("Jade",-21f),32=>("RimNorth",45f),33=>("RimSouth",257f),
                    34=>("Valley",282f),35=>("WestSwitch",29f),36=>("Alpine",-15f),
                    37=>("Recovery",19f),38=>("LastCanal",-17f),
                    39=>("Caravan",176f),40=>("Saddle",79f),
                    41=>("FaultEast",162f),42=>("FaultWest",70f),
                    43=>("KiteWest",80f),44=>("KiteEast",138f),45=>("PostRoad",-15f),
                    46=>("Firwood",31f),47=>("Rookery",-58f),_=>("Junction"+j,0f)};
                var eye=Quaternion.Euler(0,-turn,0)*Vector3.forward*5.84f;
                if(j==31)target-=up*.18f;
                Photo(title,target+eye,target);
                // The exact opposite angle at the rescue fork is high
                // on the slope. Return on the road from the ravine floor.
                var back=j==37?Quaternion.Euler(0,278,0)*Vector3.forward*6.05f:-eye;
                Photo(title+"Back",target+back,target);
                if(j==31)
                {
                    Photo("JadeHearth",OnPath(Eastreach.Fires[1])+up*2.13f,target);
                    EnamelProof(post.above[0],"The Cistern");
                }
                if(j==32)Photo("RimApproach",OnPath(new(810,-672))+up*1.84f,target);
                if(j==38)Photo("LastHearth",OnPath(Eastreach.Fires[4])+up*1.89f,target);
                if(j==45)Photo("AmberHearth",Hearthfires.At(1)+up*1.81f,target);
                if(j==46)Photo("FirwoodHearth",Hearthfires.At(3)+up*1.81f,target);
                if(j==47)
                {
                    Check(at.x>6.4f && post.above.TrueForAll(s=>s.collider.bounds.min.x>3),
                        "the turf fingerpost stays east of the opening cast");
                    Photo("RookSpur",OnPath(Marches.Trails[0][2])+up*1.76f,target);
                }
            }
        }
        Check(walks==arms,$"{walks} bearings walked both ways, {routeMetres:F0} m");
        Check(faces==arms*2 && compassError<.02f,$"{faces} inscribed faces, largest compass error {compassError:F5} degrees");
        int waymarks=0;
        foreach(var sign in props.buildings.Originals)
        {
            if(sign.obj.name!=GuideCarver.Abbey || sign.obj.transform.position.z>=0)continue;
            var t=sign.obj.transform;
            var marker=new Vector2(t.position.x,t.position.z);
            var direction=new Vector2(t.right.x,t.right.z);
            bool match=false,duplicate=false;
            foreach(var leg in towards)
            {
                float distance=Vector2.Distance(leg.Key,marker);
                if(shared.Contains(leg.Key) && distance<7)duplicate=true;
                if(Abs(distance-5.64f)<.01f && Vector2.Dot(direction,(leg.Value-leg.Key).normalized)>.99999f)match=true;
            }
            if(!match || duplicate || !sign.collider.enabled)Check(false,$"Abbey arrow at {marker}, route {match}, duplicate {duplicate}");
            if(waymarks++==0)
                Photo("Waymark",t.position+t.forward*3.6f+up*1.76f,t.position+up*1.78f);
        }
        Check(shared.Count==9 && waymarks>0,$"Abbey bearings on {shared.Count} shared and {waymarks} standalone signs");
        yield return GuideDetour(green,Check,Photo);
        if(first!=null)
        {
            var p=first.obj.transform.position;
            Travel(p.x,p.z+6,180);
            Physics.SyncTransforms();
            var arm=first.above[0];
            var t=arm.obj.transform;
            var ray=new Ray(t.position+t.right*1.26f+t.forward,-t.forward);
            bool Shot()=>arm.collider.Raycast(ray,out var hit,2) &&
                props.Focus(arm.collider,hit.point,ray.direction,new(Grimoire.Spring,SpellDamage.Spring));
            Check(Shot() && !arm.Broken && arm.wear>0 && Shot() && arm.Broken &&
                !first.Broken && !first.above[1].Broken,"two Springbolts break only one enamel finger");
            var blow=new Ray(p+up+Vector3.forward,Vector3.back);
            bool sever=first.collider.Raycast(blow,out var cut,2) &&
                props.Focus(first.collider,cut.point,blow.direction,new(Grimoire.Meteor,SpellDamage.Meteor,2));
            Check(sever && first.Broken && first.above.TrueForAll(s=>s.Broken && !s.obj.activeSelf),
                "breaking the oak bearing drops every other finger");
            ResetCourt();
            Check(first.obj.activeInHierarchy && !first.Broken && first.above.TrueForAll(s=>
                !s.Broken && s.obj.activeInHierarchy && s.collider.sharedMesh==s.original && s.wear==0),
                "reset returns the inscribed meshes and their colliders");
        }
        HarpChecks(Check,Photo);
        yield return GuideDisplay(Check);
        Debug.Log($"Guide check passed={ok}");
        Application.Quit(ok?0:1);
    }

    // Enter through the same keyboard, filter and two mouse actions as
    // a visitor. Hits on the emblems must leave their field originals intact.
    IEnumerator GuideDisplay(System.Action<bool,string> check)
    {
        StartJourney(TestSlot("guide"),false);
        using var pilot=new FieldInput(this);
        yield return pilot.Tap(Key.F12);
        check(Reviewing && exhibits!=null,"entered the review yard");
        if(!Reviewing || exhibits==null)yield break;
        var world=props.buildings;
        var pieces=new List<Section>();
        foreach(string title in new[]{"Surveyor's fingerpost",GuideCarver.Abbey,"Post house fingerpost"})
        {
            bool letter=title=="Post house fingerpost",mounted=title!=GuideCarver.Abbey;
            string emblem=mounted?GuideCarver.Finger+" / "+(letter?Rookery.Title:"Low Road"):GuideCarver.Abbey;
            yield return pilot.Tap(Key.F12);
            yield return pilot.Click(YardTab(2));
            yield return pilot.Click(searchBar);
            yield return pilot.Text(title);
            int id=ResultCount==1?ResultId(0):-1;
            bool found=id>=0 && exhibits.Name(id)==title;
            check(found,$"find {title} in the object directory");
            if(!found)yield break;
            yield return pilot.Click(YardEntry(0),true);
            check(archive.Open && archive.ObjectOpen && archive.ObjectIndex==id,"inspect "+title);
            yield return pilot.Tap(Key.F8);
            yield return pilot.Click(YardEntry(0));
            check(viewKind==2 && viewIndex==id && !Paused && exhibits.Intact(id) &&
                (Player-exhibits.Stand(id)).sqrMagnitude<.25f,"visit "+title);
            Section plaque=null,shaft=null;
            foreach(var piece in exhibits.Pieces(id))
            {
                if(!world.Resolve(piece.GetComponent<MeshCollider>(),out var part))continue;
                if(piece.name==GuideCarver.Upright)shaft=part;
                if(part.original.name==emblem)plaque=part;
            }
            check(plaque!=null && (!mounted || shaft?.above.Count==3),"live fittings on "+title);
            if(plaque==null || mounted && shaft==null)yield break;
            if(letter)check(Abs(shaft.obj.transform.lossyScale.x-1)<.001f &&
                shaft.above.TrueForAll(s=>s.collider.bounds.max.x< -3),"full-size post clear of the central aisle");
            var face=plaque.obj.transform;
            Vector3 at=mounted?shaft.obj.transform.position+Vector3.up*1.96f:face.TransformPoint(.18f,1.55f,0);
            var eye=at-Quaternion.Euler(0,letter?-31:mounted?-61:0,0)*face.forward*(mounted?6.61f:3.89f);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(at-eye));
            Capture(letter?"GuideYardLetter":mounted?"GuideYardCanal":"GuideYardAbbey",tick:false);
            var start=face.TransformPoint(mounted?new Vector3(.459f,0,-1.21f):new Vector3(-.555f,1.91f,-1.21f));
            var ray=new Ray(start,face.forward);
            bool Strike(SpellLoad load)=>plaque.collider.Raycast(ray,out var hit,2) &&
                props.Focus(plaque.collider,hit.point,ray.direction,load);
            bool chip=Strike(new(Grimoire.Spring,SpellDamage.Spring)) && !plaque.Broken && plaque.wear>0;
            bool sever=Strike(new(Grimoire.Meteor,SpellDamage.Meteor)) && plaque.Broken;
            bool original=false;
            foreach(var part in world.Originals)
                if(part.original==plaque.original && part.obj.transform.position.z<0 && part.damage==0 && part.wear==0)
                    original=true;
            check(chip && sever && !exhibits.Intact(id) && original && (!mounted ||
                !shaft.Broken && shaft.above.TrueForAll(arm=>arm==plaque || !arm.Broken)),
                "a separate break at the emblem on "+title);
            pieces.Add(plaque);
        }
        yield return HarpDisplay(pilot,check,pieces);
        yield return pilot.Tap(Key.F12);
        yield return pilot.Click(YardNavigation(1));
        while(restoring)yield return null;
        check(pieces.Count==4 && pieces.TrueForAll(p=>p.obj.activeInHierarchy && !p.Broken && p.wear==0 &&
            p.collider.sharedMesh==p.original),"three marked boards and the harp lamp reset from the yard");
        yield return pilot.Tap(Key.F9);
        check(!Reviewing && !game.practice,"return to the journey");
    }

    // Find the shortest walkable line around a fallen pier. The player
    // can turn, change shoulders or use a neighbouring arch. Only recut a
    // loose stone if neither the central nor the adjacent bays will pass.
    IEnumerator LowRoadOpening(Vector3[] route,System.Action<Vector3[]> found)
    {
        var arch=OnPath(Eastreach.Trails[12][5]);
        int j=System.Array.FindIndex(route,p=>(p-arch).sqrMagnitude<.01f);
        if(j<=0 || j>=route.Length-1)
        {
            Debug.LogError("Low Road detour needs the arch and its two approaches");
            found(null);
            yield break;
        }
        var world=props.buildings;
        var up=Vector3.up;
        using var visible=new CanalFragments();
        var span=Eastreach.BridgeTo-Eastreach.BridgeFrom;
        const int half=12,rows=half*2,centre=22,lanes=2*centre+1;
        const int layers=Physics.DefaultRaycastLayers & ~(1<<12);
        // The seven spans run almost exactly perpendicular to the road.
        // A bay is eighteen of these steps. Leave clearance at both piers.
        var across=new Vector3(span.x,0,span.y)/(7*18);
        Vector3 Floor(Vector3 p)=>OnPath(new(p.x,p.z));
        var points=new Vector3[rows+1,lanes];
        var cost=new float[rows+1,lanes];
        var prev=new int[rows+1,lanes];
        var turn=new int[rows+1];
        for(int r=0;r<=rows;r++)
        {
            var p=r<=half?Vector3.Lerp(route[j-1],arch,r/(float)half)
                :Vector3.Lerp(arch,route[j+1],(r-half)/(float)half);
            for(int i=0;i<lanes;i++)points[r,i]=Floor(p+across*(i-centre));
        }

        // Physics and the chart sample the same ground triangles. Check
        // their actual normals, as well as the grade between successive
        // footholds. Neither a pile of rubble nor empty air counts as bed.
        var hits=new RaycastHit[32];
        var overlap=new Collider[32];
        float radius=walker.radius+.075f;
        var bottom=up*(radius+.012f);
        var top=up*(walker.center.y+walker.height*.5f+.065f-radius);
        float grade=Min(walker.slopeLimit-2,41)*Deg2Rad;
        float incline=Tan(grade),normal=Cos(grade);
        bool Grounded(Vector3 p)
        {
            int n=Physics.RaycastNonAlloc(p+up*.38f,Vector3.down,hits,.52f,1,QueryTriggerInteraction.Ignore);
            for(int k=0;k<n;k++)
                if(hits[k].collider.name=="Mountain ways" && Abs(hits[k].point.y-p.y)<.045f &&
                    hits[k].normal.y>=normal)return true;
            return false;
        }
        bool Stand(Vector3 p)
        {
            int n=Physics.OverlapCapsuleNonAlloc(p+bottom,p+top,radius,overlap,layers,QueryTriggerInteraction.Ignore);
            for(int k=0;k<n;k++)
                if(overlap[k].name!="Mountain ways")return false;
            return n<overlap.Length && Grounded(p) && !visible.Occupied(p+bottom,p+top,radius);
        }
        RaycastHit obstacle=default;
        Vector3 sight=default;
        bool Walk(Vector3 a,Vector3 b,bool aim=false)
        {
            int parts=Max(1,CeilToInt(Vector3.Distance(a,b)/.83f));
            var p=a;
            for(int k=1;k<=parts;k++)
            {
                var q=k==parts?b:Floor(Vector3.Lerp(a,b,k/(float)parts));
                var d=q-p;
                float run=Sqrt(d.x*d.x+d.z*d.z);
                if(Abs(d.y)>incline*run || !Grounded(q))return false;
                int n=Physics.CapsuleCastNonAlloc(p+bottom,p+top,radius,d.normalized,hits,
                    d.magnitude+.02f,layers,QueryTriggerInteraction.Ignore);
                int first=-1;
                for(int h=0;h<n;h++)
                    if(hits[h].collider.name!="Mountain ways" && (first<0 || hits[h].distance<hits[first].distance))
                        first=h;
                if(first>=0)
                {
                    if(aim && world.IsLoose(hits[first].collider))
                    {
                        obstacle=hits[first];
                        sight=(obstacle.point-p-walker.center).normalized;
                    }
                    return false;
                }
                if(n==hits.Length)return false;
                var shell=visible.InWay(p+bottom,p+top,radius,d.normalized,d.magnitude+.02f);
                if(!shell)shell=visible.InWay(q+bottom,q+top,radius,-d.normalized,d.magnitude+.02f);
                if(shell)
                {
                    // The exposed corner may extend beyond its contact
                    // hull. Aim for the actual fragment from the last
                    // clear foothold, never cast on a preview collider.
                    if(!aim)return false;
                    var from=p+walker.center;
                    var target=Vector3.Lerp(shell.ClosestPoint(from),shell.bounds.center,.054f);
                    var ray=new Ray(from,target-from);
                    if(Physics.Raycast(ray,out var hit,64,layers,QueryTriggerInteraction.Ignore) &&
                        hit.collider==shell && world.IsLoose(hit.collider))
                    {
                        obstacle=hit;
                        sight=ray.direction;
                    }
                    return false;
                }
                p=q;
            }
            return true;
        }

        // Work forwards from the original junction. At each turn retain
        // the shortest already swept path. Limit lateral changes to under
        // three metres at once, even in the approaches to the other bays.
        bool ChartWay(int width)
        {
            cost[0,centre]=0;
            if(!Stand(points[0,centre]))return false;
            for(int r=1;r<=rows;r++)
            {
                int limit=Min(width,Min(r,rows-r)*3);
                int previous=Min(width,Min(r-1,rows-r+1)*3);
                bool reached=false;
                for(int i=centre-limit;i<=centre+limit;i++)
                {
                    cost[r,i]=float.PositiveInfinity;
                    int shoulder=Abs(i-centre);
                    if(r==half && shoulder>4 && shoulder<14)continue;
                    var b=points[r,i];
                    if(!Stand(b))continue;
                    for(int k=0;k<=6;k++)
                    {
                        int origin=i+(k%2==0?1:-1)*((k+1)/2);
                        if(Abs(origin-centre)>previous || float.IsInfinity(cost[r-1,origin]))continue;
                        var a=points[r-1,origin];
                        float length=cost[r-1,origin]+Vector3.Distance(a,b)+.016f*shoulder;
                        if(length>=cost[r,i] || !Walk(a,b))continue;
                        cost[r,i]=length;
                        prev[r,i]=origin;
                        reached=true;
                    }
                }
                if(!reached)return false;
            }
            turn[rows]=centre;
            for(int r=rows;r>0;r--)turn[r-1]=prev[r,turn[r]];
            return true;
        }
        bool StillOpen()
        {
            for(int r=0;r<=rows;r++)
            {
                var p=points[r,turn[r]];
                if(!Stand(p))return false;
                if(r==0)continue;
                var a=points[r-1,turn[r-1]];
                if(!Walk(a,p) || !Walk(p,a))return false;
            }
            return true;
        }
        int recuts=0,quiet=0,wideSearches=0,shells=0;
        var search=System.Diagnostics.Stopwatch.StartNew();
        for(int pass=0;pass<28;pass++)
        {
            search.Start();
            Physics.SyncTransforms();
            shells=Max(shells,visible.Refresh(world,arch));
            if(quiet>0 && StillOpen())quiet++;
            else if(ChartWay(4))quiet=1;
            else
            {
                wideSearches++;
                quiet=ChartWay(centre)?1:0;
            }
            search.Stop();
            if(quiet>=3)
            {
                var course=new Vector3[route.Length+rows-2];
                System.Array.Copy(route,course,j);
                System.Array.Copy(route,j+1,course,j+rows-1,route.Length-j-1);
                float widest=0;
                for(int r=1;r<rows;r++)
                {
                    course[j+r-1]=points[r,turn[r]];
                    widest=Max(widest,Abs(turn[r]-centre)*across.magnitude);
                }
                int bay=RoundToInt((turn[half]-centre)/18f);
                Debug.Log($"Low Road through {points[half,turn[half]]}, bay {bay:+0;-0;0}, widest shoulder {widest:F2} m, "+
                    $"{wideSearches} checks of neighbouring arches, {shells} full meshes, {search.ElapsedMilliseconds} ms, {recuts} recuts");
                found(course);
                yield break;
            }
            if(quiet==0)
            {
                // Aim along the original road only. Never clear an entire
                // bay to make the check pass, or hit an intact support.
                obstacle=default;
                for(int r=1;r<=rows;r++)
                    if(!Walk(points[r-1,centre],points[r,centre],true))break;
                if(obstacle.collider && props.Focus(obstacle.collider,obstacle.point,sight,
                    new(Grimoire.Meteor,SpellDamage.Meteor)))
                {
                    recuts++;
                    Debug.Log($"Low Road recut {obstacle.collider.name} at {obstacle.point}");
                }
            }
            yield return new WaitForSeconds(.194f);
        }
        Debug.LogError($"No Low Road opening after {recuts} recuts and {wideSearches} searches of neighbouring arches");
        found(null);
    }

    IEnumerator GuideDetour(List<(Vector2 origin,Section finger)> green,
        System.Action<bool,string> check,System.Action<string,Vector3,Vector3> photo)
    {
        var e=Eastreach.Trails;
        var path=new List<Vector3>();
        var junction=new List<int>();
        // Walk from the northern bridgehead by the two valley switchbacks.
        // Derive the expected bearings from this independent continuous path.
        void Leg(Vector2[] trail,int start,int end)
        {
            int step=start<end?1:-1;
            if(path.Count==0)path.Add(OnPath(trail[start]));
            else check(Vector3.Distance(path[^1],OnPath(trail[start]))<.01f,"adjoining Low Road legs");
            junction.Add(path.Count-1);
            for(int i=start;i!=end;i+=step)path.Add(OnPath(trail[i+step]));
        }
        Leg(e[10],0,e[10].Length-1);
        Leg(e[12],e[12].Length-1,0);
        Leg(e[11],4,e[11].Length-2);
        junction.Add(path.Count-1);
        var steps=path.ToArray();
        var up=Vector3.up;
        var from=OnPath(Eastreach.BridgeFrom);
        var to=OnPath(Eastreach.BridgeTo);
        var centre=Vector3.Lerp(from,to,1.5f/7);
        var eye=centre+new Vector3(-26,12,19);
        var target=centre-up*5.3f;
        photo("Canal",eye,target);
        Physics.SyncTransforms();
        var ray=new Ray(centre+up*3,Vector3.down);
        var span=props.buildings.Find("Sun canal span",centre);
        bool impact=span!=null && Physics.Raycast(ray,out var hit,4,1<<11) &&
            hit.collider==span.collider && props.Focus(hit.collider,hit.point,ray.direction,
                new(Grimoire.Meteor,SpellDamage.Meteor,2));
        check(impact && span.Broken && !span.obj.activeSelf,"meteor removed the second Sun Canal span");
        if(!impact)yield break;
        yield return new WaitForSeconds(.74f);
        photo("CanalFalling",eye,target);
        yield return new WaitForSeconds(3.22f);
        Physics.SyncTransforms();
        photo("CanalBroken",eye,target);
        // The second arch may shear its neighbouring piers. Allow these
        // to reach the valley floor before probing the remaining route.
        yield return new WaitForSeconds(5);
        Physics.SyncTransforms();
        photo("CanalSettled",eye,target);
        int gap=0;
        var along=(to-from).normalized;
        for(int i=-5;i<=5;i++)
            if(!Physics.SphereCast(ray.origin+along*i,.28f,Vector3.down,out _,4,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))gap++;
        check(gap>=6,$"clear deck probes at the break {gap}/11");

        int correct=0;
        foreach(int i in junction)
        for(int step=-1;step<=1;step+=2)
        {
            if(i+step<0 || i+step>=steps.Length)continue;
            var p=steps[i];
            var bearing=Vector3.ProjectOnPlane(steps[i+step]-p,up).normalized;
            foreach(var mark in green)
                if(mark.origin==new Vector2(p.x,p.z) && mark.finger.obj.activeInHierarchy &&
                    !mark.finger.Broken && Vector3.Dot(mark.finger.obj.transform.right,bearing)>.99999f)
                {
                    correct++;break;
                }
        }
        check(correct==6 && green.Count==6,$"{correct} of 6 green arrows along the Low Road, both directions");
        Vector3[] clear=null;
        yield return LowRoadOpening(steps,result=>clear=result);
        float before=routeMetres;
        bool crossing=clear!=null && WalkRoute("Low Road",clear);
        bool returning=clear!=null && WalkRoute("Low Road",clear,true);
        check(crossing && returning,$"Low Road after collapse, walked {routeMetres-before:F0} m");
        var arch=OnPath(e[12][5]);
        var near=Vector3.Lerp(arch,OnPath(e[12][6]),.88f);
        photo("Arch",near+up*1.94f,arch+up*21.4f);
        if(clear!=null)
        {
            int mid=System.Array.FindIndex(steps,p=>(p-arch).sqrMagnitude<.01f)+(clear.Length-steps.Length)/2;
            photo("Underpass",clear[mid-2]+up*1.67f,clear[mid-1]+up*1.62f);
            photo("UnderpassBack",clear[mid+2]+up*1.67f,clear[mid+1]+up*1.62f);
        }
        ResetCourt();
        Marches.GroundView(centre);
        Physics.SyncTransforms();
        check(!span.Broken && span.obj.activeInHierarchy && span.collider.Raycast(ray,out _,4),
            "Sun Canal bearing and collision restored");
    }
}
