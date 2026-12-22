using System;
using System.Linq;

namespace JohnsWarriors.Domain
{
    public partial class SimulationRunner
    {
        public int hires, missedMeals, victories, defeats, bonds;
        public int[] followUp=new int[25];
        public int Staff => left.Count(x=>!x);
        public int Vacancy => Array.IndexOf(left,true)<0?team.Length:Array.IndexOf(left,true);
        public int HireCost => returnedKits>0?0:40;
        public int Accrued => team.Select((m,i)=>left[i]?0:10*Math.Min((clock.Day-1)%7,clock.Day-Math.Max(1,m.joined))).Sum();
        public int NextPayroll => team.Select((m,i)=>left[i]?0:10*Math.Min(7,((clock.Day-1)/7+1)*7-Math.Max(1,m.joined)+1)).Sum();
        public static readonly string[] Names={"미라","노엘","아렌","카일","루나","세라","로웬","유나","도윤","엘린","리아","칼렌","레온","아델","비올라"};
        static readonly string[] Types={"충직함·이타적","사교적·신중함","이타적·고독함","자존심·검소함","겁이 많음·검소함",
            "호전적·충직함","탐욕·사교적","이타적·신중함","호전적·자존심","사교적·겁이 많음"};
        public static string Traits(int n)=>Types[n%Types.Length];
        public static string Name(int n)=>Names[n%Names.Length]+(n>=Names.Length?" "+(n/Names.Length+1):"");
        public bool Has(int i,string trait)
        {
            var m=team[i];
            if(m.Legacy) return Traits(m.profile).Contains(trait);
            return trait switch {
                "호전적"=>m.personality=="호전",
                "사교적"=>m.personality is "활발" or "유쾌",
                "겁이 많음"=>m.personality=="소심",
                _=>trait==m.personality || trait==m.traitA || trait==m.traitB
            };
        }

        [NonSerialized] MercenaryState[] offers;
        [NonSerialized] int offerDay,offerHires;
        public MercenaryState Candidate(int choice)
        {
            if(offers==null || offerDay!=clock.Day || offerHires!=hires){
                offerDay=clock.Day;
                offerHires=hires;
                var rng=new Random(unchecked(recruitmentSeed ^ (offerDay*73856093) ^ (hires*19349663)));
                var taken=new System.Collections.Generic.HashSet<string>(team.Select(m=>m.DisplayName));
                offers=new MercenaryState[3];
                for(int k=0;k<offers.Length;k++)
                    offers[k]=Recruitment.Roll(rng,5+hires*3+k,taken);
            }
            return offers[choice];
        }

        static int[] ResizeGrid(int[] old,int size,int reset)
        {
            int n=(int)Math.Sqrt(old.Length);
            int[] grid=new int[size*size];
            for(int i=0;i<n;i++) for(int j=0;j<n;j++)
                if(i!=reset && j!=reset) grid[i*size+j]=old[i*n+j];
            return grid;
        }

        public bool Hire(int choice)
        {
            int i=Vacancy;
            if(choice<0 || choice>2 || i>=10 || Staff>=economy.beds || clock.Slot!=1 ||
               pending.Count>0 || InCombat || (i<team.Length && arrears[i]>0)) return false;
            var member=Candidate(choice);
            int friend=Contact(choice);
            string id="hire-"+(hires+1);
            if(!economy.Post("kit:"+id,-HireCost)) return false;
            member.id=id;
            member.joined=clock.Day;
            if(returnedKits>0) returnedKits--;
            int n=Math.Max(team.Length,i+1);
            Array.Resize(ref team,n);
            Array.Resize(ref left,n);
            Array.Resize(ref party,n);
            Array.Resize(ref restOrder,n);
            Array.Resize(ref nextReview,n);
            Array.Resize(ref arrears,n);
            Array.Resize(ref relations.trust,n);
            relations.affinity=ResizeGrid(relations.affinity,n,i);
            nextHelp=ResizeGrid(nextHelp,n,i);
            lastConflict=ResizeGrid(lastConflict,n,i);
            followUp=ResizeGrid(followUp,n,i);
            team[i]=member;
            relations.trust[i]=50;
            nextReview[i]=0;
            left[i]=restOrder[i]=party[i]=false;
            if(friend>=0) Link(i,friend);
            hires++;
            Record("인사",member.DisplayName+" 입사",i);
            Plan();
            return true;
        }

        public bool Trade(int item,int quantity)
        {
            int[] price={3,12,8,5};
            if(item<0 || item>=price.Length || quantity==0 || quantity< -100 || quantity>100) return false;
            int unit=quantity>0?price[item]:Math.Max(1,price[item]/2);
            return economy.Post("market:"+economy.ledger.Count,-unit*quantity,
                item==0?4*quantity:0,item==1?quantity:0,item==2?quantity:0,item==3?quantity:0);
        }

        void ReviewBonds(int day)
        {
            int n=team.Length;
            for(int i=0;i<n;i++) for(int j=i+1;j<n;j++){
                if(left[i] || left[j]) continue;
                int p=i*n+j;
                int score=Math.Min(relations.affinity[p],relations.affinity[j*n+i]);
                if(followUp[p]==0 && score>=10){
                    followUp[p]=day+1;
                    Record("동료",$"#{i+1}·#{j+1} 합동 훈련 약속");
                } else if(followUp[p]>0 && day>=followUp[p] && !Away(i) && !Away(j)){
                    followUp[p]=-1;
                    if(score<10){Record("동료","관계 악화로 훈련 취소",i);continue;}
                    string id="bond:"+team[i].id+":"+team[j].id;
                    relations.Change(id+":a",i,-1,1);
                    relations.Change(id+":b",j,-1,1);
                    bonds++;
                    Record("동료",$"#{i+1}·#{j+1} 훈련 완료 · 신뢰 각 +1");
                }
            }
        }

        // Each route has one open posting. Refresh at dawn or after acceptance.
        public int[] posted={1,1,1};
        public string accepted="";
        public int Risk=>region==0?2:region==1?1:3;
        public int Expires=>posted[region]+1;
        public string OfferId=>$"{region+1}-{posted[region]:000}";
        public string Client=>new[]{"동부 상회","개척 조합","순찰대","서부 길드","은빛 상단"}[(posted[region]*3+region)%5];
        public int Premium=>posted[region]<=1?0:5*((posted[region]+region)%3);
        public int lockedPremium;
        public string Board => $"{OfferId} · {Client} · 위험 {Risk} · {Expires}일 마감";
        void RefreshOffers()
        {
            for(int i=0;i<3;i++)
                if(clock.Day>posted[i]+1 || (i==region && accepted==OfferId)) posted[i]=clock.Day;
        }
    }
}
