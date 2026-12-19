using System.Collections.Generic;
using UnityEngine;

internal sealed partial class Masonry
{
    Marches Relics(Material stone,Breakables props)
    {
        var parent=new GameObject("Abbey precinct").transform;
        var library=new Dictionary<string,(Mesh geometry,Material finish)>();
        GameObject Place(string id,Vector3 position,float scale=1,float yaw=0)
        {
            if(!library.TryGetValue(id,out var model))
            {
                var texture=Resources.Load<Texture2D>("Relics/"+id+"Color");
                var material=stone;
                if(texture)
                {
                    material=new Material(stone){name=id};
                    material.SetTexture("_Relic",texture);
                }
                model=(Resources.Load<Mesh>("Relics/"+id),material);
                if(!model.geometry) throw new System.InvalidOperationException("Missing model "+id);
                library.Add(id,model);
            }
            var obj=new GameObject(id);
            obj.transform.SetParent(parent);
            obj.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            obj.transform.localScale=Vector3.one*scale;
            obj.AddComponent<MeshFilter>().sharedMesh=model.geometry;
            obj.AddComponent<MeshRenderer>().sharedMaterial=model.finish;
            return obj;
        }
        void Abbey(Vector3 center,float yaw,float scale)
        {
            var rot=Quaternion.Euler(0,yaw,0);
            Vector3 At(float x,float y,float z)=>center+rot*new Vector3(x,y,z)*scale;
            var nave=props.buildings.Register(Place("Cathedral",center,scale,yaw),9);
            props.buildings.Register(Place("Gate",At(0,0,.1f),scale,yaw),3,nave);
            foreach(int sign in new[]{-1,1})
            {
                float x=sign*6.52f;
                Structures.Section support=null;
                for(int floor=0;floor<3;floor++)
                    support=props.buildings.Register(Place("Tower",At(x,4*floor,1),scale,yaw),5,support);
                support=props.buildings.Register(Place("Belfry",At(x,12,1),scale,yaw),4,support);
                props.buildings.Register(Place("Spire",At(x,16,1),scale,yaw),3,support);
                props.buildings.Register(Place("Buttress",At(x,-.1f,-1),scale,yaw+90),3);
                props.buildings.Register(Place("Buttress",At(x+2*sign,0,1),scale,yaw+(sign==1?0:180)),3);
            }
        }
        Abbey(new(-6.36f,0,15.5f),-4,1.025f);
        Abbey(new(16,0,4),90,1.08f);
        Abbey(new(-16,0,-2),-90,1.24f);

        props.buildings.Register(Place("Cathedral",new(11.88f,-.6f,18),1.07f,19),9);


        // The canopy overhangs the paving, but the trunks stay at the boundary.
        props.Add(Place("Tree",new(-6.75f,-.09f,5.7f),.478f,68));
        props.Add(Place("Tree",new(6.65f,-.07f,4.4f),.454f,201));
        var lanterns=new Vector4[3];
        foreach(int sign in new[]{-1,1})
        {
            var foot=new Vector3(sign*3.22f,0,3.54f);
            float yaw=sign*24;
            var rotation=Quaternion.Euler(0,yaw,0);
            var baseMesh=new Masonry();
            void Course(float y,float width,float h,float taper=1)
                =>baseMesh.Block(Vector3.up*y,new(width,h,width),rock,taper,4);
            Course(.11f,1.62f,.22f);
            Course(.29f,1.49f,.15f,.86f);
            Course(.8f,1.24f,.9f,.93f);
            Course(1.27f,1.31f,.18f,1.12f);
            Course(1.41f,1.55f,.12f);
            var plinth=baseMesh.Build("Plinth",stone);
            plinth.transform.SetPositionAndRotation(foot,rotation);
            var stand=props.Add(plinth);
            props.Add(Place("Lion",foot+rotation*new Vector3(0,.48f,-.65f),1.45f,yaw),stand);
            props.Add(Place("Sentinel",foot+rotation*new Vector3(0,1.466f,-.34f),1.04f,yaw),stand);
            var lantern=foot+rotation*new Vector3(.48f*sign,.01f,-1.04f);
            props.Add(Place("Lantern",lantern,1.24f,yaw+17),null,sign<0?4:5);
            lanterns[sign<0?0:1]=lantern+Vector3.up*.31f;
            props.Add(Place("Moss",new(sign*6.34f,-.09f,4.6f),.31f,sign*32));
        }
        var barrel=props.Add(Place("Barrel",new(-6.15f,0,-1.7f),1.19f,50));
        props.Add(Place("Barrel",new(-6.81f,0,-2.28f),1f,135));
        props.Add(Place("Lantern",new(-6.15f,1.10f,-1.7f),1f,13),barrel,6);
        lanterns[2]=new(-6.15f,1.34f,-1.7f,0);
        props.SetLights(lanterns);
        return new Marches(stone,props,Place);
    }
}
