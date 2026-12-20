using UnityEngine;
using JohnsWarriors.Domain;
using JohnsWarriors.Infrastructure;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        readonly Transform[] beasts=new Transform[2];
        readonly Vector3[] basePositions=new Vector3[5];
        Vector3 baseCamera;
        float baseZoom, phase;
        bool staging;
        Font korean;
        static readonly string[] Jobs={"전사","사냥꾼","사제"};
        static readonly string[] Tasks={"식사","훈련","휴식","대화","치료","대기"};
        static readonly string[] Results={"진행 대기","승리","패배","철수","시간 초과","검문 거부"};
        static readonly string[] Places={"라쿨러스","아르칸달","헤이븐"};
        static readonly string[] Contracts={"상단 호송","사무소 물자 회수","초급 마물 조사"};
        static readonly string[] Strategies={"안전","균형","성과"};

        bool ShowBattle()
        {
            if(!game.InCombat){
                if(staging){
                    view.transform.position=baseCamera;
                    view.orthographicSize=baseZoom;
                    for(int i=0;i<5;i++){
                        crew[i].position=basePositions[i];
                        crew[i].rotation=Quaternion.identity;
                        crew[i].localScale=Vector3.one;
                    }
                    foreach(var b in beasts) b.gameObject.SetActive(false);
                    staging=false;
                }
                return false;
            }
            if(!staging){
                staging=true;
                phase=0;
                baseCamera=view.transform.position;
                baseZoom=view.orthographicSize;
                for(int i=0;i<5;i++) basePositions[i]=crew[i].position;
                view.transform.position=new Vector3(0,0,-10);
                view.orthographicSize=4.4f;
            }
            if(game.pauses==Pause.Combat) phase+=Time.deltaTime*clock.speed;
            var ids=game.Squad;
            for(int i=0;i<5;i++) crew[i].gameObject.SetActive(game.party[i]);
            float swing=Mathf.Sin(Mathf.Clamp01((phase-.86f)*2)*Mathf.PI);
            for(int k=0;k<ids.Length;k++){
                int i=ids[k];
                bool up=game.team[i].hp>0;
                float strike=Mathf.Sin(Mathf.Clamp01((phase-.1f-k*.17f)*2.5f)*Mathf.PI);
                actors[i].flipX=false;
                crew[i].localScale=Vector3.one*1.28f;
                crew[i].position=new Vector3((-1.55f-k*2.05f)*Mathf.Min(1,view.aspect/1.6f)+(up?strike*.8f:0),
                    -1.85f+(k%2)*.48f+(up?.18f*strike:0),0);
                crew[i].rotation=Quaternion.Euler(0,0,up?-strike*7+4*swing:80);
            }
            for(int i=0;i<2;i++){
                beasts[i].gameObject.SetActive(game.enemy[i]>0);
                beasts[i].localScale=Vector3.one*1.56f;
                beasts[i].position=new Vector3((2.05f+2.7f*i)*Mathf.Min(1,view.aspect/1.6f)-swing*.65f,-1.82f+i*.5f,0);
                beasts[i].rotation=Quaternion.Euler(0,0,6*swing-6*Mathf.Sin(Mathf.Clamp01((phase-.45f)*2)*Mathf.PI));
            }
            if(phase>=1.6f && game.pauses==Pause.Combat){
                phase=0;
                game.StepRound();
            }
            return true;
        }

        void BattlePanel()
        {
            GUILayout.BeginArea(new Rect(Screen.width/2-195,98,390,113),GUI.skin.box);
            GUILayout.Label($"{Places[game.region]}  /  {Contracts[game.region]}     제 {game.rounds+1} 라운드 · 최대 12");
            game.policy=(Policy)GUILayout.Toolbar((int)game.policy,Strategies);
            if(GUILayout.Button(game.recall?"철수 요청 완료":"다음 라운드에 철수")) game.recall=true;
            GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(14,Screen.height-133,260,126),GUI.skin.box);
            foreach(int i in game.Squad){
                var m=game.team[i];
                GUILayout.Label($"#{i+1} {Jobs[(int)m.job]}   체력 {m.hp}/{m.maxHp}   렌 {m.ren}");
            }
            GUILayout.Label($"적 체력   ① {Mathf.Max(0,game.enemy[0])}   ② {Mathf.Max(0,game.enemy[1])}");
            GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(Screen.width-310,Screen.height-160,300,150),GUI.skin.box);
            if(game.battle.Count==0) GUILayout.Label("전투 개시  ·  작전 방침을 선택하세요");
            for(int i=Mathf.Max(0,game.battle.Count-5);i<game.battle.Count;i++) GUILayout.Label(game.battle[i]);
            GUILayout.EndArea();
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
