using System;
using System.Linq;
using JohnsWarriors.Presentation;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace JohnsWarriors.Editor
{
    // Batch-only regression test. Use -executeMethod JohnsWarriors.Editor.ActorCheck.Run without -quit.
    public static class ActorCheck
    {
        const string Key="JW.ActorCheck";
        static bool failed;
        static int frames;
        static Outpost mixed;
        static SkeletonDataAsset data;
        static SkeletonAnimation rig;
        static Spine.TrackEntry track;

        public static void Run()
        {
            if(!Application.isBatchMode) throw new InvalidOperationException("Batch mode only");
            var scene=EditorSceneManager.OpenScene("Assets/_JonesWarriors/Scenes/Outpost.unity");
            var host=Object.FindFirstObjectByType<Outpost>();
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_JonesWarriors/Prefabs/Scout.prefab");
            Check(prefab && host && host.view && host.scenery && host.crew.Length==10,"scene references");
            foreach(var root in scene.GetRootGameObjects().Append(prefab))
                foreach(var t in root.GetComponentsInChildren<Transform>(true))
                    Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0,t.name);
            foreach(var unit in host.crew)
                Check(unit && (unit.GetComponentInChildren<SpriteRenderer>(true) ||
                    unit.GetComponentInChildren<SkeletonRenderer>(true)),"crew visual");
            Debug.Log("JW SCENE PASS | prefab and 10 crew anchors");
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Resume()
        {
            if(!SessionState.GetBool(Key,false)) return;
            SessionState.EraseBool(Key);
            Application.logMessageReceived+=(message,trace,type)=>{
                if(type==LogType.Exception || type==LogType.Error || type==LogType.Assert) failed=true;
            };
            EditorApplication.update+=Tick;
        }

        static void Check(bool condition,string label)
        {
            if(!condition) throw new InvalidOperationException("Actor check failed: "+label);
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying || Time.frameCount<4) return;
            try {
                Check(!failed,"Unity errors");
                if(frames++==0){
                    var host=Object.FindFirstObjectByType<Outpost>();
                    var roots=host.gameObject.scene.GetRootGameObjects();
                    foreach(string name in new[]{"Enemy 1","Enemy 2"}){
                        var enemy=roots.Single(x=>x.name==name);
                        Check(!enemy.activeSelf && enemy.GetComponentInChildren<SkeletonRenderer>(true),name);
                    }
                    Debug.Log("JW EDITOR AWAKE PASS | Enemy 1 and Enemy 2");
                    // Clone only for this play session, while inactive so references precede Awake.
                    host.gameObject.SetActive(false);
                    mixed=Object.Instantiate(host);
                    for(int i=0;i<mixed.crew.Length;i++) mixed.crew[i]=new GameObject("Sprite test",typeof(SpriteRenderer)).transform;
                    data=SkeletonDataAsset.CreateRuntimeInstance(SpineCheck.TestJson(),Array.Empty<AtlasAssetBase>(),true,.01f);
                    var anchor=new GameObject("Rig anchor").transform;
                    mixed.crew[0]=anchor;
                    var child=new GameObject("Rig");
                    child.transform.SetParent(anchor,false);
                    SkeletonAnimation.AddToGameObject(child,data);
                    rig=child.GetComponent<SkeletonAnimation>();
                    rig.GetComponent<MeshRenderer>().sortingOrder=73;
                    track=rig.AnimationState.SetAnimation(0,"walk",true);
                    anchor.gameObject.SetActive(false);
                    var enemyRig=new GameObject("Spine opponent");
                    SkeletonAnimation.AddToGameObject(enemyRig,data);
                    var serialized=new SerializedObject(mixed);
                    serialized.FindProperty("mercenaryData").objectReferenceValue=null;
                    serialized.FindProperty("slimeData").objectReferenceValue=null;
                    var slots=serialized.FindProperty("enemyRoots");
                    slots.arraySize=2;
                    slots.GetArrayElementAtIndex(0).objectReferenceValue=enemyRig.transform;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    mixed.gameObject.SetActive(true);
                    Check(!enemyRig.activeSelf && !enemyRig.GetComponent<SpriteRenderer>() &&
                        enemyRig.GetComponent<SkeletonRenderer>().SkeletonDataAsset==data,"Spine opponent");
                    return;
                }
                if(frames<8) return;
                Check(!rig.GetComponent<SpriteRenderer>() && !mixed.crew[0].GetComponent<SpriteRenderer>(),"extra sprite");
                Check(rig.GetComponent<SkeletonRenderer>().SkeletonDataAsset==data &&
                    rig.AnimationState.GetTrack(0)==track && rig.GetComponent<MeshRenderer>().sortingOrder==73,"Spine settings");
                Check(mixed.crew[1].GetComponent<SpriteRenderer>().sprite,"mixed sprite");
                Debug.Log("JW MIXED PLAY PASS | Spine crew and opponent, animation, renderer and sprite");
                EditorApplication.update-=Tick;
                EditorApplication.Exit(0);
            } catch(Exception ex){
                Debug.LogException(ex);
                EditorApplication.update-=Tick;
                EditorApplication.Exit(1);
            }
        }
    }
}
