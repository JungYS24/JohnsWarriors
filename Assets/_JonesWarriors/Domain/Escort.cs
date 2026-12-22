using System;
using System.Linq;
using System.Collections.Generic;

namespace JohnsWarriors.Domain
{
    public enum Policy { Safe, Balanced, Bold }
    public enum Outcome { Pending, Won, Defeat, Withdrawn, Timeout, Denied }

    public partial class SimulationRunner
    {
        // 0 라쿨러스, 1 아르칸달, 2 헤이븐
        public int region, serial;
        public int[] standing=new int[3], enemy=new int[2];
        public int Duration => region==1?4:8;
        public int AdvancePay => region==1?30:90;
        public int Balance => (region==1?70:region==2?270:210)+(escortDue>0 || escortDone?lockedPremium:Premium+Commission);
        public int Toll => region==0?12:0;
        public string Contract => serial==0?"escort":"job-"+serial;
        public bool InCombat => (pauses & Pause.Combat)!=0;

        public void NextContract()
        {
            if(!escortDone || escortDue!=0 || pending.Count>0) return;
            serial++;
            escortDone=recall=riskInspection=dispatchFailed=false;
            result=Outcome.Pending;
            battle.Clear();
            rounds=0;
        }

        public bool[] party={true,true,true,false,false};
        public Policy policy=Policy.Balanced;
        public Outcome result;
        public bool recall, riskInspection;
        public int rounds;
        public List<string> battle=new();
        public int[] Squad => Enumerable.Range(0,team.Length).Where(i=>party[i]).ToArray();

        public bool Dispatch()
        {
            var ids=Squad;
            if(escortDue!=0 || escortDone || clock.Slot!=1 || DepartureProblem()!="") return false;
            int stock=Duration*ids.Length+8;
            if(economy.cash<Toll || !economy.Post(Contract+":start",AdvancePay-Toll,-stock,-1)) return false;
            lockedPremium=Premium+Commission;
            accepted=OfferId;
            queued=dispatchFailed=false;
            supplies=stock;
            escortDue=clock.completed+Duration;
            if(region==0) Ask("E07",-1,-1,"세관 검문","허가증 제시 (납부 완료)","거부 (실패)",true);
            Plan();
            return true;
        }

        void Resolve(int tick)
        {
            if(tick==forgeDue && economy.Post("sword:"+tick,0,swords:1)){
                forgeDue=0;
                if(firstWinTick>0 && tick-4>=firstWinTick) reinvested=true;
            }
            if(tick==lodgeDue && economy.Post("beds:"+tick,0,beds:5)){
                lodgeDue=0;
                if(firstWinTick>0 && tick-8>=firstWinTick) reinvested=true;
            }
            if(escortDue==0) return;
            if(region==0 && tick==escortDue-7) Record("E07",riskInspection?"검문 거절":"통행료 납부 완료");
            if(recall && (result==Outcome.Pending || result==Outcome.Won)) result=Outcome.Withdrawn;
            else if(riskInspection && tick==escortDue-7) result=Outcome.Denied;
            else if(result==Outcome.Pending && tick==escortDue-Duration+2){
                enemy=region==1?new[]{18,12}:region==2?new[]{46,36}:new[]{32,24};
                pauses|=Pause.Combat;
                if(!interactive) while(InCombat) StepRound();
            }
            bool win=result==Outcome.Won;
            if(tick%4!=0 || (tick<escortDue && (win || result==Outcome.Pending))) return;
            var receipt=Estimate((tick-escortDue+Duration)/4,result);
            SettleTraits(receipt);
            if(!economy.Post(Contract+":return",win?receipt.completion:-AdvancePay,supplies,mandatory:true)) return;
            if(win) victories++; else defeats++;
            report=receipt;
            if(report.gambled) Record("도박",$"완수금 {report.beforeBet} → {report.completion}실링");
            foreach(int i in Squad){
                if(win) Loot(i);
                FinishMission(i,win);
            }
            report.mealsReturned=supplies/4;
            if(win && firstWinTick==0) firstWinTick=tick;
            supplies=escortDue=0;
            escortDone=true;
            if(region==0) relations.Change(Contract,-1,-1,win?8:-8);
            standing[region]=region==0?relations.reputation:Math.Clamp(standing[region]+(win?8:-8),-100,100);
            foreach(int i in Squad){
                team[i].xp+=win?20:5;
                if(team[i].hp*5<=team[i].maxHp*2){
                    team[i].injury++;
                    team[i].stress=Math.Min(100,team[i].stress+15);
                    team[i].treatment=true;
                    Record("E05","부상 귀환",i);
                    Ask("E05",i,-1,$"부상자 #{i+1}","치료 예약","대기",true);
                }
                if(win) foreach(int j in Squad)
                    if(i!=j) relations.Change($"{Contract}:{i}:{j}",i,j,3);
            }
            Record("E06",win?$"성공 +{report.completion} 평판 +8":$"실패 -{AdvancePay} 평판 -8");
        }

        static int Round(double x)=>(int)Math.Round(x,MidpointRounding.AwayFromZero);
        int Weakest(IEnumerable<int> candidates) => candidates.Where(i=>team[i].hp>0)
            .OrderBy(i=>(double)team[i].hp/team[i].maxHp).ThenBy(i=>i).DefaultIfEmpty(-1).First();

        public void StepRound()
        {
            if(!InCombat || pauses!=Pause.Combat) return;
            result=recall?Outcome.Withdrawn:Fight();
            if(result!=Outcome.Pending) pauses &= ~Pause.Combat;
        }

        // A transient presentation hook. Actor indices 10 and 11 are the two enemies.
        [NonSerialized] public Action<int,int,int> OnAction;

        Outcome Fight()
        {
            int[] ids=Squad;
            int a=region==1?18:region==2?46:32, b=region==1?12:region==2?36:24;
            var order=ids.Concat(new[]{10,11}).OrderByDescending(i=>i<10?team[i].stats[1]-(Has(i,"철갑병")?2:0):i==10?7:12)
                .ThenBy(i=>i).ToArray();
            int r=rounds+1;
            {
                rounds=r;
                if(r==1) foreach(int i in ids) Exposure(i);
                int alive=ids.Count(i=>team[i].hp>0);
                int low=ids.Count(i=>team[i].hp>0 && team[i].hp*4<=team[i].maxHp);
                if(alive==0) return Outcome.Defeat;
                if(policy==Policy.Safe ? low>0 || alive<ids.Length :
                   policy==Policy.Balanced ? low*2>=alive || alive<=1 : alive==1 && low==1)
                    return Outcome.Withdrawn;
                bool[] guard=new bool[team.Length];
                foreach(int i in order){
                    int target=Weakest(ids);
                    if(target<0) return Outcome.Defeat;
                    if(i>=10){
                        if(enemy[i-10]<=0) continue;
                        EnemyHit(i,target,ids,guard);
                        continue;
                    }
                    var m=team[i];
                    if(m.hp==0) continue;
                    int other=Weakest(ids.Where(j=>j!=i && !guard[j]));
                    if(m.job==Job.Tank && other>=0 && m.ren>=8 && team[other].hp*5<=team[other].maxHp*2){
                        m.ren-=8;
                        guard[other]=true;
                        OnAction?.Invoke(i,other,0);
                        battle.Add($"{r}회 #{i+1} 수호 #{other+1}");
                        continue;
                    }
                    var ally=team[target];
                    if(m.job==Job.Bard && m.ren>=12 && ally.hp*5<=ally.maxHp*3){
                        m.ren-=12;
                        ally.hp=Math.Min(ally.maxHp,ally.hp+Round(m.stats[2]*1.2+5));
                        OnAction?.Invoke(i,target,-1);
                        battle.Add($"{r}회 #{i+1} 치유 #{target+1}");
                        if(i!=target) Help(target,i);
                        continue;
                    }
                    int f=enemy[0]<=0 || (enemy[1]>0 && enemy[1]*a<enemy[0]*b)?1:0;
                    bool aim=m.job==Job.Archer && m.ren>=10 && enemy[f]*5<=(f==0?a:b)*2;
                    if(aim) m.ren-=10;
                    double power=m.job switch {
                        Job.Tank=>m.stats[0]*1.2,
                        Job.Bard=>m.stats[2]*.7,
                        Job.Dealer=>m.stats[0]*1.25,
                        Job.Mage=>m.stats[2]*(m.ren>=8?1.3:.75),
                        _=>m.stats[1]*(aim?1.5:1)
                    };
                    if(m.job==Job.Mage && m.ren>=8) m.ren-=8;
                    int damage=Math.Max(1,Round(power+3-(f==0?5:3)));
                    damage+=AttackBonus(i,ids);
                    if(other>=0 && Has(i,"사이코패스") && Roll(i,serial,30+r)<8){
                        team[other].hp=Math.Max(0,team[other].hp-damage);
                        OnAction?.Invoke(i,other,damage);
                        battle.Add($"{r}회 #{i+1} 동료 공격 #{other+1} -{damage}");
                        Record("오발",$"#{other+1} 공격 -{damage}",i);
                        continue;
                    }
                    enemy[f]-=damage;
                    if(enemy[f]<=0) m.kills++;
                    OnAction?.Invoke(i,10+f,damage);
                    battle.Add($"{r}회 #{i+1} > 적 {f+1} -{damage}");
                    if(enemy.All(h=>h<=0)) return Outcome.Won;
                }
            }
            return Weakest(ids)<0?Outcome.Defeat:rounds>=12?Outcome.Timeout:Outcome.Pending;
        }
    }
}
