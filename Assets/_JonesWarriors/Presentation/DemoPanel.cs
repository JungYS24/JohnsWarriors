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

        void DemoPanel()
        {
            var e=game.economy;
            var last=game.report;
            bool active=game.escortDue>0;
            bool won=game.firstWinTick>0;
            GUILayout.Label("용병회사 운영 실습");
            GUILayout.Box(game.reinvested?"목표 달성  ·  첫 재투자 완료":
                won?"03   수익으로 장비 또는 시설 제작":
                active?"02   임무 수행과 귀환":"01   계약 선택과 파견 준비",GUILayout.ExpandWidth(true));
            if(!active && !game.queued && !game.escortDone){
                game.region=GUILayout.Toolbar(game.region,Places);
                var quote=game.Estimate(game.Duration/4,Outcome.Won);
                GUILayout.Label($"{Contracts[game.region]}  ·  {quote.days}일  ·  {quote.people}명");
                GUILayout.Label($"예상 보상 {quote.Earned}   직접원가 {quote.Cost}");
                GUILayout.Label($"예상 기여이익 {quote.Margin}실링");
                GUILayout.Label($"식량 {quote.Meals+2}식 / 약품 1 / 통행료 {quote.toll}");
                if(GUILayout.Button("편성 및 작전 방침 변경")) tab=1;
                string reason=game.DepartureProblem();
                if(reason!="") GUILayout.Label(reason);
                GUI.enabled=reason=="";
                if(GUILayout.Button("다음 날 출발 예약")){
                    game.queued=true;
                    game.pauses|=Pause.User;
                }
                GUI.enabled=true;
            }
            if(game.queued){
                GUILayout.Label($"{Contracts[game.region]} · 다음 날 출발 예정");
                if(GUILayout.Button("예약 취소")) game.queued=false;
            }
            if(active){
                GUILayout.Label($"{Contracts[game.region]} · {Results[(int)game.result]}");
                GUILayout.Label($"귀환까지 최대 {game.escortDue-clock.completed}슬롯");
                if(GUILayout.Button("파견 현황과 철수")) tab=1;
            }
            if(last!=null && last.days>0){
                GUILayout.Label($"최근 정산  ·  {Contracts[last.area]}");
                GUILayout.Label($"{Results[(int)last.outcome]}  /  {last.people}명  /  {last.days}일");
                GUILayout.Label(last.outcome==Outcome.Won?
                    $"선불 {last.advance} + 완료 {last.completion} = {last.Earned}":
                    $"선불 {last.advance} 반환 · 완료 보수 없음");
                if(last.gambled) GUILayout.Label($"도박 전 {last.beforeBet} → 수령 {last.completion}실링");
                GUILayout.Label($"급여 {last.Wages}  식량 {last.Meals*3}  약품 12");
                GUILayout.Label($"통행료 {last.toll}  /  잔여 식량 {last.mealsReturned}식 반환");
                GUILayout.Box($"기여이익  {last.Margin:+0;-0;0} 실링",GUILayout.ExpandWidth(true));
                GUILayout.Label("주급과 재고의 원가를 포함한 금액입니다.\n시설비는 제외하며 다시 차감하지 않습니다.");
            }
            if(won && !game.reinvested){
                GUI.enabled=game.forgeDue==0 && e.iron>=3 && e.cash>=10;
                if(GUILayout.Button("검 주조  ·  철괴 3 + 10실링")) game.Order(false);
                GUI.enabled=game.lodgeDue==0 && e.beds<10 && e.wood>=15 && e.cash>=250;
                if(GUILayout.Button("숙소 확장  ·  목재 15 + 250실링")) game.Order(true);
                GUI.enabled=true;
            }
            if(game.forgeDue>0) GUILayout.Label($"검 완성까지 {game.forgeDue-clock.completed}슬롯");
            if(game.lodgeDue>0) GUILayout.Label($"증축 완료까지 {game.lodgeDue-clock.completed}슬롯");
            if(game.escortDone && GUILayout.Button("다른 의뢰 준비")) game.NextContract();
            if(GUILayout.Button("다음 결정 또는 하루 마감까지 진행")) Skip();
            GUILayout.Label("사건과 전투에서 멈춥니다. 배속 버튼으로\n실시간 진행을 재개할 수 있습니다.");
        }
    }
}
