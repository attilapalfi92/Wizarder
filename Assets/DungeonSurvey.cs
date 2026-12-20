using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Cut the actual standing masonry at waist height. The chart is redrawn
// only when a floor opens. No renderer or camera is added to the world.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal sealed class DungeonSurvey
{
    internal sealed class Building
    {
        internal readonly int province,landmark,legacy;
        internal readonly Vector3 centre;
        internal readonly float span;
        internal readonly string title;
        internal readonly Vector3[][] paths;
        internal readonly (float y,string room,string clue)[] floors;
        internal readonly int ground;
        internal int Arrival=>Floor(paths[0][0].y);
        internal Vector2 Entrance=>new(paths[0][0].x,paths[0][0].z);
        internal Building(int province,int landmark,int legacy,string title,Vector3 centre,float span,Vector3[][] paths,
            params (float y,string room,string clue)[] floors)
        {
            this.province=province;this.landmark=landmark;this.legacy=legacy;
            this.title=title;this.centre=centre;this.span=span;
            this.paths=paths;this.floors=floors;
            for(int i=0;i<floors.Length;i++)if(floors[i].y==0)ground=i;
        }
        internal float Height(int deck)=>centre.y+floors[deck].y;
        internal int Floor(float y)
        {
            int k=0;
            for(int i=1;i<floors.Length;i++)
                if(Abs(y-Height(i))<Abs(y-Height(k)))k=i;
            return k;
        }
        internal bool Inside(Vector3 p)=>p.x>=Marches.West && p.x<=Marches.East &&
            p.z>=Marches.South && p.z<=Marches.North && (legacy==Hunt.Rook?Rookery.Contains(p):
                Abs(p.x-centre.x)<span*.47f && Abs(p.z-centre.z)<span*.47f);
        internal Vector2 UV(Vector3 p)=>new(.5f+(p.x-centre.x)/span,.5f+(p.z-centre.z)/span);
        internal Vector3 Position(Vector2 uv,int deck)=>new(centre.x+(uv.x-.5f)*span,Height(deck),centre.z+(uv.y-.5f)*span);
    }

    internal static Building For(int area)
    {
        if(area==0)return new(0,0,Hunt.Kiln,"The Lantern Kilns",LanternKilns.P(0,0,42),102,LanternKilns.Routes,
            (0,"Flooded works","Follow the north towpath to the furnace. On the south side, hit the red ring to raise the shutter or blast through it."),
            (LanternKilns.Gallery,"Glass gallery","Cross the gallery above the pools to reach the Glassblower. If a hanger fails, the towpath below stays open."));
        if(area==1)return new(1,0,0,"The Hanging Abbey",HangingAbbey.P(0,0,81),210,HangingAbbey.Routes,
            (-10,"Crypt of thorns","The brass line joins the two stairwells beneath the nave. The west stair returns to the entrance court."),
            (0,"Nave and courts","Turn west for the crypt or east for the loft. The lattice across the nave can be broken."),
            (HangingAbbey.Loft,"Choir loft","The low gallery crosses the nave. Take the west stair for the high processional."),
            (HangingAbbey.Top,"High processional","The long crossing runs east, above the choir. A broken bridge leaves the lower paths open."));
        if(area==2)return new(2,0,1,"The Sunken Crown",SunkenCrown.P(0,0,82),212,SunkenCrown.Routes,
            (0,"River court","Follow either dry channel towards the throne. Break the clock hand or cut both lines to open the south sluice."),
            (8,"Arcades","The outer walks link the courts. Two pairs of inner stairs climb to the high crossing."),
            (16,"High aqueduct","The upper passage crosses the river from east to west. Descend the south stairs for the throne court."));
        if(area==3)return new(3,0,2,"Dawnwatch",Dawnwatch.P(0,0,39),106,Dawnwatch.Routes,
            (0,"Snow court","The northern opening faces the last hearth. Climb between the tiers of seats to reach the ring."),
            (5.04f,"Gallery","The gallery circles the stage. Beneath the strings a chamber opens behind the chime screen."),
            (10.08f,"Cantabile bridge","The bridge runs between the two high ramps. If it falls, use the curved gallery underneath."));
        if(area==Hunt.Barrow)return new(1,10,Hunt.Barrow,"The Heartwood Barrow",HeartwoodBarrow.P(0,0,54),132,HeartwoodBarrow.Routes,
            (0,"Burial court","The low road winds between the ash roots. For a wider path to the stag, follow the tombs along the eastern wall."),
            (HeartwoodBarrow.Gallery,"Crown of the ash","The western side of the crown lies in the path of the old ash. The eastern walk leads to the same stair."));
        if(area==Hunt.Measures)return new(2,11,Hunt.Measures,"The Cistern of Measures",Cistern.P(25,0,37),132,Cistern.Routes,
            (0,"Measuring pool","Break the red glass link to open the sluice and drop the walk above. Break the iron grille to keep both paths."),
            (Cistern.Gallery,"Measuring walk","Cross the timber span above the sluice. If the planks give way, the north arcade still reaches the court."),
            (Cistern.Crown,"Upper stepwell","The south road meets the high rim. The western switchbacks descend to the north gate."));
        if(area==Hunt.Rook)
        {
            // Keep the east ramp on the sheet. The gate enters on the
            // upper floor and the post house descends into the hillside.
            var paths=new Vector3[Rookery.Routes.Length+1][];
            Rookery.Routes.CopyTo(paths,0);
            paths[^1]=Rookery.EastGate;
            return new(0,1,Hunt.Rook,Rookery.Title,Rookery.Centre+Vector3.right*5,102,paths,
                (0,"Dead letters","Take the north aisle to the Postmaster. The east ramp returns to the road to Firwood."),
                (Rookery.Rise,"The aviary","Enter from the west. Break the wax seal in the room below to lower the southern bridge."));
        }
        throw new System.ArgumentOutOfRangeException(nameof(area));
    }

    const int Full=608;
    readonly int N;
    readonly Collider[] nearby;
    readonly bool miniature;
    static readonly System.Threading.Tasks.ParallelOptions workers=new(){MaxDegreeOfParallelism=4};
    const float Slice=1.15f;
    const byte Empty=0,Soil=1,Floor=2,Step=3,Wall=4,Ledge=5;
    readonly float[] relief;
    readonly byte[] ink;
    readonly Color32[] paper;
    readonly List<Vector3> points=new(2048);
    readonly List<int> faces=new(4096);
    internal readonly Texture2D chart;
    internal Building site;
    internal int deck;
    internal int sections,triangles;
    internal bool CarrierWalk {get;private set;}
    internal bool Wicket {get;private set;}
    float height,below,above;

    internal DungeonSurvey(bool miniature=false,bool probe=false)
    {
        this.miniature=miniature;
        N=probe?7:miniature?208:Full;
        relief=new float[N*N];ink=new byte[N*N];
        if(probe){nearby=new Collider[48];return;}
        paper=new Color32[N*N];
        chart=new Texture2D(N,N,TextureFormat.RGBA32,miniature){
            name=miniature?"Map of the standing walls":"Cutaway of standing masonry",
            wrapMode=TextureWrapMode.Clamp,filterMode=miniature?FilterMode.Trilinear:FilterMode.Bilinear};
    }

    void SetFloor(Building building,int level)
    {
        site=building;deck=level;
        height=site.Height(deck);
        float min=level==0?4.2f:(height-site.Height(level-1))*.5f+.55f;
        float max=level+1==site.floors.Length?3.42f:(site.Height(level+1)-height)*.5f+.55f;
        below=-min;above=Min(4.92f,max);
        sections=triangles=0;
        CarrierWalk=Wicket=false;
    }
    void DrawGround(int k,float wx,float wz)
    {
        // The Rookery reaches the northern edge. The sea-level
        // fallback outside the world is not a walkable floor.
        bool mapped=wx>=Marches.West && wx<=Marches.East && wz>=Marches.South && wz<=Marches.North;
        if(site.legacy==Hunt.Rook && mapped)mapped=Rookery.Contains(new(wx,height,wz)) && Rookery.WornGround(wx,wz,1)<1;
        float h=mapped?Marches.Height(wx,wz)-height:below-1;
        relief[k]=h;
        ink[k]=h<below || h>above?Empty:Abs(h)>.74f?Step:Soil;
    }
    // A standing floor can disappear under a pin. Use the same section
    // cuts as the full map on a seven-pixel patch, without a texture or
    // a full survey while playing. Debris cannot replace a lost bridge.
    internal bool Standing(Building building,int level,Vector3 pin,Structures world)
    {
        SetFloor(building,level);
        var uv=site.UV(pin);
        float metres=site.span/Full;
        float west=site.centre.x-site.span*.5f+((int)(uv.x*Full)-N/2)*metres;
        float south=site.centre.z-site.span*.5f+((int)(uv.y*Full)-N/2)*metres;
        float reach=N*metres;
        for(int y=0;y<N;y++)
        for(int x=0;x<N;x++)
            DrawGround(x+y*N,west+(x+.5f)*metres,south+(y+.5f)*metres);
        var bounds=new Bounds(new(west+reach*.5f,height+(below+above)*.5f,south+reach*.5f),
            new(reach,above-below,reach));
        int count=Physics.OverlapBoxNonAlloc(bounds.center,bounds.extents,nearby,Quaternion.identity,1<<11,
            QueryTriggerInteraction.Ignore);
        if(count==nearby.Length)
        {
            foreach(var item in world.Originals)DrawPart(item,bounds,west,south,metres);
        }
        else for(int i=0;i<count;i++)
            if(world.Resolve(nearby[i],out var item))DrawPart(item,bounds,west,south,metres);
        System.Array.Clear(nearby,0,count);
        return Clear(new(.5f,.5f));
    }

    internal void Draw(Building building,int level,Structures world)
    {
        SetFloor(building,level);
        float metres=site.span/N;
        float west=site.centre.x-site.span*.5f,south=site.centre.z-site.span*.5f;
        if(miniature)
        {
            // Show the ground plan at smaller scales, leaving the
            // underlying contour lines and roads visible in open courts.
            below=-.38f;above=1.9f;
            System.Array.Clear(ink,0,ink.Length);
            System.Array.Fill(relief,below);
        }
        else System.Threading.Tasks.Parallel.For(0,N,workers,y=>{
            for(int x=0;x<N;x++)
                DrawGround(x+y*N,west+(x+.5f)*metres,south+(y+.5f)*metres);
        });
        var bounds=new Bounds(new(site.centre.x,height+(below+above)*.5f,site.centre.z),
            new(site.span,above-below,site.span));
        foreach(var item in world.Originals)
            DrawPart(item,bounds,west,south,metres);
        if(CarrierWalk)foreach(var p in Rookery.RoofRoute)
            if(!Clear(site.UV(p))){CarrierWalk=false;break;}
        if(miniature)Stamp();
        else System.Threading.Tasks.Parallel.For(0,N,workers,Shade);
        chart.SetPixels32(paper);
        chart.Apply(miniature);
    }
    void DrawPart(Structures.Section item,Bounds bounds,float west,float south,float metres)
    {
        if(item.Broken || !item.obj || !item.obj.activeInHierarchy || !item.collider || !item.collider.enabled ||
            !bounds.Intersects(item.collider.bounds))return;
        bool rook=site.legacy==Hunt.Rook;
        // The first ramp faces the home keep. Its stonework extends
        // into the square sheet but belongs to a different building.
        if(rook && !Rookery.Contains(item.obj.transform.position))return;
        // A fallen vault can expose a thin supporting partition.
        // Ink its rim, but only a surviving roof can carry a pin.
        bool ledge=false;
        if(rook && deck==1)
        {
            string name=item.obj.name;
            ledge=name is Rookery.Wall or Rookery.Shutter or Rookery.Column;
            if(name==Rookery.Catwalk)CarrierWalk=true;
            if(name==Rookery.Latch)Wicket=true;
        }
        var mesh=item.collider.sharedMesh;
        if(!mesh || !mesh.isReadable)return;
        var matrix=item.obj.transform.localToWorldMatrix;
        mesh.GetVertices(points);
        for(int j=0;j<points.Count;j++)
        {
            var q=matrix.MultiplyPoint3x4(points[j]);
            points[j]=new((q.x-west)/metres-.5f,(q.z-south)/metres-.5f,q.y-height);
        }
        sections++;
        for(int sub=0;sub<mesh.subMeshCount;sub++)
        {
            mesh.GetTriangles(faces,sub);
            for(int j=0;j<faces.Count;j+=3)
                Raster(points[faces[j]],points[faces[j+1]],points[faces[j+2]],ledge);
        }
    }

    static Vector3 Intersect(Vector3 p,Vector3 other)=>p+(other-p)*((Slice-p.z)/(other.z-p.z));

    // Vertical walls project to zero area in plan. Ink the intersection
    // of their triangles with the cutting plane separately.
    void Cut(Vector3 one,Vector3 two,Vector3 three)
    {
        var start=Intersect(one,two);var end=Intersect(one,three);
        int count=Clamp(CeilToInt(Max(Abs(end.x-start.x),Abs(end.y-start.y))),1,2*(miniature?N:Full));
        for(int i=0;i<=count;i++)
        {
            var p=Vector3.LerpUnclamped(start,end,i/(float)count);
            int x=FloorToInt(p.x),y=FloorToInt(p.y);
            if(x<0 || x>=N-1 || y<0 || y>=N-1)continue;
            int k=x+y*N;
            ink[k]=ink[k+1]=ink[k+N]=ink[k+N+1]=Wall;
        }
    }
    void Raster(Vector3 a,Vector3 b,Vector3 c,bool ledge)
    {
        float high=Max(a.z,Max(b.z,c.z)),low=Min(a.z,Min(b.z,c.z));
        if(high<below || low>above)return;
        triangles++;
        if(high>Slice && low<=Slice)
        {
            bool p=a.z>Slice,q=b.z>Slice,r=c.z>Slice;
            if(q==r)Cut(a,b,c);
            else if(p==r)Cut(b,a,c);
            else Cut(c,a,b);
        }
        var u=b-a;var v=c-a;
        float d=u.x*v.y-u.y*v.x;
        if(Abs(d)<.003f)return;
        int left=Max(0,CeilToInt(Min(a.x,Min(b.x,c.x))));
        int right=Min(N-1,FloorToInt(Max(a.x,Max(b.x,c.x))));
        int bottom=Max(0,CeilToInt(Min(a.y,Min(b.y,c.y))));
        int top=Min(N-1,FloorToInt(Max(a.y,Max(b.y,c.y))));
        float inv=1/d;
        for(int y=bottom;y<=top;y++)
        for(int x=left;x<=right;x++)
        {
            int k=x+y*N;
            if(ink[k]==Wall)continue;
            float dx=x-a.x,dy=y-a.y;
            float t=(dx*v.y-dy*v.x)*inv;
            if(t<-.0001f || t>1.0001f)continue;
            float w=(dy*u.x-dx*u.y)*inv;
            if(w<-.0001f || t+w>1.0001f)continue;
            float h=a.z+t*u.z+w*v.z;
            if(h<below || h>above || ink[k]!=Empty && h<relief[k]-.035f)continue;
            relief[k]=h;
            ink[k]=ledge?Ledge:h>Slice && Abs(u.z)+Abs(v.z)<.03f?Wall:Abs(h)>.62f?Step:Floor;
        }
    }
    void Stamp()
    {
        for(int k=0;k<paper.Length;k++)
        {
            bool shadow=k>N && k+N<paper.Length &&
                (ink[k+N-1]==Wall || ink[k-1]==Wall || ink[k+N]==Wall);
            paper[k]=ink[k] switch {
                Wall=>new Color32(241,207,149,245),
                Floor or Step=>new Color32(51,77,76,177),
                _=>new Color32(12,32,38,(byte)(shadow?217:0))};
        }
    }
    void Shade(int y)
    {
        for(int x=0;x<N;x++)
        {
            int k=x+y*N;
            float value=relief[k];
            byte kind=ink[k];
            float grain=(((k*5167 ^ x*25759 ^ (k>>3))&63)-31)*.00085f;
            float hatch=((x+y)%7<2)?.03f:0;
            Color color;
            if(kind is Wall or Ledge)color=new(.92f,.75f,.47f);
            else if(kind==Floor)color=new(.439f,.56f,.562f);
            else if(kind==Soil)color=new(.271f,.363f,.387f);
            else if(kind==Step)color=Color.Lerp(new(.259f,.42f,.456f),new(.718f,.628f,.44f),InverseLerp(below,above,value));
            else if(value>0)color=new(.122f+hatch,.152f+hatch,.179f+hatch);
            else color=new(.046f+hatch,.084f+hatch,.107f+hatch);
            if(x>3 && y>3 && x+4<N && y+4<N)
            {
                bool edge=ink[k-1]!=kind || ink[k+1]!=kind || ink[k-N]!=kind || ink[k+N]!=kind;
                if(ink[k-3+3*N]==Wall && kind!=Wall)color*=.58f;
                if(edge)color*=(kind==Wall?1.12f:kind==Empty?.7f:.76f);
                if(kind==Step && (FloorToInt(relief[k+1]*2)!=FloorToInt(value*2) ||
                    FloorToInt(relief[k+N]*2)!=FloorToInt(value*2)))color*=.76f;
            }
            float border=Min(Min(x,N-1-x),Min(y,N-1-y));
            color*=.52f+.48f*SmoothStep(0,1,Clamp01(border/37));
            color.r+=grain;color.g+=grain;color.b+=grain;
            color.a=1;
            paper[k]=color;
        }
    }

    internal Color32 Sample(Vector3 position)
    {
        var q=site.UV(position);
        return paper[Clamp((int)(q.x*N),0,N-1)+N*Clamp((int)(q.y*N),0,N-1)];
    }
    internal bool Clear(Vector2 uv)
    {
        int k=Clamp((int)(uv.x*N),0,N-1)+N*Clamp((int)(uv.y*N),0,N-1);
        return ink[k] is Floor or Soil or Step;
    }
    // Save coordinates have metre precision. A narrow walk can contain
    // the click but exclude the rounded point. Choose the nearest solid
    // metre still on this storey, never a wall or a missing bridge.
    internal bool PinSpot(Vector2 uv,out Vector2 spot)
    {
        spot=default;
        Vector3 point=site.Position(uv,deck);
        if(!site.Inside(point) || !Clear(uv))return false;
        int x=RoundToInt(point.x),z=RoundToInt(point.z);
        bool found=false;
        float best=1.1f*1.1f;
        for(int i=x-1;i<=x+1;i++)for(int j=z-1;j<=z+1;j++)
        {
            var candidate=new Vector3(i,point.y,j);
            float d=(candidate-point).sqrMagnitude;
            if(d>=best || !site.Inside(candidate) || !Clear(site.UV(candidate)))continue;
            spot=new(i,j);best=d;found=true;
        }
        return found;
    }
}
