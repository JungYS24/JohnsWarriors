using JohnsWarriors.Infrastructure;
using UnityEngine;
using JohnsWarriors.Domain;
namespace JohnsWarriors.Presentation
{
    public partial class Outpost : MonoBehaviour
    {
        public Camera view;
        public Transform[] crew;
        [Min(1)] public float slotSeconds = 30;
        SimulationRunner game = new();
        SimulationClock clock => game.clock;
        bool smoke, showLedger;
        void Awake()
        {
            SetupSprites();
            game.interactive=true;
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-jwDemo")){
                tab=3;
                game.pauses|=Pause.User;
            }
            smoke=System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-jwSmoke");
            for(int i=0;i<crew.Length;i++) crew[i].gameObject.SetActive(smoke || i<game.team.Length);
        }
        int selected = -1, confirm=-1;
        int slot=1, tab;
        string notice="";
        Vector2 scroll;
        string PathForSlot => System.IO.Path.Combine(UnityEngine.Application.persistentDataPath,$"outpost-{slot}.json");

        void Store(bool write)
        {
            try {
                if(write){
                    SaveService.Save(PathForSlot,game);
                    notice="저장 완료";
                } else {
                    stopAfterBattle=false;
                    game=SaveService.Load(PathForSlot,out bool recovered);
                    notice=recovered?"백업 복구 완료":"불러오기 완료";
                    selected=confirm=-1;
                }
            } catch(System.Exception e){ notice=e is System.NotSupportedException?"지원하지 않는 저장 버전":"저장 파일 또는 경로를 확인하세요"; }
        }

        void Navigate(Vector3 move, float seconds, float zoom)
        {
            float size=view.orthographicSize=Mathf.Clamp(view.orthographicSize-zoom,3,6);
            var p=view.transform.position+new Vector3(move.x,move.z,0).normalized*(8*seconds);
            float dx=Mathf.Max(0,(camp.bounds.size.x*1.05f/2-size*view.aspect)/.82f);
            float dy=(6.3f-size)/.82f;
            view.transform.position=new Vector3(Mathf.Clamp(p.x,-dx,dx),Mathf.Clamp(p.y,-dy,dy),-10);
        }

        void SelectAt(Ray ray)
        {
            selected=-1;
            Vector3 point=ray.GetPoint(-ray.origin.z/ray.direction.z);
            for(int i=0;i<crew.Length;i++){
                if(!crew[i].gameObject.activeSelf) continue;
                var local=crew[i].InverseTransformPoint(point);
                if(Mathf.Abs(local.x)>.78f || local.y<0 || local.y>1.85f) continue;
                if(selected<0 || actors[i].sortingOrder>actors[selected].sortingOrder) selected=i;
            }
        }

        bool OverPanel(Vector2 position)
        {
            var p=new Vector2(position.x,Screen.height-position.y)/UiScale;
            return p.x>=UiWidth-310 || p.y<=62 || (p.x<560 && p.y<95) ||
                   (selected>=0 && p.x<455 && p.y<=177);
        }

        float MapX(float x)
        {
            float right=Mathf.Clamp(6*view.aspect*(1-620/UiWidth)-1.25f,1.6f,6.1f);
            return Mathf.Lerp(-6.6f,right,Mathf.InverseLerp(-7.1f,6.1f,x));
        }

        void Update()
        {
            if(stopAfterBattle && !game.InCombat && !Playing){
                stopAfterBattle=false;
                game.pauses|=Pause.User;
            }
            if(!Playing) game.Advance(Time.deltaTime, slotSeconds);
            if(ShowBattle()) return;
            if(game.pending.Count==0){
                bool overlay=OverPanel(Input.mousePosition);
                Navigate(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")),
                    Time.deltaTime,overlay?0:Input.mouseScrollDelta.y);
                if(Input.GetMouseButtonDown(0) && !overlay)
                    SelectAt(view.ScreenPointToRay(Input.mousePosition));
            }
            for (int i=0;i<crew.Length;i++)
            {
                var unit = crew[i];
                bool newlyShown=!unit.gameObject.activeSelf;
                if(!smoke) unit.gameObject.SetActive(i<game.team.Length && !game.left[i] && !game.Away(i));
                if(!unit.gameObject.activeSelf) continue;
                if(!smoke){
                    var m=game.team[i];
                    float lane=m.activity switch {
                        Activity.Train=>-3, Activity.Rest=>1, Activity.Treat=>2,
                        Activity.Talk=>-1, Activity.Eat=>-1.6f, _=>-1
                    };
                    var goal=new Vector3(lane+(i%5-2)*2.05f,-2.25f+(i%2)*1.55f-i/5*2.5f,0);
                    if(m.partner>=0){
                        int first=Mathf.Min(i,m.partner);
                        goal=new Vector3(first%5*2.3f-5+(i==first?-.95f:.95f),-1.75f-first/5*2.3f,0);
                    }
                    goal.x=MapX(goal.x);
                    if((clock.completed==0 && clock.elapsed==0) || (i>=5 && newlyShown)) unit.position=goal;
                    if(game.pauses==Pause.None && clock.speed>0){
                        if(Mathf.Abs(goal.x-unit.position.x)>.05f) actors[i].flipX=goal.x<unit.position.x;
                        else if(m.partner>=0) actors[i].flipX=i>m.partner;
                        var previous=unit.position;
                        unit.position=Vector3.MoveTowards(unit.position,goal,Time.deltaTime*clock.speed*3);
                        Walk(i,Vector3.Distance(previous,unit.position));
                    }
                }
                unit.localScale = Vector3.one * (selected == i ? 1.12f : 1);
                float x = (i%5-2)*2.5f + Mathf.Sin((float)(clock.elapsed / slotSeconds * Mathf.PI * 4)+i);
                if(smoke) unit.position=new Vector3(x,(i<5?-1:1)*(clock.elapsed<slotSeconds/4?1.5f:-1.5f)-.7f,0);
            }
        }

        void CaptureView(string name)
        {
            var target=RenderTexture.GetTemporary(960,540,24);
            var former=RenderTexture.active;
            view.targetTexture=target;
            view.Render();
            RenderTexture.active=target;
            var pixels=new Texture2D(960,540,TextureFormat.RGB24,false);
            pixels.ReadPixels(new Rect(0,0,960,540),0,0);
            pixels.Apply();
            var logs=System.IO.Path.GetDirectoryName(UnityEngine.Application.consoleLogPath);
            if(!string.IsNullOrEmpty(logs))
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(logs,"JW-"+name+".png"),pixels.EncodeToPNG());
            view.targetTexture=null;
            RenderTexture.active=former;
            RenderTexture.ReleaseTemporary(target);
            Destroy(pixels);
        }

        System.Collections.IEnumerator Start()
        {
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-jwLayout")){
                yield return CheckLayout();
                yield break;
            }
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-jwCampaign")){
                Time.captureFramerate=60;
                game.clock.speed=0;
                game.queued=true;
                yield return null;
                CaptureView("camp");
                yield return null;
                bool valid=crew[4].gameObject.activeSelf && !crew[5].gameObject.activeSelf;
                game.clock.speed=1;
                game.Advance(120,30);
                game.clock.speed=0;
                yield return null;
                valid &= game.pending.Count==1 && game.pauses==Pause.Event;
                game.Decide(true);
                valid &= !crew[0].gameObject.activeSelf && crew[3].gameObject.activeSelf;
                game=JsonUtility.FromJson<SimulationRunner>(JsonUtility.ToJson(game));
                game.clock.speed=1;
                game.Advance(240,30);
                valid &= game.InCombat && korean!=null && korean.HasCharacter('전');
                yield return null;
                yield return null;
                CaptureView("battle");
                yield return null;
                valid &= scenery.sprite==pass && staging && beasts[0].gameObject.activeSelf;
                game.clock.speed=3;
                bool windup=false, strike=false, hurt=false;
                for(int frame=0;(game.InCombat || Playing) && frame<1200;frame++){
                    yield return null;
                    for(int i=0;i<12;i++){
                        windup |= actors[i].sprite==frames[i,3];
                        strike |= actors[i].sprite==frames[i,4];
                        hurt |= actors[i].sprite==frames[i,5];
                    }
                }
                Debug.Log($"JW playback {windup} {strike} {hurt} ready={valid} rounds={game.rounds} playing={Playing} combat={game.InCombat}");
                valid &= windup && strike && hurt;
                valid &= !game.InCombat && !Playing && game.rounds>0;
                game.Advance(0,30);
                game.clock.speed=0;
                yield return null;
                valid &= crew[0].gameObject.activeSelf && game.escortDone && game.economy.cash==943;
                Debug.Log($"JW CAMPAIGN {valid} cash={game.economy.cash} day={clock.Day} done={game.escortDone}");
                UnityEngine.Application.Quit(valid?0:1);
                yield break;
            }
            if (!smoke) yield break;
            clock.speed=0;
            clock.elapsed=slotSeconds/8;
            yield return null;
            yield return null;
            bool clear=actors[0].sortingOrder>actors[5].sortingOrder;
            clock.elapsed=3*slotSeconds/8;
            yield return null;
            yield return null;
            var target = RenderTexture.GetTemporary(1280,720,24);
            view.targetTexture=target;
            view.Render();
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for(int frame=0;frame<120;frame++) view.Render();
            timer.Stop();
            Debug.Log($"JW 120 renders {timer.Elapsed.TotalMilliseconds/120:F3} ms/call");
            var origin=view.transform.position;
            Navigate(Vector3.right, .5f, 100);
            bool controls=view.orthographicSize==3 && view.transform.position==origin+4*Vector3.right;
            Navigate(Vector3.left,.5f,-100);
            controls &= view.orthographicSize==6 && view.transform.position==origin;
            Physics.SyncTransforms();
            for(int i=0;i<crew.Length;i++){
                SelectAt(view.ViewportPointToRay(view.WorldToViewportPoint(crew[i].position+Vector3.up)));
                controls &= selected==i;
            }
            Debug.Log($"JW controls {controls}");
            view.targetTexture=null;
            RenderTexture.ReleaseTemporary(target);
            bool ok=FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length==0 && controls && clear && actors[0].sortingOrder<actors[5].sortingOrder && crew.Length==10 && System.Array.TrueForAll(crew,
                unit=>System.Array.Exists(unit.GetComponentsInChildren<Renderer>(),r=>r.enabled && r.isVisible));
            Debug.Log($"JW SMOKE {ok} clear={clear} reversed={actors[0].sortingOrder<actors[5].sortingOrder}");
            UnityEngine.Application.Quit(ok?0:1);
        }

        float UiScale => Mathf.Min(Screen.width/1024f,Screen.height/720f);
        float UiWidth => Screen.width/UiScale;
        float UiHeight => Screen.height/UiScale;

        void OnGUI()
        {
            GUI.matrix=Matrix4x4.Scale(new Vector3(UiScale,UiScale,1));
            ApplyTheme();
            GUILayout.BeginArea(new Rect(12,12,760,48),GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"제 {clock.Day}일   S{clock.Slot}   {clock.elapsed:00}초   |   {((game.pauses & ~Pause.Combat)==Pause.None?clock.speed:0)}x",GUILayout.Width(185));
            for(int i=0;i<=3;i++)
                if(GUILayout.Button(i==0?"일시정지":i+"x",GUILayout.Width(58))) {
                    if(i==0) game.pauses|=Pause.User;
                    else { game.pauses &= ~Pause.User; clock.speed=i; }
                }
            GUI.enabled=!Playing;
            if(GUILayout.Button("저장")) Store(true);
            if(GUILayout.Button("불러오기")) Store(false);
            GUI.enabled=true;
            GUILayout.Label(selected<0?"용병 선택":$"용병 #{selected+1:00}",GUILayout.Width(100));
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if(smoke) return;
            if(GUI.Button(new Rect(460,64,92,30),$"슬롯 {slot}")){
                slot=slot%3+1;
                notice="";
            }
            if(notice.Length>0) GUI.Box(new Rect(12,178,280,32),notice);
            if(game.InCombat || Playing){ BattlePanel(); return; }
            if(game.pending.Count>0){
                var d=game.pending[0];
                GUILayout.BeginArea(new Rect(UiWidth/2-190,UiHeight/2-70,380,140),GUI.skin.box);
                GUILayout.Label(d.code+"   "+d.prompt);
                GUI.enabled=d.code!="E01" || game.economy.cash>=15;
                if(GUILayout.Button(d.accept)) game.Decide(true);
                GUI.enabled=true;
                if(GUILayout.Button(d.decline)) game.Decide(false);
                GUILayout.EndArea();
                return;
            }
            var e=game.economy;
            GUI.Box(new Rect(12,64,440,26),$"실링 {e.cash}   채무 {e.debt}   식량 {e.rations/4f:0.##}   약품 {e.medicine}");
            GUILayout.BeginArea(new Rect(UiWidth-305,70,295,UiHeight-75),GUI.skin.box);
            int nextTab=GUILayout.Toolbar(tab,new[]{"거점","파견","기록","데모","운영"});
            if(nextTab!=tab){ tab=nextTab; scroll=Vector2.zero; confirm=-1; }
            scroll=GUILayout.BeginScrollView(scroll);
            if(tab==4) CompanyPanel();
            else if(tab==3) DemoPanel();
            else if(tab==1){
                GUI.enabled=!game.escortDone && game.escortDue==0 && !game.queued;
                game.region=GUILayout.Toolbar(game.region,Places);
                GUILayout.Label(game.escortDue>0 || game.escortDone ? $"계약 번호 {game.accepted}" : game.Board);
                GUILayout.Label($"{Contracts[game.region]} · {game.Duration/4}일 · 2~3명");
                GUILayout.Label($"선불 {game.AdvancePay} / 완료 {game.Balance} / 평판 {game.standing[game.region]}");
                for(int i=0;i<game.team.Length;i++){
                    if(game.left[i]) continue;
                    var unit=game.team[i];
                    game.party[i]=GUILayout.Toggle(game.party[i],$"{(game.party[i]?"편성":"대기")}   #{i+1} {Jobs[(int)unit.job]}  HP {unit.hp}  피로 {unit.fatigue}",GUI.skin.button);
                }

                GUI.enabled=true;
                if(game.escortDone && GUILayout.Button("다음 의뢰 준비")) game.NextContract();
                GUI.enabled=!game.escortDone;
                if(game.escortDue==0 && !game.escortDone && game.DepartureProblem()!="") GUILayout.Label(game.DepartureProblem());
                GUILayout.Label($"필요 식량 {game.Duration*game.Squad.Length/4+2}식 · 의약품 1 · 통행료 {game.Toll}");
                game.policy=(Policy)GUILayout.Toolbar((int)game.policy,new[]{"안전","균형","성과"});
                GUI.enabled=game.queued || (game.escortDue==0 && !game.escortDone && game.Squad.Length>=2 && game.Squad.Length<=3);
                if(GUILayout.Button(game.queued?"취소":"다음 날 출발")) game.queued=!game.queued;
                GUI.enabled=game.escortDue>0 && !game.recall;
                if(GUILayout.Button("일과 종료 후 철수")) game.recall=true;
                GUI.enabled=true;
                GUILayout.Label(game.dispatchFailed?"출발 실패":$"{Results[(int)game.result]}   라운드 {game.rounds}");
                foreach(string line in game.battle) GUILayout.Label(line);
            } else if(tab==2){

                if(GUILayout.Button("이전 버전 기록 불러오기")) ImportOld();
                if(GUILayout.Button("최근 거래 내역")) showLedger=!showLedger;
                if(showLedger) for(int j=e.ledger.Count-1;j>=Mathf.Max(0,e.ledger.Count-5);j--){
                    var fields=e.ledger[j].Split('|');
                    if(fields.Length==2) GUILayout.Label($"#{j+1} "+fields[1].Replace("silver","실링").Replace("debt","채무").Replace("food","배급점").Replace("med","약품").Replace("iron","철괴").Replace("wood","목재").Replace("swords","검").Replace("beds","침상"));
                }
                for(int i=0;i<game.team.Length;i++) if(game.arrears[i]>0 && GUILayout.Button($"체불 지급 #{i+1} 미지급 {game.arrears[i]}"))
                    notice=game.Pay(i)?"지급 완료":"잔액 부족";
                for(int i=game.history.Count-1;i>=0;i--) GUILayout.Label(game.history[i]);
            } else {
            GUILayout.Label($"철괴 {e.iron}   목재 {e.wood}   침상 {e.beds}   검 {e.swords}");
            GUI.enabled=game.forgeDue==0 && e.cash>=10 && e.iron>=3;
            if(GUILayout.Button(game.forgeDue>0?"주조 중":"검 주조 · 철괴 3 / 실링 10")) game.Order(false);
            GUI.enabled=game.lodgeDue==0 && e.beds<10 && e.cash>=250 && e.wood>=15;
            if(GUILayout.Button(e.beds==10?"증축 완료":game.lodgeDue>0?"공사 중":"숙소 증축 · 목재 15 / 실링 250")) game.Order(true);
            GUI.enabled=true;
            GUI.enabled=e.cash>=15;
            if(GUILayout.Button("식량 5식 구매 · 실링 15")) e.Post("market:"+e.ledger.Count,-15,20);
            GUI.enabled=e.cash>=12;
            if(GUILayout.Button("의약품 1개 구매 · 실링 12")) e.Post("market:"+e.ledger.Count,-12,meds:1);
            GUI.enabled=true;
            GUILayout.Label(game.dispatchFailed?"출발 실패 · 인원과 재고를 확인하세요":$"라쿨러스 평판 {game.relations.reputation}   원정 식량 {game.supplies/4f}");
            for(int i=0;i<game.team.Length;i++){
                if(game.left[i]) continue;
                var member=game.team[i];
                string task=game.Away(i)?"파견 중":Tasks[(int)member.activity];
                if(member.partner>=0) task+=" #"+(member.partner+1);
                if(GUILayout.Button($"#{i+1}   {task}   신뢰 {game.relations.trust[i]}")) selected=i;
            }
            if(selected>=0){
                string row="호감도 ";
                for(int j=0;j<game.team.Length;j++) row+=j==selected?"  -":$"  {game.relations.affinity[selected*game.team.Length+j]}";
                GUILayout.Label(row);
            }
            GUILayout.Label($"반환 장비 {game.returnedKits}세트 · 거래 {e.ledger.Count}건");
            if(selected>=0 && !game.left[selected] && !game.Away(selected) && clock.Slot==1){
                if(GUILayout.Button(confirm==selected?"퇴사 확정 · 임금 정산 및 장비 반환":"선택한 용병 퇴사")){
                    if(confirm==selected){ game.Leave(selected); selected=confirm=-1; }
                    else confirm=selected;
                }
                if(confirm>=0 && GUILayout.Button("취소")) confirm=-1;
            }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if(selected>=0 && selected<game.team.Length && !game.left[selected]){
                var m=game.team[selected];
                GUI.Box(new Rect(12,94,440,48),$"용병 {selected+1}   {Jobs[(int)m.job]}   {Tasks[(int)m.activity]}   경험 {m.xp}\nHP {m.hp}/{m.maxHp}   REN {m.ren}/{m.maxRen}   피로 {m.fatigue}   허기 {m.hunger}");
                if(!game.Away(selected) && clock.Slot==1 && m.hp<m.maxHp && GUI.Button(new Rect(12,145,160,28),m.treatment?"치료 취소":"치료 예약"))
                    m.treatment=!m.treatment;
            }
        }
    }
}
