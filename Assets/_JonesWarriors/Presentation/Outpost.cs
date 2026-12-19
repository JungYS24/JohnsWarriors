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
            smoke=System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-jwSmoke");
            for(int i=0;i<crew.Length;i++) crew[i].gameObject.SetActive(smoke || i<game.team.Length);
        }
        int selected = -1;
        const string Key = "JW.Outpost.v1";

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
            Navigate(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")),
                Time.deltaTime, Input.mouseScrollDelta.y);
            if (Input.GetMouseButtonDown(0) && (Input.mousePosition.y < Screen.height - 175 || Input.mousePosition.x > 460 && Input.mousePosition.y < Screen.height - 70))
                SelectAt(view.ScreenPointToRay(Input.mousePosition));
            wall.enabled = true;
            for (int i=0;i<crew.Length;i++)
            {
                var unit = crew[i];
                if(!unit.gameObject.activeSelf) continue;
                if(!smoke){
                    var m=game.team[i];
                    float lane=m.activity switch {
                        Activity.Train=>-4, Activity.Rest=>4, Activity.Treat=>5,
                        Activity.Talk=>1, Activity.Eat=>-1, _=>0
                    };
                    var goal=new Vector3(lane+(i-2)*1.15f,0,(i%2)*1.8f-1);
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
            if(GUILayout.Button("Save")) {
                PlayerPrefs.SetString(Key,JsonUtility.ToJson(game));
                PlayerPrefs.Save();
            }
            if(GUILayout.Button("Load") && PlayerPrefs.HasKey(Key))
                {
                var saved=JsonUtility.FromJson<SimulationRunner>(PlayerPrefs.GetString(Key));
                if(saved!=null && saved.version==1 && saved.team?.Length==5 && saved.clock!=null && saved.economy!=null)
                    game=saved;
            }
            GUILayout.Label(selected<0?"Select crew":$"Crew #{selected+1:00}",GUILayout.Width(100));
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if(smoke) return;
            var e=game.economy;
            GUI.Box(new Rect(12,64,440,26),$"Silver {e.cash}   Debt {e.debt}   Meals {e.rations/4f:0.##}   Med {e.medicine}");
            if(selected>=0 && selected<game.team.Length){
                var m=game.team[selected];
                GUI.Box(new Rect(12,94,440,48),$"{m.id}   {m.job}   {m.activity}   XP {m.xp}\nHP {m.hp}/{m.maxHp}   REN {m.ren}/{m.maxRen}   Fatigue {m.fatigue}   Hunger {m.hunger}");
                if(clock.Slot==1 && m.hp<m.maxHp && GUI.Button(new Rect(12,145,160,28),m.treatment?"Cancel care":"Request care"))
                    m.treatment=!m.treatment;
            }
        }
    }
}




