using UnityEngine;
using JohnsWarriors.Domain;
using JohnsWarriors.Infrastructure;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        [SerializeField, Tooltip("Optional scene actors. Empty slots use the built-in sprite enemies.")]
        Transform[] enemyRoots=new Transform[2];
        readonly Transform[] beasts=new Transform[2];
        readonly Vector3[] basePositions=new Vector3[10];
        Vector3 baseCamera;
        float baseZoom, phase;
        bool staging;
        Font korean;
        static readonly string[] Jobs={"탱커","아처","바드","딜러","메이지"};
        static readonly string[] Tasks={"식사","훈련","휴식","대화","치료","대기"};
        static readonly string[] Results={"진행 대기","승리","패배","철수","시간 초과","검문 거부"};
        static readonly string[] Places={"라쿨러스","아르칸달","헤이븐"};
        static readonly string[] Contracts={"상단 호송","사무소 물자 회수","초급 마물 조사"};

        const float SpineFps=30f;
        // Only procedural effects use the legacy normalized contact point.
        static float StrikeTime(string clip,float duration) => clip switch {
            "Atteck_1"=>25f/SpineFps,
            "Atteck_2"=>30f/SpineFps,
            _=>Contact*duration
        };

        static float CueAt(float seconds,float strike,float duration) =>
            seconds<strike ? Contact*seconds/strike :
                Mathf.Lerp(Contact,1,Mathf.InverseLerp(strike,duration,seconds));

        (string clip,float duration,float strike) CurrentAttack {
            get {
                var a=actions[beatIndex];
                var rig=actors[a.actor].Rig;
                if(rig==null) return (null,.56f,Contact*.56f);
                string clip=rig.AttackClip(game.rounds+a.actor,a.damage<=0);
                float duration=rig.Duration(clip);
                return (clip,duration,StrikeTime(clip,duration));
            }
        }

        float CueProgress {
            get {
                var attack=CurrentAttack;
                return CueAt(phase,attack.strike,attack.duration);
            }
        }
        readonly System.Collections.Generic.List<(int actor,int target,int damage,int hp)> actions=new();
        readonly int[] shownHp=new int[12];
        SimulationRunner playback;
        int beatIndex;
        bool Playing => playback==game && beatIndex<actions.Count;
        int Health(int id) => id<10?(id<game.team.Length?game.team[id].hp:0):game.enemy[id-10];

        void BeginRound()
        {
            playback=game;
            actions.Clear();
            beatIndex=0;
            phase=0;
            for(int i=0;i<12;i++) shownHp[i]=Health(i);
            game.OnAction=(a,b,d)=>actions.Add((a,b,d,Health(b)));
            try { game.StepRound(); }
            finally { game.OnAction=null; }
        }

        void Animate(int id, int index, Vector3 pos, float facing)
        {
            var actor=actors[index];
            int frame=0;
            actor.SetTint(Color.white);
            if(Playing){
                var action=actions[beatIndex];
                float t=CueProgress;
                if(id==action.actor){
                    frame=t<Contact?3:t<.82f?4:0;
                    pos=Approach(id,pos,t,facing);
                }
                if(id==action.target && t>=Contact){
                    shownHp[id]=action.hp;
                    if(action.damage>0 && t<.92f){
                        frame=5;
                        pos.x-=facing*.24f*Mathf.Sin((t-Contact)*5.6f);
                    } else if(action.damage<=0) actor.SetTint(new Color(.62f,1,.83f));
                }
            }
            if(actor.Rig!=null){
                if(Playing && id==actions[beatIndex].actor)
                    actor.Rig.Attack(CurrentAttack.clip,phase,CueProgress,actions[beatIndex].damage<=0);
                else actor.Rig.Loop("Idle");
                if(frame==5) actor.SetTint(new Color(1,.62f,.62f));
            } else actor.SetFrame(frames[index,frame]);
            actor.Root.position=pos;
            actor.Rotate(shownHp[id]<=0 && frame!=5 ? 75*facing : 0);
        }

        bool ShowBattle()
        {
            if(!game.InCombat && !Playing){
                if(staging){
                    view.transform.position=baseCamera;
                    view.orthographicSize=baseZoom;
                    for(int i=0;i<game.team.Length;i++){
                        crew[i].position=basePositions[i];
                        actors[i].Rig?.Loop("Idle");
                        actors[i].Rotate(0);
                        actors[i].SetTint(Color.white);
                        actors[i].SetFrame(frames[i,0]);
                        actors[i].Scale(1);
                    }
                    foreach(var b in beasts) b.gameObject.SetActive(false);
                    if(cue) cue.enabled=false;
                    staging=false;
                }
                return false;
            }
            if(!staging){
                staging=true;
                phase=0;
                for(int i=0;i<12;i++) shownHp[i]=Health(i);
                baseCamera=view.transform.position;
                baseZoom=view.orthographicSize;
                for(int i=0;i<game.team.Length;i++) basePositions[i]=crew[i].position;
                view.transform.position=new Vector3(0,0,-10);
                view.orthographicSize=4.4f;
            }
            if((game.pauses & ~Pause.Combat)==Pause.None){
                phase+=Time.deltaTime*clock.speed;
                while(Playing && phase>=CurrentAttack.duration){
                    phase-=CurrentAttack.duration;
                    var done=actions[beatIndex++];
                    shownHp[done.target]=done.hp;
                }
                if(!Playing && phase>=.65f && game.InCombat) BeginRound();
            }
            var ids=game.Squad;
            for(int i=0;i<game.team.Length;i++) crew[i].gameObject.SetActive(game.party[i]);
            float width=Mathf.Min(1,view.aspect/1.68f);
            // Keep feet on the open ground, above the foreground and combat panels.
            float front=BattleArt==ruins ? -1.78f : -1.97f;
            const float rowGap=.46f;
            for(int k=0;k<ids.Length;k++){
                int i=ids[k];
                actors[i].FaceLeft(false);
                actors[i].Scale(1.34f*width);
                formation[i]=new Vector3((-1.42f-k*2.08f)*width,front+(k%2)*rowGap,0);
            }
            for(int i=0;i<2;i++){
                bool impact=Playing && actions[beatIndex].target==10+i;
                beasts[i].gameObject.SetActive(shownHp[10+i]>0 || impact);
                actors[i+10].Scale(1.32f*width);
                formation[i+10]=new Vector3((2.13f+2.98f*i)*width,front+i*rowGap,0);
            }
            foreach(int id in ids) Animate(id,id,formation[id],1);
            for(int id=10;id<12;id++) Animate(id,id,formation[id],-1);
            ShowCue();
            return true;
        }

        void BattlePanel()
        {
            var v=ui.arena;
            Write(v.round,$"{Places[game.region]}  /  {Contracts[game.region]}     제 {(Playing?game.rounds:game.rounds+1)} 라운드 · 최대 12");
            Highlight(v.policy,(int)game.policy);
            Caption(v.recall,game.recall?"철수 요청 완료":"다음 라운드에 철수");
            string health="";
            foreach(int i in game.Squad){
                var m=game.team[i];
                health+=$"#{i+1} {Jobs[(int)m.job]}   체력 {shownHp[i]}/{m.maxHp}   렌 {m.ren}\n";
            }
            Write(v.health,health+$"적 체력   ① {Mathf.Max(0,shownHp[10])}   ② {Mathf.Max(0,shownHp[11])}");
            int visible=game.battle.Count-(Playing?actions.Count-beatIndex-1:0);
            string log=visible==0?"전투 개시  ·  작전 방침을 선택하세요":"";
            for(int i=Mathf.Max(0,visible-5);i<visible;i++) log+=game.battle[i]+"\n";
            Write(v.log,log.TrimEnd());
        }

        void ImportOld()
        {
            try{
                string[] keys={"JW.Spike.Clock.v1","JW.Outpost.v1","JW.Outpost.v2"};
                for(int i=2;i>=0;i--){
                    if(!PlayerPrefs.HasKey(keys[i])) continue;
                    game=SaveService.Upgrade(PlayerPrefs.GetString(keys[i]),i);
                    game.interactive=true;
                    selected=-1;
                    notice="이전 완료 · 저장할 슬롯을 선택하세요";
                    return;
                }
                notice="이전할 기록이 없습니다";
            } catch(System.Exception){ notice="이전 실패 · 원본 유지"; }
        }
    }
}
