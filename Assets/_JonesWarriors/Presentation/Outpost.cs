using JohnsWarriors.Infrastructure;
using UnityEngine;
using JohnsWarriors.Domain;
namespace JohnsWarriors.Presentation
{
    public class Outpost : MonoBehaviour
    {
        public Camera view;
        public Transform[] crew;
        public Renderer wall;
        [Min(1)] public float slotSeconds = 30;
        SimulationRunner game = new();
        SimulationClock clock => game.clock;
        bool smoke;
        void Awake()
        {
            game.interactive=true;
            smoke=System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-jwSmoke");
            for(int i=0;i<crew.Length;i++) crew[i].gameObject.SetActive(smoke || i<game.team.Length);
        }
        int selected = -1;
        int slot=1, tab;
        string notice="";
        Vector2 scroll;
        string PathForSlot => System.IO.Path.Combine(UnityEngine.Application.persistentDataPath,$"outpost-{slot}.json");

        void Store(bool write)
        {
            try {
                if(write){
                    SaveService.Save(PathForSlot,game);
                    notice="Saved";
                } else {
                    game=SaveService.Load(PathForSlot,out bool recovered);
                    notice=recovered?"Backup loaded":"Loaded";
                    selected=-1;
                }
            } catch(System.Exception e){ notice=e.Message; }
        }

        void Navigate(Vector3 move, float seconds, float zoom)
        {
            view.transform.position += move.normalized * (8 * seconds);
            view.orthographicSize = Mathf.Clamp(view.orthographicSize - zoom, 3, 14);
        }

        void SelectAt(Ray ray)
        {
            selected = Physics.Raycast(ray, out var hit)
                ? System.Array.IndexOf(crew, hit.transform.root) : -1;
        }

        void Update()
        {
            game.Advance(Time.deltaTime, slotSeconds);
            if(game.pending.Count==0){
            Navigate(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")),
                Time.deltaTime, Input.mouseScrollDelta.y);
            if (Input.GetMouseButtonDown(0) && Input.mousePosition.x < Screen.width-310 && (Input.mousePosition.y < Screen.height - 175 || Input.mousePosition.x > 460 && Input.mousePosition.y < Screen.height - 70))
                SelectAt(view.ScreenPointToRay(Input.mousePosition));
            }
            wall.enabled = true;
            for (int i=0;i<crew.Length;i++)
            {
                var unit = crew[i];
                if(!smoke) unit.gameObject.SetActive(i<game.team.Length && !game.Away(i));
                if(!unit.gameObject.activeSelf) continue;
                if(!smoke){
                    var m=game.team[i];
                    float lane=m.activity switch {
                        Activity.Train=>-4, Activity.Rest=>4, Activity.Treat=>5,
                        Activity.Talk=>1, Activity.Eat=>-1, _=>0
                    };
                    var goal=new Vector3(lane+(i-2)*1.15f,0,(i%2)*1.8f-1);
                    if(m.partner>=0){
                        int first=Mathf.Min(i,m.partner);
                        goal=new Vector3(first*2-4+(i==first?-.6f:.6f),0,1);
                    }
                    if(game.pauses==Pause.None)
                        unit.position=Vector3.MoveTowards(unit.position,goal,Time.deltaTime*clock.speed*3);
                }
                unit.localScale = Vector3.one * (selected == i ? 1.18f : 1);
                float x = (i%5-2)*2.5f + Mathf.Sin((float)(clock.elapsed / slotSeconds * Mathf.PI * 4)+i);
                if(smoke) unit.position = new Vector3(x,0,i<5 ? -1.4f + .95f*Mathf.Sin((float)(clock.elapsed / slotSeconds * Mathf.PI * 4)) : 2);
                var ray = view.ViewportPointToRay(view.WorldToViewportPoint(unit.position + Vector3.up));
                if (wall.bounds.IntersectRay(ray,out float d) && d < Vector3.Distance(ray.origin,unit.position+Vector3.up))
                    wall.enabled = false;
            }
        }

        System.Collections.IEnumerator Start()
        {
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-jwCampaign")){
                game.clock.speed=0;
                game.queued=true;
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
                game.clock.speed=0;
                yield return null;
                valid &= crew[0].gameObject.activeSelf && game.escortDone && game.economy.cash==943;
                Debug.Log($"JW CAMPAIGN {valid}");
                UnityEngine.Application.Quit(valid?0:1);
                yield break;
            }
            if (!smoke) yield break;
            clock.speed=0;
            clock.elapsed=slotSeconds/8;
            yield return null;
            yield return null;
            bool clear=wall.enabled;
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
            controls &= view.orthographicSize==14 && view.transform.position==origin;
            Physics.SyncTransforms();
            for(int i=0;i<crew.Length;i++){
                SelectAt(view.ViewportPointToRay(view.WorldToViewportPoint(crew[i].position+Vector3.up)));
                controls &= selected==i;
            }
            Debug.Log($"JW controls {controls}");
            view.targetTexture=null;
            RenderTexture.ReleaseTemporary(target);
            bool ok=controls && clear && !wall.enabled && crew.Length==10 && System.Array.TrueForAll(crew,
                unit=>unit.GetComponentInChildren<Renderer>().isVisible);
            Debug.Log($"JW SMOKE {ok} clear={clear} blocked={!wall.enabled}");
            UnityEngine.Application.Quit(ok?0:1);
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12,12,760,48),GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"DAY {clock.Day}   S{clock.Slot}   {clock.elapsed:00}s   |   {(game.pauses==Pause.None?clock.speed:0)}x",GUILayout.Width(185));
            for(int i=0;i<=3;i++)
                if(GUILayout.Button(i==0?"Pause":i+"x",GUILayout.Width(58))) {
                    if(i==0) game.pauses|=Pause.User;
                    else { game.pauses &= ~Pause.User; clock.speed=i; }
                }
            if(GUILayout.Button("Save")) Store(true);
            if(GUILayout.Button("Load")) Store(false);
            GUILayout.Label(selected<0?"Select crew":$"Crew #{selected+1:00}",GUILayout.Width(100));
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if(smoke) return;
            if(GUI.Button(new Rect(460,64,92,26),$"Slot {slot}")){
                slot=slot%3+1;
                notice="";
            }
            GUI.Label(new Rect(460,94,240,68),notice);
            if(game.pending.Count>0){
                var d=game.pending[0];
                GUILayout.BeginArea(new Rect(Screen.width/2-190,Screen.height/2-70,380,140),GUI.skin.box);
                GUILayout.Label(d.code+"   "+d.prompt);
                GUI.enabled=d.code!="E01" || game.economy.cash>=15;
                if(GUILayout.Button(d.accept)) game.Decide(true);
                GUI.enabled=true;
                if(GUILayout.Button(d.decline)) game.Decide(false);
                GUILayout.EndArea();
                return;
            }
            var e=game.economy;
            GUI.Box(new Rect(12,64,440,26),$"Silver {e.cash}   Debt {e.debt}   Meals {e.rations/4f:0.##}   Med {e.medicine}");
            GUILayout.BeginArea(new Rect(Screen.width-305,70,295,Screen.height-75),GUI.skin.box);
            tab=GUILayout.Toolbar(tab,new[]{"Camp","Escort","Log"});
            scroll=GUILayout.BeginScrollView(scroll);
            if(tab==1){
                GUI.enabled=!game.escortDone && game.escortDue==0 && !game.queued;
                GUILayout.Label("Select 2 or 3 • advance 90 / finish 210");
                for(int i=0;i<5;i++){
                    var unit=game.team[i];
                    game.party[i]=GUILayout.Toggle(game.party[i],$"#{i+1} {unit.job}  HP {unit.hp}  Fatigue {unit.fatigue}");
                }

                GUI.enabled=!game.escortDone;
                game.policy=(Policy)GUILayout.Toolbar((int)game.policy,new[]{"Safe","Balanced","Bold"});
                GUI.enabled=game.escortDue==0 && !game.escortDone && game.Squad.Length>=2 && game.Squad.Length<=3;
                if(GUILayout.Button(game.queued?"Cancel":"Depart next morning")) game.queued=!game.queued;
                GUI.enabled=game.escortDue>0 && !game.recall;
                if(GUILayout.Button("Withdraw at day end")) game.recall=true;
                GUI.enabled=true;
                GUILayout.Label(game.dispatchFailed?"Departure failed":$"{game.result}   Rounds {game.rounds}");
                foreach(string line in game.battle) GUILayout.Label(line);
            } else if(tab==2){

                for(int i=0;i<5;i++) if(game.arrears[i]>0 && GUILayout.Button($"Pay #{i+1} arrears {game.arrears[i]}"))
                    notice=game.Pay(i)?"Paid":"Insufficient funds";
                for(int i=game.history.Count-1;i>=0;i--) GUILayout.Label(game.history[i]);
            } else {
            GUILayout.Label($"Iron {e.iron}   Wood {e.wood}   Beds {e.beds}   Swords {e.swords}");
            GUI.enabled=game.forgeDue==0 && e.cash>=10 && e.iron>=3;
            if(GUILayout.Button(game.forgeDue>0?"Forging":"Forge sword | 3 iron, 10 silver")) game.Order(false);
            GUI.enabled=game.lodgeDue==0 && e.beds<10 && e.cash>=250 && e.wood>=15;
            if(GUILayout.Button(e.beds==10?"Expanded":game.lodgeDue>0?"Building":"Expand | 15 wood, 250 silver")) game.Order(true);
            GUI.enabled=true;
            GUILayout.Label(game.dispatchFailed?"Departure failed. Check crew and stock.":$"Reputation {game.relations.reputation}   Travel meals {game.supplies/4f}");
            for(int i=0;i<game.team.Length;i++){
                var member=game.team[i];
                string task=game.Away(i)?"Away":member.activity.ToString();
                if(member.partner>=0) task+=" #"+(member.partner+1);
                if(GUILayout.Button($"#{i+1}   {task}   Trust {game.relations.trust[i]}")) selected=i;
            }
            if(selected>=0){
                string row="Affinity ";
                for(int j=0;j<5;j++) row+=j==selected?"  -":$"  {game.relations.affinity[selected*5+j]}";
                GUILayout.Label(row);
            }
            GUILayout.Label("Latest transactions");
            for(int j=e.ledger.Count-1;j>=Mathf.Max(0,e.ledger.Count-3);j--) GUILayout.Label(e.ledger[j]);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if(selected>=0 && selected<game.team.Length){
                var m=game.team[selected];
                GUI.Box(new Rect(12,94,440,48),$"{m.id}   {m.job}   {m.activity}   XP {m.xp}\nHP {m.hp}/{m.maxHp}   REN {m.ren}/{m.maxRen}   Fatigue {m.fatigue}   Hunger {m.hunger}");
                if(!game.Away(selected) && clock.Slot==1 && m.hp<m.maxHp && GUI.Button(new Rect(12,145,160,28),m.treatment?"Cancel care":"Request care"))
                    m.treatment=!m.treatment;
            }
        }
    }
}
