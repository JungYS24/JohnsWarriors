using System;

namespace JohnsWarriors.Domain
{
    public partial class SimulationRunner
    {
        // Slot four uses the existing room routes without another round of
        // assignment rewards, relationship changes or resource consumption.
        public string Pastime(int i)
        {
            var m=team[i];
            if(!AtBase(i) || m.Legacy || m.hp<=0) return null;
            if(restOrder[i] || m.treatment || m.fatigue>=70 || m.hp*2<m.maxHp) return "회복";
            if(m.hunger>=60) return "식사 대기";
            return m.personality switch {
                "용감"=>"검술 연습", "소심"=>"혼자 쉬기", "낙천"=>"간식 시간",
                "냉정"=>"작전 연구", "탐욕"=>"보수 확인", "성실"=>"장비 손질",
                "태만"=>"낮잠", "유쾌"=>"말 걸기", "고집"=>"단골 자리",
                "활발"=>"순찰", "괴짜"=>"탐색", "호전"=>"대련 신청", _=>null
            };
        }

        static bool Social(string action)=>action=="말 걸기" || action=="대련 신청";

        void FreeTime()
        {
            int training=0;
            for(int i=0;i<team.Length;i++){
                var m=team[i];
                string action=Pastime(i);
                m.activity=action switch {
                    "혼자 쉬기" or "낮잠" or "회복"=>Activity.Rest,
                    "간식 시간" or "식사 대기" or "단골 자리"=>Activity.Eat,
                    "작전 연구" or "말 걸기"=>Activity.Talk,
                    "검술 연습" or "장비 손질" or "대련 신청"=>Activity.Train,
                    "탐색"=>((clock.Day+i)%3) switch {0=>Activity.Eat,1=>Activity.Talk,_=>Activity.Wait},
                    _=>Activity.Wait
                };
                if(m.activity==Activity.Train && ++training>2) m.activity=Activity.Wait;
            }
            for(int i=0;i<team.Length;i++){
                var m=team[i];
                string action=Pastime(i);
                if(!Social(action) || m.partner>=0 || m.activity==Activity.Wait) continue;
                int best=-1,score=int.MinValue;
                for(int j=0;j<team.Length;j++){
                    var n=team[j];
                    if(i==j || n.partner>=0 || (m.activity==Activity.Train && n.activity!=Activity.Train)) continue;
                    string other=Pastime(j);
                    if(other==null || n.activity==Activity.Rest || other=="식사 대기" || other=="단골 자리" || other=="순찰" ||
                       (m.activity==Activity.Talk && n.activity==Activity.Train)) continue;
                    int a=relations.affinity[i*team.Length+j], b=relations.affinity[j*team.Length+i];
                    if(Math.Min(a,b)<=-61) continue;
                    int value=a+b+(Friend(i)==j?500:0);
                    if(value>score){ best=j; score=value; }
                }
                if(best>=0){ m.partner=best; team[best].partner=i; team[best].activity=m.activity; }
            }
        }

        public string LeisureLabel(int i)
        {
            if(clock.Slot!=4) return null;
            var m=team[i];
            string action=Pastime(i);
            if(m.partner>=0) return m.activity==Activity.Train?"대련":"잡담";
            if(m.activity==Activity.Wait && (action=="검술 연습" || action=="장비 손질" || action=="대련 신청"))
                return "훈련 대기";
            return action;
        }
    }
}
