using System;

namespace JohnsWarriors.Domain
{
    [Serializable]
    public class ContractReport
    {
        public int area,people,days,advance,completion,toll,mealsReturned;
        public Outcome outcome;
        public bool gambled;
        public int beforeBet;
        public int Earned => outcome==Outcome.Won?advance+completion:0;
        public int Wages => people*days*10;
        public int Meals => people*days;
        public int Cost => Wages+Meals*3+toll+12;
        public int Margin => Earned-Cost;
    }

    public partial class SimulationRunner
    {
        public ContractReport report=new();
        public int firstWinTick;
        public bool reinvested;

        public ContractReport Estimate(int days,Outcome outcome)
        {
            return new ContractReport {
                area=region,people=Squad.Length,days=days,advance=AdvancePay,
                completion=Balance,toll=Toll,outcome=outcome
            };
        }

        public string DepartureProblem()
        {
            var ids=Squad;
            if(ids.Length<2 || ids.Length>3) return "용병을 2~3명 선택하세요.";
            foreach(int i in ids){
                var m=team[i];
                if(left[i] || m.treatment || m.hp<=0) return $"#{i+1} 퇴사 또는 치료 중";
                if(m.fatigue>=90) return $"#{i+1} 휴식 필요";
                if(relations.trust[i]<(region==2?40:20)) return $"#{i+1} 신뢰도 부족";
            }
            if(economy.rations<Duration*ids.Length+8) return "거점에서 식량을 구매하세요.";
            if(economy.medicine<1) return "의약품이 1개 필요합니다.";
            if(economy.cash<Toll) return "통행료가 부족합니다.";
            return "";
        }

        // Stop exactly at a decision, battle, return, construction or day boundary.
        public void AdvanceToDecision(double length)
        {
            if(length<=0 || (pauses & ~Pause.User)!=Pause.None || pending.Count>0) return;
            int speed=clock.speed;
            pauses &= ~Pause.User;
            clock.speed=1;
            try{
                int end=clock.completed+5-clock.Slot;
                while(clock.completed<end && pauses==Pause.None){
                    int due=clock.completed+1;
                    bool stop=due==forgeDue || due==lodgeDue;
                    Advance(Math.Max(0,length-clock.elapsed),length);
                    if(stop || clock.completed<due) break;
                }
            } finally {
                clock.speed=Math.Max(1,speed);
                if(!InCombat) pauses|=Pause.User;
            }
        }
    }
}
