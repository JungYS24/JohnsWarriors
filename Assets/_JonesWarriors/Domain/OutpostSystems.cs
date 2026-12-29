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
            else affinity[from*trust.Length+to]=Math.Clamp(affinity[from*trust.Length+to]+delta,-100,100);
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
        public bool Away(int i) => escortDue>0 && party[i];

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
                if(left[i] || Away(i)) continue;
                if(m.hp>=m.maxHp) m.treatment=false;
                if(m.treatment && economy.medicine>0 && (patient<0 ||
                    m.hp*team[patient].maxHp<team[patient].hp*m.maxHp)) patient=i;
            }
            int seats=0;
            if(clock.Slot==4){ FreeTime(); return; }
            if(clock.Slot==3) FriendsFirst(ref seats);
            for(int i=0;i<team.Length;i++){
                if(left[i] || Away(i)) continue;
                var m=team[i];
                if(clock.Slot==1) m.activity=Activity.Eat;
                if(clock.Slot==2){
                    if(m.hp==0 && i!=patient) continue;
                    if(i==patient) Reserve(i,Activity.Treat,0);
                    else if(!restOrder[i] && !m.treatment && m.hp>0 && m.hunger<60 && m.fatigue<70 &&
                            Rest(i)<350+(Has(i,"호전적")?200:0) && seats<2) Reserve(i,Activity.Train,seats++);
                    else Reserve(i,Activity.Rest,i);
                }
                if(clock.Slot!=3 || m.partner>=0) continue;
                m.activity=Activity.Rest;
                int best=-1;
                for(int j=i+1;j<team.Length;j++){
                    if(!CanTalk(i,j) || !CanTalk(j,i)) continue;
                    if(best<0 || relations.affinity[i*team.Length+j]>relations.affinity[i*team.Length+best]) best=j;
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
            int score=relations.affinity[i*team.Length+j];
            return !left[i] && !Away(i) && team[i].partner<0 && team[i].hp>0 && score>-61 &&
                   300+3*score+(Has(i,"사교적")?250:0)>=Rest(i)+(Has(i,"고독함")?250:0);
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

    }
}
