using System;
using JohnsWarriors.Presentation;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ArtistSetup
{
    static SkeletonDataAsset Data(string name,params string[] clips)
    {
        string path=$"Assets/_JonesWarriors/Art/Spine/{name}/{name}";
        var data=AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(path+"_SkeletonData.asset");
        if(!data || data.atlasAssets.Length!=1 || !data.atlasAssets[0].PrimaryMaterial.mainTexture)
            throw new InvalidOperationException("Missing Spine atlas: "+path);
        var skeleton=data.GetSkeletonData(false);
        foreach(string clip in clips)
            if(skeleton.FindAnimation(clip)==null) throw new InvalidOperationException(name+" / "+clip);
        return data;
    }

    public static void Assign(Outpost host)
    {
        var so=new SerializedObject(host);
        so.FindProperty("mercenaryData").objectReferenceValue=Data("Mercenary","Idle","Walk","Atteck_1","Atteck_2");
        so.FindProperty("slimeData").objectReferenceValue=Data("Slime","Idle","Attack_1");
        so.ApplyModifiedProperties();
    }

    public static void Install()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Batch mode only");
        foreach(var name in new[]{"Mercenary","Slime"}){
            var importer=(TextureImporter)AssetImporter.GetAtPath($"Assets/_JonesWarriors/Art/Spine/{name}/{name}.png");
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.alphaIsTransparency=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        const string path="Assets/_JonesWarriors/Scenes/Outpost.unity";
        var scene=EditorSceneManager.OpenScene(path);
        Assign(UnityEngine.Object.FindFirstObjectByType<Outpost>());
        if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(path);
        Debug.Log("JW ARTIST PASS | 2 skeletons, 2 atlases, 6 clips");
    }
}
