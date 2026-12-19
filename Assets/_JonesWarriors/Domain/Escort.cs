using System;
using System.Linq;
using System.Collections.Generic;

namespace JohnsWarriors.Domain
{
    public enum Policy { Safe, Balanced, Bold }
    public enum Outcome { Pending, Won, Defeat, Withdrawn, Timeout, Denied }

    public partial class SimulationRunner
    {
        public bool[] party={true,true,true,false,false};
        public Policy policy=Policy.Balanced;
        public Outcome result;
        public bool recall, riskInspection;
        public int rounds;
        public List<string> battle=new();
        public int[] Squad => Enumerable.Range(0,5).Where(i=>party[i]).ToArray();

        public bool Dispatch()
        {
            var ids=Squad;
            if(escortDue!=0 || escortDone || clock.Slot!=1 || ids.Length<2 || ids.Length>3) return false;
            foreach(int i in ids){
                var m=team[i];
                if(m.treatment || m.hp<=0 || m.fatigue>=90 || relations.trust[i]<20) return false;
            }
            int stock=8*(ids.Length+1);
            if(economy.cash<12 || !economy.Post("escort:start",78,-stock,-1)) return false;
            queued=dispatchFailed=false;
            supplies=stock;
            escortDue=clock.completed+8;
            Ask("E07",-1,-1,"Customs inspection","Show permit (paid)","Refuse (fail)",true);
            Plan();
            return true;
        }

        void Resolve(int tick)
        {
            if(tick==forgeDue && economy.Post("sword:"+tick,0,swords:1)) forgeDue=0;
            if(tick==lodgeDue && economy.Post("beds:"+tick,0,beds:5)) lodgeDue=0;
            if(escortDue==0) return;
            if(tick==escortDue-7) Record("E07",riskInspection?"Inspection refused":"Toll already paid");
            if(recall) result=Outcome.Withdrawn;
            else if(riskInspection && tick==escortDue-7) result=Outcome.Denied;
            else if(result==Outcome.Pending && tick==escortDue-6) result=Fight();
            bool win=result==Outcome.Won;
            if(tick%4!=0 || (tick<escortDue && (win || result==Outcome.Pending))) return;
            if(!economy.Post("escort:return",win?210:-90,supplies,mandatory:true)) return;
            supplies=escortDue=0;
            escortDone=true;
            relations.Change("escort",-1,-1,win?8:-8);
            foreach(int i in Squad){
                team[i].xp+=win?20:5;
                if(team[i].hp*5<=team[i].maxHp*2){
                    team[i].injury++;
                    team[i].stress=Math.Min(100,team[i].stress+15);
                    team[i].treatment=true;
                    Record("E05","Injured on return",i);
                    Ask("E05",i,-1,$"Injured #{i+1}","Request care","Wait",true);
                }
                if(win) foreach(int j in Squad)
                    if(i!=j) relations.Change($"escort:{i}:{j}",i,j,3);
            }
            Record("E06",win?"Success +210 Rep +8":$"{result} -90 Rep -8");
        }

        static int Round(double x)=>(int)Math.Round(x,MidpointRounding.AwayFromZero);
        int Weakest(IEnumerable<int> candidates) => candidates.Where(i=>team[i].hp>0)
            .OrderBy(i=>(double)team[i].hp/team[i].maxHp).ThenBy(i=>i).DefaultIfEmpty(-1).First();

        Outcome Fight()
        {
            int[] ids=Squad;
            int[] enemy={32,24};
            var order=ids.Concat(new[]{5,6}).OrderByDescending(i=>i<5?team[i].stats[1]:i==5?7:12)
                .ThenBy(i=>i).ToArray();
            for(int r=1;r<=12;r++){
                rounds=r;
                int alive=ids.Count(i=>team[i].hp>0);
                int low=ids.Count(i=>team[i].hp>0 && team[i].hp*4<=team[i].maxHp);
                if(alive==0) return Outcome.Defeat;
                if(policy==Policy.Safe ? low>0 || alive<ids.Length :
                   policy==Policy.Balanced ? low*2>=alive || alive<=1 : alive==1 && low==1)
                    return Outcome.Withdrawn;
                bool[] guard=new bool[5];
                foreach(int i in order){
                    int target=Weakest(ids);
                    if(target<0) return Outcome.Defeat;
                    if(i>=5){
                        if(enemy[i-5]<=0) continue;
                        var victim=team[target];
                        int hit=Math.Max(1,(i==5?16:12)-victim.stats[3]*2/5-2);
                        if(guard[target]) hit=Math.Max(1,Round(hit*.7));
                        guard[target]=false;
                        victim.hp=Math.Max(0,victim.hp-hit);
                        battle.Add($"R{r} Foe {i-4} > #{target+1} -{hit}");
                        continue;
                    }
                    var m=team[i];
                    if(m.hp==0) continue;
                    int other=Weakest(ids.Where(j=>j!=i && !guard[j]));
                    if(m.job==Job.Warrior && other>=0 && m.ren>=8 && team[other].hp*5<=team[other].maxHp*2){
                        m.ren-=8;
                        guard[other]=true;
                        battle.Add($"R{r} #{i+1} guard #{other+1}");
                        continue;
                    }
                    var ally=team[target];
                    if(m.job==Job.Priest && m.ren>=12 && ally.hp*5<=ally.maxHp*3){
                        m.ren-=12;
                        ally.hp=Math.Min(ally.maxHp,ally.hp+Round(m.stats[2]*1.2+5));
                        battle.Add($"R{r} #{i+1} heal #{target+1}");
                        if(i!=target) Help(target,i);
                        continue;
                    }
                    int f=enemy[0]<=0 || (enemy[1]>0 && enemy[1]*32<enemy[0]*24)?1:0;
                    bool aim=m.job==Job.Hunter && m.ren>=10 && enemy[f]*5<=(f==0?32:24)*2;
                    if(aim) m.ren-=10;
                    double power=m.job==Job.Warrior?m.stats[0]*1.2:m.job==Job.Priest?m.stats[2]*.7:m.stats[1]*(aim?1.5:1);
                    int damage=Math.Max(1,Round(power+3-(f==0?5:3)));
                    enemy[f]-=damage;
                    battle.Add($"R{r} #{i+1} > Foe {f+1} -{damage}");
                    if(enemy.All(h=>h<=0)) return Outcome.Won;
                }
            }
            return Weakest(ids)<0?Outcome.Defeat:Outcome.Timeout;
        }
    }
}
