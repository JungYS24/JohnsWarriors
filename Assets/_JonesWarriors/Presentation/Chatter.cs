using JohnsWarriors.Domain;
using UnityEngine;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        readonly Rect[] occupied=new Rect[3];
        readonly bool[] speaking=new bool[10];
        int bubbleCount;
        int BubbleLimit=>magnification<1.35f?1:magnification<2?2:3;

        string TaskName(int i)=>game.LeisureLabel(i)??Tasks[(int)game.team[i].activity];

        string Exchange(int i,int j)
        {
            var m=game.team[i];
            int first=Mathf.Min(i,j);
            bool reply=i!=Opener(first,Mathf.Max(i,j));
            int turn=(int)(((float)clock.elapsed+first*.47f)/5.6f)+clock.Day;
            int n=game.team.Length;
            int affinity=Mathf.Min(game.relations.affinity[i*n+j],game.relations.affinity[j*n+i]);
            if(m.activity==Activity.Train) return reply?"좋아. 먼저 들어와!":"한 판 더 어때?";
            if(game.arrears[i]>0 || game.arrears[j]>0) return reply?"같이 물어보자.":"밀린 급여, 받았어?";
            if(game.team[reply?j:i].injury>0 || game.team[reply?j:i].hp<game.team[reply?j:i].maxHp)
                return reply?"의무실까지 같이 갈게.":"상처가 또 욱신거려.";
            if(affinity<0) return reply?"…일 얘기만 해.":"잠깐 얘기 좀 할까?";
            if(game.Friend(i)==j && turn%3!=0)
                return turn%3==1 ? (reply?"그 비를 어떻게 잊어.":"첫 파견 기억나?") :
                    (reply?"늘 그랬듯이.":"내 뒤를 맡아 줄래?");
            if(affinity>=20) return reply?"네가 간다면 나도!":"다음에도 같이 갈까?";
            if(turn%3==0) return reply?"끝나고 같이 보자.":"새 의뢰 봤어?";
            if(turn%3==1) return reply?"응, 한 그릇 더 먹었어.":"오늘 수프 괜찮지?";
            return reply?"좋아, 내가 살게.":"차 한잔할래?";
        }

        string Remark(int i)
        {
            var m=game.team[i];
            if(game.arrears[i]>0) return "월급은 언제 나오지?";
            if(m.infection!=Blight.없음) return "마력이 심상치 않아…";
            if(m.activity==Activity.Treat) return "붕대를 좀 더 감아 줘.";
            if(m.injury>0 || m.hp*2<m.maxHp) return "아직도 욱신거리네…";
            if(m.hunger>=60 || m.missed>0) return "배에서 소리가 나…";
            if(m.fatigue>=70) return "눈이 자꾸 감겨…";
            if(m.stress>=70) return "잠깐 혼자 있고 싶어.";
            if(game.relations.trust[i]<20) return "여기 계속 있어도 될까?";
            bool alt=((int)(clock.elapsed/9)+clock.Day+i)%2==0;
            if(clock.Slot==4){
                if(game.LeisureLabel(i)=="훈련 대기") return "다음은 내 차례야.";
                return game.Pastime(i) switch {
                    "검술 연습"=>"한 발 더 앞으로!",
                    "혼자 쉬기"=>"여긴 조용해서 좋아.",
                    "간식 시간"=>"디저트 배는 따로지!",
                    "작전 연구"=>"이 길이 더 짧군.",
                    "보수 확인"=>"수당까지 합치면…",
                    "장비 손질"=>"칼날부터 닦아 두자.",
                    "낮잠"=>"딱 오 분만…",
                    "말 걸기"=>"다들 어디 갔지?",
                    "단골 자리"=>"역시 이 자리가 좋아.",
                    "순찰"=>"한 바퀴 더 돌까?",
                    "탐색"=>"벽 안에서 소리가 나.",
                    "대련 신청"=>"나랑 겨뤄 볼 사람?",
                    _=>"잠깐 쉬자."
                };
            }
            return m.activity switch {
                Activity.Eat when m.personality=="탐욕"=>"곱빼기도 공짜지?",
                Activity.Eat when m.personality=="유쾌"=>"맛있는 냄새가 나!",
                Activity.Eat=>alt?"잘 먹겠습니다!":"따뜻할 때 먹자.",
                Activity.Train=>alt?"이번엔 정확하게.":"한 번만 더!",
                Activity.Rest=>alt?"기지개나 켜 볼까.":"잠시 쉬어 가자.",
                _=>"다음 의뢰는 뭘까?"
            };
        }

        void Chatter()
        {
            System.Array.Clear(speaking,0,speaking.Length);
            bubbleCount=0;
            if(!smoke && !staging && game.pending.Count==0 && !menuOpen){
                int n=game.team.Length;
                int start=((int)(clock.elapsed/5.6)+clock.Day-1)%n;
                for(int pass=0;pass<2 && bubbleCount<BubbleLimit;pass++)
                    for(int k=0;k<n && bubbleCount<BubbleLimit;k++){
                        int i=(k+start)%n;
                        var m=game.team[i];
                        if(!Seated(i) || m.hp<=0 || game.left[i] || game.Away(i)) continue;
                        bool pair=m.partner>=0;
                        if(pair!=(pass==0)) continue;
                        if(pair?!Speaker(i):Mathf.Repeat((float)clock.elapsed+i*2.2f,9)>3.4f) continue;
                        if(PlaceBubble(i,pair?Exchange(i,m.partner):Remark(i),pair)){
                            speaking[i]=true;
                            bubbleCount++;
                        }
                    }
            }
            for(int k=bubbleCount;k<3;k++) Visible(ui.speech[k].transform.parent,false);
        }

        bool PlaceBubble(int i,string line,bool pair)
        {
            var unit=crew[i];
            Vector3 head=view.WorldToScreenPoint(unit.position+Vector3.up*(unit.localScale.y*1.92f))/UiScale;
            float width=Mathf.Clamp(line.Length*15+24,110,218);
            float right=UiWidth-(manageOpen?322:8);
            float x=Mathf.Clamp(head.x,width/2+8,right-width/2);
            float y=head.y+10;
            if(head.x<6 || head.x>right || Mathf.Abs(x-head.x)>width*.4f ||
                y<45 || y>UiHeight-87 || (HasSelection && x-width/2<476 && y>UiHeight-213) ||
                (manageOpen && x-width/2<432 && y>UiHeight-130)) return false;
            var box=new Rect(x-width/2-4,y-9,width+8,46);
            for(int k=0;k<bubbleCount;k++) if(occupied[k].Overlaps(box)) return false;
            occupied[bubbleCount]=box;
            var label=ui.speech[bubbleCount];
            var panel=(RectTransform)label.transform.parent;
            panel.anchoredPosition=new Vector2(x,y);
            panel.sizeDelta=new Vector2(width,32);
            ui.tails[bubbleCount].anchoredPosition=new Vector2(head.x-x,1);
            label.color=pair?new Color(.17f,.24f,.3f):new Color(.26f,.16f,.15f);
            Write(label,line);
            Visible(panel,true);
            return true;
        }
    }
}
