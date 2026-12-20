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
                ok &= Screen.width==size.x && Screen.height==size.y;
                ok &= UiWidth>=1023 && UiHeight>=719;
                Debug.Log($"JW UI {Screen.width}x{Screen.height} {UiWidth:F1} {UiHeight:F1}");
            }
            clock.speed=1;
            crew[0].position+=Vector3.left*2;
            bool stepA=false,stepB=false;
            Time.captureFramerate=60;
            for(int n=0;n<50;n++){
                yield return null;
                stepA|=actors[0].sprite==frames[0,1];
                stepB|=actors[0].sprite==frames[0,2];
                if(n==2) yield return Snapshot("walk");
            }
            Debug.Log($"JW stride {stepA} {stepB}");
            ok &= stepA && stepB;
            tab=0;
            game.region=2;
            game.Dispatch();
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
            }
            Debug.Log($"JW UI bounds and pointer {ok}");
            UnityEngine.Application.Quit(ok?0:1);
        }
    }
}
