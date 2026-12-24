using UnityEngine;
using System.Collections;
using System.IO;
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

        IEnumerator CheckLayout()
        {
            UnityEngine.Application.runInBackground=true;
            clock.speed=0;
            selected=2;
            bool ok=true;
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
                tab=1;
                yield return Snapshot("dispatch");
                tab=3;
                yield return Snapshot("demo");
                tab=4;
                yield return Snapshot("company");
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
                stepA|=actors[0].sprite==frames[0,1];
                stepB|=actors[0].sprite==frames[0,2];
                var pos=crew[0].position;
                hall |= Mathf.Abs(pos.x)<4 && pos.y==Deck(1);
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
            ok &= flames[0] && flames[0].enabled && actors[1].color.r<.5f;
            ok &= game.Purify(0) && game.Purify(1);
            selected=-1;
            yield return Snapshot("candidates");
            ok &= !flames[0].enabled && actors[1].color==Color.white;
            for(int h=0;h<5;h++) ok &= game.Hire(h%3);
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
                ok &= scenery.sprite==pass && scenery.sprite.texture==passArt;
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
            Debug.Log($"JW UI bounds and pointer {ok}");
            UnityEngine.Application.Quit(ok?0:1);
        }
    }
}
