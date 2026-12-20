using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.TextAnchor;
using static InkUI;

public sealed partial class Courtyard
{
    // The directory can hold several hundred names including the pieces
    // of miniature buildings. Keep the original object number throughout
    // searches so inspecting or visiting a result always opens that item.
    static readonly Rect searchBar=new(32,87,342,32),clearBar=new(383,87,73,32);
    readonly List<int> matches=new();
    string query="";
    Keyboard searchKeyboard;
    bool Filtering=>reviewTab!=0 && query.Length>0;
    int ResultCount=>Filtering?matches.Count:ReviewTotal(reviewTab);
    int ResultId(int row)=>Filtering?matches[row]:row;
    void StopSearch()
    {
        if(searchKeyboard==null)return;
        searchKeyboard.onTextInput-=Typed;
        searchKeyboard=null;
    }
    void ForgetSearch()
    {
        StopSearch();
        query="";matches.Clear();reviewPage=0;
    }
    void Typed(char ch)
    {
        if(panel!=Overlay.Review || reviewTab==0 || searchKeyboard==null || query.Length>=24)return;
        if(ch==' ' && (query.Length==0 || query[^1]==' '))return;
        if(ch!=' ' && ch!='\'' && ch!='-' && !char.IsLetterOrDigit(ch))return;
        query+=ch;
        FindEntries();
    }
    void FindEntries()
    {
        reviewPage=0;matches.Clear();
        if(!Filtering)return;
        string needle=query.TrimEnd();
        bool Found(string value)=>value.IndexOf(needle,StringComparison.OrdinalIgnoreCase)>=0;
        bool Match(int n)
        {
            if(Found(ReviewTitle(reviewTab,n)) || int.TryParse(needle,out int number) && number==n+1)return true;
            if(reviewTab==1)
            {
                var mob=props.hunt.At(n);
                if(mob.Elite && (Found("guardian") || Found("boss")))return true;
                if(mob.Legacy>=0 && Found("legacy"))return true;
                if(mob.species==CreatureArt.Species.Husk && Found("zombie"))return true;
                if(mob.species==CreatureArt.Species.Pilgrim && Found("skeleton"))return true;
                return Found(mob.data.Title);
            }
            if(exhibits.Name(n) is "Granite" or "Sandstone" && Found("bedrock"))return true;
            if(exhibits.Name(n)=="Wayside bell")
                for(int j=0;j<WaysideBells.Count;j++)if(Found(WaysideBells.Name(j)))return true;
            foreach(var part in exhibits.Pieces(n))if(Found(part.name))return true;
            return false;
        }
        int count=ReviewTotal(reviewTab);
        for(int j=0;j<count;j++)if(Match(j))matches.Add(j);
    }
    void ReviewAt(int kind,int id)
    {
        int slot=kind==reviewTab && Filtering?matches.IndexOf(id):id;
        if(slot<0 || kind!=reviewTab)
        {
            ForgetSearch();
            reviewTab=kind;slot=id;
        }
        reviewPage=slot/BatchSize;
    }
    // Consume printable keys before the menu's WASD/Enter shortcuts.
    // Only subscribe while focused. No text reaches a campaign save.
    bool DirectoryInput(Keyboard keys,Vector2 at,bool press,bool right,bool confirm)
    {
        if(reviewTab==0)return false;
        if(press && clearBar.Contains(at))
        {
            ForgetSearch();return true;
        }
        if(press && searchBar.Contains(at) || keys.ctrlKey.isPressed && keys.fKey.wasPressedThisFrame)
        {
            StopSearch();
            searchKeyboard=keys;
            searchKeyboard.onTextInput+=Typed;
            return true;
        }
        if(searchKeyboard==null)return false;
        if(press || right || keys.f12Key.wasPressedThisFrame || keys.f11Key.wasPressedThisFrame)
        {
            StopSearch();return false;
        }
        if(keys.escapeKey.wasPressedThisFrame){ForgetSearch();return true;}
        if(keys.backspaceKey.wasPressedThisFrame && query.Length>0)
        {
            query=keys.ctrlKey.isPressed?"":query.Substring(0,query.Length-1);
            FindEntries();
        }
        if(confirm && ResultCount>0)
        {
            StopSearch();
            int id=ResultId(reviewPage*BatchSize);
            if(Present(reviewTab,id))Visit(reviewTab,id);else StudyExhibit(reviewTab,id);
        }
        return true;
    }
    void DrawDirectorySearch()
    {
        bool focused=searchKeyboard!=null,active=Filtering;
        Image(searchBar,Texture2D.whiteTexture,A(focused?Gold:Paper,.044f));
        Frame(searchBar,focused || searchBar.Contains(ui.pointer)?Gold:Copper);
        string text=active?query:focused?"":reviewTab==1?"Search creatures   ·   Ctrl F":"Search objects or parts   ·   Ctrl F";
        ui.Type(searchBar.x+10,90,246,text+(focused && (Time.unscaledTime%1)<.56f?"|":""),
            15,active?Paper:Muted);
        if(active)ui.Type(searchBar.xMax-94,90,84,$"{ResultCount} / {ReviewTotal(reviewTab)}",14,Glow,MiddleRight);
        ui.Button(clearBar,"Clear",false,focused || active,Gold,15);
        ui.Type(473,89,679,focused?"Enter to visit the first match. Esc clears the search.":
            "Click to visit. Right-click for a close-up. Page Up / Down to browse.",16,Muted,MiddleCenter);
        if(ResultCount==0)ui.Type(35,328,1128,"No matches. Try a shorter name or an exhibit number.",20,Paper,MiddleCenter);
    }
}
