using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using JohnsWarriors.Domain;
using JohnsWarriors.Presentation;

public static class SpikeBuild
{
    const string Root = "Assets/_JonesWarriors/";
    const string Scene = Root+"Scenes/Outpost.unity";

    static Material Paint(string name, string hex)
    {
        var m = new Material(Shader.Find("Standard"));
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        m.color=color;
        AssetDatabase.CreateAsset(m,Root+"Prefabs/"+name+".mat");
        return m;
    }
    static Renderer Part(Transform parent, Material m, Vector3 p, Vector3 size, bool round=false)
    {
        var obj=GameObject.CreatePrimitive(round?PrimitiveType.Sphere:PrimitiveType.Cube);
        obj.name=m.name;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=p;
        obj.transform.localScale=size;
        obj.GetComponent<Renderer>().sharedMaterial=m;
        return obj.GetComponent<Renderer>();
    }

    static void Generate()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        var camp=new GameObject("Outpost").AddComponent<Outpost>();
        camp.view=Camera.main;
        camp.view.orthographic=true;
        camp.view.orthographicSize=6;
        camp.view.transform.SetPositionAndRotation(new(0,11,-14),Quaternion.Euler(36,0,0));
        var wood=Paint("Timber","995938");
        var ink=Paint("Leather","322536");
        var grass=Paint("Moss","70936A");
        var sand=Paint("Trail","D8AB74");
        Part(null,grass,new(0,-.16f,0),new(60,.3f,60));
        Part(null,sand,new(0,-.1f,0),new(30,.2f,2));
        camp.wall=Part(null,wood,new(0,1,-3.3f),new(5,2,.4f));
        Object.DestroyImmediate(camp.wall.GetComponent<Collider>());
        for(int i=-4;i<=4;i++)
            Part(null,wood,new(i*2,1,5),new(1.95f,2,.5f));
        var unit=new GameObject("Scout").transform;
        Part(unit,Paint("Coat","25858D"),new(0,.65f,0),new(.8f,.9f,.6f),true);
        Part(unit,Paint("Face","FFBC86"),new(0,1.32f,0),new(1.1f,1,.95f),true);
        Part(unit,ink,new(0,1.61f,.04f),new(1.25f,.73f,1.12f),true);
        Part(unit,Paint("Plume","FF633A"),new(.26f,2,0),new(.25f,.45f,.25f),true);
        foreach(int sign in new[]{-1,1})
        {
            Part(unit,ink,new(.2f*sign,1.31f,-.44f),new(.085f,.15f,.08f),true);
            Part(unit,ink,new(.22f*sign,.17f,0),new(.34f,.34f,.47f));
        }
        var prefab=PrefabUtility.SaveAsPrefabAsset(unit.gameObject,Root+"Prefabs/Scout.prefab");
        Object.DestroyImmediate(unit.gameObject);
        camp.crew=new Transform[10];
        for(int i=0;i<10;i++){
            camp.crew[i]=((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
            camp.crew[i].position=new((i%5-2)*2.5f,0,i<5?-2:2);
        }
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
        var sim=new SimulationRunner();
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
        var fast=new SimulationRunner();
        fast.clock.speed=3;
        fast.Advance(280,30);
        fast.clock.speed=1;
        if(JsonUtility.ToJson(fast)!=JsonUtility.ToJson(sim) || sim.economy.cash!=245 || sim.economy.rations!=0)
            throw new System.Exception("week");
        sim.Advance(120,30);
        if(sim.team[0].hunger!=30) throw new System.Exception("hunger");
        sim.economy.Charge(300);
        if(sim.economy.debt!=70 || sim.economy.cash!=0) throw new System.Exception("debt");
        var clinic=new SimulationRunner();
        clinic.team[0].hp=50;
        clinic.team[0].treatment=true;
        clinic.Advance(60,30);
        if(clinic.team[0].hp!=62 || clinic.economy.medicine!=7) throw new System.Exception("clinic");
        var camp=new SimulationRunner();
        camp.team[0].treatment=camp.team[1].treatment=true;
        camp.team[0].hp=60;
        camp.team[1].hp=30;
        camp.Advance(30,30);
        if(camp.team[1].activity!=Activity.Treat || camp.bookings.Count!=5) throw new System.Exception("priority");
        camp.Advance(30,30);
        if(camp.team[1].hp!=42 || camp.relations.trust[1]!=53) throw new System.Exception("medical");
        var talk=new SimulationRunner();
        talk.Advance(60,30);
        if(talk.team[2].partner!=3 || talk.team[3].partner!=2 || talk.team[4].partner!=-1)
            throw new System.Exception("pair");
        talk=JsonUtility.FromJson<SimulationRunner>(JsonUtility.ToJson(talk));
        talk.Advance(30,30);
        talk.relations.Change("talk:merc-3:1:3",2,3,2);
        if(talk.relations.affinity[13]!=2 || talk.relations.affinity[17]!=2 || talk.bookings.Count!=0)
            throw new System.Exception("dialogue");
        var route=new SimulationRunner();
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
        Debug.Log("JW PRIORITY PAIRS ORDERS ESCORT PASS");
        Debug.Log("JW CLOCK PASS / ROSTER / WEEK / RESUME / CLINIC");
        if(!System.IO.File.Exists(Scene)) Generate();
        else EditorSceneManager.OpenScene(Scene);
        var report=BuildPipeline.BuildPlayer(new[]{Scene},"Builds/Windows/JohnsWarriors.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("build");
    }
}
