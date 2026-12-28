using UnityEditor;
using UnityEngine;
using System.IO;

// The exported eyebrow is black ink. Preserve its coverage as tintable premultiplied white.
sealed class BrowMask : AssetPostprocessor
{
    const string BasePath="Assets/_JonesWarriors/Art/Spine/Mercenary/Mercenary";
    sealed class MetadataOnly : Spine.TextureLoader
    {
        public void Load(Spine.AtlasPage page,string path) {}
        public void Unload(object texture) {}
    }

    void OnPostprocessTexture(Texture2D texture)
    {
        if(assetPath!=BasePath+".png") return;
        var path=BasePath+".atlas.txt";
        context.DependsOnSourceAsset(path);
        using var reader=File.OpenText(path);
        var atlas=new Spine.Atlas(reader,"",new MetadataOnly());
        var r=atlas.FindRegion("Eyebrow_1");
        if(r==null || r.page.name!=Path.GetFileName(assetPath) ||
            r.page.width!=texture.width || r.page.height!=texture.height)
            throw new InvalidDataException("Check Mercenary eyebrow atlas size and page.");
        // Spine has already swapped packed dimensions for rotated regions.
        int y=texture.height-r.y-r.packedHeight;
        var mask=texture.GetPixels(r.x,y,r.packedWidth,r.packedHeight);
        for(int i=0;i<mask.Length;i++) mask[i]=Color.white*mask[i].a;
        texture.SetPixels(r.x,y,r.packedWidth,r.packedHeight,mask);
        texture.Apply();
        Debug.Log("JW BROW MASK "+r.packedWidth+"x"+r.packedHeight);
    }
}