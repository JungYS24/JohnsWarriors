using UnityEngine;
using JohnsWarriors.Domain;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        static readonly string[] Rooms={"식당·주점","훈련장","숙소","서재·대화","의무실","접수 로비"};
        class Traveler
        {
            public int floor,flight=-1;
            public bool present;
            public Vector3 seat;
            public float transit;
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
            int floor=plan.Destination(m.activity);
            int rank=0,count=0;
            for(int j=0;j<game.team.Length;j++){
                if(game.left[j] || game.Away(j) || plan.Destination(game.team[j].activity)!=floor) continue;
                if(SeatKey(j)<SeatKey(i)) rank++;
                count++;
            }
            float spacing=Mathf.Min(1.47f,6.05f/Mathf.Max(1,count-1));
            var seat=Origin(floor)+new Vector3(-.82f+(rank-(count-1)*.5f)*spacing,Ground);
            if(game.clock.Slot==4 && game.Pastime(i)=="순찰"){
                float stride=Mathf.PingPong((float)clock.elapsed*.38f,2)-1;
                seat.x+=stride*Mathf.Min(1.55f,spacing*.28f);
            }
            var unit=crew[i];
            if(displayed!=game || !route.present){
                route.floor=floor;
                route.flight=-1;
                route.present=true;
                unit.position=seat;
                actors[i].SetFrame(frames[i,0]);
                actors[i].FaceLeft(rank>=count*.5f);
            }
            route.seat=seat;
            float size=Mathf.Clamp(spacing*.7f,.54f,.86f)*(selected==i?1.06f:1);
            actors[i].Scale(size);
            if(game.pauses!=Pause.None || clock.speed==0)return;
            var start=unit.position;
            float dt=Time.deltaTime*clock.speed;
            if(route.floor!=floor && route.flight<0){
                route.flight=floor;
                route.transit=0;
            }
            Vector3 next=seat;
            if(route.flight>=0){
                next=Gate(route.floor);
                if(start==next){
                    route.transit+=dt;
                    if(route.transit>=.24f)route.floor=route.flight;
                    unit.position=Gate(route.floor);
                    actors[i].Scale(size*Mathf.Clamp01(Mathf.Abs(route.transit-.24f)/.24f));
                    if(route.transit>=.48f)route.flight=-1;
                    Walk(i,0);
                    return;
                }
            }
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
        Vector2 DefaultFocus=>(leftBottom+rightTop)*.5f;
        bool dragging;
        float MapWidth=>UiWidth;
        float MapHeight=>UiHeight-(editing?222:96);
        float MapSpan=>rightTop.x-leftBottom.x+11.8f;
        float MapTall=>rightTop.y-leftBottom.y+6.45f;
        float Fit=>Mathf.Min(MapWidth/MapSpan,MapHeight/MapTall);
        Vector2 MapCenter=>new(MapWidth*.5f,UiHeight*.5f+(editing?58:0));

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
            var d=DefaultFocus;
            focus=new Vector2(Mathf.Clamp(focus.x,d.x-x,d.x+x),Mathf.Clamp(focus.y,d.y-y,d.y+y));
            view.orthographicSize=UiHeight/(2*scale);
            view.transform.position=new Vector3(focus.x,focus.y-(editing?58/scale:0),-10);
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
            if(editing){DecorInput(mouse,over);return;}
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
                int cell=plan.Destination(room);
                var p=view.WorldToScreenPoint(Origin(cell)+Vector3.up*2.2f)/UiScale;
                float y=UiHeight-p.y;
                var label=ui.rooms[i].rectTransform.parent as RectTransform;
                bool show=!editing && showSigns && plan.cells[cell].role==i && p.x>=57 && p.x<=MapWidth-57 && y>=60 && y<=UiHeight-14 &&
                    !(p.x<530 && HasSelection && y<185);
                Visible(label,show);
                if(show) label.anchoredPosition=new Vector2(p.x-label.rect.width*.5f,-y+label.rect.height*.5f);
            }
            Write(ui.mapHelp,$"WASD · 우클릭 이동    휠 확대     {magnification*100:0}%");
            Visible(ui.locate,HasSelection && !game.Away(selected));
            if(HasSelection && !game.Away(selected)){
                var target=crew[selected].position;
                var room=game.team[selected].activity;
                string location=routes[selected]?.flight>=0?"마법진":Seated(selected)?"도착":"이동";
                Caption(ui.locate,$"{location}  ·  {Rooms[(int)room]}   |   용병 위치 보기");
            }
        }
    }
}
