using UnityEngine;
using UnityEngine.UI;
using JohnsWarriors.Domain;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        static readonly string[] PropNames={"나무 침대","원형 탁자","긴 식탁","의자","주방 화덕","의뢰 게시판","모집 게시판","집무 책상","작전 지도","용병단 휘장","허수아비","과녁","무기대","환자 침대","정화 제단","출입문","창문","장식 계단","수정 등불","황동 전등"};
        GameObject toolbar;
        Button editButton,roomName;
        const int FirstNormal=20, FirstCrystal=43;
        static readonly string[] SecondNames={"2층 침대","침낭","옷장","사물함","세면대","긴 벤치","대형 솥","조리대","맥주통","식량 상자","단장 의자","책장",
            "금고","갑옷대","모루","제련 화로","숫돌","훈련 수정","약품장","연금술대","샹들리에","벽난로","벽 깃발"};
        static string ItemName(int k)=>k<FirstNormal?PropNames[k]:SecondNames[k>=FirstCrystal?k-FirstCrystal:k-FirstNormal];
        readonly Button[] picks=new Button[FirstCrystal+SecondNames.Length];
        readonly Button[] pagesDecor=new Button[3];
        Text hint;
        int activeCell,tool=-1;
        bool editing;
        Furnishing moving;
        int source;
        Vector3 grab;
        RoomCell Current=>plan.cells[activeCell];

        void SetupPalette(){
            var canvas=ui.canvas.transform;
            Button Add(Transform parent,string label,float x,float y,float width,UnityEngine.Events.UnityAction click){
                var b=Instantiate(ui.manage,parent,false);
                b.name=label;
                b.onClick=new Button.ButtonClickedEvent();
                b.onClick.AddListener(click);
                var r=(RectTransform)b.transform;
                r.anchorMin=r.anchorMax=r.pivot=parent==canvas?Vector2.one:Vector2.zero;
                r.sizeDelta=new Vector2(width,36);
                r.anchoredPosition=new Vector2(x,y);
                Caption(b,label);
                var text=b.GetComponentInChildren<Text>(true);
                text.resizeTextForBestFit=true;text.resizeTextMinSize=10;text.resizeTextMaxSize=16;
                return b;
            }
            editButton=Add(canvas,"꾸미기  B",-190,-12,108,ToggleDecor);
            var panel=new GameObject("Room tools",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            toolbar=panel.gameObject;
            var rect=panel.rectTransform;rect.SetParent(canvas,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,0);
            rect.sizeDelta=new Vector2(1016,174);rect.anchoredPosition=new Vector2(0,8);
            panel.color=new Color(.065f,.045f,.114f,.98f);
            string[] labels={"기본 소품","2순위 일반","2순위 침식"};
            for(int i=0;i<labels.Length;i++){
                int page=i;
                pagesDecor[i]=Add(rect,labels[i],10+i*116,130,112,()=>SwitchDecor(page));
            }
            for(int i=0;i<picks.Length;i++){
                int k=i, columnCount=i<FirstNormal?10:12;
                int slotInPage=i<FirstNormal?i:i>=FirstCrystal?i-FirstCrystal:i-FirstNormal;
                float stride=996f/columnCount;
                picks[i]=Add(rect,ItemName(i),10+slotInPage%columnCount*stride,48-slotInPage/columnCount*40,stride-4,()=>Choose(k));
            }
            SwitchDecor(0);
            roomName=Add(rect,"방 용도",10,89,155,()=>{
                Current.role=(Current.role+1)%6;
            });
            Add(rect,"벽지 변경",171,89,105,()=>{
                Current.wall=(Current.wall+1)%(walls.Length+(kit.wallpapers?.Length??0));FinishRoom(activeCell);
            });
            Add(rect,"바닥 변경",282,89,105,()=>{
                Current.floor=(Current.floor+1)%(boards.Length+(kit.floors?.Length??0));FinishRoom(activeCell);
            });
            Add(rect,"이동",395,89,74,()=>Choose(-1));
            Add(rect,"회수",474,89,74,()=>Choose(-2));
            Add(rect,"+ 왼쪽",556,89,106,()=>Expand(-1,0));
            Add(rect,"+ 오른쪽",668,89,106,()=>Expand(1,0));
            Add(rect,"+ 위",780,89,106,()=>Expand(0,1));
            Add(rect,"+ 아래",892,89,106,()=>Expand(0,-1));
            hint=Instantiate(ui.time,rect,false);
            var hr=hint.rectTransform;
            hr.anchorMin=hr.anchorMax=hr.pivot=Vector2.zero;
            hr.anchoredPosition=new Vector2(367,130);hr.sizeDelta=new Vector2(638,35);
            hint.fontSize=16;hint.alignment=TextAnchor.MiddleLeft;hint.color=new Color(1,.86f,.6f);
            toolbar.SetActive(false);
        }
        void SwitchDecor(int page){
            Choose(-1);
            for(int i=0;i<picks.Length;i++)
                Visible(picks[i],page==(i<FirstNormal?0:i<FirstCrystal?1:2));
            for(int i=0;i<pagesDecor.Length;i++)
                pagesDecor[i].image.color=i==page?new Color(.46f,.26f,.70f):ui.manage.image.color;
        }
        void Choose(int k){
            CancelMove();tool=k;
            for(int i=0;i<picks.Length;i++)picks[i].image.color=i==k?new Color(.45f,.27f,.72f):ui.manage.image.color;
        }
        void ToggleDecor(){
            if(staging||game.InCombat||Playing||game.pending.Count!=0)return;
            editing=!editing;
            if(editing){
                foreach(var unit in crew)unit.gameObject.SetActive(false);
                foreach(var bubble in ui.speech)Visible(bubble.transform.parent,false);
            }
            selected=confirm=-1;
            manageOpen=menuOpen=false;
            Choose(-1);
            toolbar.SetActive(editing);
            ResetView();
            if(!editing)notice="배치 적용 · 메뉴에서 게임을 저장하세요";
        }
        void UpdatePalette(bool atBase){
            Visible(editButton,atBase&&!menuOpen&&!manageOpen);
            Caption(editButton,editing?"배치 완료":"꾸미기  B");
            if(!editing)return;
            Caption(roomName,$"{activeCell+1}번 · {Rooms[Current.role]}  ›");
            string action=tool==-1?"가구를 드래그":tool==-2?"회수할 가구 클릭":ItemName(tool)+" 설치";
            hint.text=$"{action}    ·    방 클릭 후 확장    ·    우클릭 이동 / 휠 확대    ·    Esc 해제";
        }
        void Expand(int dx,int dy){
            Choose(-1);
            int x=Current.x+dx,y=Current.y+dy;
            int i=plan.Find(x,y);
            if(i>=0){activeCell=i;focus=Origin(i);return;}
            activeCell=plan.cells.Count;
            plan.cells.Add(new RoomCell{x=x,y=y,role=(activeCell-1)%6});
            RebuildRooms();
        }
        void CancelMove(){
            if(moving!=null && placed.TryGetValue(moving,out var obj))
                obj.transform.position=Origin(source)+new Vector3(moving.x,moving.y);
            moving=null;
        }
        Vector3 SnapProp(int i,Furnishing item,Vector3 point){
            var obj=placed[item];
            var box=obj.GetComponent<SpriteRenderer>().sprite.bounds;
            float scale=obj.transform.localScale.x;
            Vector3 local=point-Origin(i);
            local.x=Mathf.Clamp(local.x,-4.22f-box.min.x*scale,(WallItem(item.kind)?4.22f:2.74f)-box.max.x*scale);
            local.y=WallItem(item.kind)?Mathf.Clamp(local.y,-1.55f-box.min.y*scale,1.58f-box.max.y*scale):Ground+.12f;
            if(Chandelier(item.kind))local.y=1.59f-box.max.y*scale;
            return new Vector3(local.x,local.y);
        }
        void Place(int i,int kind,Vector3 point){
            var item=new Furnishing{kind=kind};
            MakeProp(item,i);
            CommitMove(i,item,point);
        }
        void CommitMove(int i,Furnishing item,Vector3 point){
            var local=SnapProp(i,item,point);
            item.x=local.x;item.y=local.y;
            plan.cells[i].items.Add(item);
            var obj=placed[item].transform;
            obj.SetParent(shells[i].transform,false);obj.localPosition=local;
        }
        void DecorInput(Vector2 mouse,bool over){
            Vector3 point=view.ScreenToWorldPoint(mouse);point.z=0;
            int i=plan.Find(Mathf.RoundToInt(point.x/StepX),Mathf.RoundToInt(point.y/StepY));
            if(moving!=null){
                if(i>=0&&!over) placed[moving].transform.position=Origin(i)+SnapProp(i,moving,point+grab);
                if(Input.GetMouseButtonUp(0)){
                    if(i<0||over)CancelMove();
                    else{
                        plan.cells[source].items.Remove(moving);
                        CommitMove(i,moving,point+grab);
                        activeCell=i;moving=null;
                    }
                }
                return;
            }
            if(i<0||over||!Input.GetMouseButtonDown(0))return;
            activeCell=i;
            if(tool>=0){ Place(i,tool,point);Choose(-1);return; }
            var item=Current.items.FindLast(f=>{
                var b=placed[f].GetComponent<SpriteRenderer>().bounds;
                return Mathf.Abs(point.x-b.center.x)<b.extents.x && Mathf.Abs(point.y-b.center.y)<b.extents.y;
            });
            if(item==null)return;
            if(tool==-2){Current.items.Remove(item);Destroy(placed[item]);placed.Remove(item);}
            else {moving=item;source=i;grab=placed[item].transform.position-point;}
        }
    }
}
