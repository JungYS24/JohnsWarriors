using System;
using System.Linq;

namespace JohnsWarriors.Domain
{
    public partial class MercenaryState
    {
        public string friendId;
    }

    public partial class SimulationRunner
    {
        public int Friend(int i)
        {
            string id=team[i].friendId;
            if(left[i] || string.IsNullOrEmpty(id)) return -1;
            int j=Array.FindIndex(team,m=>m.id==id);
            return j>=0 && j!=i && !left[j] && team[j].friendId==team[i].id?j:-1;
        }

        // Keep one friend offer per hiring board without changing the three underlying rolls.
        public int Contact(int choice)
        {
            if(choice!=Roll(0,clock.Day,50+hires)%3) return -1;
            var available=Enumerable.Range(0,team.Length).Where(i=>!left[i] && Friend(i)<0).ToArray();
            return available.Length==0?-1:available[Roll(0,clock.Day,80+hires)%available.Length];
        }

        void Link(int i,int j)
        {
            team[i].friendId=team[j].id;
            team[j].friendId=team[i].id;
            string key="friend:"+team[i].id+":"+team[j].id;
            relations.Change(key+":a",i,j,15);
            relations.Change(key+":b",j,i,15);
            Stress(i,-10);
            Stress(j,-10);
            Record("오랜 벗",team[i].DisplayName+" · "+team[j].DisplayName+" 재회");
        }

        void Farewell(int i)
        {
            int j=Friend(i);
            if(j<0) return;
            Stress(j,20);
            relations.Change("loss:"+team[i].id,j,-1,-10);
            team[i].friendId=team[j].friendId="";
            Record("오랜 벗",team[i].DisplayName+" 퇴사 · 신뢰 -10",j);
        }

        void FriendsFirst(ref int seats)
        {
            for(int i=0;i<team.Length;i++){
                int j=Friend(i);
                if(j<=i || Away(i) || Away(j) || team[i].hp<=0 || team[j].hp<=0) continue;
                team[i].partner=j;
                team[j].partner=i;
                Reserve(i,Activity.Talk,seats++);
                Reserve(j,Activity.Talk,seats++);
            }
        }
    }
}
