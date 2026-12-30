using UnityEngine;
using JohnsWarriors.Domain;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        // Camp.png is a 1672 x 941 cutaway. Coordinates are measured from its top left.
        const float MapSpan=27, MapTall=MapSpan*941/1672;
        static readonly string[] Rooms={"식당·주점","훈련장","숙소","서재·대화","의무실","접수 로비"};
        static int Floor(Activity room) => room switch {
            Activity.Rest or Activity.Talk=>2, Activity.Train or Activity.Treat=>1, _=>0
        };
        float RoomSpan=>Mathf.Clamp(MapWidth/(2*Fit)-4.25f,4.8f,8.45f);
        float Center(Activity room) => (room is Activity.Rest or Activity.Eat or Activity.Train ? -1:1)*(3.14f+RoomSpan*.5f);
        // Walk on the visible planks, above the beams. All three stairs share x=836.
        static float Deck(int floor) => MapTall*(.5f-(floor==0?886:floor==1?607:372)/941f);
        static Vector3 Landing(int floor) => new(0,Deck(floor),0);

        class Traveler
        {
            public int floor, flight=-1;
            public bool present;
            public float roomSpan;
            public Vector3 seat;
            public Vector3 Next(Vector3 pos,int destination,Vector3 seat)
            {
                // Finish the current flight before reacting to a new assignment.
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
            float spacing=Mathf.Min(1.79f,RoomSpan/Mathf.Max(1,count-1));
            var seat=new Vector3(Center(m.activity)+(rank-(count-1)*.5f)*spacing,Deck(floor),0);
            if(game.clock.Slot==4 && game.Pastime(i)=="순찰"){
                float stride=Mathf.PingPong((float)clock.elapsed*.38f,2)-1;
                seat.x+=stride*Mathf.Min(2.7f,spacing*.4f+(count==1?2:0));
            }
            var unit=crew[i];
            if(displayed!=game || !route.present){
                route.floor=displayed==game?0:floor;
                route.flight=-1;
                route.present=true;
                unit.position=displayed==game?new Vector3(11.4f-.87f*i,Deck(0),0):seat;
                actors[i].SetFrame(frames[i,0]);
                actors[i].FaceLeft(unit.position.x>seat.x || (m.partner>=0?i>m.partner:rank>=count*.5f));
            }
            // Resize settled groups even when paused. Never jump a moving resident to a new floor.
            else if(route.roomSpan!=RoomSpan && route.flight<0 && route.floor==floor && unit.position==route.seat)
                unit.position=seat;
            route.seat=seat;
            route.roomSpan=RoomSpan;
            actors[i].Scale(Mathf.Min(1.09f,spacing*.68f)*(selected==i?1.06f:1));
            if(game.pauses!=Pause.None || clock.speed==0) return;
            var start=unit.position;
            var next=route.Next(start,floor,seat);
            if(next.x!=start.x) actors[i].FaceLeft(next.x<start.x);
            else if(next==start && m.partner>=0) actors[i].FaceLeft(i>m.partner);
            unit.position=Vector3.MoveTowards(start,next,Time.deltaTime*clock.speed*3.6f);
            if(clock.Slot==4 && m.activity==Activity.Train && actors[i].Rig!=null &&
               unit.position==seat && (m.partner<0 || Seated(m.partner)) &&
               (m.partner>=0 || m.personality=="용감")){
                // Reuse the class pose only. Practice must never call the encounter resolver.
                float practiceTime=(float)clock.elapsed+(i<m.partner?1.8f:0);
                float swing=Mathf.Repeat(practiceTime,3.6f);
                var rig=actors[i].Rig;
                string clip=rig.AttackClip(Mathf.FloorToInt(practiceTime/3.6f)+i,false);
                float duration=rig.Duration(clip);
                if(swing<duration){
                    rig.Attack(clip,swing,CueAt(swing,StrikeTime(clip,duration),duration),false);
                    return;
                }
            }
            Walk(i,Vector3.Distance(start,unit.position));
        }

        Vector2 focus,lastPointer;
        float magnification=1;
        float previousAspect;
        Vector2 DefaultFocus=>new(0,Mathf.Min(0,MapHeight/(2*Fit)-MapTall*.5f));
        bool dragging;
        float MapWidth=>UiWidth;
        float MapHeight=>UiHeight;
        float Fit=>Mathf.Max(MapWidth/MapSpan,MapHeight/MapTall);
        Vector2 MapCenter=>new(MapWidth*.5f,MapHeight*.5f);

        void ResetView()
        {
            magnification=1;
            focus=DefaultFocus;
            dragging=false;
        }

        void Navigate(Vector2 direction,float seconds,float wheel,Vector2 mouse,bool drag)
        {
            if(!Mathf.Approximately(previousAspect,view.aspect)){
                previousAspect=view.aspect;
                if(magnification==1) ResetView();
            }
            var pointer=mouse/UiScale;
            float before=Fit*magnification;
            magnification=Mathf.Clamp(magnification*Mathf.Pow(1.2f,wheel),1,4);
            float scale=Fit*magnification;
            focus+=(pointer-MapCenter)*(1/before-1/scale);
            focus+=direction.normalized*(seconds*420/scale);
            if(drag && dragging) focus+=(lastPointer-pointer)/scale;
            dragging=drag;
            lastPointer=pointer;
            if(wheel<0 && magnification==1) focus=DefaultFocus;
            float x=Mathf.Max(0,MapSpan/2-MapWidth/(2*scale));
            float y=Mathf.Max(0,MapTall/2-MapHeight/(2*scale));
            focus=new Vector2(Mathf.Clamp(focus.x,-x,x),Mathf.Clamp(focus.y,-y,y));
            view.orthographicSize=UiHeight/(2*scale);
            view.transform.position=new Vector3(focus.x,focus.y,-10);
        }

        void MapInput()
        {
            Vector2 mouse=Input.mousePosition;
            bool enabledInput=game.pending.Count==0;
            bool over=OverPanel(mouse);
            var move=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            if(enabledInput && Input.GetKeyDown(KeyCode.Home)) ResetView();
            Navigate(enabledInput?move:Vector2.zero,Time.unscaledDeltaTime,
                enabledInput && !over?Input.mouseScrollDelta.y:0,mouse,
                enabledInput && !over && (Input.GetMouseButton(1)||Input.GetMouseButton(2)));
            if(enabledInput && !over && Input.GetMouseButtonDown(0))
            {
                SelectAt(view.ScreenPointToRay(mouse));
                if(HasSelection) actors[selected].Rig?.Face?.Startle();
            }
        }

        void HouseLabels()
        {
            for(int i=0;i<Rooms.Length;i++){
                var room=(Activity)i;
                var p=view.WorldToScreenPoint(new Vector3(Center(room),Deck(Floor(room))+(Floor(room)==0?3.48f:2.85f),0))/UiScale;
                float y=UiHeight-p.y;
                var label=ui.rooms[i].rectTransform.parent as RectTransform;
                bool show=showSigns && p.x>=57 && p.x<=MapWidth-57 && y>=60 && y<=UiHeight-14 &&
                    !(p.x<530 && HasSelection && y<185);
                Visible(label,show);
                if(show) label.anchoredPosition=new Vector2(p.x-label.rect.width*.5f,-y+label.rect.height*.5f);
            }
            Write(ui.mapHelp,$"WASD · 우클릭 이동    휠 확대     {magnification*100:0}%");
            Visible(ui.locate,HasSelection && !game.Away(selected));
            if(HasSelection && !game.Away(selected)){
                var target=crew[selected].position;
                var room=game.team[selected].activity;
                string location=routes[selected]?.flight>=0?"계단":Mathf.Abs(target.x)<2.55f?"복도":
                    Mathf.Abs(target.x-Center(room))<4.5f && Mathf.Abs(target.y-Deck(Floor(room)))<.01f?"도착":"이동";
                Caption(ui.locate,$"{location}  ·  {Rooms[(int)room]}   |   용병 위치 보기");
            }
        }
    }
}
