using UnityEngine;
using System.Collections;
using System.IO;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using JohnsWarriors.Domain;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        IEnumerator Snapshot(string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            var dir=Path.GetDirectoryName(UnityEngine.Application.consoleLogPath);
            File.WriteAllBytes(Path.Combine(dir,$"UI-{Screen.width}x{Screen.height}-{name}.png"),image.EncodeToPNG());
            Destroy(image);
        }

        bool Press(Button b)
        {
            if(!b.isActiveAndEnabled || !b.IsInteractable()) return false;
            var rect=(RectTransform)b.transform;
            Vector2 center=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            if(!OverPanel(center) || hits[0].gameObject!=b.gameObject) return false;
            return ExecuteEvents.Execute(b.gameObject,pointer,ExecuteEvents.pointerClickHandler);
        }

        // Exercise each weapon on the same hired anchor without rolling a new appearance.
        IEnumerator CheckWeapons(int id)
        {
            var member=game.team[id];
            var original=member.job;
            var rig=actors[id].Rig;
            var saved=actions[beatIndex];
            float time=phase;
            int[] health=(int[])shownHp.Clone();
            string[] expected={"Shield","Bow","Lyre","Weapon_1","Staff"};
            bool valid=true;
            foreach(Job job in System.Enum.GetValues(typeof(Job))){
                member.job=job;
                rig.Dress(member);
                actions[beatIndex]=(id,10,1,health[10]);
                phase=CurrentAttack.strike*(job==Job.Dealer || job==Job.Tank?1.03f:.8f);
                yield return Snapshot("weapon-"+job);
                valid &= rig.Visible && rig.Weapon.CorrectRegion && rig.Matches(member) && rig.Weapon.Equipped==expected[(int)job] &&
                    cue && cue.enabled && (rig.Clip=="Atteck_1" || rig.Clip=="Atteck_2");
                if(job==Job.Tank || job==Job.Bard){
                    actions[beatIndex]=(id,6,job==Job.Bard?-1:0,health[6]);
                    phase=CurrentAttack.strike+.1f;
                    yield return Snapshot("support-"+job);
                    valid &= cue.enabled && cue.sprite==cues[job==Job.Bard?5:4];
                }
            }
            member.job=original;
            rig.Dress(member);
            actions[beatIndex]=saved;
            phase=time;
            health.CopyTo(shownHp,0);
            Debug.Log("JW 5 weapons and support "+valid);
            if(!valid) UnityEngine.Application.Quit(1);
        }

        IEnumerator CheckFaces()
        {
            var rig=actors[0].Rig;
            var face=rig.Face;
            var m=game.team[0];
            var other=game.team[1];
            var state=(m.activity,m.partner,other.activity,other.partner,clock.elapsed);
            var positions=(crew[0].position,crew[1].position,routes[0].seat,routes[1].seat);
            int speed=clock.speed;
            clock.speed=0;
            bool blink=false,look=false;
            face.Reset(m);
            for(int n=0;n<360;n++){
                face.Tick(1f/60,false,false,false);
                blink|=face.Closed;
                look|=face.Looking;
            }
            bool valid=blink && look && rig.Matches(m);
            m.activity=other.activity=Activity.Talk;
            m.partner=1; other.partner=0;
            crew[0].position=routes[0].seat=new Vector3(6,Deck(2),0);
            crew[1].position=routes[1].seat=new Vector3(8,Deck(2),0);
            clock.elapsed=.1f;
            valid &= Speaker(0) && !Speaker(1);
            face.Tick(.1f,false,Speaker(0),false);
            valid &= face.Talking;
            clock.elapsed=3.1f;
            valid &= Speaker(1) && !Speaker(0);
            face.Tick(.1f,false,false,false);
            valid &= !face.Talking;
            (m.activity,m.partner,other.activity,other.partner,clock.elapsed)=state;
            (crew[0].position,crew[1].position,routes[0].seat,routes[1].seat)=positions;
            magnification=4;
            focus=crew[0].position+Vector3.up;
            face.Reset(m);
            for(int n=0;n<22;n++) face.Tick(1f/60,true,false,false);
            valid &= face.Sleep==1;
            yield return Snapshot("face-sleepy");
            face.Tick(.1f,true,false,true);
            yield return Snapshot("face-surprise");
            valid &= face.Surprise==1 && face.Talking;
            for(int n=0;n<48;n++) face.Tick(1f/60,true,false,false);
            valid &= face.Sleep==1 && face.Surprise==0 && !face.Talking;
            face.Tick(.4f,false,false,false);
            valid &= face.Sleep==0 && rig.Matches(m);
            face.Reset(m);
            face.Tick(.1f,false,true,false);
            yield return Snapshot("face-talk");
            face.Reset(m);
            valid &= !face.Talking && !face.Closed && rig.Matches(m);
            Debug.Log($"JW FACE blink={blink} gaze={look} talk, pause and recovery={valid}");
            ResetView();
            clock.speed=speed;
            faceCheckPassed=valid;
        }
        bool faceCheckPassed;

        IEnumerator CheckChatter()
        {
            game=new SimulationRunner(715);
            clock.completed=3;
            clock.speed=0;
            clock.elapsed=.55;
            selected=-1;
            manageOpen=false;
            string[] styles={"유쾌","냉정","성실","소심","탐욕"};
            for(int i=0;i<5;i++){
                game.team[i].personality=styles[i];
                game.team[i].friendId=null;
            }
            game.team[0].friendId=game.team[1].id;
            game.team[1].friendId=game.team[0].id;
            game.Plan();
            ResetView();
            yield return Snapshot("chat-wide");
            bool valid=game.team[0].partner==1 && bubbleCount==1 && speaking[0] &&
                Exchange(0,1)=="첫 파견 기억나?" && !ui.speech[0].raycastTarget;
            magnification=1.55f;
            focus=new Vector2(6,1);
            clock.elapsed=3.1;
            yield return Snapshot("chat-reply");
            valid &= BubbleLimit==2 && bubbleCount<=2 && speaking[1] && !speaking[0];
            magnification=2.25f;
            focus=crew[1].position+Vector3.up;
            yield return Snapshot("chat-close");
            valid &= BubbleLimit==3 && bubbleCount<=3 && bubbleCount>0;
            game.arrears[0]=15;
            valid &= Exchange(0,1).Contains("급여");
            game.arrears[0]=0;
            game.relations.affinity[1]=-30;
            valid &= Exchange(1,0).Contains("일 얘기");
            menuOpen=true;
            yield return null;
            valid &= bubbleCount==0;
            menuOpen=false;
            ResetView();
            game=new SimulationRunner(715);
            clock.completed=3;
            clock.speed=0;
            clock.elapsed=2.44;
            string[] practice={"용감","호전","탐욕","태만","소심"};
            for(int i=0;i<5;i++) game.team[i].personality=practice[i];
            game.Plan();
            for(int limit=1;limit<=3;limit++){
                magnification=1+(limit-1)*.5f;
                focus=new Vector2(-7,1.13f);
                yield return Snapshot("chat-limit"+limit);
                Debug.Log($"JW BUBBLES {limit} displayed={bubbleCount}");
                valid &= bubbleCount==limit;
            }
            valid &= game.team[0].partner==1 && game.team[1].partner==0;
            clock.elapsed=.35;
            clock.speed=1;
            yield return Snapshot("chat-practice");
            valid &= actors[1].Rig.Clip.StartsWith("Atteck_");
            ResetView();
            Debug.Log("JW CHAT zoom, friends, replies, arrears, conflict "+valid);
            chatterPassed=valid;
        }
        bool chatterPassed;

        IEnumerator CheckLayout()
        {
            UnityEngine.Application.runInBackground=true;
            clock.speed=0;
            selected=2;
            yield return null;
            yield return null;
            int count=ui.GetComponentsInChildren<RectTransform>(true).Length;
            bool ok=EventSystem.current && ui.canvas && ui.raycaster && ui.time.font.HasCharacter('전');
            ok &= ui.time.preferredWidth>0 && ui.time.mainTexture!=Texture2D.whiteTexture &&
                ui.time.canvasRenderer.materialCount>0;
            ok &= System.Array.TrueForAll(actors,a=>a.Rig!=null && a.Rig.Clip=="Idle");
            for(int i=0;i<game.team.Length;i++) ok &= actors[i].Rig.Matches(game.team[i]);
            ok &= Press(ui.speeds[0]);
            yield return Snapshot("pause");
            ok &= ui.pause.activeSelf && Press(ui.resume);
            clock.speed=0;
            ok &= game.pauses==Pause.None && Press(ui.menu);
            for(int frame=0;frame<10;frame++) yield return null;
            yield return Snapshot("menu");
            ok &= Press(ui.slot) && slot==2 && Press(ui.signs) && showSigns;
            ok &= Press(ui.signs) && !showSigns && Press(ui.menu);
            yield return null;
            slot=1;
            Debug.Log($"JW HUD input {ok}");
            foreach(var size in new[]{new Vector2Int(1024,768),new Vector2Int(1680,720),new Vector2Int(1280,720),
                    new Vector2Int(1920,1080),new Vector2Int(1366,768)}){
                Screen.SetResolution(size.x,size.y,false);
                for(int k=0;k<10;k++) yield return null;
                for(int i=0;i<5;i++){
                    var pixel=view.WorldToScreenPoint(crew[i].position+Vector3.up);
                    ok &= !OverPanel(pixel) && pixel.x>0 && pixel.x<Screen.width &&
                        pixel.y>0 && pixel.y<Screen.height;
                    SelectAt(view.ScreenPointToRay(pixel));
                    ok &= selected==i;
                }
                selected=-1;
                tab=0;
                yield return Snapshot("camp");
                if(size.x==1280){
                    ok &= Press(ui.menu);
                    yield return Snapshot("menu");
                    ok &= Press(ui.menu);
                    yield return null;
                }
                var backdrop=scenery.bounds;
                var lower=view.ViewportToWorldPoint(new Vector3(0,0,10));
                var upper=view.ViewportToWorldPoint(new Vector3(1,1,10));
                ok &= lower.x>=backdrop.min.x-.001f && lower.y>=backdrop.min.y-.001f &&
                    upper.x<=backdrop.max.x+.001f && upper.y<=backdrop.max.y+.001f;
                var edge=new Vector2(Screen.width-120*UiScale,Screen.height*.5f);
                ok &= !OverPanel(edge) && !ui.drawer.activeSelf && Press(ui.manage);
                yield return Snapshot("manage");
                ok &= OverPanel(edge) && ui.drawer.activeSelf;
                ok &= Press(ui.tabs[1]);
                yield return Snapshot("dispatch");
                ok &= tab==1 && ui.pages[1].isActiveAndEnabled && Press(ui.dispatch.regions[1]) && game.region==1;
                ok &= Press(ui.dispatch.regions[0]) && game.region==0;
                ok &= Press(ui.tabs[2]);
                yield return Snapshot("records");
                ok &= Press(ui.records.ledger) && showLedger && Press(ui.records.ledger) && !showLedger;
                ok &= Press(ui.tabs[3]);
                yield return Snapshot("demo");
                ok &= Press(ui.demo.edit) && tab==1;
                ok &= Press(ui.tabs[4]);
                yield return Snapshot("company");
                ok &= Press(ui.company.people[1]) && selected==1;
                ok &= Press(ui.tabs[0]) && Press(ui.manage);
                yield return null;
                ok &= Screen.width==size.x && Screen.height==size.y;
                ok &= UiWidth>=1023 && UiHeight>=719;
                Debug.Log($"JW UI {Screen.width}x{Screen.height} ok={ok} {UiWidth:F1} {UiHeight:F1}");
            }
            clock.speed=1;
            ok &= scenery.sprite==camp && camp.texture==campArt;
            ok &= Floor(Activity.Eat)==0 && Floor(Activity.Wait)==0 && Floor(Activity.Train)==1 &&
                Floor(Activity.Treat)==1 && Floor(Activity.Rest)==2 && Floor(Activity.Talk)==2;
            game.team[0].activity=Activity.Rest;
            bool stepA=false,stepB=false,hall=false,stairs=false;
            Time.captureFramerate=60;
            for(int n=0;n<650;n++){
                yield return null;
                stepA|=actors[0].Rig?.Clip=="Walk";
                stepB|=actors[0].Rig?.Clip=="Walk" && actors[0].Rig.Time>.15f;
                var pos=crew[0].position;
                hall |= Mathf.Abs(pos.x)<.01f && pos.y==Deck(1);
                if(routes[0].flight>=0) ok &= Mathf.Abs(pos.x)<.01f;
                if(!stairs && routes[0].flight==2 && pos.y>.3f){
                    stairs=true;
                    yield return Snapshot("walk");
                    game.pauses=Pause.User;
                    var stopped=crew[0].position;
                    yield return null;
                    ok &= stopped==crew[0].position;
                    game.pauses=Pause.None;
                }
            }
            Debug.Log($"JW stride {stepA} {stepB}");
            Debug.Log($"JW route hall={hall} stairs={stairs} end={crew[0].position} prior={ok}");
            ok &= hall && stairs && stepA && stepB && routes[0].floor==2 && crew[0].position.x==Center(Activity.Rest);
            game.team[0].activity=Activity.Treat;
            for(int n=0;n<480;n++) yield return null;
            ok &= routes[0].floor==1 && crew[0].position==new Vector3(Center(Activity.Treat),Deck(1),0);
            Debug.Log($"JW clinic {crew[0].position} valid={ok}");
            Time.captureFramerate=0;
            var center=MapCenter*UiScale;
            Navigate(Vector2.zero,0,4,center,true);
            Navigate(Vector2.zero,0,0,center+new Vector2(50,50),true);
            ok &= focus.x<0 && focus.y<0;
            Navigate(Vector2.zero,0,-100,center,false);
            ok &= focus==DefaultFocus && magnification==1;
            magnification=2.5f;
            focus=crew[0].position;
            yield return Snapshot("zoom");
            yield return CheckFaces();
            ok &= faceCheckPassed;
            yield return CheckChatter();
            ok &= chatterPassed;
            magnification=1;
            tab=0;
            game=new SimulationRunner(20261222);
            game.Order(true);
            game.Advance(240,30);
            game.clock.speed=0;
            tab=4;
            manageOpen=true;
            selected=0;
            game.team[0].infection=Blight.마염존속;
            game.team[1].infection=Blight.타락한존재;
            yield return Snapshot("infection");
            ok &= flames[0] && flames[0].enabled && actors[1].Tint.r<.5f;
            ok &= game.Purify(0) && game.Purify(1);
            selected=-1;
            yield return Snapshot("candidates");
            ok &= !flames[0].enabled && actors[1].Tint==Color.white;
            ok &= Press(ui.company.candidates[0]) && game.Staff==6;
            for(int h=1;h<5;h++) ok &= game.Hire(h%3);
            game.clock.speed=0;
            tab=4;
            yield return Snapshot("expanded");
            for(int i=0;i<game.team.Length;i++) ok &= actors[i].Rig.Matches(game.team[i]);
            Debug.Log("JW outfit after hire and purification "+ok);
            for(int i=5;i<10;i++) ok &= crew[i].position!=crew[i-1].position;
            tab=0;
            game.interactive=true;
            manageOpen=false;
            game.region=2;
            System.Array.Clear(game.party,0,10);
            game.party[5]=game.party[6]=game.party[9]=true;
            ok &= game.Dispatch();
            clock.speed=1;
            game.Advance(60,30);
            clock.speed=0;
            yield return null;
            BeginRound();
            int hit=actions.FindIndex(a=>a.damage>0);
            if(hit<0){ UnityEngine.Application.Quit(1); yield break; }
            beatIndex=hit;
            phase=CurrentAttack.strike+.12f;
            foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1024,768),new Vector2Int(1366,768),new Vector2Int(1920,1080)}){
                Screen.SetResolution(size.x,size.y,false);
                for(int k=0;k<10;k++) yield return null;
                yield return Snapshot("battle");
                foreach(int id in game.Squad) ok &= actors[id].Rig.Matches(game.team[id]);
                foreach(int id in new[]{5,6,9,10,11}){
                    var foot=view.WorldToViewportPoint(actors[id].Root.position);
                    ok &= foot.x>.05f && foot.x<.95f && foot.y>.22f && foot.y<.42f;
                }
                ok &= scenery.sprite==pass && scenery.sprite.texture==passArt &&
                    actors[10].Rig.Visible && actors[11].Rig.Visible && actors[5].Rig.Visible;
            }
            ok &= !ui.arena.health.isActiveAndEnabled && Press(ui.details);
            yield return Snapshot("details");
            ok &= ui.arena.health.isActiveAndEnabled && Press(ui.details);
            yield return CheckWeapons(9);
            // Freeze playback and preview the same frame with each contract backdrop.
            game.region=1;
            yield return Snapshot("ruins");
            ok &= scenery.sprite==ruins && scenery.sprite.texture==ruinsArt && ruinsArt!=passArt;
            game.region=0;
            yield return new WaitForEndOfFrame();
            ok &= scenery.sprite==pass;
            if(!ok){
                Debug.LogError("JW cutaway or region regression");
            }
            ok &= ui.battle.activeSelf && !ui.headquarters.activeSelf &&
                ui.GetComponentsInChildren<RectTransform>(true).Length==count &&
                Press(ui.arena.policy[0]) && game.policy==Policy.Safe;
            Debug.Log($"JW UI bounds and pointer {ok}");
            UnityEngine.Application.Quit(ok?0:1);
        }
    }
}
