using JohnsWarriors.Infrastructure;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using JohnsWarriors.Domain;
using JohnsWarriors.Presentation;

public static class SpikeBuild
{
    const string Root = "Assets/_JonesWarriors/";
    const string Scene = Root+"Scenes/Outpost.unity";

    static Texture2D Art(string name)
    {
        string path=Root+"Art/"+name+".png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Default;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.alphaIsTransparency=name!="Camp" && name!="Pass" && name!="Ruins";
        importer.mipmapEnabled=true;
        importer.filterMode=FilterMode.Trilinear;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    public static void Generate()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var camp=new GameObject("Outpost").AddComponent<Outpost>();
        camp.sheet=Art("Roster");
        camp.poses=new[]{Art("StrideA"),Art("StrideB"),Art("Windup"),Art("Strike"),Art("Hurt")};
        foreach(var tex in camp.poses)
            if(tex.width!=camp.sheet.width || tex.height!=camp.sheet.height)
                throw new System.Exception("Frame atlas grid mismatch");
        camp.campArt=Art("Camp");
        camp.passArt=Art("Pass");
        camp.ruinsArt=Art("Ruins");
        camp.view=new GameObject("Main Camera").AddComponent<Camera>();
        camp.view.tag="MainCamera";
        camp.view.gameObject.AddComponent<AudioListener>();
        camp.view.orthographic=true;
        camp.view.orthographicSize=6;
        camp.view.transform.position=new Vector3(0,0,-10);
        camp.view.clearFlags=CameraClearFlags.SolidColor;
        camp.view.backgroundColor=new Color(.09f,.055f,.08f);
        camp.scenery=new GameObject("Painted backdrop").AddComponent<SpriteRenderer>();
        const string scoutPath=Root+"Prefabs/Scout.prefab";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(scoutPath);
        if(!prefab){
            var unit=new GameObject("Scout",typeof(SpriteRenderer));
            prefab=PrefabUtility.SaveAsPrefabAsset(unit,scoutPath);
            Object.DestroyImmediate(unit);
        }
        camp.crew=new Transform[10];
        for(int i=0;i<10;i++){
            camp.crew[i]=((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
            camp.crew[i].position=new(-1.6f+(i%5-2)*2.05f,-2.25f+(i%2)*1.55f,0);
            camp.crew[i].gameObject.SetActive(i<5);
        }
        ArtistSetup.Assign(camp);
        UISceneBuilder.Ensure(camp);
        EditorSceneManager.SaveScene(scene,Scene);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
    }

    public static void Run()
    {
        foreach(int speed in new[]{1,2,3})
        {
            var c=new SimulationClock{speed=speed};
            int count=0;
            c.Advance(120d/speed,30,n=>{if(n!=++count) throw new System.Exception("order");});
            c.speed=0;
            c.Advance(90,30);
            c=JsonUtility.FromJson<SimulationClock>(JsonUtility.ToJson(c));
            if(count!=4 || c.Day!=2 || c.Slot!=1 || c.elapsed!=0) throw new System.Exception("clock");
        }
        var sim=new SimulationRunner(0);
        sim.pauses=Pause.User | Pause.Event;
        sim.pauses &= ~Pause.User;
        sim.Advance(60,30);
        if(sim.clock.completed!=0) throw new System.Exception("pause");
        sim.pauses=Pause.None;
        sim.Advance(30,30);
        if(sim.team[0].activity!=Activity.Train || sim.team[2].activity!=Activity.Rest)
            throw new System.Exception("capacity");
        sim=JsonUtility.FromJson<SimulationRunner>(JsonUtility.ToJson(sim));
        sim.Advance(30,30);
        if(sim.team[0].xp!=5 || sim.economy.rations!=130) throw new System.Exception("resume");
        sim.Advance(780,30);
        var fast=new SimulationRunner(0);
        fast.clock.speed=3;
        fast.Advance(280,30);
        fast.clock.speed=1;
        if(JsonUtility.ToJson(fast)!=JsonUtility.ToJson(sim) || sim.economy.cash!=245 || sim.economy.rations!=0)
            throw new System.Exception("week");
        sim.Advance(120,30);
        if(sim.team[0].hunger!=30) throw new System.Exception("hunger");
        sim.economy.Charge(300);
        if(sim.economy.debt!=70 || sim.economy.cash!=0) throw new System.Exception("debt");
        var clinic=new SimulationRunner(0);
        clinic.team[0].hp=50;
        clinic.team[0].treatment=true;
        clinic.Advance(60,30);
        if(clinic.team[0].hp!=62 || clinic.economy.medicine!=7) throw new System.Exception("clinic");
        var camp=new SimulationRunner(0);
        camp.team[0].treatment=camp.team[1].treatment=true;
        camp.team[0].hp=60;
        camp.team[1].hp=30;
        camp.Advance(30,30);
        if(camp.team[1].activity!=Activity.Treat || camp.bookings.Count!=5) throw new System.Exception("priority");
        camp.Advance(30,30);
        if(camp.team[1].hp!=42 || camp.relations.trust[1]!=53) throw new System.Exception("medical");
        var talk=new SimulationRunner(0);
        // Isolate the original tie-break case from individual preference modifiers.
        foreach(var person in talk.team) person.profile=3;
        talk.Advance(60,30);
        if(talk.team[2].partner!=3 || talk.team[3].partner!=2 || talk.team[4].partner!=-1)
            throw new System.Exception("pair");
        talk=JsonUtility.FromJson<SimulationRunner>(JsonUtility.ToJson(talk));
        talk.Advance(30,30);
        talk.relations.Change("talk:merc-3:1:3",2,3,2);
        if(talk.relations.affinity[13]!=2 || talk.relations.affinity[17]!=2 || talk.bookings.Count!=0)
            throw new System.Exception("dialogue");
        var route=new SimulationRunner(0);
        if(!route.Order(false) || route.Order(false) || !route.Order(true) || !route.Dispatch() || route.Dispatch())
            throw new System.Exception("orders");
        route.Advance(120,30);
        if(route.economy.swords!=1 || route.economy.beds!=5 || route.supplies!=20) throw new System.Exception("day one");
        route=JsonUtility.FromJson<SimulationRunner>(JsonUtility.ToJson(route));
        route.Advance(120,30);
        var wallet=route.economy;
        if(wallet.cash!=698 || wallet.rations!=100 || wallet.medicine!=7 || wallet.beds!=10 ||
           route.relations.reputation!=8 || route.relations.affinity[1]!=3 || route.Dispatch() ||
           wallet.Post("escort:return",210) || wallet.Post("bad",-1,-200) || wallet.cash!=698)
            throw new System.Exception("settlement");
        var pair=new SimulationRunner(0);
        pair.party=new[]{false,false,true,false,true};
        if(!pair.Dispatch() || pair.Away(0) || !pair.Away(4) || pair.supplies!=24) throw new System.Exception("party");
        pair.recall=true;
        pair.economy.cash=20;
        pair.Advance(120,30);
        if(pair.result!=Outcome.Withdrawn || pair.economy.debt!=85 || pair.relations.reputation!=-8 ||
           pair.economy.rations!=120 || pair.team[4].xp!=5) throw new System.Exception("recall");
        var lost=new SimulationRunner(0){policy=Policy.Bold};
        lost.party[2]=false;
        lost.team[0].hp=lost.team[1].hp=1;
        lost.Dispatch();
        lost.Advance(120,30);
        if(lost.result!=Outcome.Defeat || !lost.team[0].treatment || lost.team[0].hp!=0)
            throw new System.Exception("defeat");
        var events=new SimulationRunner(0);
        events.economy.cash=events.economy.rations=0;
        events.relations.trust[0]=19;
        events.relations.affinity[1]=events.relations.affinity[5]=-40;
        events.team[1].profile=3;
        events.team[0].stress=events.team[1].stress=80;
        events.Advance(840,30);
        foreach(string code in new[]{"E01","E02","E03","E08"})
            if(!events.history.Exists(line=>line.Contains(code))) throw new System.Exception(code);
        var file=Path.Combine("Temp",System.Guid.NewGuid()+".json");
        TraitCheck.Run(file);
        RecruitmentCheck.Run(file+".recruits");
        var disk=new SimulationRunner(0);
        disk.Dispatch();
        disk.Advance(120,30);
        SaveService.Save(file,disk);
        disk.Advance(120,30);
        SaveService.Save(file,disk);
        if(SaveService.Load(file,out bool backup).result!=Outcome.Won || backup) throw new System.Exception("save");
        File.WriteAllText(file,"{broken");
        var restored=SaveService.Load(file,out backup);
        restored.Advance(120,30);
        if(!backup || JsonUtility.ToJson(disk)!=JsonUtility.ToJson(restored)) throw new System.Exception("backup");
        SaveService.Save(file,restored);
        File.WriteAllText(file,"{\"version\":99}");
        try { SaveService.Save(file,disk); throw new System.Exception("future overwritten"); }
        catch(System.NotSupportedException){}
        var question=new SimulationRunner(0){interactive=true,queued=true};
        question.Advance(240,30);
        if(question.clock.completed!=4 || question.pending.Count!=1) throw new System.Exception("decision pause");
        var pendingFile=file+".pending";
        SaveService.Save(pendingFile,question);
        question=SaveService.Load(pendingFile,out backup);
        question.Decide(false);
        question.Decide(true);
        question.Advance(0,30);
        if(question.result!=Outcome.Denied || !question.escortDone || question.economy.cash!=658)
            throw new System.Exception("inspection");
        var support=new SimulationRunner(0);
        support.team[0].hp=50;
        support.Dispatch();
        support.Advance(60,30);
        if(!support.history.Exists(x=>x.Contains("E04"))) throw new System.Exception("support");
        if(!lost.history.Exists(x=>x.Contains("E05")) || !disk.history.Exists(x=>x.Contains("E06")))
            throw new System.Exception("return events");
        var repeat=new SimulationRunner(0){region=1};
        if(!repeat.Dispatch()) throw new System.Exception("local start");
        repeat.Advance(120,30);
        if(!repeat.escortDone || repeat.economy.cash!=785 || repeat.standing[1]!=8) throw new System.Exception("local");
        repeat.NextContract();
        repeat.region=2;
        if(!repeat.Dispatch()) throw new System.Exception("repeat start");
        repeat.Advance(240,30);
        if(!repeat.escortDone || repeat.economy.cash!=1115 || repeat.standing[2]!=8) throw new System.Exception("second");
        if(!repeat.Leave(4) || repeat.Leave(4) || repeat.economy.cash!=1085 || repeat.returnedKits!=1)
            throw new System.Exception("exit");
        int food=repeat.economy.rations;
        repeat.Advance(120,30);
        if(repeat.economy.rations!=food-16 || repeat.bookings.Exists(b=>b.occupant=="merc-5")) throw new System.Exception("former staff");
        var staged=new SimulationRunner(0){interactive=true,region=2};
        staged.Dispatch();
        staged.Advance(60,30);
        if(!staged.InCombat) throw new System.Exception("battle");
        staged.StepRound();
        SaveService.Save(file+".combat",staged);
        staged=SaveService.Load(file+".combat",out backup);
        staged.recall=true;
        staged.StepRound();
        if(staged.InCombat || staged.result!=Outcome.Withdrawn) throw new System.Exception("round recall");
        foreach(int version in new[]{1,2,3,4,5}){
            var previous=new SimulationRunner(0){version=version};
            previous.economy.cash=321;
            string old=JsonUtility.ToJson(previous);
            var upgraded=SaveService.Upgrade(old,version);
            if(upgraded.version!=SimulationRunner.CurrentVersion || upgraded.economy.cash!=321) throw new System.Exception("upgrade");
        }
        var legacy=SaveService.Upgrade("{\"completed\":9,\"elapsed\":3,\"speed\":2}",0);
        if(legacy.clock.Day!=3 || legacy.clock.Slot!=2) throw new System.Exception("clock restore");
        if(legacy.left.Length!=5 || legacy.pending.Count!=0) throw new System.Exception("legacy defaults");
        var again=new SimulationRunner(0){region=1};
        for(int i=0;i<2;i++){
            if(!again.Dispatch()) throw new System.Exception("replay start");
            again.Advance(120,30);
            again.NextContract();
        }
        if(again.standing[1]!=16 || again.economy.cash!=870) throw new System.Exception("repeat rewards");
        var v1=new SimulationRunner(0);
        var roster=string.Join(",",System.Array.ConvertAll(v1.team,m=>JsonUtility.ToJson(m)));
        var sparse="{\"version\":1,\"team\":["+roster+"],\"clock\":{\"completed\":2,\"speed\":1},\"economy\":{\"cash\":123}}";
        var imported=SaveService.Upgrade(sparse,1);
        if(imported.clock.Slot!=3 || imported.economy.cash!=123 || imported.pending.Count!=0 ||
           imported.team[2].partner!=-1 || imported.left.Length!=5) throw new System.Exception("old roster");
        var demo=new SimulationRunner(0){interactive=true,queued=true,pauses=Pause.User};
        demo.AdvanceToDecision(30);
        if(!demo.Away(0) || demo.pending.Count!=1) throw new System.Exception("demo departure");
        demo.Decide(true);
        demo.AdvanceToDecision(30);
        if(!demo.InCombat) throw new System.Exception("demo encounter");
        while(demo.InCombat) demo.StepRound();
        demo.AdvanceToDecision(30);
        demo.AdvanceToDecision(30);
        if(demo.report.Margin!=198 || demo.report.Cost!=102 || demo.report.mealsReturned!=2 ||
           demo.economy.cash!=943 || !demo.Order(false)) throw new System.Exception("demo settlement");
        SaveService.Save(file+".demo",demo);
        demo=SaveService.Load(file+".demo",out backup);
        demo.AdvanceToDecision(30);
        if(!demo.reinvested || demo.economy.swords!=1 || demo.economy.cash!=918 || demo.report.Margin!=198)
            throw new System.Exception("demo reinvestment");
        var social=new SimulationRunner(0);
        social.Advance(60,30);
        if(social.team[1].partner<0 || social.team[2].partner>=0) throw new System.Exception("social preference");
        var hiring=new SimulationRunner(0);
        if(hiring.Hire(0) || hiring.Trade(2,-13) || !hiring.Order(true)) throw new System.Exception("hire gates");
        hiring.Advance(240,30);
        hiring.relations.affinity[7]=17;
        if(!hiring.Hire(0) || hiring.relations.affinity[8]!=17 || hiring.relations.trust[5]!=50)
            throw new System.Exception("recruit");
        hiring.Advance(600,30);
        if(hiring.economy.cash!=0 || hiring.economy.debt!=95) throw new System.Exception("partial pay "+hiring.economy.debt);
        var replacement=new SimulationRunner(0);
        if(!replacement.Leave(0) || !replacement.Hire(1) || replacement.returnedKits!=0 ||
           replacement.economy.cash!=700 || replacement.team[0].id=="merc-1") throw new System.Exception("replace");
        if(!replacement.Trade(2,2) || !replacement.Trade(2,-2) || replacement.economy.cash!=692)
            throw new System.Exception("market spread");
        var chain=new SimulationRunner(0);
        chain.relations.affinity[1]=chain.relations.affinity[5]=12;
        chain.Advance(120,30);
        SaveService.Save(file+".bond",chain);
        chain=SaveService.Load(file+".bond",out backup);
        chain.Advance(240,30);
        if(chain.bonds!=1 || chain.relations.trust[0]!=51 || chain.OfferId=="1-001") throw new System.Exception("bond / offers");
        var csv=new System.Text.StringBuilder("mode,day,staff,cash,debt,rations,medicine,wins,losses,missed,bonds\n");
        for(int mode=0;mode<4;mode++){
            var month=MonthTrial.Run(mode,(day,s)=>csv.AppendLine($"{mode},{day},{s.Staff},{s.economy.cash},{s.economy.debt},{s.economy.rations},{s.economy.medicine},{s.victories},{s.defeats},{s.missedMeals},{s.bonds}"));
            if(mode==0 && (month.missedMeals>0 || month.economy.debt>0 || month.victories<1))
                throw new System.Exception("baseline viability");
            if((mode==1 || mode==3) && (month.Staff!=10 || month.Accrued!=200))
                throw new System.Exception("expanded payroll");
            if(mode==2 && (month.missedMeals!=460 || month.economy.debt!=1150))
                throw new System.Exception("idle consumption");
            var replay=MonthTrial.Run(mode,null,3);
            SaveService.Save(file+".month",month);
            var loaded=SaveService.Load(file+".month",out backup);
            if(JsonUtility.ToJson(month)!=JsonUtility.ToJson(replay) || JsonUtility.ToJson(month)!=JsonUtility.ToJson(loaded))
                throw new System.Exception("monthly replay");
            Debug.Log($"JW MONTH {mode} cash={month.economy.cash} debt={month.economy.debt} wins={month.victories} misses={month.missedMeals}");
        }
        File.WriteAllText("Logs/month.csv",csv.ToString());
        Debug.Log("JW DEMO PASS");
        Debug.Log("JW REPEAT AND LEGACY ROSTER PASS");
        Debug.Log("JW REGIONS EXIT ROUND MIGRATION PASS");
        Debug.Log("JW DECISIONS PASS");
        Debug.Log("JW PARTY DEFEAT RECALL EVENTS RECOVERY PASS");
        Debug.Log("JW PRIORITY PAIRS ORDERS ESCORT PASS");
        Debug.Log("JW CLOCK PASS / ROSTER / WEEK / RESUME / CLINIC");
        if(!System.IO.File.Exists(Scene) || System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-jwSetup")) Generate();
        else EditorSceneManager.OpenScene(Scene);
        var report=BuildPipeline.BuildPlayer(new[]{Scene},"Builds/Windows/JohnsWarriors.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("build");
    }
}
