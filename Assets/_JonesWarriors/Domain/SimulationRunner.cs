using System;

namespace JohnsWarriors.Domain
{
    [Flags] public enum Pause { None=0, User=1, Event=2, Combat=4 }
    public enum Job { Warrior, Hunter, Priest }
    public enum Activity { Eat, Train, Rest, Talk, Treat, Wait }

    [Serializable]
    public class MercenaryState
    {
        public string id;
        public Job job;
        public int hp, maxHp, ren, maxRen, hunger, missed, fatigue=10, stress, xp;
        public int[] stats;
        public Activity activity;
        public bool treatment;

        public MercenaryState(int index, Job role)
        {
            id="merc-"+(index+1);
            job=role;
            hp=maxHp=role==Job.Warrior?100:role==Job.Hunter?80:70;
            ren=maxRen=role==Job.Warrior?30:role==Job.Hunter?40:70;
            stats=role switch {
                Job.Warrior=>new[]{12,8,5,12,7},
                Job.Hunter=>new[]{7,13,8,8,7},
                _=>new[]{5,7,13,7,10}
            };
            for(int i=0;i<5;i++) stats[i]+=(index+i)%5-2;
        }
    }

    [Serializable]
    public class EconomySystem
    {
        public int cash=700, rations=140, medicine=8, debt;
        public void Charge(int amount)
        {
            if(amount<0) throw new ArgumentOutOfRangeException();
            int paid=Math.Min(cash,amount);
            cash-=paid;
            debt+=amount-paid;
        }
        public bool Feed()
        {
            if(rations<=0) return false;
            rations--;
            return true;
        }
        public bool Treat()
        {
            if(medicine<=0) return false;
            medicine--;
            return true;
        }
    }

    [Serializable]
    public class SimulationRunner
    {
        public int version=1;
        public SimulationClock clock=new();
        public Pause pauses;
        public EconomySystem economy=new();
        public MercenaryState[] team={
            new(0,Job.Warrior), new(1,Job.Hunter), new(2,Job.Priest),
            new(3,Job.Warrior), new(4,Job.Hunter)
        };

        public void Advance(double seconds, double length)
        {
            if(pauses==Pause.None) clock.Advance(seconds,length,Finish);
        }

        // The completed slot and roster are saved together. No partial tick saves.
        void Finish(int tick)
        {
            int slot=(tick-1)%4+1;
            foreach(var m in team)
            {
                if(!economy.Feed()) m.missed++;
                if(slot==4){
                    int delta=(int)Math.Round((-100+55*m.missed)/4d,MidpointRounding.AwayFromZero);
                    m.hunger=Math.Clamp(m.hunger+delta,0,100);
                    if(m.hunger>=80) m.hp=Math.Max(0,m.hp-5);
                    m.missed=0;
                }
                if(slot==2) CompleteAssignment(m);
            }
            if(slot==4){
                economy.Charge(15);
                if(tick%28==0) economy.Charge(70*team.Length);
            }
            Plan();
        }

        public void Plan()
        {
            int training=2, clinic=Math.Min(1,economy.medicine);
            foreach(var m in team)
            {
                int rest=200+8*m.fatigue+3*m.stress;
                switch(clock.Slot)
                {
                    case 1: m.activity=Activity.Eat; break;
                    case 2:
                        if(m.treatment && m.hp<m.maxHp && clinic>0){
                            clinic--;
                            m.activity=Activity.Treat;
                        } else if(!m.treatment && m.hp>0 && m.hunger<60 && m.fatigue<70 && rest<350 && training>0){
                            training--;
                            m.activity=Activity.Train;
                        } else m.activity=Activity.Rest;
                        break;
                    case 3: m.activity=rest>300?Activity.Rest:Activity.Talk; break;
                    default: m.activity=Activity.Wait; break;
                }
            }
        }

        void CompleteAssignment(MercenaryState m)
        {
            switch(m.activity)
            {
                case Activity.Train:
                    m.fatigue=Math.Min(100,m.fatigue+15);
                    m.xp+=5;
                    break;
                case Activity.Rest:
                    m.fatigue=Math.Max(0,m.fatigue-30);
                    m.stress=Math.Max(0,m.stress-10);
                    m.hp=Math.Min(m.maxHp,m.hp+3);
                    m.ren=Math.Min(m.maxRen,m.ren+10);
                    break;
                case Activity.Treat:
                    if(!economy.Treat()) break;
                    m.fatigue=Math.Max(0,m.fatigue-20);
                    m.hp=Math.Min(m.maxHp,m.hp+12);
                    m.treatment=false;
                    break;
            }
        }
    }
}
