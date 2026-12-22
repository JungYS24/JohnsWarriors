using JohnsWarriors.Domain;
using UnityEngine;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        int market, scenario;
        string results="";
        static string TraitLabel(string t)=>Recruitment.IsRisk(t)?"[!] "+t:t;
        static string Profile(MercenaryState m)
        {
            if(m.Legacy) return m.Traits;
            return $"{m.race} · {m.origin} · {m.personality}\n{TraitLabel(m.traitA)} · {TraitLabel(m.traitB)}";
        }
        static string Stats(MercenaryState m)=>
            $"힘{m.stats[0]} 민{m.stats[1]} 지{m.stats[2]} 방{m.stats[3]} 정{m.stats[4]}";

        void Details(int i,MercenaryState m)
        {
            GUILayout.Label($"{Profile(m)}\n{Stats(m)}\n{Mathf.Max(1,m.joined)}일 입사\n허기 {m.hunger}   피로 {m.fatigue}   스트레스 {m.stress}");
            int friend=game.Friend(i);
            if(friend>=0) GUILayout.Label($"오랜 벗  {game.team[friend].DisplayName} · 동행 피해 +2");
            if(m.infection!=Blight.없음){
                GUILayout.Box(m.Condition+(m.infection==Blight.마염존속?
                    "  ·  피해 +4\n귀환 스트레스 +10":"  ·  피격 -3\n귀환 피로 +10"),GUILayout.Width(248));
                GUI.enabled=!game.Away(i) && game.economy.cash>=SimulationRunner.PurifyCost && game.economy.medicine>=1;
                if(GUILayout.Button(game.Away(i)?"귀환 후 정화 가능":$"정화  ·  {SimulationRunner.PurifyCost}실링 + 약품 1"))
                    notice=game.Purify(i)?"정화 완료":"정화 조건을 확인하세요.";
                GUI.enabled=true;
            }
            if(!m.Legacy){
                GUILayout.Label($"{m.traitA}  ·  {SimulationRunner.Effect(m.traitA)}\n{m.traitB}  ·  {SimulationRunner.Effect(m.traitB)}");
            }
            GUILayout.Label($"전투 {m.fights}   처치 {m.kills}   빈사 생환 {m.closeCalls}\n성공 {m.successes}   실패 {m.failures}   정화 {m.cleansed}\n후천 특성  {m.Career}");
        }

        void CompanyPanel()
        {
            GUILayout.BeginVertical(GUILayout.Width(254));
            GUILayout.Label($"주인공  {Recruitment.Protagonist}   |   용병 {game.Staff}/{game.economy.beds}");
            GUILayout.Label($"다음 주급 {game.NextPayroll}실링");
            GUILayout.Label($"계약 성공 {game.victories}   실패 {game.defeats}   유대 {game.bonds}");
            if(game.NextPayroll>game.economy.cash) GUILayout.Label("주의 · 다음 주급 대비 잔액 부족");
            if(game.economy.rations<game.Staff*8) GUILayout.Label("주의 · 본사 기준 식량 2일분 미만");
            for(int i=0;i<game.team.Length;i++){
                if(game.left[i]) continue;
                var m=game.team[i];
                if(GUILayout.Button($"#{i+1} {m.DisplayName} · {Jobs[(int)m.job]} · {(m.infection==Blight.없음?"신뢰 "+game.relations.trust[i]:"감염")}"))
                    selected=i;
                if(selected==i) Details(i,m);
            }
            if(game.Staff>=game.economy.beds)
                GUILayout.Label(game.Staff<10?"숙소 증축 후 채용할 수 있습니다.":"숙소 정원에 도달했습니다.");
            else {
                GUILayout.Label($"S1 채용   [!] 위험   장비 {game.HireCost}실링");
                for(int i=0;i<3;i++){
                    var n=game.Candidate(i);
                    int friend=game.Contact(i);
                    if(friend>=0) GUILayout.Label($"오랜 벗  ·  {game.team[friend].DisplayName}의 친구");
                    GUI.enabled=clock.Slot==1 && game.economy.cash>=game.HireCost;
                    if(GUILayout.Button($"{n.DisplayName}  ·  {Jobs[(int)n.job]}  |  채용\n{Profile(n)}\n{Stats(n)}",GUILayout.Width(250))){
                        notice=game.Hire(i)?"입사 완료":"퇴사자의 체불 급여를 먼저 지급하세요.";
                        GUI.enabled=true;
                        break;
                    }
                }
                GUI.enabled=true;
            }
            GUILayout.Label($"철괴 {game.economy.iron}  목재 {game.economy.wood}  여분 장비 {game.returnedKits}");
            market=GUILayout.Toolbar(market,new[]{"식량","약품","철괴","목재"});
            int price=new[]{3,12,8,5}[market];
            GUILayout.BeginHorizontal();
            if(GUILayout.Button($"매입 {price}")) notice=game.Trade(market,1)?"1개 매입":"실링 부족";
            if(GUILayout.Button($"매각 {price/2}")) notice=game.Trade(market,-1)?"1개 매각":"재고 부족";
            GUILayout.EndHorizontal();
            GUILayout.Label("별도 모의 회사 · 현재 저장에 영향 없음");
            int choice=GUILayout.SelectionGrid(scenario,new[]{"5인 유지","3일 확장","무대응","22일 확장"},2);
            if(choice!=scenario){ results=""; scenario=choice; }
            GUILayout.Label(scenario==2?"거래·파견 없이 유지":scenario==0?"기본 5명으로 세 지역 순환":$"숙소 증축 후 {(scenario==1?3:22)}일차 5명 추가 채용");
            if(GUILayout.Button("30일 자동 운영 검사")){
                var sim=MonthTrial.Run(scenario);
                results=$"{sim.Staff}인 · 성공 {sim.victories} / 실패 {sim.defeats}\n현금 {sim.economy.cash} · 채무 {sim.economy.debt}\n미지급 근무분 {sim.Accrued}실링\n배급 누락 {sim.missedMeals}회 · 유대 {sim.bonds}건";
            }
            GUILayout.Label(results);
            GUILayout.EndVertical();
        }
    }
}
