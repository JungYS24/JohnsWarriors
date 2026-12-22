using System;
using System.Collections.Generic;

namespace JohnsWarriors.Domain
{
    [Serializable]
    public class Decision
    {
        public string code, prompt, accept, decline;
        public int actor, other;
    }

    public partial class SimulationRunner
    {
        public List<string> history=new();
        public int[] arrears=new int[5], nextReview=new int[5], nextHelp=new int[25];
        public bool[] restOrder=new bool[5];
        public bool interactive;
        public List<Decision> pending=new();
        public int choiceDay, choices;
        public int[] lastConflict=new int[25];

        bool Ask(string code,int actor,int other,string prompt,string accept,string decline,bool urgent=false)
        {
            if(!interactive) return false;
            int day=Math.Max(1,(clock.completed+3)/4);
            if(code=="E07") day++;
            if(choiceDay!=day){ choices=0; choiceDay=day; }
            if(!urgent && choices>=2) return false;
            if(!urgent) choices++;
            pending.Add(new Decision{code=code,actor=actor,other=other,prompt=prompt,accept=accept,decline=decline});
            pauses|=Pause.Event;
            return true;
        }

        public void Decide(bool accept)
        {
            if(pending.Count==0) return;
            var d=pending[0];
            int i=d.actor;
            switch(d.code){
                case "E07": riskInspection=!accept; break;
                case "E05": team[i].treatment=accept; break;
                case "E08": if(!accept) Leave(i); break;
                case "E03": Dispute(i,d.other,accept); break;
                case "E01":
                    if(accept && !economy.Post("food:"+clock.completed,-15,20)) return;
                    break;
            }
            Record(d.code,accept?d.accept:d.decline,i);
            pending.RemoveAt(0);
            if(pending.Count==0) pauses &= ~Pause.Event;
        }

        public bool[] left=new bool[5];
        public int returnedKits;

        public bool Leave(int i)
        {
            if(i<0 || i>=team.Length || left[i] || Away(i) || clock.Slot!=1) return false;
            int partial=Math.Min((clock.Day-1)%7,clock.Day-Math.Max(1,team[i].joined))*10;
            int shortfall=Math.Max(0,partial-economy.cash);
            if(!economy.Post("exit:"+team[i].id,-partial,mandatory:true)) return false;
            arrears[i]+=shortfall;
            int pay=Math.Min(arrears[i],economy.cash);
            if(pay>0 && economy.Post("exit-arrears:"+team[i].id,-pay)){
                economy.debt-=pay;
                arrears[i]-=pay;
            }
            Farewell(i);
            left[i]=true;
            party[i]=false;
            team[i].treatment=false;
            returnedKits++;
            Record("E08","퇴사 · 기본 장비 1세트 반환",i);
            Plan();
            return true;
        }

        void Dispute(int i,int j,bool mediate)
        {
            int delta=mediate?-2:-5;
            relations.Change($"conflict:{clock.Day}:a",i,j,delta);
            relations.Change($"conflict:{clock.Day}:b",j,i,delta);
            Record("E03",$"다툼 상대 #{j+1} ({delta})",i);
        }

        void Record(string code,string message,int i=-1)
        {
            int day=Math.Max(1,(clock.completed+3)/4);
            string entry=$"D{day} {code} "+(i<0?"":$"#{i+1} ")+message;
            if(!history.Contains(entry)) history.Add(entry);
        }

        public bool Pay(int i)
        {
            int amount=arrears[i];
            if(amount<=0 || economy.cash<amount || economy.debt<amount) return false;
            string id=$"settle:{i}:{clock.completed}";
            if(!economy.Post(id,-amount)) return false;
            economy.debt-=amount;
            arrears[i]=0;
            relations.Change(id,i,-1,4);
            return true;
        }

        void Help(int recipient,int helper)
        {
            int pair=recipient*team.Length+helper;
            if(clock.Day<nextHelp[pair]) return;
            nextHelp[pair]=clock.Day+3;
            relations.Change($"help:{pair}:{clock.Day}",recipient,helper,4);
            Record("E04",$"도움 제공자 #{helper+1}",recipient);
        }

        void CheckConflict()
        {
            for(int i=0;i<team.Length;i++) for(int j=i+1;j<team.Length;j++){
                if(left[i]||left[j]||Away(i)||Away(j)||team[i].hp==0||team[j].hp==0||
                   team[i].partner>=0||team[j].partner>=0||
                   relations.affinity[i*team.Length+j]>-30||relations.affinity[j*team.Length+i]>-30||
                   Math.Max(team[i].stress,team[j].stress)<70) continue;
                int pair=i*team.Length+j;
                if(clock.Day<lastConflict[pair]) continue;
                lastConflict[pair]=clock.Day+3;
                if(!Ask("E03",i,j,$"다툼 #{i+1} / #{j+1}","중재 (-2)","관망 (-5)"))
                    Dispute(i,j,false);
                return;
            }
        }
    }
}
