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
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-jwCampaign" || a=="-jwLayout"))
                game=new SimulationRunner(20261222);
            if(crew==null || crew.Length!=10 || System.Array.Exists(crew,t=>!t)){
                Debug.LogError("Outpost requires 10 assigned crew anchors.",this);
                enabled=false;
                return;
            }
            SetupSprites();
            ConnectUI();
            game.interactive=true;
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-jwDemo")){
                tab=3; manageOpen=true;
                game.pauses|=Pause.User;
            }
            smoke=System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-jwSmoke");
            for(int i=0;i<crew.Length;i++) crew[i].gameObject.SetActive(smoke || i<game.team.Length);
        }
        int selected = -1, confirm=-1;
        int slot=1, tab;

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

        void SelectAt(Ray ray)
        {
            selected=-1;
            Vector3 point=ray.GetPoint(-ray.origin.z/ray.direction.z);
            for(int i=0;i<crew.Length;i++){
                if(!crew[i].gameObject.activeSelf) continue;
                var local=crew[i].InverseTransformPoint(point);
                if(Mathf.Abs(local.x)>.78f || local.y<0 || local.y>1.85f) continue;
                if(selected<0 || actors[i].Order>actors[selected].Order) selected=i;
            }
        }

        void Update()
        {
            SyncRooms();
            if(Input.GetKeyDown(KeyCode.B) && !menuOpen && !manageOpen && !smoke) ToggleDecor();
            if(editing){
                if(Input.GetKeyDown(KeyCode.Escape)){
                    if(tool!=-1 || moving!=null)Choose(-1);else ToggleDecor();
                }
                MapInput();
                return;
            }
            OverlayInput();
            if(stopAfterBattle && !game.InCombat && !Playing){
                stopAfterBattle=false;
                game.pauses|=Pause.User;
            }
            if(!Playing) game.Advance(Time.deltaTime, slotSeconds);
            for(int i=0;i<game.team.Length;i++) Bind(i);
            if(ShowBattle()){ Chatter(); UpdateFaces(true); return; }
            MapInput();
            for(int i=0;i<crew.Length;i++){
                var unit=crew[i];
                if(!smoke){
                    bool here=i<game.team.Length && !game.left[i] && !game.Away(i);
                    unit.gameObject.SetActive(here);
                    if(here) MoveResident(i);
                    else if(routes[i]!=null) routes[i].present=false;
                    continue;
                }
                float x = (i%5-2)*2.5f + Mathf.Sin((float)(clock.elapsed / slotSeconds * Mathf.PI * 4)+i);
                unit.position=new Vector3(x,(i<5?-1:1)*(clock.elapsed<slotSeconds/4?1.5f:-1.5f)-.7f,0);
            }
            displayed=game;
            Chatter();
            UpdateFaces(false);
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
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-jwRooms")){
                yield return CheckRooms();yield break;
            }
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
                yield return null;
                valid &= ui.decision.activeInHierarchy && !ui.headquarters.activeInHierarchy && Press(ui.accept);
                valid &= game.pending.Count==0;
                valid &= !crew[0].gameObject.activeSelf && crew[3].gameObject.activeSelf;
                game=JsonUtility.FromJson<SimulationRunner>(JsonUtility.ToJson(game));
                game.clock.speed=1;
                game.Advance(240,30);
                valid &= game.InCombat && korean!=null && korean.HasCharacter('전');
                yield return null;
                yield return null;
                CaptureView("battle");
                if(System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-jwLapis")){
                    valid &= canyon && canyon.Ready && !scenery.enabled;
                    clock.speed=0;
                    Time.captureFramerate=20;
                    for(int n=0;n<140;n++){
                        yield return null;
                        CaptureView($"lapis-{n:D3}");
                    }
                    Time.captureFramerate=60;
                }
                yield return null;
                valid &= scenery.sprite==pass && game.region==0 && staging && beasts[0].gameObject.activeSelf;
                game.clock.speed=3;
                bool windup=false, strike=false, hurt=false;
                for(int frame=0;(game.InCombat || Playing) && frame<1200;frame++){
                    yield return null;
                    for(int i=0;i<12;i++){
                        var rig=actors[i].Rig;
                        if(rig==null) continue;
                        windup |= i<10 && (rig.Clip=="Atteck_1" || rig.Clip=="Atteck_2");
                        strike |= i>=10 && rig.Clip=="Attack_1";
                        hurt |= rig.Tint.g<.7f;
                    }
                }
                Debug.Log($"JW playback {windup} {strike} {hurt} ready={valid} rounds={game.rounds} playing={Playing} combat={game.InCombat}");
                valid &= windup && strike && hurt;
                valid &= !game.InCombat && !Playing && game.rounds>0;
                game.Advance(0,30);
                game.clock.speed=0;
                yield return null;
                yield return null; // LateUpdate restores the hall after the final combat frame.
                valid &= !staging && scenery.sprite==camp && crew[0].gameObject.activeSelf && game.escortDone && game.report.completion==220 && game.economy.cash==953;
                Debug.Log($"JW CAMPAIGN {valid} cash={game.economy.cash} day={clock.Day} done={game.escortDone}");
                UnityEngine.Application.Quit(valid?0:1);
                yield break;
            }
            if (!smoke) yield break;
            clock.speed=0;
            clock.elapsed=slotSeconds/8;
            yield return null;
            yield return null;
            bool clear=actors[0].Order>actors[5].Order;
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
            Navigate(Vector2.right,.5f,100,MapCenter*UiScale,false);
            bool controls=magnification==4 && focus.x>0;
            Navigate(Vector2.zero,0,-100,MapCenter*UiScale,false);
            controls &= magnification==1 && view.transform.position==origin;
            Physics.SyncTransforms();
            for(int i=0;i<crew.Length;i++){
                SelectAt(view.ViewportPointToRay(view.WorldToViewportPoint(crew[i].position+Vector3.up)));
                controls &= selected==i;
            }
            Debug.Log($"JW controls {controls}");
            view.targetTexture=null;
            RenderTexture.ReleaseTemporary(target);
            bool ok=System.Array.TrueForAll(actors,a=>a.IsSpine || a.Frame) && controls && clear && actors[0].Order<actors[5].Order && crew.Length==10 && System.Array.TrueForAll(crew,
                unit=>System.Array.Exists(unit.GetComponentsInChildren<Renderer>(),r=>r.enabled && r.isVisible));
            Debug.Log($"JW SMOKE {ok} clear={clear} reversed={actors[0].Order<actors[5].Order}");
            UnityEngine.Application.Quit(ok?0:1);
        }

        float UiScale => Mathf.Min(Screen.width/1024f,Screen.height/720f);
        float UiWidth => Screen.width/UiScale;
        float UiHeight => Screen.height/UiScale;

    }
}
