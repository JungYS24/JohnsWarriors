using System;
using System.Collections.Generic;
using JohnsWarriors.Domain;
using JohnsWarriors.Infrastructure;
using UnityEngine;

static class RecruitmentCheck
{
    public static void Run(string path)
    {
        var leisure=new SimulationRunner(916);
        leisure.clock.completed=3;
        var names=new HashSet<string>();
        foreach(var style in "용감 소심 낙천 냉정 탐욕 성실 태만 유쾌 고집 활발 괴짜 호전".Split(' ')){
            leisure.team[0].personality=style;
            leisure.Plan();
            names.Add(leisure.Pastime(0));
            if(leisure.bookings.Count!=0 || leisure.team[0].partner>=0 &&
               leisure.team[leisure.team[0].partner].partner!=0) throw new Exception("free time pairing");
        }
        leisure.restOrder[0]=true;
        leisure.Plan();
        if(names.Count!=12 || leisure.team[0].activity!=Activity.Rest) throw new Exception("free time priorities");
        leisure.party[1]=true;
        leisure.escortDue=9;
        leisure.Plan();
        if(leisure.team[1].partner!=-1 || leisure.team[1].activity!=Activity.Wait) throw new Exception("away");
        Debug.Log("JW FREE TIME PASS | 12 personalities, rest, away");
        var rng=new System.Random(614);
        var pairs=new HashSet<string>();
        var careers=new HashSet<Job>();
        var traits=new HashSet<string>();
        var personalities=new HashSet<string>();
        var taken=new HashSet<string>();
        var colors=new Dictionary<string,(int total,int hair,int eye)>();
        int elf=0,nature=0,single=0,doubled=0,east=0,leader=0;
        for(int i=0;i<30000;i++){
            taken.Clear();
            var m=Recruitment.Roll(rng,i,taken);
            if(!Recruitment.Valid(m) || m.stats.Length!=5 || Array.Exists(m.stats,x=>x<=0))
                throw new Exception("invalid mercenary");
            colors.TryGetValue(m.race,out var c);
            var (hair,eye)=m.race switch {
                "인간"=>(0x895744,0x975735), "엘프"=>(0xE6B861,0x369D75),
                "마족"=>(0x413949,0xC63451), _=>(0x895744,0xD59223)
            };
            colors[m.race]=(c.total+1,c.hair+(m.hairRgb==hair?1:0),c.eye+(m.irisRgb==eye?1:0));
            pairs.Add(m.race+"-"+m.origin);
            careers.Add(m.job);
            personalities.Add(m.personality);
            traits.Add(m.traitA);
            traits.Add(m.traitB);
            if(m.origin=="선호대") east++;
            if(m.traitA=="대주역" || m.traitB=="대주역") leader++;
            if(m.race=="엘프"){ elf++; if(m.origin=="네이처유니온") nature++; }
            int risk=(Recruitment.IsRisk(m.traitA)?1:0)+(Recruitment.IsRisk(m.traitB)?1:0);
            if(risk==1) single++;
            if(risk==2) doubled++;
        }
        Debug.Log($"JW ROLLS pairs={pairs.Count} traits={traits.Count} east={east} lead={leader} elfNature={nature}/{elf} risk={single}/{doubled}");
        if(pairs.Count!=21 || careers.Count!=5 || traits.Count!=32 || personalities.Count!=12 ||
            Math.Abs(nature/(double)elf-.60)>.03 || Math.Abs(single-6900)>400 ||
            Math.Abs(doubled-600)>120 || leader<east*.09) throw new Exception("recruitment distribution");

        foreach(var pair in colors){
            var (h,e)=pair.Key switch { "인간"=>(34,45), "엘프"=>(30,40), "마족"=>(31,40), _=>(32,36) };
            var c=pair.Value;
            if(Math.Abs(100d*c.hair/c.total-h)>3 || Math.Abs(100d*c.eye/c.total-e)>3)
                throw new Exception("palette weights "+pair.Key);
        }
        var hero=new MercenaryState(0,Job.Bard){name=Recruitment.Protagonist};
        Recruitment.AssignColors(hero);
        if(hero.hairRgb!=0 || hero.irisRgb!=0) throw new Exception("hero recolored");
        var old=new SimulationRunner(1234){version=6};
        string legacy=System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(old),
            ",\"(hairRgb|irisRgb)\":[0-9]+","");
        var migrated=SaveService.Upgrade(legacy,6);
        if(JsonUtility.ToJson(migrated)!=JsonUtility.ToJson(new SimulationRunner(1234))) throw new Exception("v6 appearance");
        Debug.Log("JW COLORS PASS | 30000 rolls, 4 races, Leila, v6");
        var game=new SimulationRunner(1234);
        if(!game.Leave(1)) throw new Exception("vacancy");
        SaveService.Save(path,game);
        var copy=SaveService.Load(path,out bool recovered);
        taken.Clear();
        foreach(var m in copy.team) if(!Recruitment.Valid(m) || !taken.Add(m.name)) throw new Exception("founders");
        for(int i=0;i<3;i++){
            var offer=copy.Candidate(i);
            if(!taken.Add(offer.name) || JsonUtility.ToJson(offer)!=JsonUtility.ToJson(game.Candidate(i)))
                throw new Exception("offer reload");
        }
        var chosen=copy.Candidate(2);
        if(recovered || !copy.Hire(2) || copy.team[1]!=chosen || copy.Hire(0))
            throw new Exception("hire identity");
        SaveService.Save(path,copy);
        var hired=SaveService.Load(path,out recovered);
        if(recovered || JsonUtility.ToJson(hired)!=JsonUtility.ToJson(copy)) throw new Exception("hired reload");
        Debug.Log("JW RECRUIT PASS");
    }
}
