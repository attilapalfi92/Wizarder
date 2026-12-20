using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

// Isolate the turntable outside the camera range of the playable landscape.
internal sealed partial class Archive
{
    static readonly Vector3 stage=new(0,900,-91);
    readonly Camera camera;
    readonly Wizard mage;
    readonly Hunt hunt;
    readonly Renderer vault;
    readonly Material sky,backdrop;
    readonly Transform dais;
    readonly Hunt.Mob[] studies=new Hunt.Mob[CreatureArt.Catalog.Length];
    readonly System.Collections.Generic.Dictionary<Renderer,Renderer> outfits=new();
    readonly GUIContent caption=new();
    string category,statistics,preview;
    int variant=-1;
    bool hasVariants;
    float elapsed;
    readonly string[] notes={
        "The compass on his coat points to the court he served. It has been turning for years.",
        "A veil hangs from the antlers. When the hart listens, the seam in its skull opens wide.",
        "The sleeper on its back has never opened her eyes. Her tears tell the weaver where to go.",
        "Once, the valley heard a bell before the flock arrived. Now the sound comes from its gills.",
        "The little faces on its shoulders once watched over graves. One eye keeps watch for them all.",
        "Its snout has split around a second mouth. The old jaws still chew in its sleep.",
        "The mouth above the sting tastes the wind. The claws turn toward whatever it remembers.",
        "Two hands pray for you. The other two are already measuring your shroud.",
        "The sluice keepers fed it by ringing a brass key against the stones. Now it answers the sound of wet boots.",
        "Each winter the sea fell a little farther from the observatory. Its tide still comes in, one white circle at a time.",
        "Nineteen watchmen gave an eye apiece. They sent the clerk down the road to count them. He is still walking.",
        "A cord tied round the wrist let one pilgrim find another in the dark. The cord has long since broken.",
        "On the morning of the flood, the court left its prisoners hanging. A few came down by themselves.",
        "The fen grows taller every time it sings. Fresh reeds bloom where its voice falls.",
        "The forester carves a new mask each winter. The old ones put down roots wherever it walks.",
        "When the sand caught fire, the pack ran towards the light. A ridge of black glass marks the survivors.",
        "On clear mornings you can hear the bells across the pass. The flock has outlived every shepherd.",
        "The last astronomer turned the lens towards the court. Now the stars come down to look for themselves."
    };
    bool closeUp;
    void FramePortrait(bool enabled)
    {
        closeUp=enabled;
        camera.fieldOfView=enabled?16:36;
        mage.StaffVisible=!enabled;
    }
    int index;
    float zoom,turn,height,fov;
    GUIStyle type;
    public bool Open{get;private set;}
    public Archive(Camera camera,Renderer vault,Wizard mage,Hunt hunt)
    {
        this.camera=camera;this.mage=mage;this.hunt=hunt;this.vault=vault;
        sky=vault.sharedMaterial;
        var floor=new Material(Resources.Load<Shader>("Archive"));
        floor.SetTexture("_Stone",Resources.Load<Texture2D>("Stonework/dark_rock_diff_2k"));
        backdrop=new Material(floor);
        backdrop.SetFloat("_Backdrop",1);
        var plate=new Shape();
        plate.Ribbon(new(-5,0,-5),new(-5,0,5),new(5,0,5),new(5,0,-5),Color.white);
        dais=plate.Mount(null,stage,floor,"Archive floor");
        dais.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        dais.gameObject.SetActive(false);
    }
    // Keep the turntable centred under a tracked subject during stride previews.
    internal void CenterStage(Vector3 at)=>dais.position=at;
    public void Enter()
    {
        Open=true;
        fov=camera.fieldOfView;
        camera.fieldOfView=36;
        vault.sharedMaterial=backdrop;
        dais.gameObject.SetActive(true);
        Show(index);
    }
    public void Leave()
    {
        ClearModel();
        Hide();
        FramePortrait(false);
        dais.position=stage;
        camera.fieldOfView=fov;
        vault.sharedMaterial=sky;
        dais.gameObject.SetActive(false);
        Open=false;
    }
    void Hide()
    {
        if(index>0)studies[index-1].root.gameObject.SetActive(false);
        else mage.EndStudy();
        mage.Pose(stage,0,0,10,false,0,0);
    }
    internal Hunt.Mob Subject=>index>0?studies[index-1]:null;
    int NextVariant(int current)
    {
        for(int i=current+1;i<hunt.Variants.Count;i++)
            if(hunt.Variants[i].kind==Subject.species)return i;
        return -1;
    }
    void Dress(int choice)
    {
        var m=Subject;
        if(m.regalia)m.regalia.enabled=false;
        if(m.quill)m.quill.enabled=false;
        m.regalia=null;
        m.Title=m.data.Title;m.Level=1;m.Elite=false;
        m.Legacy=m.outfit=-1;
        m.hp=m.MaxHP;
        m.windup=m.attack=m.tell=m.strikePhase=0;
        m.art=default;
        preview=null;
        variant=choice;
        if(choice>=0)
        {
            var item=hunt.Variants[choice];
            if(!outfits.TryGetValue(item.kit,out var copy))
            {
                // The ornament has the same mesh and material as the field
                // kit, with an independent socket and renderer state.
                copy=!item.elite && m.species is CreatureArt.Species.Pilgrim or CreatureArt.Species.Husk?
                    CreatureArt.Equipment(m,item.kit):
                    Object.Instantiate(item.kit,m.root.Find(item.kit.transform.parent.name),false);
                copy.gameObject.layer=copy.transform.parent.gameObject.layer;
                copy.SetPropertyBlock(null);
                outfits.Add(item.kit,copy);
            }
            copy.enabled=true;
            m.regalia=copy;
            m.Title=item.title;m.Level=item.level;m.Elite=item.elite;
            m.outfit=System.Array.IndexOf(Hunt.PatrolNames,m.Title);
            for(int i=0;i<hunt.Legacies.Length;i++)
                if(hunt.Legacies[i]?.regalia==item.kit)m.Legacy=i;
            if(m.Legacy==Hunt.Rook)Hunt.FitQuill(m,hunt.Legacies[Hunt.Rook].quill);
        }
        caption.text=m.Title;
        string number=CreatureIndex<0?(index+1).ToString("D2"):
            hunt.ReviewName(CreatureIndex)==m.Title?(CreatureIndex+1).ToString("D2"):"OTHER FORM";
        category=number+(m.Elite?"     /     GUARDIAN":"     /     BESTIARY");
        statistics=m.Elite?"Level "+m.Level+"      /      "+m.data.Title:
            m.data.Health+" base HP      /      "+m.data.Pace.ToString("0.00")+" m/s";
    }
    internal void CycleVariant()
    {
        if(!hasVariants)return;
        Dress(NextVariant(variant));
        Pose(false);
    }
    internal void PlayStrike(float seconds)
    {
        elapsed=seconds;
        preview=Combat.Preview(Subject,elapsed);
    }
    public void Show(int page)
    {
        Hide();
        index=(page+studies.Length+1)%(studies.Length+1);
        FramePortrait(false);
        zoom=1;turn=index==0?15:27;height=0;
        hasVariants=false;preview=null;
        if(index>0)
        {
            var sample=studies[index-1]??=hunt.Instance((CreatureArt.Species)(index-1));
            sample.hitbox.enabled=false;
            if(sample.mouth)sample.mouth.enabled=false;
            sample.root.gameObject.SetActive(true);
            hasVariants=NextVariant(-1)>=0;
            Dress(-1);
        }
        else {category="01     /     HUMAN";caption.text="Aurel";statistics="Court sorcerer";}
        Pose(false);
    }
    public void Browse(Keyboard keys,Mouse mouse)
    {
        if(ObjectOpen){BrowseObjects(keys,mouse);return;}
        if(keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame)NextPage(-1);
        if(keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)NextPage(1);
        if(keys.rKey.wasPressedThisFrame)
        {
            int keep=variant;
            Show(index);
            if(index>0 && keep>=0)Dress(keep);
        }
        if(index==0)
        {
            if(keys.vKey.wasPressedThisFrame)mage.NextStudy();
            if(mouse.rightButton.wasPressedThisFrame)mage.PlayStudy();
            if(keys.pKey.wasPressedThisFrame)
            {
                FramePortrait(!closeUp);
                zoom=1;turn=0;height=0;
            }
        }
        else
        {
            if(keys.vKey.wasPressedThisFrame)CycleVariant();
            if(mouse.rightButton.wasPressedThisFrame)PlayStrike(0);
            else if(preview!=null)PlayStrike(elapsed+Time.unscaledDeltaTime);
        }
        var delta=mouse.delta.ReadValue();
        turn+=delta.x*.22f;
        height=Clamp(height+delta.y*.0013f/zoom,-.51f,.59f);
        zoom=Clamp(zoom*Pow(1.19f,Clamp(mouse.scroll.ReadValue().y,-1,1)),.76f,closeUp?1.7f:3.75f);
        Pose(mouse.leftButton.isPressed);
    }
    internal void Inspect(float degrees,bool casting=false)
    {
        FramePortrait(true);
        turn=degrees;
        Pose(casting);
    }
    void Pose(bool action)
    {
        float span=2.76f,center=1.09f;
        if(index==0)mage.PoseStudy(stage,turn,action);
        else
        {
            var m=studies[index-1];
            var species=m.species;
            bool fly=species==CreatureArt.Species.Drake;
            float offset=fly || species==CreatureArt.Species.Augur?.94f:species==CreatureArt.Species.Mourner?.14f:
                species==CreatureArt.Species.Warden?.34f:0;
            float leap=preview!=null && !m.art.Live && species is CreatureArt.Species.Weaver or CreatureArt.Species.Jackal?
                (species==CreatureArt.Species.Jackal?.53f:.68f)*Sin(m.strikePhase*PI):0;
            m.root.SetPositionAndRotation(stage+Vector3.up*(offset+leap),Quaternion.Euler(0,turn,0));
            if(fly)m.flight.Preview(m,Time.unscaledDeltaTime,action);
            else if(action)m.stride+=Time.unscaledDeltaTime*m.data.Pace*BeastMotion.Cadence(species);
            m.attention=MoveTowards(m.attention,action || preview!=null?1:0,Time.unscaledDeltaTime*2.4f);
            hunt.Animate(m,action);
            center=m.data.Size*m.data.Height*.5f+offset;
            span=Max(2.86f,center*2.75f);
            if(species==CreatureArt.Species.Colossus){center=1.99f;span=5.42f;}
            if(species==CreatureArt.Species.Hart){center=1.18f;span=3.35f;}
            if(species==CreatureArt.Species.Weaver){center=.86f;span=3.83f;}
            if(species==CreatureArt.Species.Mourner){center=1.44f;span=3.66f;}
            if(species==CreatureArt.Species.Witness){center=1.68f;span=4.29f;m.watcher.Preview(m.attention);}
            if(species==CreatureArt.Species.Maw){center=.82f;span=3.26f;}
            if(species==CreatureArt.Species.Augur){center=1.59f;span=3.91f;}
            if(species==CreatureArt.Species.Tusk){center=.9f;span=3.28f;}
            if(species==CreatureArt.Species.Scourge){center=1.51f;span=4.66f;}
            if(m.outfit==1)span*=1.09f;
            if(species==CreatureArt.Species.Pilgrim){center=.956f;span=2.52f;}
            if(m.Legacy==Hunt.Rook){center=1.017f;span=2.67f;}
            if(species==CreatureArt.Species.Husk){center=.92f;span=2.38f;}
            if(species==CreatureArt.Species.Mire){center=1.05f;span=3.42f;}
            if(species==CreatureArt.Species.Forester){center=1.69f;span=4.39f;}
            if(species==CreatureArt.Species.Jackal){center=.91f;span=3.11f;}
            if(species==CreatureArt.Species.Ram){center=1.25f;span=3.61f;}
            if(m.Legacy==2){center=1.53f;span=4.08f;}
            if(m.Legacy==Hunt.Kiln){center=1.59f;span=3.8f;}
            if(m.Legacy==Hunt.Barrow){center=1.38f;span=3.99f;}
            if(species==CreatureArt.Species.Warden){center=2.46f;span=6.57f;}
            if(fly){center=2.22f;span=4.82f;}
            if(m.Elite){center*=1.09f;span*=1.13f;}
            if(preview!=null && species==CreatureArt.Species.Maw)
            {
                float widen=m.windup>0?SmoothStep(0,1,m.tell):1-SmoothStep(0,1,InverseLerp(.52f,1,m.strikePhase));
                span+=5.24f*widen;
            }
            span*=Max(1,1.51f/camera.aspect);
        }
        if(closeUp)
        {
            span=.366f*Max(1,1.25f/camera.aspect)/zoom;
            var focus=mage.PortraitCenter+new Vector3(0,height*span,0);
            // Keep a portrait distance, even when zooming in to study
            // the eyes. Changing focal length preserves the projection.
            const float range=1.41f;
            camera.fieldOfView=2*Atan(span/(2*range))*Rad2Deg;
            camera.transform.SetPositionAndRotation(focus+Vector3.forward*range,Quaternion.Euler(0,180-Atan(.186f*camera.aspect*Tan(camera.fieldOfView*Deg2Rad*.5f))*Rad2Deg,0));
            return;
        }
        float distance=span/(2*Tan(camera.fieldOfView*Deg2Rad*.5f)*zoom);
        var target=stage+new Vector3(.098f*camera.aspect*span/zoom,center+height*span,0);
        target.y=Max(stage.y+.09f,target.y);
        camera.transform.SetPositionAndRotation(target+new Vector3(0,.153f,1).normalized*distance,Quaternion.Euler(8.7f,180,0));
    }
    public void Draw(float w,float h)
    {
        type??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,wordWrap=true};
        var gold=new Color(.96f,.826f,.592f);
        var white=new Color(.95f,.923f,.84f);
        var grey=new Color(.817f,.855f,.865f);
        float left=w*.055f, width=Min(296,w*.235f), top=h*.34f;
        void Text(float y,int size,Color tint,string text,float tall=33)
        {
            type.fontSize=size;type.normal.textColor=Color.white;
            GUI.color=new Color(.01f,.015f,.02f,.78f);
            GUI.Label(new Rect(left+1,y+2,width,tall),text,type);
            GUI.color=tint;
            GUI.Label(new Rect(left,y,width,tall),text,type);
        }
        Text(42,14,gold,"W I Z A R D E R      /      A R C H I V E");
        Text(top-42,14,gold,category);
        int size=Min(34,(int)(width*.116f));
        type.fontSize=size;
        var measured=type.CalcSize(caption).x;
        Text(top,Min(size,FloorToInt(size*(width-7)/Max(1,measured))),white,caption.text,47);
        GUI.color=new Color(.67f,.491f,.287f,.68f);
        GUI.DrawTexture(new Rect(left+4,top+63,width*.78f,1),Texture2D.whiteTexture);
        Text(top+75,16,gold,statistics);
        string detail=ObjectOpen?partIndex>=0?"Part of "+catalogue[objectIndex].name+". Dimensions at yard scale.":
            catalogue[objectIndex].ComponentCount>1?$"Intact model at yard scale. Inspect {catalogue[objectIndex].ComponentCount} different parts.":
            "Width, height and depth at yard scale. The display turns an intact copy.":
            index==0?notes[0]:Subject.Legacy switch {
                0=>"The brothers carried his bells up the ridge. At dusk the roots began to sing the missing notes.",
                1=>"Her silver wheel turns with the current. Follow the gap in the wave as the well runs dry.",
                2=>"The strings on its horns freeze in order, one after another, from the lowest note to the highest.",
                Hunt.Barrow=>"Roots rise in rings, beginning at the marked centre. Stand on the unbroken ground between the rows of shoots.",
                Hunt.Measures=>"Leave the crossbar before it strikes. Keep between the two pans as they fall, one after the other.",
                Hunt.Kiln=>"A drop of molten glass shatters into glowing spokes. Step between them before the shards race outwards.",
                Hunt.Rook=>"Wait for the ink to settle. Step between the lines before the feathers fly. At close range, roll past his cleaver.",
                _=>notes[index]};
        Text(top+109,16,grey,detail,100);
        void Timing(float row,string title,float phase,bool releasing)
        {
            Text(row,17,gold,title);
            if(phase<0)return;
            GUI.color=new Color(.29f,.245f,.186f);
            GUI.DrawTexture(new Rect(left+4,row+34,width*.78f,2),Texture2D.whiteTexture);
            GUI.color=releasing?white:gold;
            GUI.DrawTexture(new Rect(left+4,row+34,width*.78f*phase,2),Texture2D.whiteTexture);
        }
        if(ObjectOpen)
        {
            Text(h-237,15,white,"Shift + mouse      Tilt view");
            if(catalogue[objectIndex].ComponentCount>1)
            {
                if(partIndex>=0)Text(h-209,15,white,"Space      Whole model");
                Text(h-181,15,white,"Up   /   Down      Inspect parts");
            }
            else Text(h-181,15,white,"F8    Back to the yard list");
        }
        else if(index==0)
        {
            Timing(h-292,mage.StudyName,mage.StudyProgress,false);
            Text(h-237,15,white,"V      Change spell");
            Text(h-209,15,white,"RMB      Preview cast");
            Text(h-181,15,white,closeUp?"P      Full figure":"P      Portrait");
        }
        else
        {
            var m=Subject;
            if(preview!=null)Timing(h-264,preview,m.windup>0?m.tell:1-m.strikePhase,m.attack>0);
            if(hasVariants)Text(h-209,15,white,"V      Change form");
            Text(h-181,15,white,"RMB      Preview attack");
        }
        Text(h-153,15,white,subset==null?"A   /   D      Browse":"A   /   D      Browse matches");
        Text(h-123,15,grey,"Mouse      Rotate and pan");
        Text(h-95,15,grey,"Wheel      Zoom");
        Text(h-67,15,grey,ObjectOpen?"Hold LMB      Auto rotate":index==0?"Hold LMB      Casting pose":"Hold LMB      Movement");
        GUI.color=gold;type.fontSize=15;
        GUI.Label(new Rect(w-249,h-65,224,32),"R    Recenter      /      F8    Return",type);
    }
}
