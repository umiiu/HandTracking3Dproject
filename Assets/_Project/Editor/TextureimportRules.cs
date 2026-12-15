#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HandTrackingProject.EditorTools
{
  // Tu cai dat dung cho cac texture trong Assets/_Project/Texture (khong phai bam tay):
  // - File co chu "NormalGL" trong ten  => kieu Normal Map (neu khong, chieu noi se sai).
  // - Moi texture: lap lai (Repeat), loc Trilinear + Aniso 8 de gach khong bi mo khi nhin nghieng.
  // Chi chay khi texture duoc nhap vao (hoac Reimport). Co san menu Tools > HandTracking > Reimport Textures.
  public class TextureImportRules : AssetPostprocessor
  {
    // LUU Y: thu muc that la "Texture" (so it). Ban cu ghi "Textures" nen rule chua tung chay.
    private const string TextureFolder = "Assets/_Project/Texture/";

    private void OnPreprocessTexture()
    {
      if (!assetPath.StartsWith(TextureFolder)) return;
      var importer = (TextureImporter)assetImporter;

      if (assetPath.Contains("NormalGL"))
      {
        importer.textureType = TextureImporterType.NormalMap;
      }
      else if (assetPath.Contains("NormalDX"))
      {
        Debug.LogWarning("TextureImportRules: " + assetPath + " la NormalDX. Hay dung file NormalGL cho Unity.");
      }

      importer.wrapMode = TextureWrapMode.Repeat;
      importer.filterMode = FilterMode.Trilinear;
      importer.anisoLevel = 8;
      importer.mipmapEnabled = true;
    }

    // Texture da nhap tu truoc nen phai nhap lai moi ap dung rule: bam menu nay mot lan.
    [MenuItem("Tools/HandTracking/Reimport Textures")]
    private static void ReimportTextures()
    {
      AssetDatabase.ImportAsset(TextureFolder.TrimEnd('/'),
        ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
      Debug.Log("TextureImportRules: da nhap lai texture trong " + TextureFolder);
    }
  }
}
#endif