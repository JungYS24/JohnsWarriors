using System;
using System.Collections.Generic;
using System.Linq;
using JohnsWarriors.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        [SerializeField] OutpostUI ui;
        readonly List<RaycastResult> hits=new();
        PointerEventData pointer;
        static void Visible(Component c,bool on) => Visible(c.gameObject,on);
        static void Visible(GameObject target,bool on)
        {
            if(target.activeSelf!=on) target.SetActive(on);
        }
        static void Write(Text t,string value)
        {
            Visible(t,!string.IsNullOrEmpty(value));
            if(t.text!=value) t.text=value;
        }
        static void Caption(Button b,string text)
        {
            var label=b.GetComponentInChildren<Text>(true);
            if(label.text!=text) label.text=text;
        }
        static void BindButtons(Button[] buttons,Action<int> run)
        {
            for(int i=0;i<buttons.Length;i++){
                int index=i;
                buttons[i].onClick.AddListener(()=>run(index));
            }
        }
        static void Highlight(Button[] buttons,int index,bool enabled=true)
        {
            for(int i=0;i<buttons.Length;i++){
                var b=buttons[i];
                b.interactable=enabled;
                var c=b.colors;
                var target=i==index?new Color(1.75f,1.42f,1.1f):Color.white;
                if(c.normalColor!=target){ c.normalColor=target; b.colors=c; }
            }
        }

        bool OverPanel(Vector2 position)
        {
            if(pointer==null) pointer=new PointerEventData(EventSystem.current);
            pointer.position=position;
            hits.Clear();
            ui.raycaster.Raycast(pointer,hits);
            return hits.Count!=0;
        }
        void Tab(int i)
        {
            if(tab==i) return;
            tab=i; confirm=-1;
            var page=ui.pages[i];
            page.StopMovement();
            page.content.anchoredPosition=Vector2.zero;
        }
        void Speed(int i)
        {
            if(i==0) game.pauses|=Pause.User;
            else {game.pauses &= ~Pause.User; clock.speed=i;}
        }
        bool HasSelection => selected>=0 && selected<game.team.Length && !game.left[selected];
        bool CanAssign => HasSelection && !game.Away(selected) && clock.Slot==1;
        bool CanEdit => !game.escortDone && game.escortDue==0 && !game.queued;
        bool CanForge => game.forgeDue==0 && game.economy.cash>=10 && game.economy.iron>=3;
        bool CanExpand => game.lodgeDue==0 && game.economy.beds<10 && game.economy.wood>=15 && game.economy.cash>=250;

        bool manageOpen,menuOpen,detailsOpen,showSigns;
        float noticeUntil;
        string message="";
        string notice {
            get=>message;
            set { message=value; noticeUntil=Time.unscaledTime+3; }
        }

        void ToggleManagement()
        {
            manageOpen=!manageOpen;
            menuOpen=false;
            confirm=-1;
        }

        void OverlayInput()
        {
            if(smoke) return;
            bool battle=game.InCombat || Playing;
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(menuOpen) menuOpen=false;
                else if(battle && detailsOpen) detailsOpen=false;
                else if(!battle && manageOpen) ToggleManagement();
                else if(!battle && HasSelection) selected=confirm=-1;
                else menuOpen=true;
            }
            if(Input.GetKeyDown(KeyCode.Tab)){
                if(battle){ detailsOpen=!detailsOpen; menuOpen=false; }
                else if(game.pending.Count==0) ToggleManagement();
            }
        }

        void CompactView(bool atBase,bool fighting)
        {
            Visible(ui.options,menuOpen && !smoke);
            Caption(ui.menu,menuOpen?"닫기":"메뉴");
            Visible(ui.drawer,atBase && manageOpen);
            Visible(ui.resources.transform.parent,atBase && manageOpen);
            Visible(ui.signs,atBase && menuOpen);
            Visible(ui.home,atBase && menuOpen);
            Visible(ui.mapHelp.transform.parent,atBase && menuOpen);
            Caption(ui.signs,showSigns?"시설 이름 끄기":"시설 이름 켜기");
            Caption(ui.manage,manageOpen?"닫기":"관리");
            Caption(ui.details,detailsOpen?"닫기":"전황");
            Visible(ui.arena.health.transform.parent,fighting && detailsOpen);
            Visible(ui.arena.log.transform.parent,fighting && detailsOpen);
        }

        void ConnectUI()
        {
            if(!ui) throw new InvalidOperationException("Tools/용병주식회사/Generate UI Hierarchy");
            ui.manage.onClick.AddListener(ToggleManagement);
            ui.details.onClick.AddListener(()=>{ detailsOpen=!detailsOpen; menuOpen=false; });
            ui.menu.onClick.AddListener(()=>{ menuOpen=!menuOpen; if(menuOpen) manageOpen=false; });
            ui.signs.onClick.AddListener(()=>showSigns=!showSigns);
            BindButtons(ui.tabs,Tab);
            BindButtons(ui.speeds,Speed);
            ui.resume.onClick.AddListener(()=>Speed(Mathf.Max(1,clock.speed)));
            ui.save.onClick.AddListener(()=>Store(true));
            ui.load.onClick.AddListener(()=>Store(false));
            ui.slot.onClick.AddListener(()=>{slot=slot%3+1;notice="";});
            ui.home.onClick.AddListener(ResetView);
            ui.locate.onClick.AddListener(()=>{
                if(!HasSelection || game.Away(selected)) return;
                manageOpen=false; magnification=2.5f; focus=crew[selected].position+Vector3.up*.8f;
            });
            ui.treatment.onClick.AddListener(()=>{
                if(CanAssign) game.team[selected].treatment=!game.team[selected].treatment;
            });
            ui.accept.onClick.AddListener(()=>{if(game.pending.Count>0) game.Decide(true);});
            ui.decline.onClick.AddListener(()=>{if(game.pending.Count>0) game.Decide(false);});
            var b=ui.camp;
            b.forge.onClick.AddListener(()=>game.Order(false));
            b.expand.onClick.AddListener(()=>game.Order(true));
            b.food.onClick.AddListener(()=>game.economy.Post("market:"+game.economy.ledger.Count,-15,20));
            b.medicine.onClick.AddListener(()=>game.economy.Post("market:"+game.economy.ledger.Count,-12,meds:1));
            BindButtons(b.roster,i=>selected=i);
            b.leave.onClick.AddListener(()=>{
                if(!CanAssign) return;
                if(confirm==selected){ game.Leave(selected); selected=confirm=-1; }
                else confirm=selected;
            });
            b.cancel.onClick.AddListener(()=>confirm=-1);
            var d=ui.dispatch;
            BindButtons(d.regions,i=>game.region=i);
            BindButtons(d.squad,i=>game.party[i]=!game.party[i]);
            BindButtons(d.policy,i=>game.policy=(Policy)i);
            d.next.onClick.AddListener(()=>game.NextContract());
            d.depart.onClick.AddListener(()=>game.queued=!game.queued);
            d.recall.onClick.AddListener(()=>game.recall=true);
            BindButtons(ui.arena.policy,i=>game.policy=(Policy)i);
            ui.arena.recall.onClick.AddListener(()=>game.recall=true);
            var r=ui.records;
            r.import.onClick.AddListener(ImportOld);
            r.ledger.onClick.AddListener(()=>showLedger=!showLedger);
            BindButtons(r.pay,i=>notice=game.Pay(i)?"지급 완료":"잔액 부족");
            ConnectDemo();
            ConnectCompany();
        }

        void RefreshUI()
        {
            bool fighting=game.InCombat || Playing;
            bool decision=!fighting && game.pending.Count>0;
            bool atBase=!smoke && !fighting && !decision;
            CompactView(atBase,fighting);
            UpdatePalette(atBase);
            ui.manage.interactable=ui.menu.interactable=!editing;
            foreach(var speedButton in ui.speeds)speedButton.interactable=!editing;
            Visible(ui.headquarters,atBase);
            Visible(ui.battle,!smoke && fighting);
            Visible(ui.decision,!smoke && decision);
            Visible(ui.pause,!smoke && (game.pauses & Pause.User)!=0);
            int speed=(game.pauses & ~Pause.Combat)==Pause.None?clock.speed:0;
            Write(ui.time,$"{clock.Day}일   S{clock.Slot}   {clock.elapsed:00}초");
            Highlight(ui.speeds,speed);
            ui.save.interactable=ui.load.interactable=!Playing;
            Write(ui.selected,"Tab  관리 / 전황     ·     Esc  닫기");
            Visible(ui.slot,!smoke);
            Caption(ui.slot,$"슬롯 {slot}");
            Visible(ui.notice.transform.parent,!smoke && notice.Length>0 && Time.unscaledTime<noticeUntil);
            ui.notice.text=notice;
            if(smoke) return;
            if(fighting){ BattlePanel(); return; }
            if(decision){
                var d=game.pending[0];
                Write(ui.prompt,d.code+"   "+d.prompt);
                ui.accept.interactable=d.code!="E01" || game.economy.cash>=15;
                Caption(ui.accept,d.accept); Caption(ui.decline,d.decline);
                return;
            }
            var e=game.economy;
            Write(ui.resources,$"실링 {e.cash}   채무 {e.debt}   식량 {e.rations/4f:0.##}   약품 {e.medicine}");
            Visible(ui.selection,HasSelection);
            if(HasSelection){
                var m=game.team[selected];
                Write(ui.summary,$"#{selected+1} {m.DisplayName}   {Jobs[(int)m.job]}   {TaskName(selected)}   경험 {m.xp}\nHP {m.hp}/{m.maxHp}   REN {m.ren}/{m.maxRen}   피로 {m.fatigue}   허기 {m.hunger}");
                Visible(ui.treatment,CanAssign && m.hp<m.maxHp);
                Caption(ui.treatment,m.treatment?"치료 취소":"치료 예약");
            }
            HouseLabels();
            if(!manageOpen) return;
            Highlight(ui.tabs,tab);
            for(int i=0;i<ui.pages.Length;i++) Visible(ui.pages[i],i==tab);
            switch(tab){
                case 0: CampPanel(); break;
                case 1: DispatchPanel(); break;
                case 2: RecordsPanel(); break;
                case 3: DemoPanel(); break;
                case 4: CompanyPanel(); break;
            }
        }
        void CampPanel()
        {
            var b=ui.camp;
            var e=game.economy;
            Write(b.stock,$"철괴 {e.iron}   목재 {e.wood}   침상 {e.beds}   검 {e.swords}");
            b.forge.interactable=CanForge; b.expand.interactable=CanExpand;
            Caption(b.forge,game.forgeDue>0?"주조 중":"검 주조 · 철괴 3 / 실링 10");
            Caption(b.expand,e.beds==10?"증축 완료":game.lodgeDue>0?"공사 중":"숙소 증축 · 목재 15 / 실링 250");
            b.food.interactable=e.cash>=15; b.medicine.interactable=e.cash>=12;
            Write(b.reputation,game.dispatchFailed?"출발 실패 · 인원과 재고를 확인하세요":$"라쿨러스 평판 {game.relations.reputation}   원정 식량 {game.supplies/4f}");
            string affinity=HasSelection?"호감도 ":"";
            for(int i=0;i<b.roster.Length;i++){
                if(HasSelection && i<game.team.Length) affinity+=i==selected?"  -":$"  {game.relations.affinity[selected*game.team.Length+i]}";
                bool show=i<game.team.Length && !game.left[i];
                Visible(b.roster[i],show);
                if(!show) continue;
                var m=game.team[i];
                string task=game.Away(i)?"파견 중":TaskName(i);
                if(m.partner>=0) task+=" #"+(m.partner+1);
                Caption(b.roster[i],$"#{i+1} {m.DisplayName}  {task}  신뢰 {game.relations.trust[i]}");
            }
            Write(b.affinity,affinity);
            Write(b.returned,$"반환 장비 {game.returnedKits}세트 · 거래 {e.ledger.Count}건");
            Visible(b.leave,CanAssign);
            Visible(b.cancel,CanAssign && confirm>=0);
            Caption(b.leave,confirm==selected?"퇴사 확정 · 임금 정산 및 장비 반환":"선택한 용병 퇴사");
        }

        void DispatchPanel()
        {
            var d=ui.dispatch;
            Highlight(d.regions,game.region,CanEdit);
            Write(d.board,game.escortDue>0 || game.escortDone ? $"계약 번호 {game.accepted}" : game.Board);
            Write(d.terms,$"{Contracts[game.region]} · {game.Duration/4}일 · 2~3명\n선불 {game.AdvancePay} / 완료 {game.Balance} / 평판 {game.standing[game.region]}");
            for(int i=0;i<d.squad.Length;i++){
                bool show=i<game.team.Length && !game.left[i];
                var btn=d.squad[i];
                Visible(btn,show);
                if(!show) continue;
                var m=game.team[i];
                btn.interactable=CanEdit;
                Caption(btn,$"{(game.party[i]?"편성":"대기")}   {m.DisplayName} {Jobs[(int)m.job]} HP{m.hp} 피로{m.fatigue}");
            }
            Visible(d.next,game.escortDone);
            Write(d.problem,game.escortDue==0 && !game.escortDone?game.DepartureProblem():"");
            var squad=game.Squad;
            Write(d.cost,$"필요 식량 {game.Duration*squad.Length/4+2}식 · 의약품 1 · 통행료 {game.Toll}");
            string bonus=game.Gambling?"도박꾼 동행 · 성공 시 완수금 0~3배":"";
            foreach(int i in squad)
                if(i<game.Friend(i) && game.party[game.Friend(i)]) bonus+=$"\n오랜 벗  #{i+1} · #{game.Friend(i)+1} 피해 +2";
            Write(d.bonuses,bonus.Trim());
            Highlight(d.policy,(int)game.policy,!game.escortDone);
            d.depart.interactable=game.queued || (CanEdit && squad.Length>=2 && squad.Length<=3);
            Caption(d.depart,game.queued?"취소":"다음 날 출발");
            d.recall.interactable=game.escortDue>0 && !game.recall;
            Write(d.status,game.dispatchFailed?"출발 실패":$"{Results[(int)game.result]}   라운드 {game.rounds}");
            Write(d.log,string.Join("\n",game.battle));
        }

        void RecordsPanel()
        {
            var r=ui.records;
            var e=game.economy;
            string rows="";
            if(showLedger) for(int j=e.ledger.Count-1;j>=Mathf.Max(0,e.ledger.Count-5);j--){
                var fields=e.ledger[j].Split('|');
                if(fields.Length==2) rows+=$"#{j+1} "+fields[1].Replace("silver","실링").Replace("debt","채무").Replace("food","배급점").Replace("med","약품").Replace("iron","철괴").Replace("wood","목재").Replace("swords","검").Replace("beds","침상")+"\n";
            }
            Write(r.transactions,rows.TrimEnd());
            for(int i=0;i<r.pay.Length;i++){
                bool due=i<game.team.Length && game.arrears[i]>0;
                Visible(r.pay[i],due);
                if(due) Caption(r.pay[i],$"체불 지급 #{i+1} 미지급 {game.arrears[i]}");
            }
            Write(r.history,string.Join("\n",game.history.AsEnumerable().Reverse()));
        }
    }
}
