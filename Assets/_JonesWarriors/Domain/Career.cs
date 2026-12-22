using System;
using System.Linq;

namespace JohnsWarriors.Domain
{
    [Flags] public enum Merit {
        없음=0, 전쟁의화신=1, 백전노장=2, 죄책감=4, 극한직업=8,
        고참=16, 중역=32, 파괴병기=64, 사고뭉치=128
    }
    public enum Blight { 없음, 마염존속, 타락한존재 }

    public partial class MercenaryState
    {
        public int successes, failures, fights, kills, closeCalls, cleansed;
        public Merit merits;
        public Blight infection;
        public bool Earned(Merit flag)=>(merits & flag)!=0;
        public string Condition=>infection==Blight.타락한존재?"타락한 존재":infection.ToString();
        public string Career=>merits.ToString().Replace("전쟁의화신","전쟁의 화신");
    }

    public partial class SimulationRunner
    {
        void Award(int i,Merit flag)
        {
            var m=team[i];
            if(m.Earned(flag)) return;
            m.merits|=flag;
            Record("후천 특성",flag.ToString().Replace("전쟁의화신","전쟁의 화신")+" 획득",i);
        }

        public int ExposureChance(int i)
        {
            int chance=(region==2?16:8)+(Has(i,"마력중독")?10:0);
            return Has(i,"신성교")?chance/2:chance;
        }

        void Exposure(int i)
        {
            var m=team[i];
            if(m.infection!=Blight.없음 || Roll(i,serial,5)>=ExposureChance(i)) return;
            m.infection=Roll(i,serial,6)<50?Blight.마염존속:Blight.타락한존재;
            Record("감염",m.Condition+" · 귀환 후 운영 탭에서 정화",i);
            battle.Add("#"+(i+1)+" 감염 · "+m.Condition);
        }

        public const int PurifyCost=30;
        public bool Purify(int i)
        {
            if(i<0 || i>=team.Length || !AtBase(i) || InCombat || pending.Count!=0) return false;
            var m=team[i];
            if(m.infection==Blight.없음 ||
               !economy.Post($"purify:{m.id}:{m.cleansed}",-PurifyCost,meds:-1)) return false;
            Record("정화",m.Condition+" 제거",i);
            m.infection=Blight.없음;
            m.cleansed++;
            Plan();
            return true;
        }

        void FinishMission(int i,bool win)
        {
            var m=team[i];
            if(win) m.successes++; else m.failures++;
            if(rounds>0){
                m.fights++;
                if(m.hp>0 && m.hp*5<=m.maxHp) m.closeCalls++;
                if(m.hp>0 && Squad.Count(j=>team[j].hp>0)==1) Award(i,Merit.죄책감);
                if(Has(i,"부두교 장로")) Stress(i,8);
                if(m.infection==Blight.마염존속) Stress(i,10);
                if(m.infection==Blight.타락한존재) m.fatigue=Math.Min(100,m.fatigue+10);
            }
            if(m.successes>=10) Award(i,Merit.전쟁의화신);
            if(m.failures>=10) Award(i,Merit.사고뭉치);
            if(m.fights>=50) Award(i,Merit.백전노장);
            if(m.closeCalls>=3) Award(i,Merit.극한직업);
            if(m.kills>=30) Award(i,Merit.파괴병기);
            if(m.Earned(Merit.사고뭉치) && Roll(i,serial,7)<25){
                m.fatigue=Math.Min(100,m.fatigue+15);
                Record("사고뭉치","귀환 지연 · 피로 +15",i);
            }
            int j=Friend(i);
            if(j>=0 && m.hp*5<=m.maxHp*2){
                Stress(j,10);
                Record("오랜 벗",m.DisplayName+" 부상으로 스트레스 +10",j);
            }
        }

        void ReviewCareer(int i,int day)
        {
            var m=team[i];
            if(day-Math.Max(1,m.joined)+1>=100) Award(i,Merit.고참);
            if(m.successes>=5 && relations.trust[i]>=85) Award(i,Merit.중역);
            if(m.Earned(Merit.죄책감)) Stress(i,3);
            if(!Away(i) && m.Earned(Merit.고참))
                for(int j=0;j<team.Length;j++)
                    if(i!=j && AtBase(j) && day-team[j].joined<7) Stress(j,-3);
            if(m.Earned(Merit.중역) && day%7==0)
                economy.Post($"executive:{day}:{m.id}",5);
        }
    }
}
