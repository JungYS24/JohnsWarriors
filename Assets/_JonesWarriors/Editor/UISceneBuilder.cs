using System;
using System.Linq;
using JohnsWarriors.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class UISceneBuilder
{
    const string ScenePath="Assets/_JonesWarriors/Scenes/Outpost.unity";
    const string Menu="Tools/용병주식회사/Generate UI Hierarchy";
    static Font font;
    static readonly Color Dark=new(.105f,.076f,.105f,.96f), Oak=new(.30f,.19f,.16f), Paper=new(1,.92f,.77f);
    static readonly Vector2 TL=new(0,1), TR=Vector2.one, Mid=Vector2.one*.5f;
    static readonly string[] Regions={"라쿨러스","아르칸달","헤이븐"}, Policies={"안전","균형","성과"};

    [MenuItem(Menu)]
    public static void Generate()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Play를 먼저 종료하세요.");
        var scene=SceneManager.GetActiveScene();
        var host=Find<Outpost>(scene);
        if(!host) throw new InvalidOperationException("Outpost 씬을 열어 주세요.");
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Generate UI Hierarchy");
        try {
            var ui=Ensure(host);
            Selection.activeGameObject=ui.gameObject;
            Debug.Log("JW UI ready · 기존 디자인 유지 · 저장은 Ctrl+S");
        } catch { Undo.RevertAllDownToGroup(group); throw; }
        Undo.CollapseUndoOperations(group);
    }

    static T Find<T>(Scene scene) where T:Component =>
        scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).SingleOrDefault();

    public static OutpostUI Ensure(Outpost host)
    {
        var scene=host.gameObject.scene;
        var ui=Find<OutpostUI>(scene);
        var events=Find<EventSystem>(scene);
        if(!events){
            var go=new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(go,scene);
            Undo.RegisterCreatedObjectUndo(go,"EventSystem");
        } else if(!events.GetComponent<BaseInputModule>()) Undo.AddComponent<StandaloneInputModule>(events.gameObject);
        font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(!ui){
            if(scene.GetRootGameObjects().Any(o=>o.name=="UI_Root")) throw new InvalidOperationException("UI_Root 이름 충돌");
            var root=new GameObject("UI_Root",typeof(RectTransform),typeof(OutpostUI));
            SceneManager.MoveGameObjectToScene(root,scene);
            Undo.RegisterCreatedObjectUndo(root,"UI_Root");
            ui=root.GetComponent<OutpostUI>();
            var main=Node(root.transform,"Canvas_Main");
            ui.canvas=main.gameObject.AddComponent<Canvas>();
            ui.canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=main.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1024,720);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            ui.raycaster=main.gameObject.AddComponent<GraphicRaycaster>();
            Layout(ui,main);
            if(!Application.isBatchMode) ui.ResolveFonts();
            EditorUtility.SetDirty(ui);
        }
        if(!ui.manage) Compact(ui);
        if(ui.speech==null || ui.speech.Length==0){
            var layer=Fill(ui.headquarters.transform,"자율 대화");
            layer.SetAsFirstSibling();
            ui.speech=new Text[3];
            ui.tails=new RectTransform[3];
            var paper=new Color(1,.953f,.829f,.98f);
            var bottom=new Vector2(.5f,0);
            for(int i=0;i<3;i++){
                var card=At(layer,"말풍선 "+(i+1),Vector2.zero,190+i*230,174,190,32);
                card.pivot=bottom;
                var image=Paint(card,paper,false);
                image.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                image.type=Image.Type.Sliced;
                var shadow=card.gameObject.AddComponent<Shadow>();
                shadow.effectDistance=new Vector2(0,-2);
                var tail=ui.tails[i]=At(card,"꼬리",bottom,0,1,10,10);
                tail.pivot=Mid;
                tail.localRotation=Quaternion.Euler(0,0,45);
                Paint(tail,paper,false);
                var label=ui.speech[i]=Label(Fill(card,"대사",3),"첫 파견 기억나?");
                label.color=Dark;
                label.resizeTextForBestFit=true;
                label.resizeTextMinSize=12; label.resizeTextMaxSize=15;
                card.gameObject.SetActive(false);
            }
            EditorUtility.SetDirty(ui);
        }
        var so=new SerializedObject(host);
        so.FindProperty("ui").objectReferenceValue=ui;
        so.ApplyModifiedProperties();
        Validate(host,ui);
        return ui;
    }

    static RectTransform Node(Transform parent,string name)
    {
        var rt=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        rt.gameObject.layer=5;
        rt.SetParent(parent,false);
        return rt;
    }
    static RectTransform Fill(Transform p,string name,int inset=0)
    {
        var r=Node(p,name);
        r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one;
        r.offsetMin=Vector2.one*inset; r.offsetMax=-r.offsetMin;
        return r;
    }
    static RectTransform At(Transform p,string name,Vector2 anchor,float x,float y,float w,float h)
    {
        var r=Node(p,name);
        r.anchorMin=r.anchorMax=r.pivot=anchor;
        r.anchoredPosition=new Vector2(x,y);
        r.sizeDelta=new Vector2(w,h);
        return r;
    }
    static Image Paint(RectTransform r,Color color,bool block=true)
    {
        var img=r.gameObject.AddComponent<Image>();
        img.color=color; img.raycastTarget=block;
        return img;
    }
    static Text Label(RectTransform r,string value,bool center=true,int size=15)
    {
        var t=r.gameObject.AddComponent<Text>();
        t.font=font; t.text=value; t.fontSize=size; t.color=Paper; t.raycastTarget=false;
        t.supportRichText=false;
        t.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        return t;
    }
    static Text Badge(RectTransform r,string value,bool block=true)
    {
        Paint(r,Dark,block);
        return Label(Fill(r,"Text",2),value);
    }
    static Button ButtonAt(RectTransform r,string title)
    {
        var img=Paint(r,Oak);
        var b=r.gameObject.AddComponent<Button>();
        b.targetGraphic=img;
        var colors=b.colors;
        colors.highlightedColor=new Color(1.4f,1.4f,1.3f);
        colors.pressedColor=new Color(.7f,.7f,.7f);
        b.colors=colors;
        b.navigation=new Navigation{mode=Navigation.Mode.None};
        var label=Label(Fill(r,"Caption",3),title);
        label.resizeTextForBestFit=true; label.resizeTextMinSize=11; label.resizeTextMaxSize=15;
        return b;
    }
    static RectTransform Item(Transform p,string name,int h)
    {
        var r=Node(p,name);
        r.gameObject.AddComponent<LayoutElement>().minHeight=h;
        return r;
    }
    static Text Line(Transform p,string name,string sample,int h=26) =>
        Label(Item(p,name,h),sample,false);
    static Button Btn(Transform p,string name,string title,int h=34) => ButtonAt(Item(p,name,h),title);
    static Button[] Row(RectTransform r,params string[] labels)
    {
        var layout=r.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing=3; layout.childControlWidth=layout.childControlHeight=true;
        return labels.Select((s,i)=>ButtonAt(Node(r,$"{i+1:00} {s}"),s)).ToArray();
    }
    static Button[] Slots(Transform p,string name,int count,int height,int visible)
    {
        var list=new Button[count];
        for(int i=0;i<count;i++){
            list[i]=Btn(p,$"{name} {i+1:00}",$"{name} {i+1:00}",height);
            list[i].gameObject.SetActive(i<visible);
        }
        return list;
    }
    static RectTransform Page(OutpostUI u,RectTransform p,int i,string name)
    {
        var area=Fill(p,name);
        area.offsetMin=new Vector2(8,9); area.offsetMax=new Vector2(-8,-51);
        Paint(area,Color.clear);
        var scroll=u.pages[i]=area.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal=false; scroll.scrollSensitivity=28;
        scroll.movementType=ScrollRect.MovementType.Clamped;
        var viewport=scroll.viewport=Fill(area,"Viewport");
        viewport.gameObject.AddComponent<RectMask2D>();
        var list=scroll.content=Node(viewport,"Content");
        list.anchorMin=list.pivot=TL; list.anchorMax=TR;
        list.sizeDelta=Vector2.zero;
        var layout=list.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing=5; layout.childControlWidth=layout.childControlHeight=true;
        layout.childForceExpandHeight=false;
        list.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        return list;
    }
    static void Layout(OutpostUI u,RectTransform main)
    {
        var hud=Fill(main,"HUD · 거점");
        u.headquarters=hud.gameObject;
        var rooms=Fill(hud,"시설 표지");
        u.rooms=new Text[6];
        string[] names={"1F  식당·주점","2F  훈련장","3F  숙소","3F  서재·대화","2F  의무실","1F  접수 로비"};
        for(int i=0;i<6;i++)
            u.rooms[i]=Badge(At(rooms,names[i],TL,i<3?115:490,-425+Math.Min(i,5-i)*120,114,25),names[i],false);
        u.resources=Badge(At(hud,"재화",TL,12,-64,440,28),"실링 700    채무 0    식량 35    약품 8");
        var info=At(hud,"선택 용병",TL,12,-96,452,80);
        u.selection=info.gameObject;
        u.summary=Badge(At(info,"능력치",TL,0,0,452,46),"용병 정보 · 체력 · 피로 · 허기");
        u.treatment=ButtonAt(At(info,"치료",TL,0,-50,150,30),"치료 예약");
        u.locate=ButtonAt(At(info,"추적",TL,154,-50,298,30),"용병 위치 보기");
        u.selection.SetActive(false);
        u.mapHelp=Badge(At(hud,"카메라 안내",Vector2.zero,12,6,425,29),"이동 WASD · 우클릭 드래그    확대 휠 100%");
        u.home=ButtonAt(At(hud,"시점 초기화",Vector2.zero,443,6,140,29),"전체 보기  Home");
        var side=At(hud,"관리 패널",TR,-6,-68,298,0);
        side.anchorMin=Vector2.right; side.sizeDelta=new Vector2(298,-76);
        Paint(side,Dark);
        u.tabs=Row(At(side,"탭",TL,8,-8,282,36),"거점","파견","기록","데모","운영");
        u.pages=new ScrollRect[5];
        Camp(Page(u,side,0,"01 거점 · 시설과 용병"),u.camp);
        Dispatch(Page(u,side,1,"02 파견 · 의뢰 게시판"),u.dispatch);
        Records(Page(u,side,2,"03 기록 · 급여"),u.records);
        Demo(Page(u,side,3,"04 데모 · 정산"),u.demo);
        Company(Page(u,side,4,"05 운영 · 채용과 거래"),u.company);
        for(int i=1;i<5;i++) u.pages[i].gameObject.SetActive(false);

        var fight=Fill(main,"Battle · 전투");
        u.battle=fight.gameObject;
        var orders=At(fight,"전투 지휘",new Vector2(.5f,1),0,-102,420,118);
        Paint(orders,Dark);
        u.arena.round=Label(At(orders,"라운드",TL,8,-4,404,30),"파견 지역 / 계약 · 라운드");
        u.arena.policy=Row(At(orders,"작전 방침",TL,8,-38,404,34),Policies);
        u.arena.recall=ButtonAt(At(orders,"철수",TL,8,-77,404,34),"다음 라운드에 철수");
        u.arena.health=Badge(At(fight,"전투 체력",Vector2.zero,12,10,285,114),"아군과 적 체력");
        u.arena.log=Badge(At(fight,"전투 기록",Vector2.right,-12,10,310,145),"전투 개시");
        u.arena.log.resizeTextForBestFit=true; u.arena.log.resizeTextMinSize=11; u.arena.log.resizeTextMaxSize=15;
        u.battle.SetActive(false);

        var popups=Fill(main,"Popups · 사건");
        var box=At(popups,"사건 선택창",Mid,0,0,456,196);
        Paint(box,Dark);
        u.decision=box.gameObject;
        u.prompt=Label(At(box,"사건 설명",TL,12,-8,432,80),"사건 설명");
        u.accept=ButtonAt(At(box,"수락",TL,12,-94,432,40),"수락");
        u.decline=ButtonAt(At(box,"거절",TL,12,-142,432,40),"거절");
        u.decision.SetActive(false);

        var system=Fill(main,"System · 시간과 저장");
        var bar=At(system,"상단 HUD",TL,12,-10,766,48);
        Paint(bar,Dark);
        u.time=Label(At(bar,"시계",TL,6,0,182,48),"제 1일   S1   00초   |   1x");
        u.speeds=Row(At(bar,"시간 제어",TL,191,-6,245,36),"일시정지","1x","2x","3x");
        u.save=ButtonAt(At(bar,"저장",TL,442,-6,95,36),"저장");
        u.load=ButtonAt(At(bar,"불러오기",TL,542,-6,106,36),"불러오기");
        u.selected=Label(At(bar,"선택 표시",TL,652,0,110,48),"용병 선택");
        u.slot=ButtonAt(At(system,"저장 슬롯",TL,458,-64,92,28),"슬롯 1");
        u.notice=Badge(At(system,"알림",TL,12,-180,360,32),"저장 완료");
        u.notice.transform.parent.gameObject.SetActive(false);
        var paused=At(system,"일시정지 창",TR,-8,-10,228,48);
        u.pause=paused.gameObject;
        Paint(paused,Dark);
        Label(At(paused,"상태",TL,4,0,108,48),"일시정지");
        u.resume=ButtonAt(At(paused,"재개",TL,112,-6,110,36),"계속하기");
        u.pause.SetActive(false);
    }
    // Migrate existing controls in place so scene references and Inspector edits survive.
    static void Compact(OutpostUI u)
    {
        var tl=TL;
        var top=new Vector2(.5f,1);
        var bottom=new Vector2(.5f,0);
        var hud=u.headquarters.transform;
        var fight=u.battle.transform;
        var bar=u.time.transform.parent;
        var system=bar.parent;
        var side=u.pages[0].transform.parent;
        var orders=u.arena.recall.transform.parent;
        static void Place(Transform item,Vector2 anchor,float x,float y,float w,float h){
            var r=(RectTransform)item;
            r.anchorMin=r.anchorMax=r.pivot=anchor;
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x,y);
        }
        var ink=new Color(.105f,.078f,.115f,.91f);
        var copper=new Color(.46f,.255f,.17f,.98f);
        var gold=new Color(1,.81f,.49f);
        var tile=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        void Card(Transform node,Color color){
            var image=node.GetComponent<Image>();
            image.color=color;
            if(tile){image.sprite=tile; image.type=Image.Type.Sliced;}
        }
        void Style(Button b,string title,Color color){
            Card(b.transform,color);
            var t=b.GetComponentInChildren<Text>(true);
            t.text=title;
            t.fontStyle=FontStyle.Bold;
        }
        Place(bar,tl,14,-12,311,38);
        Card(bar,ink);
        Place(u.time.transform,tl,6,0,134,38);
        u.time.text="1일   S1   00초";
        u.time.color=gold;
        u.time.fontStyle=FontStyle.Bold;
        Place(u.speeds[0].transform.parent,tl,144,-4,163,30);
        for(int i=0;i<4;i++) Style(u.speeds[i],i==0?"II":i+"x",new Color(.37f,.28f,.23f,.82f));
        // The resume control replaces pause in the same footprint.
        Place(u.pause.transform,tl,158,-16,39,30);
        u.pause.transform.GetChild(0).gameObject.SetActive(false);
        Place(u.resume.transform,tl,0,0,39,30);
        Style(u.resume,"재개",copper);
        u.manage=ButtonAt(At(hud,"관리 열기",TR,-96,-12,83,38),"관리");
        Style(u.manage,"관리",copper);
        u.menu=ButtonAt(At(system,"메뉴 열기",TR,-14,-12,76,38),"메뉴");
        Style(u.menu,"메뉴",ink);
        u.drawer=side.gameObject;
        var drawer=(RectTransform)side;
        drawer.anchoredPosition=new Vector2(-14,-57);
        drawer.sizeDelta=new Vector2(298,-71);
        Card(side,new Color(.095f,.069f,.098f,.96f));
        Place(u.resources.transform.parent,tl,14,-57,408,32);
        Card(u.resources.transform.parent,ink);
        Place(u.selection.transform,tl,14,-96,452,80);
        Card(u.summary.transform.parent,ink);
        u.resources.transform.parent.gameObject.SetActive(false);
        u.drawer.SetActive(false);

        var menu=At(system,"메뉴 · 저장과 조작",TR,-14,-57,310,85);
        u.options=menu.gameObject;
        Paint(menu,ink);
        Card(menu,ink);
        u.slot.transform.SetParent(menu,false);
        u.save.transform.SetParent(menu,false);
        u.load.transform.SetParent(menu,false);
        u.selected.transform.SetParent(menu,false);
        Place(u.slot.transform,tl,8,-8,93,33);
        Place(u.save.transform,tl,107,-8,88,33);
        Place(u.load.transform,tl,201,-8,101,33);
        Place(u.selected.transform,tl,8,-45,294,31);
        u.selected.color=gold;
        u.options.SetActive(false);
        Place(u.home.transform,TR,-14,-148,149,34);
        u.home.GetComponentInChildren<Text>(true).text="시점 초기화   Home";
        u.signs=ButtonAt(At(hud,"시설 표지 전환",TR,-169,-148,155,34),"시설 이름 켜기");
        Place(u.mapHelp.transform.parent,TR,-14,-188,310,34);
        u.mapHelp.fontSize=13;
        u.home.gameObject.SetActive(false);
        u.signs.gameObject.SetActive(false);
        u.mapHelp.transform.parent.gameObject.SetActive(false);
        foreach(var room in u.rooms) room.transform.parent.gameObject.SetActive(false);
        Place(u.notice.transform.parent,top,0,-60,350,32);

        u.details=ButtonAt(At(fight,"전황 열기",TR,-96,-12,83,38),"전황");
        Style(u.details,"전황",copper);
        u.arena.round.transform.SetParent(fight,false);
        Place(u.arena.round.transform,top,0,-12,348,38);
        u.arena.round.fontSize=14;
        u.arena.round.color=gold;
        var plate=At(fight,"계약",top,0,-12,348,38);
        Paint(plate,ink,false);
        Card(plate,ink);
        u.arena.round.transform.SetParent(plate,false);
        Place(u.arena.round.transform,tl,0,0,348,38);
        Place(orders,bottom,0,12,403,42);
        Card(orders,ink);
        Place(u.arena.policy[0].transform.parent,tl,5,-5,219,32);
        Place(u.arena.recall.transform,tl,230,-5,168,32);
        Place(u.arena.health.transform.parent,Vector2.zero,14,65,288,108);
        Place(u.arena.log.transform.parent,Vector2.right,-14,65,318,138);
        Card(u.arena.health.transform.parent,ink);
        Card(u.arena.log.transform.parent,ink);
        u.arena.health.transform.parent.gameObject.SetActive(false);
        u.arena.log.transform.parent.gameObject.SetActive(false);
        EditorUtility.SetDirty(u);
    }

    static void Camp(Transform p,OutpostUI.BaseView b)
    {
        b.stock=Line(p,"재고","철괴 3   목재 15   침상 5   검 0");
        b.forge=Btn(p,"주조","검 주조 · 철괴 3 / 실링 10");
        b.expand=Btn(p,"증축","숙소 증축 · 목재 15 / 실링 250");
        b.food=Btn(p,"식량","식량 5식 구매 · 실링 15");
        b.medicine=Btn(p,"약품","의약품 1개 구매 · 실링 12");
        b.reputation=Line(p,"평판","라쿨러스 평판 0   원정 식량 0");
        b.roster=Slots(p,"용병",10,35,5);
        b.affinity=Line(p,"호감도","호감도");
        b.returned=Line(p,"거래","반환 장비 0세트 · 거래 0건");
        b.leave=Btn(p,"퇴사 확인","선택한 용병 퇴사");
        b.cancel=Btn(p,"퇴사 취소","취소");
        b.affinity.gameObject.SetActive(false); b.leave.gameObject.SetActive(false); b.cancel.gameObject.SetActive(false);
    }
    static void Dispatch(Transform p,OutpostUI.DispatchView d)
    {
        d.regions=Row(Item(p,"지역",34),Regions);
        d.board=Line(p,"게시판","오늘의 의뢰");
        d.terms=Line(p,"계약 조건","호송 기간 · 인원 · 보상");
        d.squad=Slots(p,"편성",10,38,5);
        d.next=Btn(p,"다음 의뢰","다음 의뢰 준비");
        d.problem=Line(p,"출발 제한","출발 조건");
        d.cost=Line(p,"파견 비용","필요 식량 · 약품 · 통행료");
        d.bonuses=Line(p,"동행 효과","오랜 벗 · 도박꾼");
        d.policy=Row(Item(p,"작전 방침",34),Policies);
        d.depart=Btn(p,"예약","다음 날 출발");
        d.recall=Btn(p,"철수","일과 종료 후 철수");
        d.status=Line(p,"결과","진행 대기");
        d.log=Line(p,"전투 내역","전투 기록");
    }
    static void Records(Transform p,OutpostUI.RecordsView r)
    {
        r.import=Btn(p,"기록 이전","이전 버전 기록 불러오기");
        r.ledger=Btn(p,"거래 보기","최근 거래 내역");
        r.transactions=Line(p,"거래 내역","거래 내역");
        r.pay=Slots(p,"체불 지급",10,34,0);
        r.history=Line(p,"누적 기록","운영 기록");
    }
    static void Demo(Transform p,OutpostUI.DemoView d)
    {
        Line(p,"제목","용병회사 운영 실습");
        d.goal=Line(p,"목표","01   계약 선택과 파견 준비");
        d.regions=Row(Item(p,"지역",34),Regions);
        d.quote=Line(p,"견적","기간 · 원가 · 예상 이익");
        d.edit=Btn(p,"편성","편성 및 작전 방침 변경");
        d.issue=Line(p,"제한","출발 조건");
        d.depart=Btn(p,"출발","다음 날 출발 예약");
        d.queued=Line(p,"예약 정보","출발 예정");
        d.cancel=Btn(p,"취소","예약 취소");
        d.active=Line(p,"현황","귀환까지 남은 시간");
        d.details=Btn(p,"상세","파견 현황과 철수");
        d.report=Line(p,"정산","최근 정산");
        d.margin=Line(p,"기여이익","기여이익");
        d.forge=Btn(p,"주조","검 주조 · 철괴 3 + 10실링");
        d.expand=Btn(p,"증축","숙소 확장 · 목재 15 + 250실링");
        d.production=Line(p,"제작 현황","제작 현황");
        d.next=Btn(p,"다음 의뢰","다른 의뢰 준비");
        d.skip=Btn(p,"진행","다음 결정 또는 하루 마감까지 진행");
        Line(p,"안내","사건과 전투에서 멈춥니다. 배속 버튼으로 실시간 진행을 재개할 수 있습니다.");
    }
    static void Company(Transform p,OutpostUI.CompanyView v)
    {
        v.headline=Line(p,"회사 현황","주인공 레일라 · 용병 현황");
        v.warning=Line(p,"경고","주급과 식량 경고");
        v.people=Slots(p,"용병 상세",10,34,5);
        v.profile=Line(p,"선택한 용병","능력치 · 특성 · 경력");
        v.condition=Line(p,"감염 정보","감염 상태");
        v.purify=Btn(p,"정화","정화");
        v.hiring=Line(p,"채용 기준","S1 채용");
        v.candidates=Slots(p,"채용 후보",3,112,3);
        v.stock=Line(p,"보유 자원","철괴 · 목재 · 장비");
        v.goods=Row(Item(p,"거래 품목",34),"식량","약품","철괴","목재");
        var trade=Row(Item(p,"거래",34),"매입","매각");
        v.buy=trade[0]; v.sell=trade[1];
        Line(p,"모의 운영","별도 모의 회사 · 현재 저장에 영향 없음");
        v.scenarios=Row(Item(p,"시나리오",42),"5인 유지","3일 확장","무대응","22일 확장");
        v.explanation=Line(p,"시나리오 안내","기본 5명으로 세 지역 순환");
        v.simulate=Btn(p,"검사","30일 자동 운영 검사");
        v.results=Line(p,"결과","운영 결과");
    }

    static void Validate(Outpost host,OutpostUI ui)
    {
        var so=new SerializedObject(ui);
        var prop=so.GetIterator();
        while(prop.NextVisible(true)){
            if(prop.propertyType==SerializedPropertyType.ObjectReference && !prop.objectReferenceValue)
                throw new InvalidOperationException("UI 연결 누락 "+prop.propertyPath);
        }
        if(new SerializedObject(host).FindProperty("ui").objectReferenceValue!=ui ||
           !Find<EventSystem>(host.gameObject.scene).GetComponent<StandaloneInputModule>() ||
           ui.pages.Length!=5 || ui.camp.roster.Length!=10 || ui.company.candidates.Length!=3 ||
           ui.GetComponentsInChildren<Button>(true).Any(b=>!b.GetComponentInChildren<Text>(true)))
            throw new InvalidOperationException("Invalid UI hierarchy");
    }

    // Test a copy first, then save only the UI addition to the original scene.
    public static void Install()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Use the Generate UI Hierarchy menu in the editor.");
        string copy=AssetDatabase.GenerateUniqueAssetPath("Assets/JW_UI_Check.unity");
        if(!AssetDatabase.CopyAsset(ScenePath,copy)) throw new InvalidOperationException(copy);
        try {
            foreach(var path in new[]{copy,ScenePath}){
                var scene=EditorSceneManager.OpenScene(path);
                var host=Find<Outpost>(scene);
                int roots=scene.rootCount;
                var ui=Ensure(host);
                int count=scene.rootCount;
                if(Ensure(host)!=ui || count!=scene.rootCount || host.crew.Length!=10 || !host.view || !host.scenery)
                    throw new InvalidOperationException("UI build changed scene references");
                if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(path);
                scene=EditorSceneManager.OpenScene(path);
                ui=Find<OutpostUI>(scene);
                Validate(Find<Outpost>(scene),ui);
                if(ui.battle.activeSelf || ui.decision.activeSelf || ui.pause.activeSelf ||
                   ui.pages.Skip(1).Any(x=>x.gameObject.activeSelf)) throw new InvalidOperationException("Popup defaults");
                var f=ui.time.font;
                f.RequestCharactersInTexture("전투",15);
                Canvas.ForceUpdateCanvases();
                if(!f.HasCharacter('전') || !f.material || !f.material.mainTexture || ui.time.preferredWidth<=0)
                    throw new InvalidOperationException("Korean text failed to load");
                Debug.Log($"JW UI PASS {path} roots={roots}->{count} buttons={ui.GetComponentsInChildren<Button>(true).Length} Korean={ui.time.font.HasCharacter('전')}");
            }
        } finally {
            if(SceneManager.GetActiveScene().path==copy) EditorSceneManager.OpenScene(ScenePath);
            AssetDatabase.DeleteAsset(copy);
        }
    }
}
