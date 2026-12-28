using Spine.Unity;
using UnityEditor;
using UnityEngine;

namespace JohnsWarriors.Editor
{
    public static class SpineCheck
    {
        internal static TextAsset TestJson() => new TextAsset(@"{
                ""skeleton"":{""hash"":""JW-test"",""spine"":""4.3.00""},
                ""bones"":[{""name"":""root""}],
                ""animations"":{""walk"":{""bones"":{""root"":{
                    ""translate"":[{""x"":0},{""time"":1,""x"":100}]
                }}}}
            }"){name="JW-SpineCheck"};

        [MenuItem("Johns Warriors/Spine/런타임 재생 검사")]
        public static void Run()
        {
            // An attachment-free test skeleton keeps the check independent of character art.
            var json=TestJson();
            SkeletonDataAsset data=null;
            var actor=new GameObject("Spine check"){hideFlags=HideFlags.HideAndDontSave};
            try {
                data=SkeletonDataAsset.CreateRuntimeInstance(json,System.Array.Empty<AtlasAssetBase>(),true,.01f);
                SkeletonAnimation.AddToGameObject(actor,data);
                var state=actor.GetComponent<SkeletonAnimation>().AnimationState;
                var skeleton=actor.GetComponent<SkeletonRenderer>().Skeleton;
                state.SetAnimation(0,"walk",true);
                state.Update(.5f);
                state.Apply(skeleton);
                float x=skeleton.RootBone.Pose.X;
                if(!Mathf.Approximately(x,.5f)) throw new System.Exception($"Spine root X = {x}");
                Debug.Log($"JW SPINE PASS | walk 0.5 s | root X = {x}");
            } finally {
                Object.DestroyImmediate(actor);
                if(data) Object.DestroyImmediate(data);
                Object.DestroyImmediate(json);
            }
        }
    }
}
