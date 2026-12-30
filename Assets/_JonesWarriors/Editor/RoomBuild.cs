using UnityEditor;
using UnityEngine;
using JohnsWarriors.Presentation;
using UnityEditor.Build.Reporting;
public static class RoomBuild {
 public static void Run(){
 const string root="Assets/_JonesWarriors/";
 const string path=root+"Resources/RoomKit.asset";
 const string art=root+"Art/PropsP1/";
 var kit=AssetDatabase.LoadAssetAtPath<RoomKit>(path);
 if(!kit){
 kit=ScriptableObject.CreateInstance<RoomKit>();
 kit.room=AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Art/Cells/Empty.png");
 kit.lantern=AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Art/Cells/Lantern.png");
 kit.sky=AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Resources/AetherLapis/Sky.png");
 kit.pulse=AssetDatabase.LoadAssetAtPath<Material>(art+"CrystalPulse.mat");
 string[] ids="01_Bed 09_RoundTable 10_DiningTable 11_Chair 13_Stove 19_QuestBoard 20_RecruitBoard 21_CaptainDesk 23_MapTable 27_Banner 28_Dummy 29_Target 30_WeaponRack 37_InfirmaryBed 40_Altar 43_Door 44_Window 45_Stairs 46_Torch".Split(' ');
 kit.props=System.Array.ConvertAll(ids,id=>AssetDatabase.LoadAssetAtPath<GameObject>(art+"Prefabs/"+id+".prefab"));
 if(!kit.room||!kit.sky||!kit.pulse||!kit.lantern||System.Array.Exists(kit.props,x=>!x))throw new System.Exception("Missing art");
 AssetDatabase.CreateAsset(kit,path);
 AssetDatabase.SaveAssets();
 }
 var report=BuildPipeline.BuildPlayer(new[]{root+"Scenes/Outpost.unity"},System.Environment.GetEnvironmentVariable("JW_ROOM_BUILD") ?? "Builds/RoomTest/JW.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
 if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
 }
}
