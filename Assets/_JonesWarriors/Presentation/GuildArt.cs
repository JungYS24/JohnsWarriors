using UnityEngine;
using System.Collections.Generic;
using JohnsWarriors.Domain;

namespace JohnsWarriors.Presentation
{
    // All dimensions are in local model space, facing negative Z.
    public static class GuildArt
    {
        const string Ink="251D32", Gold="F3BA61", Bone="FFE7BB", Steel="8195AB";
        static readonly Dictionary<string,Material> palette=new();
        static Transform Piece(Transform root,string color,float x,float y,float z,float w,float h,float d,
                               float roll=0,bool round=true)
        {
            var obj=GameObject.CreatePrimitive(round?PrimitiveType.Sphere:PrimitiveType.Cube);
            obj.GetComponent<Collider>().enabled=false;
            if(!palette.TryGetValue(color,out var mat)){
                ColorUtility.TryParseHtmlString("#"+color,out var tint);
                mat=new Material(Shader.Find("Standard")){color=tint};
                mat.SetFloat("_Glossiness",.16f);
                mat.SetColor("_EmissionColor",tint*.24f);
                mat.EnableKeyword("_EMISSION");
                palette[color]=mat;
            }
            obj.GetComponent<Renderer>().sharedMaterial=mat;
            var t=obj.transform;
            t.SetParent(root,false);
            t.localPosition=new Vector3(x,y,z);
            t.localScale=new Vector3(w,h,d);
            t.localRotation=Quaternion.Euler(0,0,roll);
            return t;
        }

        public static void Dress(Transform root,Job job,int index)
        {
            foreach(var r in root.GetComponentsInChildren<Renderer>()) r.enabled=false;
            var body=new GameObject("Guild uniform").transform;
            body.SetParent(root,false);
            string cloth=job==Job.Warrior?"A52F45":job==Job.Hunter?"19736D":"544187";
            string accent=index>=3?"F07C46":Gold;
            string hair=index switch{0=>"492939",1=>"923D30",2=>"F4DFB8",3=>"CBC7DA",_=>"263342"};
            Piece(body,Ink,0,.68f,0,.8f,.93f,.55f);
            Piece(body,cloth,0,.68f,-.04f,.72f,.88f,.55f);
            Piece(body,Ink,0,.6f,-.04f,.77f,.14f,.59f,0,false);
            Piece(body,accent,0,.6f,-.36f,.13f,.13f,.04f,45,false);
            Piece(body,cloth,0,.72f,.23f,.94f,1.14f,.28f);
            for(int s=-1;s<=1;s+=2){
                Piece(body,Ink,s*.19f,.19f,-.05f,.29f,.38f,.42f);
                Piece(body,Ink,s*.4f,.83f,0,.28f,.54f,.34f,s*12);
                Piece(body,job==Job.Warrior?Steel:cloth,s*.4f,.95f,0,.33f,.32f,.42f);
                Piece(body,Bone,s*.44f,.72f,-.13f,.21f,.23f,.22f);
            }
            Piece(body,Gold,0,1.07f,0,.82f,.23f,.62f);
            Piece(body,Ink,0,1.53f,0,1.1f,1.06f,.99f);
            Piece(body,hair,0,1.56f,-.02f,1.04f,1,.97f);
            Piece(body,index==3?"C48161":"FFCAA0",0,1.45f,-.2f,.89f,.78f,.77f);
            for(int s=-1;s<=1;s+=2){
                Piece(body,hair,s*.36f,1.61f,-.37f,.19f,.49f,.29f,s*14);
                Piece(body,Ink,s*.174f,1.46f,-.549f,.09f,.153f,.053f);
                Piece(body,Bone,s*.174f-.012f,1.5f,-.579f,.028f,.04f,.013f);
                Piece(body,Ink,s*.175f,1.589f,-.54f,.15f,.035f,.04f,s*12,false);
            }
            Piece(body,hair,-.13f,1.81f,-.39f,.56f,.27f,.32f,22);
            Piece(body,hair,.19f,1.83f,-.38f,.44f,.27f,.32f,-29);
            Piece(body,Ink,0,1.305f,-.55f,.1f,.018f,.025f);
            if(job==Job.Warrior){
                Piece(body,Steel,0,1.91f,0,1.07f,.48f,.99f);
                Piece(body,Gold,0,1.84f,-.49f,.15f,.15f,.06f,45,false);
                Piece(body,cloth,.12f,2.15f,.04f,.26f,.57f,.19f,-55);
                Piece(body,Ink,-.48f,.84f,-.33f,.75f,.85f,.18f);
                Piece(body,Gold,-.48f,.84f,-.38f,.68f,.78f,.16f);
                Piece(body,cloth,-.48f,.84f,-.43f,.57f,.68f,.1f);
                Piece(body,Bone,-.48f,.84f,-.5f,.24f,.24f,.05f,45,false);
                Piece(body,Steel,.61f,1.14f,-.27f,.13f,.78f,.075f,-17,false);
                Piece(body,Gold,.49f,.78f,-.28f,.37f,.076f,.1f,-17,false);
            } else if(job==Job.Hunter){
                Piece(body,cloth,0,1.98f,0,1.16f,.35f,1.02f);
                Piece(body,accent,-.38f,2.15f,0,.15f,.57f,.12f,39);
                Piece(body,Bone,.48f,.92f,-.29f,.018f,1.36f,.022f,0,false);
                for(int k=-3;k<=3;k++)
                    Piece(body,Gold,.73f-.026f*k*k,.92f+k*.19f,-.29f,.07f,.24f,.07f,k*14,false);
            } else {
                Piece(body,Bone,0,.69f,-.34f,.24f,.85f,.05f,0,false);
                Piece(body,Gold,0,1.94f,-.24f,.89f,.12f,.71f);
                Piece(body,cloth,0,1.95f,-.6f,.18f,.18f,.06f,45,false);
                Piece(body,Gold,.59f,1,-.24f,.07f,1.68f,.07f,0,false);
                Piece(body,Gold,.59f,1.86f,-.24f,.34f,.34f,.08f,45,false);
                Piece(body,"5EE6DF",.59f,1.86f,-.31f,.23f,.23f,.1f,45,false);
            }
        }

        public static Transform Beast(int id)
        {
            var root=new GameObject("Rift beast").transform;
            Piece(root,Ink,0,.73f,0,1.55f,1.4f,1.28f);
            Piece(root,id==0?"773B52":"3D566E",0,.9f,-.18f,1.46f,1.27f,1.26f);
            for(int s=-1;s<=1;s+=2){
                Piece(root,Bone,s*.55f,1.52f,0,.24f,.85f,.31f,-s*32);
                Piece(root,"FF6038",s*.27f,1,-.75f,.33f,.13f,.08f,s*23);
                Piece(root,Bone,s*.22f,.6f,-.73f,.1f,.32f,.1f);
                Piece(root,Ink,s*.5f,.25f,-.25f,.48f,.48f,.65f);
            }
            return root;
        }

        public static void Arena()
        {
            var root=new GameObject("Dusk pass").transform;
            root.position=new Vector3(0,0,-80);
            Piece(root,"392D48",0,-.18f,0,42,.35f,30,0,false);
            Piece(root,"6B384B",0,0,0,25,.02f,5,0,false);
            for(int i=-6;i<=6;i++){
                Piece(root,"281E39",i*1.8f,1,4,1.5f,4+i*i%5,1.5f,i*4,false);
                Piece(root,"EE7546",i*1.8f,1,3,.15f,2,.15f,0,false);
            }
        }
    }
}
