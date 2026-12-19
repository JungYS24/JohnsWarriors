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
        SimulationClock clock = new();
        int selected = -1;
        const string Key = "JW.Spike.Clock.v1";

        void Update()
        {
            clock.Advance(Time.deltaTime, slotSeconds);
            var move = new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
            view.transform.position += move.normalized * (8 * Time.deltaTime);
            view.orthographicSize = Mathf.Clamp(view.orthographicSize - Input.mouseScrollDelta.y, 3, 14);
            if (Input.GetMouseButtonDown(0) && Input.mousePosition.y < Screen.height - 70)
            {
                selected = -1;
                if (Physics.Raycast(view.ScreenPointToRay(Input.mousePosition), out var hit))
                    selected = System.Array.IndexOf(crew, hit.transform.root);
            }
            wall.enabled = true;
            for (int i=0;i<crew.Length;i++)
            {
                var unit = crew[i];
                unit.localScale = Vector3.one * (selected == i ? 1.18f : 1);
                float x = (i%5-2)*2.5f + Mathf.Sin((float)(clock.elapsed / slotSeconds * Mathf.PI * 4)+i);
                unit.position = new Vector3(x,0,i<5 ? -1.4f + .95f*Mathf.Sin((float)(clock.elapsed / slotSeconds * Mathf.PI * 4)) : 2);
                var ray = view.ViewportPointToRay(view.WorldToViewportPoint(unit.position + Vector3.up));
                if (wall.bounds.IntersectRay(ray,out float d) && d < Vector3.Distance(ray.origin,unit.position+Vector3.up))
                    wall.enabled = false;
            }
        }

        System.Collections.IEnumerator Start()
        {
            if (!System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-jwSmoke")) yield break;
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
            view.targetTexture=null;
            RenderTexture.ReleaseTemporary(target);
            bool ok=clear && !wall.enabled && crew.Length==10 && System.Array.TrueForAll(crew,
                unit=>unit.GetComponentInChildren<Renderer>().isVisible);
            Debug.Log($"JW SMOKE {ok} clear={clear} blocked={!wall.enabled}");
            UnityEngine.Application.Quit(ok?0:1);
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12,12,760,48),GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"DAY {clock.Day}   S{clock.Slot}   {clock.elapsed:00}s   |   {clock.speed}x",GUILayout.Width(185));
            for(int i=0;i<=3;i++)
                if(GUILayout.Button(i==0?"Pause":i+"x",GUILayout.Width(58))) clock.speed=i;
            if(GUILayout.Button("Save")) {
                PlayerPrefs.SetString(Key,JsonUtility.ToJson(clock));
                PlayerPrefs.Save();
            }
            if(GUILayout.Button("Load") && PlayerPrefs.HasKey(Key))
                clock=JsonUtility.FromJson<SimulationClock>(PlayerPrefs.GetString(Key));
            GUILayout.Label(selected<0?"Select crew":$"Crew #{selected+1:00}",GUILayout.Width(100));
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}


