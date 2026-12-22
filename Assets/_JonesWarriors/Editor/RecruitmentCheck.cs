using System;
using System.Collections.Generic;
using JohnsWarriors.Domain;
using JohnsWarriors.Infrastructure;
using UnityEngine;

static class RecruitmentCheck
{
    public static void Run(string path)
    {
        var rng=new System.Random(614);
        var pairs=new HashSet<string>();
        var careers=new HashSet<Job>();
        var traits=new HashSet<string>();
        var personalities=new HashSet<string>();
        var taken=new HashSet<string>();
        int elf=0,nature=0,single=0,doubled=0,east=0,leader=0;
        for(int i=0;i<30000;i++){
            taken.Clear();
            var m=Recruitment.Roll(rng,i,taken);
            if(!Recruitment.Valid(m) || m.stats.Length!=5 || Array.Exists(m.stats,x=>x<=0))
                throw new Exception("invalid mercenary");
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
