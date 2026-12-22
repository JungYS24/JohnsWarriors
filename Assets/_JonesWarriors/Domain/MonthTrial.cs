using System;
using System.Linq;

namespace JohnsWarriors.Domain
{
    // A sandbox company runs through the same commands and slot boundaries as the player.
    public static class MonthTrial
    {
        public static SimulationRunner Run(int mode, Action<int,SimulationRunner> observe=null,int speed=1)
        {
            var s=new SimulationRunner(20261222);
            s.clock.speed=speed;
            if(mode==1 || mode==3) s.Order(true);
            for(int day=1;day<=30;day++){
                if(mode!=2){
                    if((day==3 && mode==1) || (day==22 && mode==3))
                        for(int n=0;n<5;n++) if(!s.Hire(n%3)) throw new InvalidOperationException("staffing");
                    if(s.escortDone) s.NextContract();
                    int food=Math.Max(0,s.Staff*2+8-s.economy.rations/4);
                    if(food>0) s.Trade(0,Math.Min(food,s.economy.cash/3));
                    if(s.economy.medicine<2) s.Trade(1,1);
                    if(s.escortDue==0){
                        s.region=new[]{0,1,2}[(s.victories+s.defeats)%3];
                        Array.Clear(s.party,0,s.party.Length);
                        foreach(int i in Enumerable.Range(0,s.team.Length)
                            .Where(i=>!s.left[i] && !s.team[i].treatment && s.team[i].hp>0)
                            .OrderBy(i=>s.team[i].fatigue+s.team[i].maxHp-s.team[i].hp).Take(3))
                            s.party[i]=true;
                        s.queued=day+s.Duration/4<=30 && s.DepartureProblem()=="";
                    }
                }
                s.Advance(120d/speed,30);
                if(s.clock.completed!=day*4 || s.economy.cash<0 || s.economy.rations<0 ||
                    s.economy.medicine<0 || s.supplies<0 || s.Staff>s.economy.beds ||
                    s.team.Any(m=>m.hp<0 || m.hp>m.maxHp || m.fatigue<0 || m.fatigue>100) ||
                    s.relations.trust.Any(t=>t<0 || t>100))
                    throw new InvalidOperationException("monthly invariant "+day);
                observe?.Invoke(day,s);
            }
            s.clock.speed=1;
            return s;
        }
    }
}
