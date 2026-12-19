using System;
using System.Collections.Generic;

namespace JohnsWarriors.Domain
{
    [Serializable]
    public class Relationships
    {
        public int reputation;
        public int[] trust={50,50,50,50,50}, affinity=new int[25];
        public List<string> events=new();

        public void Change(string key,int from,int to,int delta)
        {
            if(events.Contains(key)) return;
            events.Add(key);
            if(from<0) reputation=Math.Clamp(reputation+delta,-100,100);
            else if(to<0) trust[from]=Math.Clamp(trust[from]+delta,0,100);
            else affinity[from*5+to]=Math.Clamp(affinity[from*5+to]+delta,-100,100);
        }
    }

    [Serializable]
    public class Reservation
    {
        public string facility, occupant;
        public int seat, expires;
        public string Id => $"{facility}:{seat}:{expires}";
    }

    public partial class SimulationRunner
    {
        public Relationships relations=new();
        public List<Reservation> bookings=new();
        public int forgeDue, lodgeDue, escortDue, supplies;
        public bool escortDone;
        public bool Away(int i) => escortDue>0 && i<3;

        void Reserve(int i, Activity action, int seat)
        {
            team[i].activity=action;
            bookings.Add(new Reservation{facility=action.ToString(),seat=seat,
                occupant=team[i].id,expires=clock.completed+1});
        }

        public void Plan()
        {
            bookings.Clear();
            int patient=-1;
            for(int i=0;i<team.Length;i++){
                var m=team[i];
                m.partner=-1;
                m.activity=Activity.Wait;
                if(Away(i)) continue;
                if(m.hp>=m.maxHp) m.treatment=false;
                if(m.treatment && economy.medicine>0 && (patient<0 ||
                    m.hp*team[patient].maxHp<team[patient].hp*m.maxHp)) patient=i;
            }
            int seats=0;
            for(int i=0;i<team.Length;i++){
                if(Away(i)) continue;
                var m=team[i];
                if(clock.Slot==1) m.activity=Activity.Eat;
                if(clock.Slot==2){
                    if(i==patient) Reserve(i,Activity.Treat,0);
                    else if(!m.treatment && m.hp>0 && m.hunger<60 && m.fatigue<70 &&
                            Rest(i)<350 && seats<2) Reserve(i,Activity.Train,seats++);
                    else Reserve(i,Activity.Rest,i);
                }
                if(clock.Slot!=3 || m.partner>=0) continue;
                m.activity=Activity.Rest;
                int best=-1;
                for(int j=i+1;j<team.Length;j++){
                    if(!CanTalk(i,j) || !CanTalk(j,i)) continue;
                    if(best<0 || relations.affinity[i*5+j]>relations.affinity[i*5+best]) best=j;
                }
                if(best<0) continue;
                m.partner=best;
                team[best].partner=i;
                Reserve(i,Activity.Talk,seats++);
                Reserve(best,Activity.Talk,seats++);
            }
        }

        int Rest(int i) => 200+8*team[i].fatigue+3*team[i].stress;
        bool CanTalk(int i,int j)
        {
            int score=relations.affinity[i*5+j];
            return !Away(i) && team[i].partner<0 && team[i].hp>0 && score>-61 &&
                   300+3*score>=Rest(i);
        }

        public bool Order(bool lodge)
        {
            if(lodge ? lodgeDue!=0 || economy.beds>=10 : forgeDue!=0) return false;
            int due=clock.completed+(lodge?8:4);
            if(lodge){
                if(!economy.Post("lodge:"+due,-250,wood:-15)) return false;
                lodgeDue=due;
            } else {
                if(!economy.Post("forge:"+due,-10,iron:-3)) return false;
                forgeDue=due;
            }
            return true;
        }

        // Prototype route: fixed first three, no combat encounter.
        public bool Dispatch()
        {
            if(escortDue!=0 || escortDone || clock.Slot!=1 || clock.elapsed!=0) return false;
            for(int i=0;i<3;i++){
                var m=team[i];
                if(m.treatment || m.hp<=0 || m.fatigue>=90 || relations.trust[i]<20) return false;
            }
            if(economy.cash<12 || !economy.Post("escort:start",78,-32,-1)) return false;
            supplies=32;
            escortDue=clock.completed+8;
            Plan();
            return true;
        }

        void Resolve(int tick)
        {
            if(tick==forgeDue && economy.Post("sword:"+tick,0,swords:1)) forgeDue=0;
            if(tick==lodgeDue && economy.Post("beds:"+tick,0,beds:5)) lodgeDue=0;
            if(tick!=escortDue || !economy.Post("escort:return",210,supplies)) return;
            supplies=escortDue=0;
            escortDone=true;
            relations.Change("escort",-1,-1,8);
            for(int i=0;i<3;i++)
                for(int j=0;j<3;j++)
                    if(i!=j) relations.Change($"escort:{i}:{j}",i,j,3);
        }
    }
}
