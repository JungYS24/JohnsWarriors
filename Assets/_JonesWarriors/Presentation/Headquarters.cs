using UnityEngine;
using JohnsWarriors.Domain;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        // One horizontal path per floor. Stair flights alternate direction.
        static readonly string[] Rooms={"식당","훈련장","숙소","주점","의무실","중앙 로비"};
        static int Floor(Activity room) => room switch {
            Activity.Rest or Activity.Treat=>2, Activity.Eat or Activity.Talk=>1, _=>0
        };
        static float Center(Activity room) => room is Activity.Rest or Activity.Eat or Activity.Train ? -8.5f:8.5f;
        static float Deck(int floor) => -5.4f+4*floor;
        static Vector3 Landing(int floor) => new(floor==1?1.65f:-1.65f,Deck(floor),0);

        class Traveler
        {
            public int floor, flight=-1;
            public bool present;
            public Vector3 Next(Vector3 pos,int destination,Vector3 seat)
            {
                if(flight>=0){
                    if(pos!=Landing(flight)) return Landing(flight);
                    floor=flight;
                    flight=-1;
                }
                if(floor==destination) return seat;
                if(pos!=Landing(floor)) return Landing(floor);
                flight=floor+(destination>floor?1:-1);
                return Landing(flight);
            }
        }
        readonly Traveler[] routes=new Traveler[10];
        SimulationRunner displayed;

        int SeatKey(int i)
        {
            int partner=game.team[i].partner;
            return partner<0?2*i:2*Mathf.Min(i,partner)+(i>partner?1:0);
        }

        void MoveResident(int i)
        {
            var m=game.team[i];
            var route=routes[i]??=new Traveler();
            int rank=0,count=0;
            for(int j=0;j<game.team.Length;j++){
                if(game.left[j] || game.Away(j) || game.team[j].activity!=m.activity) continue;
                if(SeatKey(j)<SeatKey(i)) rank++;
                count++;
            }
            int floor=Floor(m.activity);
            float spacing=Mathf.Min(1.62f,8.15f/Mathf.Max(1,count-1));
            var seat=new Vector3(Center(m.activity)+(rank-(count-1)*.5f)*spacing,Deck(floor),0);
            var unit=crew[i];
            if(displayed!=game || !route.present){
                route.floor=displayed==game?0:floor;
                route.flight=-1;
                route.present=true;
                unit.position=displayed==game?new Vector3(12.2f-.82f*i,Deck(0),0):seat;
                actors[i].sprite=frames[i,0];
                actors[i].flipX=unit.position.x>seat.x || (m.partner>=0?i>m.partner:rank>=count*.5f);
            }
            unit.localScale=Vector3.one*Mathf.Min(.94f,spacing*.66f)*(selected==i?1.06f:1);
            if(game.pauses!=Pause.None || clock.speed==0) return;
            var start=unit.position;
            var next=route.Next(start,floor,seat);
            if(next!=start) actors[i].flipX=next.x<start.x;
            else if(m.partner>=0) actors[i].flipX=i>m.partner;
            unit.position=Vector3.MoveTowards(start,next,Time.deltaTime*clock.speed*3.6f);
            Walk(i,Vector3.Distance(start,unit.position));
        }

        Vector2 focus,lastPointer;
        float magnification=1;
        bool dragging;
        float MapWidth=>UiWidth-310;
        float MapHeight=>UiHeight-212;
        float Fit=>Mathf.Min(MapWidth/27,MapHeight/13);
        Vector2 MapCenter=>new(MapWidth*.5f,MapHeight*.5f+36);

        void Navigate(Vector2 direction,float seconds,float wheel,Vector2 mouse,bool drag)
        {
            var pointer=mouse/UiScale;
            float before=Fit*magnification;
            magnification=Mathf.Clamp(magnification*Mathf.Pow(1.2f,wheel),1,4);
            float scale=Fit*magnification;
            focus+=(pointer-MapCenter)*(1/before-1/scale);
            focus+=direction.normalized*(seconds*420/scale);
            if(drag && dragging) focus+=(lastPointer-pointer)/scale;
            dragging=drag;
            lastPointer=pointer;
            float x=Mathf.Max(0,13.5f-MapWidth/(2*scale));
            float y=Mathf.Max(0,6.5f-MapHeight/(2*scale));
            focus=new Vector2(Mathf.Clamp(focus.x,-x,x),Mathf.Clamp(focus.y,-y,y));
            view.orthographicSize=UiHeight/(2*scale);
            Vector2 pos=focus+(new Vector2(UiWidth,UiHeight)*.5f-MapCenter)/scale;
            view.transform.position=new Vector3(pos.x,pos.y,-10);
        }

        void MapInput()
        {
            Vector2 mouse=Input.mousePosition;
            bool enabledInput=game.pending.Count==0;
            bool over=OverPanel(mouse);
            var move=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            if(enabledInput && Input.GetKeyDown(KeyCode.Home)) magnification=1;
            Navigate(enabledInput?move:Vector2.zero,Time.unscaledDeltaTime,
                enabledInput && !over?Input.mouseScrollDelta.y:0,mouse,
                enabledInput && !over && (Input.GetMouseButton(1)||Input.GetMouseButton(2)));
            if(enabledInput && !over && Input.GetMouseButtonDown(0))
                SelectAt(view.ScreenPointToRay(mouse));
        }

        void HouseLabels()
        {
            for(int i=0;i<Rooms.Length;i++){
                var room=(Activity)i;
                var p=view.WorldToScreenPoint(new Vector3(Center(room),Deck(Floor(room))+2.95f,0))/UiScale;
                float y=UiHeight-p.y;
                if(p.x<52 || p.x>MapWidth-52 || y<108 || y>UiHeight-48 ||
                    (p.x<505 && selected>=0 && y<185)) continue;
                GUI.Box(new Rect(p.x-52,y-12,104,24),$"{Floor(room)+1}F   {Rooms[i]}");
            }
            GUI.Box(new Rect(12,UiHeight-34,435,28),$"이동  WASD · 우클릭 드래그      확대  휠     {magnification*100:0}%");
            if(GUI.Button(new Rect(452,UiHeight-34,127,28),"전체 보기  Home")) magnification=1;
            if(selected>=0 && selected<game.team.Length && !game.left[selected] && !game.Away(selected)){
                var target=crew[selected].position;
                var room=game.team[selected].activity;
                string location=routes[selected]?.flight>=0?"계단":Mathf.Abs(target.x)<4?"복도":
                    Mathf.Abs(target.x-Center(room))<4.5f && Mathf.Abs(target.y-Deck(Floor(room)))<.01f?"도착":"이동";
                if(GUI.Button(new Rect(180,145,272,28),$"{location}  ·  {Rooms[(int)room]}   |   용병 위치 보기")){
                    magnification=2.5f;
                    focus=target+Vector3.up*.8f;
                }
            }
        }
    }
}
