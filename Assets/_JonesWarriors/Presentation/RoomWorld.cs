using UnityEngine;
using UnityEngine.Rendering;
using JohnsWarriors.Domain;
using System.Collections.Generic;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        RoomKit kit;
        RoomPlan plan;
        GameObject village;
        Sprite roomSprite,lampSprite,portalSprite,haloSprite;
        Material finish;
        readonly List<SpriteRenderer> shells=new(), portals=new();
        readonly Dictionary<Furnishing,GameObject> placed=new();
        readonly Color[] walls={Color.white,new(.56f,.89f,1.52f),new(.7f,1.3f,1.18f),new(1.25f,1.28f,1.15f)};
        readonly Color[] boards={Color.white,new(.56f,.58f,.72f),new(.76f,.85f,1.28f),new(1.22f,1.4f,1.54f)};
        const float StepX=10.2f, StepY=5.15f, Ground=-1.92f;
        Vector2 leftBottom,rightTop;
        Vector3 Origin(int i)=>new(plan.cells[i].x*StepX,plan.cells[i].y*StepY,0);
        Vector3 Gate(int i)=>Origin(i)+new Vector3(3.38f,Ground);
        static bool Chandelier(int k)=>k==FirstNormal+20 || k==FirstCrystal+20;
        static bool WallItem(int k)=>k==9 || k==16 || k==18 || k==19 || Chandelier(k) || k==FirstNormal+22 || k==FirstCrystal+22;

        void InitRooms(){
            kit=Resources.Load<RoomKit>("RoomKit");
            camp=Backdrop(kit.sky,12);
            roomSprite=Backdrop(kit.room,5);
            lampSprite=Backdrop(kit.lantern,.84f);
            finish=new Material(Resources.Load<Shader>("RoomFinish"));
            haloSprite=Radial(false);
            portalSprite=Radial(true);
            village=new GameObject("Portal rooms");
            SetupPalette();
            SyncRooms();
        }

        static Sprite Radial(bool rune){
            const int n=256;
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,true);
            var data=new Color32[n*n];
            for(int j=0;j<data.Length;j++){
                float x=(j%n-127.5f)/128,y=(j/n-127.5f)/128;
                float r=Mathf.Sqrt(x*x+y*y),a=Mathf.Atan2(y,x);
                float alpha= Mathf.Pow(Mathf.Clamp01(1-r),2);
                if(rune){
                    float d=Mathf.Min(Mathf.Abs(r-.9f),Mathf.Abs(r-.72f));
                    float star=Mathf.Min(Mathf.Abs(Mathf.Max(Mathf.Abs(x),Mathf.Abs(y))-.49f),
                        Mathf.Abs((Mathf.Abs(x)+Mathf.Abs(y))*.7071f-.49f));
                    d=Mathf.Min(d,star);
                    if(r>.755f && r<.86f) d=Mathf.Min(d,.08f*Mathf.Abs(Mathf.Sin(20*a)));
                    alpha=Mathf.Clamp01(.16f*(1-r)+Mathf.Exp(-d*55)+.35f*Mathf.Exp(-d*16));
                }
                data[j]=new Color(1,1,1,alpha);
            }
            texture.SetPixels32(data);texture.Apply(true,true);
            return Backdrop(texture,1);
        }
        static SpriteRenderer Paint(Transform parent,string title,Sprite sprite,int order){
            var s=new GameObject(title).AddComponent<SpriteRenderer>();
            s.transform.SetParent(parent,false);s.sprite=sprite;s.sortingOrder=order;
            return s;
        }
        void SyncRooms(){
            if(game.headquarters==null || game.headquarters.cells==null || game.headquarters.cells.Count==0)
                game.headquarters=new RoomPlan();
            if(plan==game.headquarters)return;
            plan=game.headquarters;
            System.Array.Clear(routes,0,routes.Length);
            activeCell=0;
            RebuildRooms();
        }
        void RebuildRooms(){
            foreach(Transform t in village.transform){ t.gameObject.SetActive(false);Destroy(t.gameObject); }
            shells.Clear();portals.Clear();placed.Clear();
            leftBottom=rightTop=Vector2.zero;
            for(int i=0;i<plan.cells.Count;i++){
                var o=Origin(i);
                leftBottom=Vector2.Min(leftBottom,o);
                rightTop=Vector2.Max(rightTop,o);
                var shell=Paint(village.transform,"Cell "+i,roomSprite,-1800);
                shell.sharedMaterial=finish;shell.transform.position=o;
                shells.Add(shell);
                FinishRoom(i);
                var gate=Paint(shell.transform,"Portal",portalSprite,-1100);
                gate.transform.position=Gate(i);
                gate.transform.localScale=new Vector3(1.64f,.47f,1);
                gate.sharedMaterial=kit.pulse;
                portals.Add(gate);
                foreach(var item in plan.cells[i].items) MakeProp(item,i);
            }
            ResetView();
        }
        void FinishRoom(int i){
            var cell=plan.cells[i];
            var block=new MaterialPropertyBlock();
            shells[i].GetPropertyBlock(block);
            void Surface(int id,Color[] palette,Texture2D[] extra,string key){
                bool custom=id>=palette.Length && id-palette.Length<(extra?.Length??0) && extra[id-palette.Length];
                var tint=custom?Color.white:palette[id%palette.Length];
                tint.a=custom?1:0;
                block.SetColor(key+"Tint",tint);
                if(custom)block.SetTexture(key,extra[id-palette.Length]);
            }
            Surface(cell.wall,walls,kit.wallpapers,"_Wall");
            Surface(cell.floor,boards,kit.floors,"_Floor");
            shells[i].SetPropertyBlock(block);
        }

        void MakeProp(Furnishing item,int index){
            GameObject obj;
            if(item.kind==19){
                var lamp=Paint(shells[index].transform,"Lantern",lampSprite,0);
                obj=lamp.gameObject;
                var light=Paint(obj.transform,"Amber glow",haloSprite,1);
                light.transform.localScale=Vector3.one*2.35f;
                light.transform.localPosition=Vector3.down*.12f;
                light.color=new Color(1,.49f,.14f,.68f);
                light.sharedMaterial=kit.pulse;
                obj.AddComponent<SortingGroup>();
            }else{
                int k=item.kind;
                var prefab=k<FirstNormal?kit.props[k]:k<FirstCrystal?kit.normalP2[k-FirstNormal]:kit.crystalP2[k-FirstCrystal];
                obj=Instantiate(prefab,shells[index].transform,false);
                obj.transform.localScale=Vector3.one*.91f;
            }
            obj.GetComponent<SortingGroup>().sortingOrder=WallItem(item.kind)?-1600:-1400;
            placed[item]=obj;
            obj.transform.localPosition=new Vector3(item.x,item.y);
        }
        void DrawVillage(){
            village.SetActive(!staging);
            if(staging)return;
            float size=view.orthographicSize;
            var p=view.transform.position;
            scenery.transform.position=new Vector3(p.x,p.y,2);
            scenery.transform.localScale=Vector3.one*Mathf.Max(size/6,2*size*view.aspect/camp.bounds.size.x);
            scenery.color=new Color(.37f,.34f,.5f);
            for(int i=0;i<portals.Count;i++){
                shells[i].color=editing && i!=activeCell?new Color(.71f,.69f,.78f):Color.white;
                float power=.82f+.16f*Mathf.Sin(Time.unscaledTime*2+i);
                foreach(var route in routes)
                    if(route!=null && route.present && route.flight>=0 && (route.floor==i||route.flight==i))power=1.6f;
                portals[i].color=new Color(.28f,.92f,1,Mathf.Min(1,power));
                portals[i].transform.localScale=new Vector3(1.64f,.47f,1)*Mathf.Max(1,power*.76f);
            }
        }
        void ReleaseVillage(){
            if(village)Destroy(village);
            if(finish)Destroy(finish);
            if(roomSprite)Destroy(roomSprite);
            if(lampSprite)Destroy(lampSprite);
            foreach(var s in new[]{haloSprite,portalSprite})if(s){Destroy(s.texture);Destroy(s);}
        }
    }
}
