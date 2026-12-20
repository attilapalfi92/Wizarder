using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Part=Breakables.Part;
using Section=Structures.Section;
using Object=UnityEngine.Object;

// The north half of the review yard. Group the parts of a real assembly
// together. Its colliders, bearings and spell damage are live, but its
// lights, bells and relics must never change a journey in the other world.
internal sealed partial class ReviewObjects
{
    const float North=3500;
    internal int ExtraBays {get;private set;}
    static partial void WestAnnex(Annex a);
    static partial void EastAnnex(Annex a);
    static partial void DungeonAnnex(Annex a);
    static partial void KilnAnnex(Annex a);
    static partial void DawnAnnex(Annex a);
    static partial void SunkenAnnex(Annex a);
    static partial void HearthAnnex(Annex a);
    static partial void SouthAnnex(Annex a);
    static partial void LakeAnnex(Annex a);
    static partial void BarrowAnnex(Annex a);
    static partial void CisternAnnex(Annex a);
    // Assemble a scaled study of a complete site using its original modules,
    // including their rotation, strength, materials and support graph.
    internal sealed class Annex
    {
        readonly ReviewObjects gallery;
        readonly Breakables props;
        readonly Transform parent;
        readonly Material stone;
        readonly List<Section> sections;
        internal Annex(ReviewObjects gallery,Breakables props,Transform parent,Material stone)
        {
            this.gallery=gallery;this.props=props;this.parent=parent;this.stone=stone;
            sections=new(props.buildings.Originals);
        }
        internal void Group(string title,float x,float z,Vector2 origin,float yaw,float scale,params string[] names)
        {
            Group(title,x,z,origin,yaw,scale,80,names);
        }
        internal Dictionary<Section,Section> Group(string title,float x,float z,Vector2 origin,float yaw,float scale,
            float radius,params string[] names)
        {
            var chosen=new List<Section>();
            foreach(var section in sections)
            {
                if(System.Array.IndexOf(names,section.obj.name)<0)continue;
                Vector3 p=section.obj.transform.position;
                if((origin-new Vector2(p.x,p.z)).sqrMagnitude<=radius*radius)chosen.Add(section);
            }
            return chosen.Count>0?Mount(title,x,z,scale,180-yaw,chosen,null,true):null;
        }
        // Isolate one bay even when its span is wider than the distance
        // between the centres of two successive bays.
        internal void Span(string title,float x,float z,float west,float east,
            float yaw,float scale,params string[] names)
        {
            var chosen=sections.FindAll(s=>s.obj.transform.position.x>west &&
                s.obj.transform.position.x<east && System.Array.IndexOf(names,s.obj.name)>=0);
            if(chosen.Count>0)Mount(title,x,z,scale,180-yaw,chosen,null,true);
        }
        internal void Sample(string title,float x,float z,string source,float scale=1,float yaw=0)
        {
            foreach(var p in props.Originals)
                if(p.obj.name==source){Mount(title,x,z,scale,yaw,null,p);return;}
            foreach(var s in sections)
                if(s.obj.name==source){Mount(title,x,z,scale,yaw,new(){s},null);return;}
        }
        Dictionary<Section,Section> Mount(string title,float x,float z,float scale,float yaw,
            List<Section> chosen,Part prop,bool assembly=false)
        {
            var show=new Exhibit{label=title};
            var view=Quaternion.Euler(0,yaw,0);
            var bounds=new Bounds();
            int count=chosen?.Count??1;
            for(int i=0;i<count;i++)
            {
                var original=prop?.obj??chosen[i].obj;
                var mesh=prop?.mesh??chosen[i].original;
                var copy=new GameObject(original.name);
                var t=copy.transform;
                t.SetParent(parent,false);
                var source=original.transform;
                if(assembly)
                {
                    t.SetPositionAndRotation(view*(source.position-chosen[0].obj.transform.position)*scale,view*source.rotation);
                    t.localScale=source.lossyScale*scale;
                }
                else { t.rotation=view;t.localScale=Vector3.one*scale; }
                copy.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=copy.AddComponent<MeshRenderer>();
                r.sharedMaterial=original.GetComponent<MeshRenderer>().sharedMaterial;
                if(i==0)bounds=r.bounds;else bounds.Encapsulate(r.bounds);
                show.pieces.Add(copy);
            }
            var extent=bounds.size;
            float fit=Min(1,Min(8/Max(.01f,extent.z),12/Max(.01f,extent.y)));
            var basePoint=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            var spot=new Vector3(x,.007f,North+z);
            var map=new Dictionary<Section,Section>();
            var supported=new HashSet<Section>();
            for(int i=0;i<count;i++)
            {
                var go=show.pieces[i];
                var t=go.transform;
                t.position=spot+(t.position-basePoint)*fit;
                t.localScale*=fit;
                if(prop!=null)
                {
                    var p=props.Add(go,ashSize:prop.ashSize,exhibit:true,material:prop.material);
                    if(prop.leaves)p.leaves=Object.Instantiate(prop.leaves,t,false);
                }
                else
                {
                    var s=chosen[i];
                    map[s]=props.buildings.Register(go,s.capacity,material:s.material);
                    map[s].kgPerMetre=s.kgPerMetre;
                    if(s.timber)supported.Add(map[s]);
                    // The water clock has paired lamps with distinct
                    // meshes. Preserve their order for its local controls.
                    foreach(Transform child in s.obj.transform)
                        if(child.name=="Lamplight")CopyLights(child,t,fit*scale);
                }
            }
            foreach(var pair in map)
                foreach(var upper in pair.Key.above)
                    if(map.TryGetValue(upper,out var next))
                    {
                        pair.Value.above.Add(next);
                        supported.Add(next);
                    }
            props.buildings.CopyBearings(map);
            // A bridge or viaduct on two different banks needs the missing
            // hillside under its high foot. Leave this off the turntable.
            if(assembly)foreach(var section in map.Values)
            {
                var b=section.obj.GetComponent<MeshRenderer>().bounds;
                if(supported.Contains(section) || b.min.y<.09f)continue;
                var baseCourse=new Masonry();
                baseCourse.Block(Vector3.up*b.min.y*.5f,
                    new(b.size.x+.14f,b.min.y+.003f,b.size.z+.14f),new(.162f,.146f,.14f),.91f);
                var plinth=baseCourse.Build("Elevated stand",stone);
                plinth.transform.SetParent(parent,false);
                plinth.transform.position=new(b.center.x,0,b.center.z);
                props.buildings.Register(plinth,4).above.Add(section);
            }
            show.aim=spot+Vector3.up*extent.y*(fit*.5f);
            show.stand=new(x,0,North+z-Clamp(2.88f+fit*Max(extent.z*.47f,extent.y*.31f),3.66f,6.45f));
            if(count==1)show.target=show.pieces[0].GetComponent<MeshRenderer>();
            gallery.collection.Add(show);
            gallery.ExtraBays=Max(gallery.ExtraBays,CeilToInt((z+extent.z*fit*.5f+1-56)/8));
            return map;
        }
        internal static void CopyLights(Transform source,Transform owner,float scale)
        {
            // LanternGlass stores each halo's world radius in its UV data.
            // Scale a private copy without touching the lamp in the field.
            var copy=Object.Instantiate(source.gameObject,owner,false);
            copy.name="Lamplight";
            var filter=copy.GetComponent<MeshFilter>();
            var mesh=Object.Instantiate(filter.sharedMesh);
            mesh.name="Lamplight";
            var uv=new List<Vector4>();
            mesh.GetUVs(0,uv);
            for(int i=0;i<uv.Count;i++)
            {
                var v=uv[i];v.z*=scale;v.w*=scale;uv[i]=v;
            }
            mesh.SetUVs(0,uv);
            filter.sharedMesh=mesh;
        }
    }
    sealed class Exhibit
    {
        internal string label;
        internal Vector3 stand,aim;
        internal Renderer target;
        internal readonly List<GameObject> pieces=new();
    }
    readonly List<Exhibit> collection=new();
    internal int Count=>collection.Count;
    internal string Name(int index)=>collection[index].label;
    internal Vector3 Stand(int index)=>collection[index].stand;
    internal IReadOnlyList<GameObject> Pieces(int index)=>collection[index].pieces;
    internal Vector3 Centre(int index)
    {
        var exhibit=collection[index];
        return exhibit.target && exhibit.target.gameObject.activeInHierarchy?
            exhibit.target.bounds.center:exhibit.aim;
    }
    internal bool Intact(int index)
    {
        foreach(var obj in collection[index].pieces)if(!obj.activeInHierarchy)return false;
        return true;
    }

    // Store the pristine meshes. The player may open the yard while the
    // corresponding piece in the field is disabled, breached or in flight.
    readonly struct Model
    {
        internal readonly GameObject original;
        internal readonly Mesh mesh;
        internal readonly Material finish;
        internal readonly int strength;
        internal readonly Part part;
        internal readonly Section section;
        internal SpellLoad.Material? Surface=>section?.material??part?.material;
        internal Model(GameObject obj,Mesh mesh,Material finish,int strength=0,Part part=null)
        {
            original=obj;this.mesh=mesh;this.finish=finish;this.strength=strength;this.part=part;section=null;
        }
        internal Model(Section s):this(s.obj,s.original,s.capacity){section=s;}
        internal Model(GameObject obj,Mesh mesh,int strength=0,Part part=null):
            this(obj,mesh,obj.GetComponent<MeshRenderer>().sharedMaterial,strength,part){}
    }

    internal ReviewObjects(Breakables props,Material stone,Transform parent)
    {
        var annex=new Annex(this,props,parent,stone);
        var models=new Dictionary<string,Model>();
        var rings=new List<Model>();
        var meridians=new List<Model>();
        foreach(var p in props.Originals)
        {
            string key=p.obj.name;
            if(models.ContainsKey(key))continue;
            models.Add(key,new(p.obj,p.mesh,part:p));
        }
        foreach(var s in props.buildings.Originals)
        {
            string key=s.obj.name;
            if(key=="Sighting rings"){rings.Add(new(s));continue;}
            if(key=="Meridian"){meridians.Add(new(s));continue;}
            // The two signal houses use different stone, shaft height and roof.
            if(s.obj.transform.position.x<0 &&
               key is "Signal foundation" or "Signal arcade" or "Sounding chamber" or "Resonator")
                key="West "+key;
            if(models.TryGetValue(key,out var old))
            {
                // Prefer the compact watchtower over the tall skyline silhouettes.
                if(key!="Watchtower" || Abs(s.original.bounds.size.y-12)>=Abs(old.mesh.bounds.size.y-12))continue;
            }
            models[key]=new(s);
        }
        // Environmental batches and pickups have no destruction record.
        // Read just the matching mesh renderers, including collected relics.
        // Do not duplicate scripts, rigidbodies or campaign interactions.
        const string floats="A pair of swimming floats",order="An order for dry blankets",
            tally="A nurse's tally",cup="A ferryman's eyecup",shipping="Sen's shipping order";
        var wanted=new HashSet<string>{
            floats,order,tally,cup,shipping,"Vigil stone","West reliquary","Votive basin",
            "Choir grille","The last ember","Choir screens","Scald bell","Resonant bronze",
            "Clapper",
            "The eclipsed star","Marigold","Shale","Ground cover","Bentgrass","Bedrock"
        };
        Material rye=null,rushes=null;
        foreach(var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            string id=f.name;
            if(id=="Dry rye")
            {
                if(f.gameObject.layer==10)rye??=f.GetComponent<MeshRenderer>().sharedMaterial;
                if(f.gameObject.layer==9)rushes??=f.GetComponent<MeshRenderer>().sharedMaterial;
            }
            if(!wanted.Contains(id) || !f.sharedMesh)continue;
            // Stone fragments can survive until the end of the reset frame.
            // Each cut adds a time-stamped face to the otherwise uncut mesh.
            if(id=="Vigil stone" && System.Array.Exists(f.sharedMesh.uv,tag=>tag.x>=0))continue;
            if(models.ContainsKey(id))continue;
            models[id]=new(f.gameObject,f.sharedMesh);
        }
        rings.Sort((a,b)=>b.mesh.bounds.size.x.CompareTo(a.mesh.bounds.size.x));
        // A MeshFilter can point at a previous, incomplete working mesh.
        // Large scenery sheets provide a sample from the original art.
        var rail=Masonry.YardRailing();
        models["Court railing"]=new(null,Panel(rail),stone,4);
        Object.Destroy(rail);
        var screen=models["Choir screens"];
        models["Choir screens"]=new(null,Panel(screen.mesh),screen.finish,4);
        var flora=models["Ground cover"].finish;
        var grass=new Material(flora);
        grass.SetTexture("_Brush",models["Bentgrass"].finish.GetTexture("_Brush"));
        models["Cobbles"]=new(null,Masonry.YardPaving(),stone,2);
        var rock=models["Bedrock"].finish;
        var gravel=new List<Breakables.Pebble>();
        var saved=Random.state;
        try
        {
            Random.InitState(3727);
            models["Granite"]=new(null,Marches.YardRock(false),rock);
            models["Sandstone"]=new(null,Marches.YardRock(true),rock);
            models["Scree"]=new(null,Marches.YardRock(false,gravel),rock);
        }
        finally{Random.state=saved;}

        Exhibit current=null;
        Vector3 Site(float x,float z,float y=0)=>new(x,y,North+z);
        void Start(string label,float x,float z,float distance=4)
        {
            current=new Exhibit{label=label,stand=Site(x,z-distance)};
            collection.Add(current);
        }
        GameObject Copy(string id,float x,float z,float scale=1,float yaw=0,float y=0,bool centre=false)
        {
            var model=models[id];
            var item=new GameObject(id);
            var t=item.transform;
            t.SetParent(parent,false);
            t.SetPositionAndRotation(Site(x,z,y),Quaternion.Euler(0,yaw,0));
            t.localScale=Vector3.one*scale;
            if(centre)
            {
                var b=model.mesh.bounds;
                t.position-=t.TransformVector(new(b.center.x,b.min.y,b.center.z));
            }
            item.AddComponent<MeshFilter>().sharedMesh=model.mesh;
            var renderer=item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=model.finish;
            if(model.original)
            {
                // Keep visual attachments such as the censer's moving flame.
                // The signal roof's audio and global sky channel stay in Orra.
                var light=model.original.transform.Find("Lamplight");
                if(light)Annex.CopyLights(light,t,scale);
            }
            current.pieces.Add(item);
            if(!current.target)
            {
                current.target=renderer;
                current.aim=t.TransformPoint(model.mesh.bounds.center);
            }
            return item;
        }
        Section Place(string id,float x,float z,float size=1,float yaw=0,float y=0,Section below=null,bool centre=false)
        {
            var go=Copy(id,x,z,size,yaw,y,centre);
            var model=models[id];
            if(id is "Granite" or "Sandstone")return props.buildings.RegisterBoulder(go);
            var piece=props.buildings.Register(go,Max(1,model.strength),below,model.Surface);
            if(model.section!=null)piece.kgPerMetre=model.section.kgPerMetre;
            return piece;
        }
        Part Display(string id,float x,float z,float scale=1,float yaw=0,float y=0,Part below=null,bool centre=false,
            SpellLoad.Material? surface=null)
        {
            var go=Copy(id,x,z,scale,yaw,y,centre);
            var original=models[id].part;
            var prop=props.Add(go,below,ashSize:original?.ashSize??0,exhibit:true,material:surface??models[id].Surface);
            if(original!=null && original.leaves)
                prop.leaves=Object.Instantiate(original.leaves,go.transform,false);
            return prop;
        }
        void Prop(string id,float x,float scale=1,float yaw=0,string title=null)
        {
            Start(title??id,x,7.6f,3.45f);
            Display(id,x,7.6f,scale,yaw,.014f,centre:true);
        }
        Part Support(Masonry shape,string id,float x,float z)
        {
            // Plinths stay in the garden when a study is put on the turntable.
            var go=shape.Build(id,stone);
            go.transform.SetParent(parent,false);
            go.transform.position=Site(x,z);
            return props.Add(go,exhibit:true);
        }

        // First walk. Movable household objects on the left, recovered
        // relics and court stonework on the right. The stands and their five
        // exhibits have individual supports and separate spell hitboxes.
        Prop("Lantern",-4.5f,1.25f,154);
        Prop("Pail",-7.3f,1.31f,12);
        Prop("Barrel",-10.1f,1.19f);
        Prop("Cask",-13,1.3f,8);
        Prop("Coffer",-16,1.55f,180);
        Prop("Ladder",-19,1.55f);
        Prop("Log",-23,1.26f,-11);
        Prop("Stump",-27,1.55f,23);
        Prop("Crag",-30.6f,1.1f,14);
        Prop("Shale",-33.7f,11,-16);
        Prop("Moss",-36.8f,.34f,-18,"Mossy rock");
        Prop("Marigold",-40,3.1f,12);
        foreach(var relic in new[]{floats,order,tally,cup,shipping})
        {
            float x=4.5f+(collection.Count-12)*2.68f;
            Start(relic,x,7.6f,2.47f);
            var pedestal=new Masonry();
            pedestal.Block(Vector3.up*.12f,new(1.16f,.24f,1.16f),new(.27f,.24f,.19f),.79f,8);
            pedestal.Block(Vector3.up*.62f,new(.76f,.79f,.76f),new(.141f,.166f,.18f),.76f,8);
            pedestal.Block(Vector3.up*1.06f,new(.94f,.14f,.94f),new(.46f,.303f,.124f),1.14f,8);
            var support=Support(pedestal,"Display stand",x,7.6f);
            Display(relic,x,7.6f,1.72f,180,1.14f,support,true);
        }
        Prop("Gaslight",18.5f);
        Start("Plinth",21.6f,7.6f);
        var plinth=Display("Plinth",21.6f,7.6f);
        Start("Lion relief",21.6f,7.6f);
        Display("Lion",21.6f,6.95f,1.45f,0,.48f,plinth);
        Start("Sentinel",21.6f,7.6f);
        Display("Sentinel",21.6f,7.26f,1.04f,0,1.466f,plinth);
        Prop("Gravestone",25,1,180);
        Prop("Vigil stone",28.3f);
        Start("Censer",31.5f,7.6f);Display("Censer",31.5f,7.6f,1,0,-.065f);
        Prop("Way shrine",34.8f);
        Start("Votive basin and ember",38.6f,7.6f);
        var basin=Display("Votive basin",38.6f,7.6f);
        Display("The last ember",38.6f,7.6f,below:basin);


        // Second walk. The botanical beds display all sixteen painted cards
        // from the live herbarium. Their individual stems move with spell gusts.
        void Bed(string label,float x,float height,params int[] pages)
        {
            Start(label,x,12.65f,2.44f);
            models[label]=new(null,Marches.YardBed(label,height,pages,out var tips),pages.Length==0?grass:flora);
            var soil=label switch
            {
                "Water lilies"=>new Color(.045f,.19f,.21f),
                "Desert thorn"=>new Color(.53f,.31f,.14f),
                _=>new Color(.122f,.083f,.051f)
            };
            var pot=Masonry.YardPlanter(soil).Build("Planting bed",stone);
            pot.transform.SetParent(parent,false);
            pot.transform.position=Site(x,12.65f);
            props.Plant(Copy(label,x,12.65f,y:.249f),pot,tips);
        }
        Bed("Bentgrass",-5.2f,.56f);
        Bed("Wood ferns",-11.5f,.83f,0,1,2);
        Bed("Alpine flowers",-17.5f,.82f,3,4,5,6,7,15);
        Bed("Fen rushes",-24.5f,1.04f,8,9,10);
        Bed("Water lilies",-31,.14f,11,12);
        Bed("Desert thorn",-37,.78f,13,14);
        Bed("Fescue",-8.35f,.47f);
        void Tree(string id,float x,float size,string label=null)
        {
            Start(label??id,x,18.65f,4.1f);
            Display(id,x,18.65f,size,0,-.14f);
        }
        Tree("Tree",-7.9f,.38f,"Winter tree");
        Tree("Amber ash",-17.6f,1);
        Tree("Silver fir",-27,.96f);
        Tree("Fen cypress",-36.4f,.96f);

        annex.Group("The Last Lens",13.45f,17.9f,Hearthfires.Lens,0,1,6,
            Hearthfires.LensPlinth,Hearthfires.LensRim);
        Start("Wayside bell",9,17.9f);
        var bell=Place("Scald bell",9,17.9f);
        var bronze=Place("Resonant bronze",9,17.9f,y:2.26f,below:bell);
        Place("Clapper",9,17.9f,y:2.26f,below:bronze);
        Start("West reliquary",21.5f,17.9f,6.1f);
        var shrine=Place("West reliquary",21.5f,17.9f,.81f,180);
        Start("Choir grille",21.5f,17.9f);
        Place("Choir grille",21.5f,17.9f,.81f,180,below:shrine);
        Start("Court railing",30.9f,17.9f,5);
        Place("Court railing",30.9f,17.9f,centre:true);
        Start("Choir screen",38.6f,17.9f,5);
        Place("Choir screens",38.6f,17.9f,.61f,centre:true);

        // The original cloister and aqueduct are built in map coordinates.
        // Rebase their bounds and align the springing of the arch to its pier.
        void Course(string name,float x,float scale=1,float yaw=0,float depth=5,float y=0)
        {
            Start(name,x,27.6f,depth);
            Place(name,x,27.6f,scale,yaw,y,centre:true);
        }
        Course("Granite",-5.2f,1,0,4,-1);
        Course("Sandstone",-9.7f,1,0,4,-1);
        // Like the road gravel, these are independent nonblocking stones.
        // Spells graze them and continue on to a solid surface.
        Start("Scree",-13.7f,27.6f,3);
        var grit=Copy("Scree",-13.7f,27.6f).GetComponent<MeshFilter>();
        for(int i=0;i<gravel.Count;i++)
        {
            var p=gravel[i];
            gravel[i]=new(grit.transform.TransformPoint(p.at),p.width,p.height,p.end);
        }
        props.Gravel(grit.sharedMesh,gravel,new(grit.sharedMesh.triangles),grit);
        Course("Cobbles",-17.5f,1,0,3);
        Course("Watchtower",-22.1f,.73f,0,6.3f);
        Course("Buttress",-27.3f,.84f,180,5.1f);
        Course("Cloister",-35.5f,.54f,0,6);
        Start("Aqueduct and piers",10.2f,27.6f,6.3f);
        var anchor=Place("Aqueduct pier",7.32f,27.6f,.72f,centre:true);
        var pillar=Place("Aqueduct pier",13.08f,27.6f,.72f,centre:true);
        var bay=Place("Aqueduct arch",10.2f,27.6f,.72f,0,
            .72f*(anchor.original.bounds.size.y+models["Aqueduct arch"].mesh.bounds.min.y-11.735f),anchor,true);
        pillar.above.Add(bay);
        Start("Sunstone and meridian",23.4f,27.6f,7);
        var hub=Place("Sunstone",23.4f,27.6f,.61f);
        foreach(var dial in meridians)
        {
            models["Meridian"]=dial;
            Place("Meridian",23.4f,27.6f,.61f,below:hub);
        }
        Course("Fossil arch",32,.94f);

        Course("Basalt stack",38.2f,.78f);
        // Last two walks. Scaled landmark studies preserve the original
        // bearing relationships so a strike can bring down the upper tiers.
        Section Beacon(string name,float x,float z,float size,float height)
        {
            var baseCourse=Place(name,x,z,size);
            Place(name+" lantern",x,z,size,0,height*size,baseCourse);
            return baseCourse;
        }
        const float crest=37,back=48;
        Start("Drowned bell",-6.6f,crest,6.05f);
        Beacon("Drowned bell",-6.6f,crest,.65f,9.92f);
        Start("Sluice post",-10.8f,crest);
        Place("Sluice post",-10.8f,crest);
        void Gateway(string title,string tower,string arch,float x,float r,float h,float scale)
        {
            Start(title,x,crest,6.4f);
            var left=Beacon(tower,x-r*scale,crest,scale,h);
            var right=Beacon(tower,x+r*scale,crest,scale,h);
            var tracery=Place(arch,x,crest,scale,180,below:left);
            right.above.Add(tracery);
            current.target=tracery.obj.GetComponent<MeshRenderer>();
        }
        Gateway("Forester gate and copper branches","Forester gate","The copper branches",-17.2f,4.48f,6.48f,.71f);
        Start("Saffron obelisk and pyramidion",-25,crest,6.4f);
        var baseStone=Place("Saffron obelisk",-25,crest,.62f);
        Place("Saffron pyramidion",-25,crest,.62f,0,(baseStone.original.bounds.max.y-.205f)*.62f,baseStone);
        Start("Sun cradle",-34.1f,crest,6.8f);
        Place("Sun cradle",-34.1f,crest,.52f,180);
        Start("Buried processional",-40.6f,crest);
        Place("Buried processional",-40.6f,crest,.71f);
        Gateway("Alpine cloister and rose window","Alpine cloister","Rose window",8.8f,5.11f,11.17f,.68f);
        Start("Chapel aisle",15,crest);
        Place("Chapel aisle",15,crest);
        Start("Cathedral",22.3f,crest,6.8f);
        var nave=Place("Cathedral",22.3f,crest,.89f);
        Start("Gate",22.3f,crest,5);
        Place("Gate",22.3f,crest+.089f,.89f,below:nave);
        Start("Tower",30,crest,6.3f);
        var shaft=Place("Tower",30,crest,.75f);
        Start("Belfry",30,crest,6.3f);
        var belfry=Place("Belfry",30,crest,.75f,0,3,shaft);
        Start("Spire",30,crest,6.3f);
        Place("Spire",30,crest,.75f,0,6,belfry);
        Start("Solar column",35,crest,6);
        Place("Solar column",35,crest);
        Start("Polar dial",39.5f,crest,5.1f);
        Place("Polar dial",39.5f,crest);

        Start("West sentinel",-6.6f,back,6.6f);
        Beacon("West sentinel",-6.6f,back,.72f,14.6f);
        Start("Meridian pier and sighting fork",-15.3f,back,7);
        float peak=models["Meridian pier"].mesh.bounds.max.y-.14f;
        var pier=Beacon("Meridian pier",-15.3f,back,.57f,peak);
        Place("Sighting fork",-15.3f,back,.57f,below:pier);
        Start("Suspended orrery",-24.5f,back,7);
        var pupil=Place("The eclipsed star",-24.5f,back,.4f,y:5);
        pupil.obj.transform.localRotation=Quaternion.Euler(18,0,0);
        var planes=new Transform[rings.Count];
        for(int i=0;i<rings.Count;i++)
        {
            models["Sighting rings"]=rings[i];
            planes[i]=Place("Sighting rings",-24.5f,back,.4f,y:5).obj.transform;
        }
        Orrery.Study(parent,planes);
        void Signal(string id,float x,float size,float height)
        {
            Start(id,x,back,6.85f);
            string variant=id=="West signal"?"West ":"";
            var corners=new Section[4];
            var bays=new Section[4];
            for(int i=0;i<4;i++)
            {
                float angle=i*90;
                var foot=Quaternion.Euler(0,angle,0)*new Vector3(-4.8f,0,4.8f)*size;
                corners[i]=Place(variant+"Signal foundation",x+foot.x,back+foot.z,size,angle);
            }
            for(int i=0;i<4;i++)
            {
                float angle=i*90;
                var foot=Quaternion.Euler(0,angle,0)*Vector3.forward*(4.8f*size);
                bays[i]=Place(variant+"Signal arcade",x+foot.x,back+foot.z,size,angle,below:corners[i]);
                corners[(i+1)%4].above.Add(bays[i]);
            }
            var chamber=Place(variant+"Sounding chamber",x,back,size,below:bays[0]);
            for(int i=1;i<4;i++)bays[i].above.Add(chamber);
            var support=Place(variant+"Resonator",x,back,size,0,13.32f*size,chamber);
            Place(id,x,back,size,180,(13.32f+height)*size,support);
            current.target=chamber.obj.GetComponent<MeshRenderer>();
        }
        Signal("West signal",-36.1f,.46f,9.63f);
        Start("East sentinel",7,back,6.6f);
        Beacon("East sentinel",7,back,.72f,11.3f);
        Signal("East signal",17.5f,.46f,13.25f);
        WestAnnex(annex);
        EastAnnex(annex);
        DungeonAnnex(annex);
        KilnAnnex(annex);
        DawnAnnex(annex);
        SunkenAnnex(annex);
        HearthAnnex(annex);
        SouthAnnex(annex);
        LakeAnnex(annex);
        GuideAnnex(annex);
        DisplayTreasures(props,parent);
        GardenAnnex(props,parent,stone,rye,rushes);
        BarrowAnnex(annex);
        CisternAnnex(annex);
        FaultAnnex(annex);
        PassHarpAnnex(annex);
        if(props.buildings.refugeBell)props.buildings.refugeBell.Still();
        var shelter=annex.Group(HighPass.Haven,-35,312,HighPass.CampSite,
            HighPass.TurnFromNorth+180,.54f,9,HighPass.RefugeParts);
        props.buildings.studyBell=SnowbellChime.Copy(shelter);
        annex.Group(HighPass.Fleet,-18,312,HighPass.KeelPoint,0,.486f,12,HighPass.ShipParts);
        annex.Group("Wind cutter",5,312,HighPass.Cutter,147,.803f,12,HighPass.ShipParts);
        annex.Group("Stranded hull",27,312,HighPass.Wreck,-80,.81f,12,HighPass.ShipParts);
        KiteAnnex(annex);
        RookAnnex(annex);
        Rookery.LiftExhibit(annex);
        PostHouseSign(annex);
    }

    // One full panel from a two-sided screen, excluding any foundation
    // below ground. Use only referenced vertices in the new piece's bounds.
    static Mesh Panel(Mesh source)
    {
        var v=source.vertices;var tint=source.colors;var tag=source.uv;
        var triangles=source.triangles;
        var screen=new Masonry();
        var n=source.normals;
        for(int i=0;i<triangles.Length;i+=3)
        {
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            if(v[a].x<0 || Max(v[a].y,v[b].y,v[c].y)<0)continue;
            screen.Polygon(new[]{v[a],v[b],v[c]},v[a]-n[a],tint[a],tag[a].x);
        }
        return screen.Geometry(source.name+" panel");
    }
}

internal sealed partial class Masonry
{
    internal static Masonry YardPlanter(Color soil)
    {
        var pot=new Masonry();
        var slate=new Color(.172f,.181f,.195f);
        var trim=new Color(.373f,.281f,.142f);
        pot.Block(Vector3.up*.11f,new(2.68f,.22f,1.23f),slate,1.04f);
        pot.Block(Vector3.up*.23f,new(2.69f,.06f,1.16f),soil);
        foreach(int sign in new[]{-1,1})
        {
            pot.Block(new(0,.24f,.604f*sign),new(2.88f,.122f,.115f),slate,.92f);
            pot.Block(new(1.385f*sign,.24f,0),new(.11f,.122f,1.1f),slate,.92f);
            pot.Block(new(0,.175f,.63f*sign),new(2.82f,.024f,.05f),trim);
            for(int j=-1;j<=1;j++)
                pot.Block(new(j*1.37f,.284f,.604f*sign),new(.164f,.092f,.154f),trim,.62f,8);
        }
        return pot;
    }
    internal static Mesh YardRailing()
    {
        var rail=new Masonry();
        rail.Railing(Quaternion.identity,true);
        return rail.Geometry("Gate railing");
    }
    internal static Mesh YardPaving()
    {
        var p=new Masonry();
        var stone=new Color(.23f,.23f,.24f);
        p.Block(Vector3.up*.093f,new(2,.186f,2),rock);
        p.Polygon(new Vector3[]{new(-1,.19f,-1),new(-1,.19f,1),new(1,.19f,1),new(1,.19f,-1)},
            Vector3.zero,stone,-4);
        return p.Geometry("Cobbles");
    }
}

internal sealed partial class Marches
{
    // Terrain foliage batches have already released their CPU vertices.
    // Reuse their atlas on hand-sized clumps made with the same blade builder.
    internal static Mesh YardBed(string label,float height,int[] pages,out int[] tips)
    {
        var cards=new Batch();
        bool pool=pages.Length>0 && pages[0]==11;
        bool outer=label=="Fescue";
        int count=pool?5:outer?7:pages.Length==0?11:pages.Length;
        tips=new int[count];
        for(int i=0;i<count;i++)
        {
            int page=pool?pages[i==2?1:0]:pages.Length==0?-1:pages[i];
            bool fern=page is >=0 and <3,lily=page is 11 or 12;
            Vector3 root=new((i-(count-1)*.5f)*Min(.57f,2.07f/count),0,.17f*Cos(i*2.4f));
            for(int j=0;j<(lily?1:fern?8:outer?2:3);j++)
            {
                float a=i*.3f+j*2.44f;
                var along=new Vector3(Cos(a),0,Sin(a));
                Vector3 side=Vector3.Cross(along,Vector3.up);
                float width=height*(fern?.23f:outer?.73f:.39f);
                var tip=root+height*(along*.17f+Vector3.up*(.95f+.15f*Sin(i+j)));
                if(fern)
                {
                    float rise=.74f+.31f*Sin(i+j*4.3f);
                    tip=root+height*(along*(1.27f-.71f*rise)+Vector3.up*rise);
                }
                if(lily)
                {
                    width=.221f+.05f*Sin(4.88f*i);
                    root.y=.037f+.006f*i;
                    root-=along*width;
                    tip=root+along*(2*width)+Vector3.up*(page==12?.087f:.012f);
                }
                float light=fern||lily?1.09f+.27f*Sin(i+j*3.81f):1.49f;
                Color grass=outer?Color.Lerp(new(.082f,.198f,.038f),new(.39f,.426f,.086f),i/6f):new(.29f,.54f,.063f);
                cards.Blade(root,side*width,tip,page<0?grass:Color.white*light);
                if(page<0)
                {
                    var tile=new Vector2((i+j)%2,(i/2+j)%2);
                    for(int k=cards.uv.Count-4;k<cards.uv.Count;k++)
                        cards.uv[k]=.5f*(tile+.98f*cards.uv[k]+Vector2.one*.01f);
                    continue;
                }
                for(int k=cards.uv.Count-4;k<cards.uv.Count;k++)
                    cards.uv[k]=.25f*(new Vector2(page%4,page/4)+.98f*cards.uv[k]+Vector2.one*.01f);
            }
            tips[i]=cards.v.Count/4;
        }
        return cards.Geometry(label);
    }

    internal static Mesh YardRock(bool sand,List<Breakables.Pebble> stones=null)=>
        new RockFace().Study(sand,stones);

    sealed partial class RockFace
    {
        // Use the same carving and vertex colours without depending on
        // whether procedural placement still allows a particular site.
        internal Mesh Study(bool sand,List<Breakables.Pebble> stones)
        {
            float x=sand?-296:251,z=sand?-293:-388,y=Height(x,z);
            if(stones==null)
            {
                Carve(x,y,z,1.26f,2.25f,.425f,sand,false);
                var centre=deposits[0].bounds.center;
                for(int i=0;i<rock.v.Count;i++)rock.v[i]-=centre;
                return rock.Geometry("Bedrock");
            }
            for(int j=0;j<11;j++)
            {
                int start=grit.v.Count;
                Carve(x,y,z,.17f,.17f,j*.71f+.425f,false,true);
                var p=pebbles[j];
                var at=new Vector3(Cos(j*2.4f)*j*.103f,0,Sin(j*2.4f)*j*.067f);
                for(int i=start;i<grit.v.Count;i++)grit.v[i]+=at-p.at;
                stones.Add(new(at,p.width,p.height,p.end));
            }
            return grit.Geometry("Scree");
        }
    }
}
