using System;
using System.Linq;

namespace JohnsWarriors.Domain
{
    public partial class SimulationRunner
    {
        // Stateless rolls keep save/load, accelerated play and UI previews in sync.
        int Roll(int i,int period,int channel)
        {
            unchecked {
                uint x=(uint)recruitmentSeed ^ (uint)period*2654435761u ^ (uint)channel*2246822519u;
                foreach(char c in team[i].id??"") x=(x^c)*16777619;
                x=(x^(x>>16))*0x7feb352d;
                x=(x^(x>>15))*0x846ca68b;
                return (int)((x^(x>>16))%100);
            }
        }

        public static string Effect(string trait)=>trait switch {
            "괴력"=>"공격 피해 +3",
            "대주역"=>"파티에 혼자일 때 피해 +4",
            "슬라이더"=>"적 공격 20% 회피",
            "자기암시"=>"체력 절반 이하 피해 +4",
            "지휘관"=>"파티 피해 +1 (중첩 없음)",
            "선봉장"=>"첫 라운드 피해 +5",
            "기사도"=>"체력 40% 이하 동료 대신 피격",
            "마안"=>"약점 공략 피해 +2",
            "철갑병"=>"피격 -3, 행동 순서 민첩 -2",
            "천문학자"=>"파견 하루당 피로 -5",
            "심리학자"=>"대화 상대 스트레스 -10",
            "고고학자"=>"아르칸달 성공 시 철괴 +2",
            "수완가"=>"파티 완수금 +10 (중첩 없음)",
            "수집가"=>"의뢰 성공 시 목재 +1",
            "바이오 헌터"=>"헤이븐 피해 +4, 성공 시 약품 +1",
            "마도학자"=>"휴식 렌 +10, 훈련 경험 +3",
            "채식주의자"=>"거점 식사 시 허기 추가 -10",
            "미식가"=>"식사 시 요리사 유무로 스트레스 -8/+2",
            "드림이터"=>"함께 쉴 때 피로 -10, 상대 피로 +5",
            "책벌레"=>"두 번째 일과 휴식 시 경험 +3",
            "요리사"=>"함께 식사한 용병 스트레스 -3",
            "동물 애호가"=>"수인 동료와 파견 시 피해 +3",
            "신성교"=>"마력 감염 확률 절반",
            "방랑자"=>"파견 하루당 피로 -8",
            "소믈리에"=>"주점 대화 시 양쪽 스트레스 -5",
            "사이코패스"=>"피해 +4, 8% 확률로 동료 공격",
            "반란종자"=>"저신뢰 또는 체불 시 25% 반란",
            "부두교 장로"=>"적 공격 -2, 파견 후 스트레스 +8",
            "도벽"=>"거점에서 하루 15% 확률로 8실링 절도",
            "마력중독"=>"피해 +3, 렌 소모와 감염 위험 증가",
            "험담꾼"=>"대화 상대의 호감도 추가 -6",
            "도박꾼"=>"파티당 한 번 완수금 0~3배",
            _=>""
        };

        void Stress(int i,int amount)=>team[i].stress=Math.Clamp(team[i].stress+amount,0,100);
        bool AtBase(int i)=>!left[i] && !Away(i);
        bool Present(string trait,Activity activity)=>Enumerable.Range(0,team.Length)
            .Any(i=>AtBase(i) && team[i].activity==activity && Has(i,trait));

        void Meal(int i)
        {
            bool chef=Present("요리사",Activity.Eat);
            if(chef) Stress(i,-3);
            if(Has(i,"미식가")) Stress(i,chef?-8:2);
            if(Has(i,"채식주의자")) team[i].hunger=Math.Max(0,team[i].hunger-10);
        }

        void RestEffects(int i)
        {
            var m=team[i];
            if(Has(i,"책벌레")) m.xp+=3;
            if(Has(i,"마도학자")) m.ren=Math.Min(m.maxRen,m.ren+10);
            if(!Has(i,"드림이터")) return;
            int j=Array.FindIndex(team,x=>x!=m && x.activity==Activity.Rest);
            if(j<0) return;
            m.fatigue=Math.Max(0,m.fatigue-10);
            team[j].fatigue=Math.Min(100,team[j].fatigue+5);
            Record("드림이터",$"#{j+1}의 꿈 흡수",i);
        }

        void Conversation(int i,int j,string key)
        {
            if(Has(i,"심리학자")) Stress(j,-10);
            if(Has(i,"소믈리에")){ Stress(i,-5); Stress(j,-5); }
            if(Has(i,"험담꾼")){
                relations.Change("gossip:"+key,j,i,-6);
                Record("험담",$"#{j+1}의 호감도 -6",i);
            }
            if(Friend(i)==j) Stress(i,-4);
        }

        void CampRisks(int i,int day)
        {
            string key=day+":"+team[i].id;
            if(Has(i,"도벽") && Roll(i,day,1)<15 && economy.Post("theft:"+key,-8))
                Record("도벽","회사 금고에서 8실링 분실",i);
            if(!Has(i,"반란종자") || (relations.trust[i]>=35 && arrears[i]==0) || Roll(i,day,2)>=25) return;
            Record("반란","거점 동료 신뢰 -4, 선동자 다음 훈련 중단",i);
            restOrder[i]=true;
            for(int j=0;j<team.Length;j++){
                if(j==i || !AtBase(j)) continue;
                relations.Change($"revolt:{key}:{j}",j,-1,Friend(i)==j?-8:-4);
            }
        }

        int AttackBonus(int i,int[] ids)
        {
            var m=team[i];
            int bonus=0;
            if(Has(i,"괴력")) bonus+=3;
            if(Has(i,"대주역") && ids.Count(j=>Has(j,"대주역"))==1) bonus+=4;
            if(Has(i,"자기암시") && m.hp*2<=m.maxHp) bonus+=4;
            if(ids.Any(j=>Has(j,"지휘관"))) bonus++;
            if(rounds==1 && Has(i,"선봉장")) bonus+=5;
            if(Has(i,"마안")) bonus+=2;
            if(region==2 && Has(i,"바이오 헌터")) bonus+=4;
            if(Has(i,"동물 애호가") && ids.Any(j=>j!=i && team[j].race=="수인")) bonus+=3;
            if(Has(i,"사이코패스")) bonus+=4;
            if(Has(i,"마력중독")){
                bonus+=3;
                if(m.ren<5) Stress(i,4);
                m.ren=Math.Max(0,m.ren-5);
            }
            if(ids.Contains(Friend(i))) bonus+=2;
            if(m.Earned(Merit.전쟁의화신)) bonus+=2;
            if(m.Earned(Merit.파괴병기)) bonus+=3;
            if(m.infection==Blight.마염존속) bonus+=4;
            return bonus;
        }

        void EnemyHit(int enemyId,int target,int[] ids,bool[] guard)
        {
            if(team[target].hp*5<=team[target].maxHp*2){
                int knight=Array.FindIndex(ids,j=>j!=target && team[j].hp>0 && Has(j,"기사도"));
                if(knight>=0){
                    Help(target,ids[knight]);
                    target=ids[knight];
                    battle.Add($"{rounds}회 #{target+1} 기사도 방어");
                }
            }
            var victim=team[target];
            int hit=(enemyId==10?16:12)-victim.stats[3]*2/5-2;
            if(Has(target,"철갑병")) hit-=3;
            if(ids.Any(j=>Has(j,"부두교 장로"))) hit-=2;
            if(victim.Earned(Merit.백전노장)) hit-=2;
            if(victim.infection==Blight.타락한존재) hit-=3;
            hit=Math.Max(1,guard[target]?Round(hit*.7):hit);
            guard[target]=false;
            if(Has(target,"슬라이더") && Roll(target,serial,100*rounds+enemyId)<20){
                battle.Add($"{rounds}회 #{target+1} 회피");
                return;
            }
            if(victim.Earned(Merit.극한직업) && hit>=victim.hp && victim.hp>1) hit=victim.hp-1;
            victim.hp=Math.Max(0,victim.hp-hit);
            OnAction?.Invoke(enemyId,target,hit);
            battle.Add($"{rounds}회 적 {enemyId-9} > #{target+1} -{hit}");
        }

        public bool Gambling=>Squad.Any(i=>Has(i,"도박꾼"));
        int Commission=>Squad.Any(i=>Has(i,"수완가"))?10:0;
        public static int Winnings(int amount,int roll)=>roll<20?0:roll<50?amount/2:roll<75?amount:roll<95?amount*2:amount*3;

        void SettleTraits(ContractReport receipt)
        {
            if(receipt.outcome!=Outcome.Won) return;
            int gambler=Squad.Where(i=>Has(i,"도박꾼")).DefaultIfEmpty(-1).First();
            if(gambler<0) return;
            receipt.gambled=true;
            receipt.beforeBet=receipt.completion;
            receipt.completion=Winnings(receipt.completion,Roll(gambler,serial,3));
        }

        void Loot(int i)
        {
            int iron=region==1 && Has(i,"고고학자")?2:0;
            int wood=Has(i,"수집가")?1:0;
            int meds=region==2 && Has(i,"바이오 헌터")?1:0;
            if(iron+wood+meds>0 && economy.Post(Contract+":loot:"+team[i].id,0,meds:meds,iron:iron,wood:wood))
                Record("수확",$"철괴 +{iron} 목재 +{wood} 약품 +{meds}",i);
        }
    }
}
