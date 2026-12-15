using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

// Isolate the turntable outside the camera range of the playable landscape.
internal sealed class Archive
{
    static readonly Vector3 stage=new(0,900,-91);
    readonly Camera camera;
    readonly Wizard mage;
    readonly Hunt hunt;
    readonly Renderer vault;
    readonly Material sky,backdrop;
    readonly Transform dais;
    readonly Hunt.Mob[] studies=new Hunt.Mob[CreatureArt.Catalog.Length];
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
        "Nineteen watchmen gave an eye apiece. They sent the clerk down the road to count them. He is still walking."
    };
    bool closeUp;
    void FramePortrait(bool enabled)
    {
        closeUp=enabled;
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
        mage.Pose(stage,0,0,10,false,0,0);
    }
    internal Hunt.Mob Subject=>index>0?studies[index-1]:null;
    public void Show(int page)
    {
        Hide();
        index=(page+studies.Length+1)%(studies.Length+1);
        FramePortrait(false);
        zoom=1;turn=index==0?15:27;height=0;
        if(index>0)
        {
            var sample=studies[index-1]??=hunt.Instance((CreatureArt.Species)(index-1));
            sample.hitbox.enabled=false;
            if(sample.mouth)sample.mouth.enabled=false;
            sample.root.gameObject.SetActive(true);
        }
        Pose(false);
    }
    public void Browse(Keyboard keys,Mouse mouse)
    {
        if(keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame)Show(index-1);
        if(keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)Show(index+1);
        if(keys.rKey.wasPressedThisFrame)Show(index);
        if(index==0 && keys.pKey.wasPressedThisFrame)
        {
            FramePortrait(!closeUp);
            zoom=1;turn=0;height=0;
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
        if(index==0) mage.Pose(stage,turn,action?1:0,10,true,0,0);
        else
        {
            var m=studies[index-1];
            var species=m.species;
            bool fly=species==CreatureArt.Species.Drake;
            float offset=fly || species==CreatureArt.Species.Augur?.94f:species==CreatureArt.Species.Mourner?.14f:0;
            m.root.SetPositionAndRotation(stage+Vector3.up*offset,Quaternion.Euler(0,turn,0));
            if(fly)m.flight.Preview(m,Time.unscaledDeltaTime,action);
            else if(action)m.stride+=Time.unscaledDeltaTime*m.data.Pace*BeastMotion.Cadence(species);
            m.attention=MoveTowards(m.attention,action?1:0,Time.unscaledDeltaTime*2.4f);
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
            if(fly){center=2.22f;span=4.82f;}
            span*=Max(1,1.51f/camera.aspect);
        }
        if(closeUp)
        {
            span=.39f*Max(1,1.25f/camera.aspect)/zoom;
            var focus=mage.PortraitCenter+new Vector3(0,height*span,0);
            float range=span/(2*Tan(camera.fieldOfView*Deg2Rad*.5f))+.05f;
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
        var gold=new Color(.87f,.71f,.46f);
        var white=new Color(.95f,.923f,.84f);
        var grey=new Color(.71f,.749f,.756f);
        float left=w*.055f, width=Min(296,w*.235f), top=h*.34f;
        void Text(float y,int size,Color tint,string text,float tall=33)
        {
            type.fontSize=size;GUI.color=tint;
            GUI.Label(new Rect(left,y,width,tall),text,type);
        }
        var meta=index==0?null:studies[index-1].data;
        Text(42,14,gold,"W I Z A R D E R      /      A R C H I V E");
        Text(top-42,14,gold,index==0?"01     /     HUMAN":(index+1).ToString("D2")+"     /     BESTIARY");
        Text(top,Min(34,(int)(width*.116f)),white,meta?.Title??"Aurel",47);
        GUI.color=new Color(.67f,.491f,.287f,.68f);
        GUI.DrawTexture(new Rect(left+4,top+63,width*.78f,1),Texture2D.whiteTexture);
        Text(top+75,16,gold,index==0?"Court sorcerer":meta.Health+" HP      /      "+meta.Pace.ToString("0.00")+" m/s");
        Text(top+109,16,grey,notes[index],100);
        if(index==0)Text(h-181,15,white,closeUp?"P      Full figure":"P      Portrait");
        Text(h-153,15,white,"A   /   D      Browse");
        Text(h-123,15,grey,"Mouse      Rotate and pan");
        Text(h-95,15,grey,"Wheel      Zoom");
        Text(h-67,15,grey,index==0?"Hold LMB      Casting pose":"Hold LMB      Movement");
        GUI.color=gold;type.fontSize=15;
        GUI.Label(new Rect(w-249,h-65,224,32),"R    Recenter      /      F8    Return",type);
    }
}
