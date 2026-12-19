using UnityEngine;
using static UnityEngine.Mathf;

// A small, resettable field collection. Read in discovery order, so the
// identity of objects in unexplored places stays hidden.
internal sealed class Watchbook
{
    sealed class Leaf
    {
        internal readonly string title,place,text;
        internal readonly Vector3 at;
        internal Transform relic;
        internal Structures.Section casting;
        internal bool found;
        internal Leaf(float x,float z,string title,string place,string text)
        {
            at=new(x,Marches.Height(x,z)+.79f,z);
            this.title=title;this.place=place;this.text=text;
        }
    }
    readonly Leaf[] pages={
        new(1.42f,-5.1f,"A pair of swimming floats","High court of Orra",
            "Two hollow brass shells, small enough to close around a child's wrists. The marks in the metal were made by two different sets of teeth.\n\nAurel remembers his sister tying them on. He remembers being very frightened of the water.\n\nThere is no record of a second child in his house."),
        new(-1.55f,-18.6f,"An order for dry blankets","South gate",
            "Veyr came back at midnight. A blue star, just where my grandmother said it would be.\n\nWe have taken in four hundred of the drowned. Their hands are in a dreadful state. They keep trying to swim across the paving.\n\nSend blankets. And find out who taught them our children's names."),
        new(-39.6f,-49.4f,"A nurse's tally","The western graves",
            "Hold the burial glass above the patient's face until a relative appears. Permit one visit per bed. Wipe the silver with vinegar between families.\n\nThale's little girl has come to eighty beds tonight. At the last one she asked me to turn the glass over.\n\nI could still hear her through the wood."),
        new(13.35f,-194.2f,"A ferryman's eyecup","The dark pass",
            "Soot-black brass. Fits the empty setting in the foot of Aurel's staff.\n\nKeep the dark star between you and the animal. A glimpse will give it the shape of your face. A second glimpse will give it everything you thought in between.\n\nIf someone calls from the far bank, answer only in shadow."),
        new(1.55f,-282.35f,"Sen's shipping order","Sun court, beneath the silver moon",
            "One berth for the maintenance of the delay. One child born on the seventh day. No allowance for a return voyage.\n\nThe name Aurel has been carefully scraped away. Beneath it a child has written her own name.\n\nOn the back, in an old woman's hand,\n\nPlease tell him I did teach him to swim.")
    };
    readonly Leaf[] collected;
    readonly SpellMesh embers;
    int page;
    Leaf near;
    GUIStyle heading,copy,small;
    internal int Count {get;private set;}
    internal int[] Entries()
    {
        var result=new int[Count];
        for(int i=0;i<Count;i++)result[i]=System.Array.IndexOf(pages,collected[i]);
        return result;
    }
    internal void Restore(int[] entries)
    {
        Reset();
        foreach(int index in entries)
        {
            if(index<0 || index>=pages.Length || pages[index].found)continue;
            pages[index].found=true;
            collected[Count++]=pages[index];
        }
        page=Max(0,Count-1);
    }
    internal bool Open;
    internal string Prompt=>near?.title;

    internal Watchbook(Transform eye,Breakables props)
    {
        collected=new Leaf[pages.Length];
        embers=new SpellMesh("Arc",eye);
        var mat=new Material(Resources.Load<Shader>("Vestment"));
        var brass=new Color(.28f,.13f,.026f,.79f);
        var gold=new Color(1.48f,.76f,.17f);
        var red=new Color(.25f,.026f,.009f,.17f);
        var paper=new Color(.46f,.31f,.14f,.17f);
        for(int k=0;k<pages.Length;k++)
        {
            var item=pages[k];
            var shape=new Shape();
            if(k==0 || k==3)
            {
                for(int j=0;j<(k==0?2:1);j++)
                {
                    var offset=new Vector3(.054f-j*.107f,j*.064f,0);
                    for(int i=0;i<3;i++)
                    {
                        float r=.072f-.012f*i;
                        shape.Seam(t=>offset+new Vector3(r*Cos(2*PI*t),r*Sin(2*PI*t),.011f*i),32,.009f,i==1?gold:brass);
                    }
                    if(k==0)shape.Ball(offset,new(.067f,.067f,.017f),brass,24);
                    shape.Curve(offset+Vector3.up*.062f,new(.04f,.19f,0),new(0,.217f,.02f),.005f,.002f,red);
                }
            }
            else
            {
                shape.Spindle(new(-.17f,0,0),new(.17f,0,0),.051f,.047f,paper,24);
                foreach(int side in new[]{-1,1})
                {
                    var end=Vector3.right*.171f*side;
                    shape.Ball(end,new(.023f,.058f,.058f),brass,16);
                    shape.Ball(end*1.16f,Vector3.one*.019f,gold,12);
                }
                shape.Spindle(new(-.028f,0,0),new(.028f,0,0),.054f,.054f,red,16);
                shape.Ball(new(0,0,.043f),new(.043f,.043f,.025f),red,18);
                shape.Gem(new(0,0,.073f),.022f,gold);
            }
            item.relic=shape.Mount(null,item.at,mat,item.title);
            item.casting=props.buildings.Register(item.relic.gameObject,1,material:k==0 || k==3?
                SpellLoad.Material.Iron:SpellLoad.Material.Wood);
            item.relic.gameObject.SetActive(false);
        }
    }

    internal void Reset()
    {
        Open=false;near=null;page=Count=0;
        foreach(var item in pages){item.found=false;item.relic.gameObject.SetActive(false);}
        embers.Flush();
    }

    internal void Tick(Vector3 player)
    {
        near=null;
        var light=new Color(1.37f,.68f,.17f);
        float t=Time.time;
        foreach(var item in pages)
        {
            if(item.found || item.casting.Broken)continue;
            float d=(player-item.at).sqrMagnitude;
            bool visible=d<32*32;
            if(visible!=item.relic.gameObject.activeSelf)item.relic.gameObject.SetActive(visible);
            if(!visible)continue;
            var at=item.at+Vector3.up*(.047f*Sin(t*1.7f));
            item.relic.SetPositionAndRotation(at,Quaternion.Euler(12,t*26,19));
            embers.Glow(at,.48f,light*.42f);
            for(int i=0;i<12;i++)
            {
                float a=t*1.6f+2.4f*i,r=.105f+.049f*Sin(a*3);
                float u=Repeat(i*.258f+t*.39f,1);
                embers.Glow(at+new Vector3(r*Cos(a),1.09f*(u-.47f),r*Sin(a)),.045f,light*Sin(u*PI));
            }
            if(d<2.85f*2.85f && (!Physics.Linecast(player+Vector3.up*1.25f,at,out var hit,
                Physics.DefaultRaycastLayers & ~(1<<12),QueryTriggerInteraction.Ignore) || hit.collider==item.casting.collider))
                near=item;
        }
        embers.Flush();
    }

    internal bool Collect(WorldAudio audio)
    {
        if(near==null || near.casting.Broken)return false;
        near.found=true;
        near.relic.gameObject.SetActive(false);
        audio.Play(WorldAudio.Cue.ChoirBell,near.at,.47f,1.51f);
        page=Count;collected[Count++]=near;
        near=null;
        return true;
    }
    internal void Turn(int delta)
    {
        if(Count>0)page=(page+delta+Count)%Count;
    }

    internal void Draw(float w,float h)
    {
        heading??=new GUIStyle(GUI.skin.label){fontSize=31,alignment=TextAnchor.MiddleLeft};
        copy??=new GUIStyle(GUI.skin.label){fontSize=18,wordWrap=true,alignment=TextAnchor.UpperLeft};
        small??=new GUIStyle(GUI.skin.label){fontSize=14,alignment=TextAnchor.MiddleLeft};
        var gold=new Color(.89f,.72f,.42f);
        float width=Min(586,w-44),x=(w-width)*.5f,y=(h-480)*.5f;
        void Panel(float left,float top,float a,float b,Color tint)
        {
            GUI.color=tint;
            GUI.DrawTexture(new Rect(left,top,a,b),Texture2D.whiteTexture);
        }
        Panel(0,0,w,h,new(.007f,.016f,.029f,.65f));
        Panel(x,y,width,480,new(.022f,.046f,.069f,.97f));
        Panel(x,y,width,2,gold);Panel(x,y+479,width,1,gold);
        var leaf=Count>0?collected[page]:null;
        float left=x+40,area=width-80;
        GUI.color=gold;
        GUI.Label(new Rect(left,y+23,area,25),"T H E    M E R C Y    O F    D I S T A N C E",small);
        GUI.Label(new Rect(x+width-100,y+23,95,25),$"{(leaf==null?0:page+1)}  /  {Count}",small);
        GUI.color=new Color(.97f,.91f,.76f);
        GUI.Label(new Rect(left,y+61,area,44),leaf?.title??"An empty ledger",heading);
        GUI.color=new Color(.57f,.72f,.8f);
        GUI.Label(new Rect(left,y+109,area,24),leaf?.place??"High court of Orra",small);
        Panel(left,y+148,area,1,new(.55f,.49f,.34f,.54f));
        GUI.color=new Color(.88f,.87f,.81f);
        GUI.Label(new Rect(left,y+169,area,245),leaf?.text??"A glint of brass near the courtyard gate catches your eye. Approach and press E to collect it.",copy);
        GUI.color=gold;
        GUI.Label(new Rect(left,y+424,area,28),Count>1?"Left / Right    Turn page                 Tab / Esc    Return":"Tab / Esc    Return",small);
    }
}
