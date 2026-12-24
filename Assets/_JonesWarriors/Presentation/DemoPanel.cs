using UnityEngine;
using JohnsWarriors.Domain;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        bool stopAfterBattle;

        void Skip()
        {
            game.AdvanceToDecision(slotSeconds);
            stopAfterBattle=game.InCombat;
        }

        void ConnectDemo()
        {
            var d=ui.demo;
            BindButtons(d.regions,i=>game.region=i);
            d.edit.onClick.AddListener(()=>Tab(1));
            d.depart.onClick.AddListener(()=>{game.queued=true; game.pauses|=Pause.User;});
            d.cancel.onClick.AddListener(()=>game.queued=false);
            d.details.onClick.AddListener(()=>Tab(1));
            d.forge.onClick.AddListener(()=>game.Order(false));
            d.expand.onClick.AddListener(()=>game.Order(true));
            d.next.onClick.AddListener(()=>game.NextContract());
            d.skip.onClick.AddListener(Skip);
        }
        void DemoPanel()
        {
            var d=ui.demo;
            var last=game.report;
            bool active=game.escortDue>0, won=game.firstWinTick>0;
            Write(d.goal,game.reinvested?"목표 달성  ·  첫 재투자 완료":won?"03   수익으로 장비 또는 시설 제작":
                active?"02   임무 수행과 귀환":"01   계약 선택과 파견 준비");
            Visible(d.regions[0].transform.parent,CanEdit);
            Visible(d.edit,CanEdit); Visible(d.depart,CanEdit);
            string estimate="",problem="";
            if(CanEdit){
                Highlight(d.regions,game.region);
                var q=game.Estimate(game.Duration/4,Outcome.Won);
                estimate=$"{Contracts[game.region]}  ·  {q.days}일  ·  {q.people}명\n예상 보상 {q.Earned}   직접원가 {q.Cost}\n예상 기여이익 {q.Margin}실링\n식량 {q.Meals+2}식 / 약품 1 / 통행료 {q.toll}";
                problem=game.DepartureProblem();
                d.depart.interactable=problem=="";
            }
            Write(d.quote,estimate); Write(d.issue,problem);
            Write(d.queued,game.queued?$"{Contracts[game.region]} · 다음 날 출발 예정":"");
            Visible(d.cancel,game.queued);
            Write(d.active,active?$"{Contracts[game.region]} · {Results[(int)game.result]}\n귀환까지 최대 {game.escortDue-clock.completed}슬롯":"");
            Visible(d.details,active);
            bool report=last!=null && last.days>0;
            Visible(d.report,report); Visible(d.margin,report);
            if(report){
                Write(d.report,$"최근 정산  ·  {Contracts[last.area]}\n{Results[(int)last.outcome]}  /  {last.people}명  /  {last.days}일\n"+
                    (last.outcome==Outcome.Won?$"선불 {last.advance} + 완료 {last.completion} = {last.Earned}":$"선불 {last.advance} 반환 · 완료 보수 없음")+
                    (last.gambled?$"\n도박 전 {last.beforeBet} → 수령 {last.completion}실링":"")+
                    $"\n급여 {last.Wages}  식량 {last.Meals*3}  약품 12\n통행료 {last.toll}  /  잔여 식량 {last.mealsReturned}식 반환");
                Write(d.margin,$"기여이익  {last.Margin:+0;-0;0} 실링\n주급과 재고의 원가를 포함한 금액입니다.\n시설비는 제외하며 다시 차감하지 않습니다.");
            }
            Visible(d.forge,won && !game.reinvested); Visible(d.expand,won && !game.reinvested);
            d.forge.interactable=CanForge; d.expand.interactable=CanExpand;
            Write(d.production,((game.forgeDue>0?$"검 완성까지 {game.forgeDue-clock.completed}슬롯\n":"")+
                (game.lodgeDue>0?$"증축 완료까지 {game.lodgeDue-clock.completed}슬롯":"")).Trim());
            Visible(d.next,game.escortDone);
        }
    }
}
