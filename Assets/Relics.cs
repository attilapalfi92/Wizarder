using System.Collections.Generic;
using UnityEngine;

internal sealed partial class Masonry
{
    void Relics(Material stone)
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
        void Obstacle(Vector3 foot,Vector3 size,float yaw=0)
        {
            var box=new GameObject("Scenery collision").AddComponent<BoxCollider>();
            box.transform.SetParent(parent);
            box.transform.SetPositionAndRotation(foot+Vector3.up*size.y*.5f,Quaternion.Euler(0,yaw,0));
            box.size=size;
        }
        void Abbey(Vector3 center,float yaw,float scale)
        {
            var rot=Quaternion.Euler(0,yaw,0);
            Vector3 At(float x,float y,float z)=>center+rot*new Vector3(x,y,z)*scale;
            Place("Cathedral",center,scale,yaw);
            Place("Gate",At(0,0,.1f),scale,yaw);
            foreach(int sign in new[]{-1,1})
            {
                float x=sign*6.52f;
                for(int floor=0;floor<3;floor++)
                    Place("Tower",At(x,4*floor,1),scale,yaw);
                Place("Belfry",At(x,12,1),scale,yaw);
                Place("Spire",At(x,16,1),scale,yaw);
                Place("Buttress",At(x,-.1f,-1),scale,yaw+90);
                Place("Buttress",At(x+2*sign,0,1),scale,yaw+(sign==1?0:180));
            }
        }
        Abbey(new(-6.36f,0,15.5f),-4,1.025f);
        Abbey(new(16,0,4),90,1.08f);
        Abbey(new(-16,0,-2),-90,1.24f);
        Abbey(new(1,0,-16),180,1.06f);
        Place("Cathedral",new(11.88f,-.6f,18),1.07f,19);
        Place("Gate",new(0,0,-7.84f),1.2f,180);

        // The canopy overhangs the paving, but the trunks stay at the boundary.
        Place("Tree",new(-6.75f,-.09f,5.7f),.478f,68);
        Place("Tree",new(6.65f,-.07f,4.4f),.454f,201);
        var lanterns=new Vector4[3];
        foreach(int sign in new[]{-1,1})
        {
            Obstacle(new(sign*6.7f,0,sign<0?5.7f:4.4f),new(.7f,3,.7f));
            var foot=new Vector3(sign*3.22f,0,3.54f);
            float yaw=sign*24;
            var rotation=Quaternion.Euler(0,yaw,0);
            void Course(float y,float width,float h,float taper=1)
                =>Block(foot+Vector3.up*y,new(width,h,width),rock,taper,4,yaw);
            Course(.11f,1.62f,.22f);
            Course(.29f,1.49f,.15f,.86f);
            Course(.8f,1.24f,.9f,.93f);
            Course(1.27f,1.31f,.18f,1.12f);
            Course(1.41f,1.55f,.12f);
            Place("Lion",foot+rotation*new Vector3(0,.48f,-.65f),1.45f,yaw);
            Place("Sentinel",foot+rotation*new Vector3(0,1.466f,-.34f),1.04f,yaw);
            Obstacle(foot,new(1.48f,3,1.48f),yaw);
            var lantern=foot+rotation*new Vector3(.48f*sign,.01f,-1.04f);
            Place("Lantern",lantern,1.24f,yaw+17);
            lanterns[sign<0?0:1]=lantern+Vector3.up*.31f;
            Obstacle(lantern,new(.25f,.42f,.25f),yaw+17);
            Place("Moss",new(sign*6.34f,-.09f,4.6f),.31f,sign*32);
        }
        Place("Barrel",new(-6.15f,0,-1.7f),1.19f,50);
        Place("Barrel",new(-6.81f,0,-2.28f),1f,135);
        Place("Lantern",new(-6.15f,1.10f,-1.7f),1f,13);
        lanterns[2]=new(-6.15f,1.34f,-1.7f,0);
        Shader.SetGlobalVectorArray("_Lanterns",lanterns);
        Obstacle(new(-6.48f,0,-2),new(1.52f,1.05f,.76f),-40);
    }
}
