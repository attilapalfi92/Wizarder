using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

// Stable hotkeys are independent of the four-column reading order.
internal sealed class Grimoire
{
    internal const int Crown=4, Jet=5, Shear=6, Funnel=7, Hole=8, Crush=9, Blade=10,
        Wake=11, Echo=12, Reverse=13, Magma=14, Moths=15, Bell=16;
    internal readonly struct Page
    {
        internal readonly string name,voice,action;
        internal readonly float seconds;
        internal Page(string name,string voice,float seconds,string action)
        {
            this.name=name;this.voice=voice;this.seconds=seconds;this.action=action;
        }
    }
    internal static readonly Page[] Book={
        new("Reality Fracture",null,.65f,"Part everything along a thirty-metre plane."),
        new("Cinder Halo",null,.65f,"Draw a ring of fire into a rolling disc."),
        new("Rime Swarm",null,.16f,"Slow a target in a shower of crystals."),
        new("Forked Sky",null,.29f,"Arc through three exposed targets."),
        new("Crown of Wildfire","Wildfire",.92f,"Send a wall of fire out in every direction."),
        new("Tidebreaker","Jet",.48f,"Punch through the air with a jet of water."),
        new("Galeshear","Shear",.38f,"Lash the target with a spinning gale."),
        new("Stormspire","Funnel",.86f,"Hold and steer the funnel. Release to disperse."),
        new("Black Hole","Horizon",.88f,"Launch a starved singularity through the crowd."),
        new("Gravity Crush","Crush",.69f,"Fold the sky down onto the aimed ground."),
        new("Vesper Blade","Blade",0,"Click to swing. Chain four cuts and repeat."),
        new("Winter's Wake","Floe",.71f,"Raise a running fracture of ice underfoot."),
        new("Cathedral Echo","Echo",.59f,"Bank sound off walls. Its echo strikes again."),
        new("Tidal Reversal","Reverse",.56f,"Overturn gravity along the street."),
        new("Magma Choir","Magma",.68f,"Open a spreading fan of volcanic vents."),
        new("Ashen Pilgrims","Moths",0,"Loose a brood of fire moths that hunt by sight."),
        new("The Drowned Bell","Bell",.78f,"Imprison a group in a rising globe of water.")
    };
    static readonly int[] order={1,Crown,Magma,Moths, 2,Jet,Wake,Bell, 3,Shear,Funnel,Echo, 0,Hole,Crush,Reverse, Blade};
    static readonly string[] schools={"F I R E","W A T E R    /    I C E","W I N D","G R A V I T Y"};
    static readonly Color[] inks={new(1,.51f,.29f),new(.44f,.85f,1),new(.63f,.9f,.73f),new(.81f,.67f,1)};
    static string KeyName(int i)=>i==Blade?"Q":i<10?((i+1)%10).ToString():"Ctrl "+(i-10);
    internal bool Open {get;private set;}
    int slot;
    internal void Show(int selected){Open=true;slot=System.Array.IndexOf(order,selected);}
    internal int Browse(Keyboard k,Mouse m)
    {
        if(k.escapeKey.wasPressedThisFrame){Open=false;return -1;}
        int step=(k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame?-1:0)
            +(k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame?1:0)
            +(k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame?4:0)
            -(k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame?4:0);
        float scroll=m.scroll.y.ReadValue();
        if(scroll!=0)step=scroll>0?-1:1;
        slot=(slot+step+order.Length)%order.Length;
        if(k.gKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || m.leftButton.wasPressedThisFrame)
        {
            Open=false;return order[slot];
        }
        return -1;
    }
    internal static int Shortcut(Keyboard k,int current,float scroll)
    {
        if(k.qKey.wasPressedThisFrame)return Blade;
        bool upper=k.ctrlKey.isPressed;
        for(int i=0;i<(upper?6:10);i++)
            if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)return upper?Wake+i:i;
        return (current+Book.Length+(scroll==0?0:scroll>0?1:-1))%Book.Length;
    }
    internal static string Mode(int kind)=>kind switch {
        Blade=>"Click to chain",Funnel=>"Keep holding to steer",Moths=>"Click to cast",_=>"Hold, then release"
    };
    GUIStyle text;
    internal void Draw(float width,float height)
    {
        float scale=Min(1,Min((width-24)/938,(height-24)/528));
        var prior=GUI.matrix;
        GUI.matrix*=Matrix4x4.TRS(new Vector3((width-938*scale)*.5f,(height-528*scale)*.5f),Quaternion.identity,Vector3.one*scale);
        var gold=new Color(.98f,.8f,.53f);
        var vellum=new Color(.94f,.91f,.84f);
        var muted=new Color(.63f,.71f,.75f);
        void Panel(float x,float y,float w,float h,Color c)
        {
            GUI.color=c;GUI.DrawTexture(new(x,y,w,h),Texture2D.whiteTexture);
        }
        text??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
        void Say(float x,float y,string s,int size,Color c,float w=840)
        {
            text.fontSize=size;GUI.color=c;GUI.Label(new Rect(x,y,w,30),s,text);
        }
        Panel(-2000,-2000,5000,5000,new(.005f,.011f,.027f,.71f));
        Panel(0,0,938,528,new(.024f,.044f,.065f,.98f));
        Panel(0,0,938,2,gold);Panel(0,526,938,2,gold);
        Say(33,25,"T H E    G R I M O I R E",20,gold);
        Say(695,25,"A U R E L    /    "+(slot+1).ToString("00")+"   OF   17",14,muted);
        for(int i=0;i<order.Length;i++)
        {
            int kind=order[i],col=i/4;
            var ink=col==4?gold:inks[col];
            float x=30+(col%4)*222,y=i==16?320:109+(i%4)*49;
            if(i<16 && i%4==0)Say(x+5,72,schools[col],13,ink);
            if(i==slot)
            {
                Panel(x,y,i==16?876:210,42,new(ink.r,ink.g,ink.b,.13f));Panel(x,y,3,42,ink);
            }
            Say(x+9,y+6,KeyName(kind),12,ink);
            Say(x+50,y+6,Book[kind].name,16,vellum,161);
            if(i==16)Say(x+239,y+6,"STAFF ART     /     Click in succession to weave four cuts",14,muted);
        }
        var p=Book[order[slot]];
        Panel(30,379,876,1,new(.33f,.32f,.28f));
        Say(33,391,p.name,22,gold);
        Say(560,391,(p.seconds>0?p.seconds.ToString("0.00")+" s     /     ":"")+Mode(order[slot]),16,muted);
        Say(33,425,p.action,17,vellum);
        Say(33,479,"WASD or arrows    Browse               Mouse wheel    Cycle               G, Enter or LMB    Equip               Esc    Cancel",14,muted);
        GUI.matrix=prior;GUI.color=Color.white;
    }
}

// Volumes and release notes are independent of the positional contact pool.
internal sealed class SpellVoices
{
    readonly AudioSource bed,wind;
    readonly AudioSource[] voices=new AudioSource[6];
    readonly AudioClip[] notes=new AudioClip[Grimoire.Book.Length];
    int voice;
    internal SpellVoices(Transform listener)
    {
        AudioSource Voice(AudioClip clip=null)
        {
            var a=listener.gameObject.AddComponent<AudioSource>();
            a.playOnAwake=false;a.loop=clip!=null;a.clip=clip;a.volume=0;return a;
        }
        for(int i=4;i<notes.Length;i++)notes[i]=Resources.Load<AudioClip>("Audio/Art"+Grimoire.Book[i].voice);
        for(int i=0;i<voices.Length;i++)voices[i]=Voice();
        bed=Voice(Resources.Load<AudioClip>("Audio/ArtGather"));wind=Voice(notes[Grimoire.Funnel]);
    }
    internal void Strike(int kind,float pitch=1)
    {
        if(kind==Grimoire.Funnel)return;
        var a=voices[voice++%voices.Length];
        a.Stop();a.clip=notes[kind];a.volume=.76f;a.pitch=pitch;a.Play();
    }
    internal void Fade(int holding,float charge)
    {
        void Cross(AudioSource s,float target,float pitch)
        {
            if(target>0 && !s.isPlaying)s.Play();
            s.volume=MoveTowards(s.volume,target,Time.unscaledDeltaTime*3);
            if(s.volume==0 && s.isPlaying)s.Stop();
            if(target>0)s.pitch=pitch;
        }
        bool channel=holding==Grimoire.Funnel && charge>=1;
        Cross(bed,holding<0 || channel?0:.12f+.26f*charge,.59f+.074f*(holding%6)+.33f*charge);
        Cross(wind,channel?.68f:0,1);
    }
    internal void Clear()
    {
        foreach(var v in voices)if(v)v.Stop();
        if(bed){bed.Stop();bed.volume=0;}
        if(wind){wind.Stop();wind.volume=0;}
    }
}
