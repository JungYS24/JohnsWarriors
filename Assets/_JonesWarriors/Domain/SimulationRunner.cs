using System;

namespace JohnsWarriors.Domain
{
    [Flags] public enum Pause { None=0, User=1, Event=2, Combat=4 }
    public enum Job { Tank=0, Archer=1, Bard=2, Dealer=3, Mage=4 }
    public enum Activity { Eat, Train, Rest, Talk, Treat, Wait }

    [Serializable]
    public partial class MercenaryState
    {
        public string id;
        public string name,race,origin,personality,traitA,traitB;
        public bool Legacy=>string.IsNullOrEmpty(name);
        public string DisplayName=>Legacy?SimulationRunner.Name(profile):name;
        public string Traits=>Legacy?SimulationRunner.Traits(profile):traitA+" · "+traitB;
        public int profile, joined=1;
        // Store RGB values, independent of future palette order. Brows follow the hair.
        public int hairRgb, irisRgb;
        public Job job;
        public int hp, maxHp, ren, maxRen, hunger, missed, fatigue=10, stress, xp;
        public int[] stats;
        public Activity activity;
        public bool treatment;
        public int partner=-1, injury;

        public MercenaryState(int index, Job role)
        {
            profile=index;
            id="merc-"+(index+1);
            job=role;
            hp=maxHp=role==Job.Tank?100:role==Job.Archer?80:role==Job.Dealer?90:70;
            ren=maxRen=role==Job.Tank?30:role is Job.Archer or Job.Dealer?40:70;
            stats=role switch {
                Job.Tank=>new[]{12,8,5,12,7},
                Job.Archer=>new[]{7,13,8,8,7},
                Job.Dealer=>new[]{14,11,5,8,6},
                Job.Mage=>new[]{4,9,15,6,10},
                _=>new[]{5,7,13,7,10}
            };

        }
    }

    [Serializable]
    public class EconomySystem
    {
        public int cash=700, rations=140, medicine=8, debt;
        public int iron=12, wood=20, beds=5, swords;
        public System.Collections.Generic.List<string> ledger=new();

        public bool Post(string id,int silver,int food=0,int meds=0,int iron=0,int wood=0,
                         int swords=0,int beds=0,bool mandatory=false)
        {
            if(ledger.Exists(line=>line.StartsWith(id+"|",StringComparison.Ordinal)) ||
               (!mandatory && cash+silver<0) || rations+food<0 || medicine+meds<0 ||
               this.iron+iron<0 || this.wood+wood<0) return false;
            int owed=Math.Max(0,-cash-silver);
            cash+=silver+owed;
            debt+=owed;
            rations+=food;
            medicine+=meds;
            this.iron+=iron;
            this.wood+=wood;
            this.swords+=swords;
            this.beds+=beds;
            ledger.Add($"{id}|silver {silver+owed} debt {owed} food {food} med {meds} iron {iron} wood {wood} swords {swords} beds {beds}");
            return true;
        }
        public void Charge(int amount)
        {
            if(amount<0) throw new ArgumentOutOfRangeException();
            Post("expense:"+ledger.Count,-amount,mandatory:true);
        }
    }

    [Serializable]
    public partial class SimulationRunner
    {
        public const int CurrentVersion=7;
        public int version=CurrentVersion;
        public SimulationClock clock=new();
        public Pause pauses;
        public EconomySystem economy=new();
        public MercenaryState[] team;
        public int recruitmentSeed;

        public SimulationRunner():this(Guid.NewGuid().GetHashCode()|1,true) {}
        public SimulationRunner(int seed):this(seed,false) {}

        SimulationRunner(int seed,bool solo)
        {
            recruitmentSeed=seed;
            team=new MercenaryState[solo?1:5];
            // Seed zero is reserved for pre-v5 save defaults and historical regression fixtures.
            if(seed==0){
                for(int i=0;i<team.Length;i++){
                    team[i]=new MercenaryState(i,(Job)(i%3));
                    Recruitment.AssignColors(team[i]);
                    for(int j=0;j<5;j++) team[i].stats[j]+=(i+j)%5-2;
                }
                return;
            }
            var rng=new Random(seed);
            var taken=new System.Collections.Generic.HashSet<string>();
            for(int i=0;i<team.Length;i++) team[i]=Recruitment.Roll(rng,i,taken);
            if(solo){
                left=new bool[1];
                party=new[]{true};
                restOrder=new bool[1];
                nextReview=new int[1];
                arrears=new int[1];
                relations.trust=new[]{50};
                relations.affinity=new int[1];
                nextHelp=new int[1];
                lastConflict=new int[1];
                followUp=new int[1];
                return;
            }
            int first=rng.Next(5);
            Link(first,(first+1+rng.Next(4))%5);
        }

        public void Advance(double seconds, double length)
        {
            if(pauses==Pause.None) clock.Advance(seconds,length,Finish,()=>pauses==Pause.None);
        }

        // The completed slot and roster are saved together. No partial tick saves.
        void Finish(int tick)
        {
            int slot=(tick-1)%4+1;
            int day=(tick-1)/4+1;
            bool shortage=false;
            for(int i=0;i<team.Length;i++){
                if(left[i]) continue;
                var m=team[i];
                string key=m.id+":"+day;
                if(Away(i)) supplies--;
                else if(!economy.Post(key+":"+slot,0,-1)) m.missed++;
                else if(slot==1) Meal(i);
                if(slot==4){
                    if(m.missed>0){ shortage=true; missedMeals+=m.missed; }
                    if(m.missed>0) Record("E01","배급 누락",i);
                    if(m.missed>0) relations.Change("hungry:"+key,i,-1,Has(i,"충직함")?-2:-3);
                    int delta=(int)Math.Round((-100+55*m.missed)/4d,MidpointRounding.AwayFromZero);
                    m.hunger=Math.Clamp(m.hunger+delta,0,100);
                    if(m.hunger>=80) m.hp=Math.Max(0,m.hp-5);
                    m.missed=0;
                    if(Away(i)){
                        m.fatigue=Math.Min(100,m.fatigue+25-(Has(i,"방랑자")?8:0)-(Has(i,"천문학자")?5:0));
                        m.stress=Math.Min(100,m.stress+(region==2 && Has(i,"겁이 많음")?10:5));
                    }
                }
                if(slot==2 && !Away(i)) CompleteAssignment(m,i,key);
                if(slot==3 && m.partner>=0)
                    relations.Change("talk:"+key+":"+m.partner,i,m.partner,2);
            }
            if(slot==2) for(int i=0;i<team.Length;i++){
                if(AtBase(i) && team[i].activity==Activity.Rest) RestEffects(i);
            }
            if(slot==3){
                for(int i=0;i<team.Length;i++)
                    if(AtBase(i) && team[i].partner>=0) Conversation(i,team[i].partner,team[i].id+":"+day);
                CheckConflict();
            }
            Resolve(tick);
            if(slot==4){
                ReviewBonds(day);
                if(day%7==0) for(int i=0;i<team.Length;i++){
                    if(left[i]) continue;
                    string id="pay:"+team[i].id+":"+day;
                    int due=10*Math.Min(7,day-Math.Max(1,team[i].joined)+1);
                    bool paid=economy.cash>=due;
                    if(!paid){
                        arrears[i]+=due-economy.cash;
                        Record("E02","급여 체불",i);
                    }
                    if(economy.Post(id,-due,mandatory:true)) relations.Change(id,i,-1,paid?5:Has(i,"충직함")?-7:Has(i,"탐욕")?-10:-8);
                }
                economy.Post("upkeep:"+day,-15,mandatory:true);
                for(int i=0;i<team.Length;i++){
                    restOrder[i]=false;
                    if(!left[i]){
                        ReviewCareer(i,day);
                        if(!Away(i)) CampRisks(i,day);
                    }
                    if(!left[i] && !Away(i) && relations.trust[i]<20 && day>=nextReview[i]){
                        nextReview[i]=day+3;
                        restOrder[i]=true;
                        Record("E08","퇴사 요청",i);
                        Ask("E08",i,-1,$"#{i+1} 퇴사 요청","휴식 제안","퇴사 및 장비 반환");
                    }
                }
                if(shortage) Ask("E01",-1,-1,"식량 부족","5식 구매 (15실링)","보류");
                if(queued){
                    queued=false;
                    dispatchFailed=!Dispatch();
                }
                RefreshOffers();
            }
            Plan();
        }

        public bool queued, dispatchFailed;
        void CompleteAssignment(MercenaryState m,int i,string key)
        {
            switch(m.activity)
            {
                case Activity.Train:
                    m.fatigue=Math.Min(100,m.fatigue+15);
                    m.xp+=5+(Has(i,"마도학자")?3:0);
                    break;
                case Activity.Rest:
                    m.fatigue=Math.Max(0,m.fatigue-30);
                    m.stress=Math.Max(0,m.stress-10);
                    m.hp=Math.Min(m.maxHp,m.hp+3);
                    m.ren=Math.Min(m.maxRen,m.ren+10);
                    break;
                case Activity.Treat:
                    if(!economy.Post("care:"+key,0,meds:-1)) break;
                    relations.Change("care:"+m.id+":"+m.injury,i,-1,3);
                    m.fatigue=Math.Max(0,m.fatigue-20);
                    m.hp=Math.Min(m.maxHp,m.hp+12);
                    m.treatment=false;
                    break;
            }
        }
    }
}
