using System.Collections;
using UnityEngine;
using JohnsWarriors.Domain;
using JohnsWarriors.Infrastructure;
namespace JohnsWarriors.Presentation {
 public partial class Outpost {
    void Furnish(int kind,float x,float y=0)=>Place(activeCell,kind,Origin(activeCell)+new Vector3(x,y));
    IEnumerator CheckRooms(){
        Time.captureFramerate=60;
        clock.speed=0;
        yield return null;yield return null;
        bool ok=plan.cells.Count==1 && placed.Count==0;
        CaptureView("empty");
        ok &= game.Staff==1 && game.team.Length==1 && System.Array.FindAll(crew,t=>t.gameObject.activeSelf).Length==1;
        string solo=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.consoleLogPath),"solo-test.json");
        for(int n=1;n<=4;n++){
            SaveService.Save(solo,game);
            game=SaveService.Load(solo,out bool backup);
            SyncRooms();
            ok &= !backup && game.Staff==n && plan.cells.Count==1 && game.Hire(0);
            yield return null;
        }
        Debug.Log($"SOLO test={ok} hiredTo={game.Staff}");
        game=new SimulationRunner(20261222){interactive=true};
        clock.speed=0;
        SyncRooms();
        yield return null;
        ok &= Press(editButton) && editing;
        yield return null;
        ok &= Press(picks[19]) && tool==19;
        Choose(-1);
        Place(0,19,Vector3.zero);
        var trial=Current.items[0];
        Current.items.Remove(trial);
        CommitMove(0,trial,new Vector3(1,1));
        ok &= trial.x==1 && trial.y==1;
        Current.items.Remove(trial);
        Destroy(placed[trial]);placed.Remove(trial);
        Furnish(0,-2.95f);Furnish(19,-2.3f,1.25f);Furnish(16,-.1f,.68f);
        Furnish(9,1.7f,1.45f);Furnish(5,.9f);Furnish(18,-3.75f,.65f);
        Current.wall=1;Current.floor=2;FinishRoom(0);
        yield return null;yield return null;
        var mode=ui.canvas.renderMode;
        ui.canvas.renderMode=RenderMode.ScreenSpaceCamera;
        ui.canvas.worldCamera=view;
        ui.canvas.planeDistance=2;
        yield return null;
        Canvas.ForceUpdateCanvases();
        CaptureView("decor");
        ui.canvas.renderMode=mode;
        ToggleDecor();
        yield return null;yield return null;
        CaptureView("home");
        ok &= crew[0].gameObject.activeSelf;
        ToggleDecor();
        Expand(1,0);
        Furnish(4,-3);Furnish(1,-1.38f);Furnish(3,-.35f);Furnish(2,1.43f);
        Furnish(19,.3f,1.21f);
        Expand(0,1);
        Furnish(10,-3.2f);Furnish(11,-1.42f);Furnish(12,.52f);Furnish(17,2.03f);
        Current.wall=2;FinishRoom(activeCell);
        Expand(-1,0);
        Furnish(13,-2.7f);Furnish(14,-.45f);Furnish(15,1.6f);
        Current.wall=3;FinishRoom(activeCell);
        Expand(0,1);
        Furnish(6,-2.94f);Furnish(7,-.84f);Furnish(8,1.42f);Furnish(19,1.9f,1.25f);
        Current.floor=1;FinishRoom(activeCell);
        ToggleDecor();
        game.team[0].activity=Activity.Train;
        game.team[1].activity=Activity.Rest;
        game.team[2].activity=Activity.Eat;
        game.team[3].activity=Activity.Treat;
        clock.speed=1;
        bool gate=false;
        for(int n=0;n<370;n++){
            yield return null;
            gate|=routes[0].transit>0;
        }
        ok &= gate && routes[0].floor==2 && Seated(0);
        CaptureView("rooms");
        string file=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.consoleLogPath),"rooms-test.json");
        SaveService.Save(file,game);
        game=SaveService.Load(file,out bool recovered);
        yield return null;yield return null;
        ok &= !recovered && plan.cells.Count==5 && placed.Count==22 && plan.cells[0].wall==1 && plan.cells[0].floor==2;
        Debug.Log($"ROOMS test={ok} travel={gate} count={placed.Count} loaded={plan.cells.Count}");
        clock.speed=0;
        game.headquarters=new RoomPlan();SyncRooms();ToggleDecor();
        yield return null;
        for(int page=1;page<=2;page++){
            ok &= Press(pagesDecor[page]);
            yield return null;
            int offset=page==1?FirstNormal:FirstCrystal;
            for(int i=0;i<SecondNames.Length;i++){
                int k=offset+i;
                ok &= Press(picks[k]) && tool==k;
                Furnish(k,0);Choose(-1);
            }
        }
        SaveService.Save(file,game);
        game=SaveService.Load(file,out recovered);
        SyncRooms();
        ok &= !recovered && placed.Count==46;
        for(int i=0;i<46;i++)ok &= Current.items[i].kind==FirstNormal+i;
        Debug.Log($"P2 test={ok} restored={placed.Count}");
        for(int page=1;page<=2;page++){
            game.headquarters=new RoomPlan();SyncRooms();ResetView();
            SwitchDecor(page);
            int k=page==1?FirstNormal:FirstCrystal;
            Furnish(k,-2.93f);Furnish(k+19,-.65f);Furnish(k+21,1.68f);
            Furnish(k+20,-.57f,1.4f);Furnish(k+22,3.44f,1.55f);
            ui.canvas.renderMode=RenderMode.ScreenSpaceCamera;
            ui.canvas.worldCamera=view;ui.canvas.planeDistance=2;
            yield return null;yield return null;
            Canvas.ForceUpdateCanvases();
            CaptureView(page==1?"yellow-normal":"yellow-crystal");
            ui.canvas.renderMode=mode;
        }
        Application.Quit(ok?0:1);
    }
 }
}
