using System;
using System.Linq;
using JohnsWarriors.Domain;
using JohnsWarriors.Infrastructure;
using UnityEngine;

static class TraitCheck
{
    static void Check(bool pass,string what)
    {
        if(!pass) throw new Exception("trait check: "+what);
    }

    // Controlled combat with no incidental rolls, healing or kills.
    static SimulationRunner Trial(string a="",string b="")
    {
        var s=new SimulationRunner(0){region=1};
        foreach(var m in s.team){
            m.name=m.id;
            m.race="인간";
            m.infection=Blight.타락한존재;
        }
        s.team[0].traitA=a;
        s.team[0].traitB=b;
        s.team[1].race="수인";
        return s;
    }

    static int Hit(string trait,bool duplicate=false)
    {
        var s=Trial(trait);
        if(duplicate) s.team[1].traitA=trait;
        s.region=2;
        s.team[0].stats[1]=40;
        s.team[0].hp=50;
        s.enemy=new[]{300,300};
        s.pauses=Pause.Combat;
        int strike=0;
        s.OnAction=(a,b,d)=>{if(a==0 && b>=10) strike=d;};
        s.StepRound();
        return strike;
    }

    static void Combat()
    {
        int baseline=Hit("");
        foreach(string t in new[]{"괴력","대주역","자기암시","지휘관","선봉장","마안","바이오 헌터","동물 애호가","마력중독"})
            Check(Hit(t)>baseline,t);
        Check(Hit("대주역",true)==baseline && Hit("지휘관",true)==baseline+1,"stacking");
        bool dodge=false,friendly=false,theft=false,revolt=false;
        for(int seed=1;seed<=300;seed++){
            var s=Trial("슬라이더","사이코패스");
            s.recruitmentSeed=seed;
            s.enemy=new[]{300,300};
            s.pauses=Pause.Combat;
            s.StepRound();
            dodge|=s.battle.Any(x=>x.Contains("회피"));
            friendly|=s.battle.Any(x=>x.Contains("동료 공격"));
            var camp=Trial("반란종자","도벽");
            camp.recruitmentSeed=seed;
            camp.relations.trust[0]=30;
            camp.Advance(120,30);
            theft|=camp.economy.cash==677;
            revolt|=camp.relations.trust[1]==46 && camp.restOrder[0];
        }
        Check(dodge && friendly && theft && revolt,"risk triggers");
        var defense=Trial("철갑병","부두교 장로");
        defense.enemy=new[]{300,300};
        defense.pauses=Pause.Combat;
        defense.team[0].hp=80;
        defense.StepRound();
        Check(defense.team[0].hp==78,"armor and curse");
        var knight=Trial("기사도");
        knight.team[1].hp=20;
        knight.enemy=new[]{300,300};
        knight.pauses=Pause.Combat;
        knight.StepRound();
        Check(knight.team[0].hp<100 && knight.team[1].hp>=20,"knight");
    }

    static void Base()
    {
        var s=Trial("채식주의자","미식가");
        s.team[1].traitA="요리사";
        s.team[0].hunger=s.team[0].stress=50;
        s.Advance(30,30);
        Check(s.team[0].hunger==40 && s.team[0].stress==39,"meal");
        s=Trial("마도학자","책벌레");
        s.team[0].ren=0;
        s.team[0].fatigue=60;
        s.team[1].fatigue=60;
        s.team[1].traitA="드림이터";
        s.Advance(60,30);
        Check(s.team[0].xp==3 && s.team[0].ren==20 && s.team[0].fatigue==35 && s.team[1].fatigue==20,"rest");
        s=Trial("심리학자","소믈리에");
        s.team[1].traitA="험담꾼";
        s.team[0].stress=s.team[1].stress=25;
        s.team[0].personality=s.team[1].personality="활발";
        s.Advance(90,30);
        Check(s.relations.affinity[1]==-4 && s.team[1].stress==0,"talk");
    }

    static void Money()
    {
        int[] expected={0,50,100,200,300};
        int k=0;
        foreach(int roll in new[]{19,20,50,75,95})
            Check(SimulationRunner.Winnings(100,roll)==expected[k++],"payout");
        var s=Trial("도박꾼","수완가");
        s.team[1].traitA="도박꾼";
        s.team[1].traitB="수집가";
        s.team[2].traitA="고고학자";
        s.team[2].traitB="방랑자";
        s.team[3].traitA="천문학자";
        Check(s.Dispatch(),"dispatch");
        s.Advance(120,30);
        Check(s.report.gambled && s.report.beforeBet==80 && s.economy.cash==685+s.report.Earned &&
              s.economy.iron==14 && s.economy.wood==21 && s.history.Count(x=>x.Contains("도박"))==1,"payout report");
        Check(s.team[2].fatigue==s.team[1].fatigue-8,"travel");
        s=Trial("도박꾼","천문학자");
        s.Dispatch();
        s.recall=true;
        s.Advance(120,30);
        Check(!s.report.gambled && s.economy.cash==685 && s.team[0].fatigue==30,"recall");
    }

    static void Friends(string path)
    {
        var s=new SimulationRunner(42);
        int i=Array.FindIndex(s.team,m=>!string.IsNullOrEmpty(m.friendId));
        int j=s.Friend(i);
        Check(j>=0 && s.Friend(j)==i,"mutual");
        s.Advance(60,30);
        Check(s.team[i].partner==j && s.team[j].partner==i,"friend priority");
        SaveService.Save(path,s);
        s=SaveService.Load(path,out _);
        s.Advance(60,30);
        Check(s.Friend(i)==j && s.Leave(i) && s.Friend(j)<0 && s.relations.trust[j]==40,"farewell");
        int offer=Enumerable.Range(0,3).First(n=>s.Contact(n)>=0);
        int contact=s.Contact(offer);
        Check(s.Hire(offer) && s.Friend(i)==contact && s.Friend(contact)==i,"reunion");
    }

    static void Career(string path)
    {
        var s=Trial();
        var m=s.team[0];
        m.successes=9; m.fights=49; m.kills=30;
        s.clock.completed=396;
        s.relations.trust[0]=90;
        s.Dispatch();
        s.Advance(120,30);
        Check(m.Earned(Merit.전쟁의화신) && m.Earned(Merit.백전노장) && m.Earned(Merit.파괴병기)
             && m.Earned(Merit.중역) && m.Earned(Merit.고참),"milestones");
        s=Trial();
        m=s.team[0];
        m.failures=9; m.closeCalls=2;
        s.Dispatch();
        s.rounds=1;
        s.recall=true;
        m.hp=10;
        s.team[1].hp=s.team[2].hp=0;
        s.Advance(120,30);
        Check(m.Earned(Merit.사고뭉치) && m.Earned(Merit.죄책감) && m.Earned(Merit.극한직업),"loss");
        bool fire=false,dark=false;
        for(int seed=1;seed<=100 && !(fire && dark);seed++){
            s=new SimulationRunner(seed){region=2};
            s.Dispatch();
            s.Advance(60,30);
            fire|=s.Squad.Any(i=>s.team[i].infection==Blight.마염존속);
            dark|=s.Squad.Any(i=>s.team[i].infection==Blight.타락한존재);
        }
        Check(fire && dark,"infection rolls");
        int actor=Array.FindIndex(s.team,x=>x.infection!=Blight.없음);
        Check(!s.Purify(actor),"away");
        s.Advance(180,30);
        s.team[actor].merits=Merit.고참|Merit.전쟁의화신;
        SaveService.Save(path,s);
        s=SaveService.Load(path,out _);
        int meds=s.economy.medicine;
        s.economy.cash=29;
        Check(!s.Purify(actor) && s.economy.medicine==meds,"cost gate");
        s.economy.cash=30;
        Check(s.Purify(actor) && !s.Purify(actor) && s.economy.cash==0 && s.economy.medicine==meds-1,"cleanse");
        SaveService.Save(path,s);
        s=SaveService.Load(path,out _);
        Check(s.team[actor].infection==Blight.없음 && s.team[actor].cleansed==1 &&
            s.team[actor].Earned(Merit.고참),"persist");
        Check(Trial("신성교").ExposureChance(0)==4,"resistance");
    }

    public static void Run(string file)
    {
        Combat();
        Base();
        Money();
        Friends(file+".friends");
        Career(file+".career");
        Debug.Log("JW TRAITS FRIENDS CAREER PURIFY PASS");
    }
}
