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

        static readonly int[] Prices={3,12,8,5};
        void ConnectCompany()
        {
            var v=ui.company;
            BindButtons(v.people,i=>selected=i);
            v.purify.onClick.AddListener(()=>{
                if(HasSelection) notice=game.Purify(selected)?"정화 완료":"정화 조건을 확인하세요.";
            });
            BindButtons(v.candidates,i=>notice=game.Hire(i)?"입사 완료":"퇴사자의 체불 급여를 먼저 지급하세요.");
            BindButtons(v.goods,i=>market=i);
            v.buy.onClick.AddListener(()=>notice=game.Trade(market,1)?"1개 매입":"실링 부족");
            v.sell.onClick.AddListener(()=>notice=game.Trade(market,-1)?"1개 매각":"재고 부족");
            BindButtons(v.scenarios,i=>{ if(i!=scenario){results=""; scenario=i;} });
            v.simulate.onClick.AddListener(()=>{
                var sim=MonthTrial.Run(scenario);
                results=$"{sim.Staff}인 · 성공 {sim.victories} / 실패 {sim.defeats}\n현금 {sim.economy.cash} · 채무 {sim.economy.debt}\n미지급 근무분 {sim.Accrued}실링\n배급 누락 {sim.missedMeals}회 · 유대 {sim.bonds}건";
            });
        }

        void CompanyPanel()
        {
            var v=ui.company;
            var e=game.economy;
            Write(v.headline,$"주인공  {Recruitment.Protagonist}   |   용병 {game.Staff}/{e.beds}\n다음 주급 {game.NextPayroll}실링\n계약 성공 {game.victories}   실패 {game.defeats}   유대 {game.bonds}");
            Write(v.warning,((game.NextPayroll>e.cash?"주의 · 다음 주급 대비 잔액 부족\n":"")+
                (e.rations<game.Staff*8?"주의 · 본사 기준 식량 2일분 미만":"")).Trim());
            for(int i=0;i<v.people.Length;i++){
                bool show=i<game.team.Length && !game.left[i];
                Visible(v.people[i],show);
                if(!show) continue;
                var m=game.team[i];
                Caption(v.people[i],$"#{i+1} {m.DisplayName} · {Jobs[(int)m.job]} · {(m.infection==Blight.없음?"신뢰 "+game.relations.trust[i]:"감염")}");
            }
            Visible(v.profile,HasSelection);
            bool infected=HasSelection && game.team[selected].infection!=Blight.없음;
            Visible(v.condition,infected); Visible(v.purify,infected);
            if(HasSelection){
                int i=selected;
                var m=game.team[i];
                string detail=$"{Profile(m)}\n{Stats(m)}\n{Mathf.Max(1,m.joined)}일 입사\n허기 {m.hunger}   피로 {m.fatigue}   스트레스 {m.stress}";
                int friend=game.Friend(i);
                if(friend>=0) detail+=$"\n오랜 벗  {game.team[friend].DisplayName} · 동행 피해 +2";
                if(!m.Legacy) detail+=$"\n{m.traitA}  ·  {SimulationRunner.Effect(m.traitA)}\n{m.traitB}  ·  {SimulationRunner.Effect(m.traitB)}";
                Write(v.profile,detail+$"\n전투 {m.fights}   처치 {m.kills}   빈사 생환 {m.closeCalls}\n성공 {m.successes}   실패 {m.failures}   정화 {m.cleansed}\n후천 특성  {m.Career}");
                if(infected){
                    Write(v.condition,m.Condition+(m.infection==Blight.마염존속?"  ·  피해 +4\n귀환 스트레스 +10":"  ·  피격 -3\n귀환 피로 +10"));
                    v.purify.interactable=!game.Away(i) && e.cash>=SimulationRunner.PurifyCost && e.medicine>=1;
                    Caption(v.purify,game.Away(i)?"귀환 후 정화 가능":$"정화  ·  {SimulationRunner.PurifyCost}실링 + 약품 1");
                }
            }
            bool space=game.Staff<e.beds;
            Write(v.hiring,space?$"S1 채용   [!] 위험   장비 {game.HireCost}실링":
                game.Staff<10?"숙소 증축 후 채용할 수 있습니다.":"숙소 정원에 도달했습니다.");
            for(int i=0;i<v.candidates.Length;i++){
                var b=v.candidates[i];
                Visible(b,space);
                if(!space) continue;
                var n=game.Candidate(i);
                int friend=game.Contact(i);
                b.interactable=clock.Slot==1 && e.cash>=game.HireCost;
                Caption(b,(friend>=0?$"오랜 벗  ·  {game.team[friend].DisplayName}의 친구\n":"")+
                    $"{n.DisplayName}  ·  {Jobs[(int)n.job]}  |  채용\n{Profile(n)}\n{Stats(n)}");
            }
            Write(v.stock,$"철괴 {e.iron}  목재 {e.wood}  여분 장비 {game.returnedKits}");
            Highlight(v.goods,market);
            Caption(v.buy,$"매입 {Prices[market]}"); Caption(v.sell,$"매각 {Prices[market]/2}");
            Highlight(v.scenarios,scenario);
            Write(v.explanation,scenario==2?"거래·파견 없이 유지":scenario==0?"기본 5명으로 세 지역 순환":$"숙소 증축 후 {(scenario==1?3:22)}일차 5명 추가 채용");
            Write(v.results,results);
        }
    }
}
