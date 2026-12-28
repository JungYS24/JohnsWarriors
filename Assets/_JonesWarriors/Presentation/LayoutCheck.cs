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
            ok &= Press(ui.speeds[0]);
            yield return Snapshot("pause");
            ok &= ui.pause.activeSelf && Press(ui.resume);
            clock.speed=0;
            ok &= game.pauses==Pause.None && Press(ui.slot) && slot==2;
            slot=1;
            Debug.Log($"JW HUD input {ok}");
            foreach(var size in new[]{new Vector2Int(1024,768),new Vector2Int(1280,720),
                    new Vector2Int(1920,1080),new Vector2Int(1366,768)}){
                Screen.SetResolution(size.x,size.y,false);
                for(int k=0;k<10;k++) yield return null;
                for(int i=0;i<5;i++){
                    var pixel=view.WorldToScreenPoint(crew[i].position+Vector3.up);
                    ok &= !OverPanel(pixel);
                    SelectAt(view.ScreenPointToRay(pixel));
                    ok &= selected==i;
                }
                selected=2;
                ok &= OverPanel(new Vector2(Screen.width-120*UiScale,Screen.height*.5f));
                tab=0;
                yield return Snapshot("camp");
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
                ok &= Press(ui.tabs[0]);
                ok &= Screen.width==size.x && Screen.height==size.y;
                ok &= UiWidth>=1023 && UiHeight>=719;
                Debug.Log($"JW UI {Screen.width}x{Screen.height} {UiWidth:F1} {UiHeight:F1}");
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
            ok &= focus==Vector2.zero && magnification==1;
            magnification=2.5f;
            focus=crew[0].position;
            yield return Snapshot("zoom");
            magnification=1;
            tab=0;
            game=new SimulationRunner(20261222);
            game.Order(true);
            game.Advance(240,30);
            game.clock.speed=0;
            tab=4;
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
            for(int i=5;i<10;i++) ok &= crew[i].position!=crew[i-1].position;
            tab=0;
            game.interactive=true;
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
            phase=Beat*.55f;
            foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1024,768),new Vector2Int(1366,768),new Vector2Int(1920,1080)}){
                Screen.SetResolution(size.x,size.y,false);
                for(int k=0;k<10;k++) yield return null;
                yield return Snapshot("battle");
                foreach(int id in new[]{5,6,9,10,11}){
                    var foot=view.WorldToViewportPoint(actors[id].Root.position);
                    ok &= foot.x>.05f && foot.x<.95f && foot.y>.22f && foot.y<.42f;
                }
                ok &= scenery.sprite==pass && scenery.sprite.texture==passArt &&
                    actors[10].Rig.Visible && actors[11].Rig.Visible && actors[5].Rig.Visible;
            }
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
