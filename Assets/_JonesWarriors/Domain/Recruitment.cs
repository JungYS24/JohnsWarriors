using System;
using System.Collections.Generic;

namespace JohnsWarriors.Domain
{
    public static class Recruitment
    {
        public const string Protagonist="레일라";
        public const string East="선호대";
        static readonly string[] Races={"인간","엘프","마족","수인"};
        static readonly string[] Places={East,"하벤그라드","우버클래스","마국 크라임","라쿨러스제국","아르칸달","GX","헤이븐","네이처유니온"};
        static readonly int[][] Origins={
            new[]{15,15,10,5,20,15,10,5,5},
            new[]{0,15,0,0,0,0,0,25,60},
            new[]{0,15,20,50,0,0,15,0,0},
            new[]{35,15,0,0,10,0,0,20,20}
        };
        static readonly string[] Temper="용감 소심 낙천 냉정 탐욕 성실 태만 유쾌 고집 활발 괴짜 호전".Split(' ');
        static readonly string[] Common={
            "괴력","대주역","슬라이더","자기암시","지휘관","선봉장","기사도","마안","철갑병",
            "천문학자","심리학자","고고학자","수완가","수집가","바이오 헌터","마도학자","채식주의자","미식가",
            "드림이터","책벌레","요리사","동물 애호가","신성교","방랑자","소믈리에"
        };
        static readonly string[] Risks={"사이코패스","반란종자","부두교 장로","도벽","마력중독","험담꾼","도박꾼"};
        static readonly string[] EasternNames=("레이바라 시노우 하나비 케츠 아오린 켄토 카에데 렌지 아카네 유즈키 코하쿠 히비키 "+
            "유키하 세이란 아사히 카즈마 치하야 아오이 류세이 사쿠야 미즈키 하루카 츠키노 나츠키 카이토 이로하 소우마 코토네 신게츠 시구레 키리야 스즈네").Split(' ');
        static readonly string[] Names=("아델린 카이렌 베르딘 루시엔 엘로아 세르반 브리엘 칼릭 실피아 라비엘 아르웬스 벨테르 "+
            "리오넬 플로렌 로데릭 에델린 발렌 드레이븐 코르빈 테오른 메이브 에드린 세릴 엘리아 프레이아 로제타 린델 카르덴 "+
            "세라핀 페리온 레비안 네리사 에일린 파벨 레나드 베라 실반 라에나 미렌 니엘 타린 오르벨 델핀 이벨 카시오 루시엘 펠릭스 렐리아").Split(' ');

        // Each matching background doubles a trait's weight within its pool.
        static readonly string[][] RaceBias={
            new[]{"수완가","지휘관","요리사","도박꾼"},
            new[]{"천문학자","마안","채식주의자","책벌레","험담꾼"},
            new[]{"마도학자","드림이터","자기암시","마력중독"},
            new[]{"괴력","슬라이더","바이오 헌터","방랑자","도벽"}
        };
        static readonly string[][] PlaceBias={
            new[]{"대주역","선봉장"},new[]{"수완가","소믈리에","도박꾼"},new[]{"철갑병","수집가"},
            new[]{"마안","마도학자","부두교 장로"},new[]{"기사도","지휘관","반란종자"},
            new[]{"고고학자","신성교","책벌레"},new[]{"심리학자","바이오 헌터"},
            new[]{"방랑자","동물 애호가","요리사"},new[]{"채식주의자","동물 애호가","천문학자"}
        };

        public static bool IsRisk(string trait)=>Array.IndexOf(Risks,trait)>=0;
        public static bool IsEastern(string name)=>Array.IndexOf(EasternNames,name)>=0;
        public static bool Valid(MercenaryState m)
        {
            int race=Array.IndexOf(Races,m.race), place=Array.IndexOf(Places,m.origin);
            bool Allowed(string t)=>(Array.IndexOf(Common,t)>=0 || IsRisk(t)) && (t!="대주역" || m.origin==East);
            return race>=0 && place>=0 && Origins[race][place]>0 && Array.IndexOf(Temper,m.personality)>=0 &&
                m.traitA!=m.traitB && Allowed(m.traitA) && Allowed(m.traitB) &&
                !string.IsNullOrEmpty(m.name) && m.name!=Protagonist && IsEastern(m.name)==(place==0);
        }

        static int Pick(Random rng,int[] weights)
        {
            int sum=0;
            foreach(int w in weights) sum+=w;
            int roll=rng.Next(sum);
            for(int i=0;i<weights.Length;i++) if((roll-=weights[i])<0) return i;
            throw new InvalidOperationException("Empty recruitment pool");
        }

        static string Trait(Random rng,int race,int place,bool risk,string skip)
        {
            var pool=risk?Risks:Common;
            var weights=new int[pool.Length];
            for(int i=0;i<pool.Length;i++){
                string t=pool[i];
                if(t==skip || (t=="대주역" && place!=0)) continue;
                weights[i]=Array.IndexOf(RaceBias[race],t)>=0?2:1;
                if(Array.IndexOf(PlaceBias[place],t)>=0) weights[i]*=2;
            }
            return pool[Pick(rng,weights)];
        }

        // Order follows Races. Weights per row total 100.
        // Charcoal, chestnut, gold, silver, auburn, ivory, mint, pink, purple, blue, copper, grey, cream.
        static readonly int[] Hair={0x413949,0x895744,0xE6B861,0xB7BFDB,0x9B3845,0xF7F4EF,
            0x9CCFB0,0xE9ABBF,0x775294,0x556DB1,0xD57C40,0x858295,0xEFCEA0};
        static readonly int[][] HairWeights={
            new[]{32,34,22, 6, 6, 0,0,0, 0,0, 0, 0,0},
            new[]{ 0, 0,30,25, 0,27,9,9, 0,0, 0, 0,0},
            new[]{31, 0, 0, 0,26, 9,0,0,25,9, 0, 0,0},
            new[]{ 0,32, 0, 0, 0, 9,0,0, 0,0,28,22,9}
        };
        // Brown, blue, green, amber, violet, red.
        static readonly int[] Iris={0x975735,0x4381CA,0x369D75,0xD59223,0x945ACB,0xC63451};
        static readonly int[][] IrisWeights={
            new[]{45,25,15,12, 3, 0}, new[]{ 5,30,40,10,15, 0},
            new[]{ 4, 8, 3,20,25,40}, new[]{28,12,18,36, 4, 2}
        };

        public static void AssignColors(MercenaryState m)
        {
            if(m.name==Protagonist) return;
            // Stable for regenerated offers and old saves. Do not advance gameplay RNG.
            int seed=m.profile+17;
            unchecked {
                foreach(char c in m.DisplayName) seed=seed*31+c;
                foreach(int value in m.stats) seed=seed*31+value;
            }
            var rng=new Random(seed);
            int row=Math.Max(0,Array.IndexOf(Races,m.race));
            m.hairRgb=Hair[Pick(rng,HairWeights[row])];
            m.irisRgb=Iris[Pick(rng,IrisWeights[row])];
        }

        public static MercenaryState Roll(Random rng,int index,HashSet<string> taken)
        {
            int race=rng.Next(Races.Length),place=Pick(rng,Origins[race]);
            var m=new MercenaryState(index,(Job)rng.Next(5)){
                race=Races[race],origin=Places[place],personality=Temper[rng.Next(Temper.Length)]
            };
            var pool=place==0?EasternNames:Names;
            int start=rng.Next(pool.Length);
            for(int k=0;k<pool.Length;k++){
                string name=pool[(start+k)%pool.Length];
                if(taken.Add(name)){ m.name=name; break; }
            }
            if(m.name==null) throw new InvalidOperationException("No available name");
            int risk=rng.Next(100);
            m.traitA=Trait(rng,race,place,risk>=98,null);
            m.traitB=Trait(rng,race,place,risk>=75,m.traitA);
            for(int i=0;i<m.stats.Length;i++) m.stats[i]+=rng.Next(-2,3);
            AssignColors(m);
            return m;
        }
    }
}
