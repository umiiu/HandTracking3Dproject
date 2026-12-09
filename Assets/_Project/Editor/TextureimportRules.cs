#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HandTrackingProject.EditorTools
{
  // Tu cai dat dung cho cac texture trong Assets/_Project/Textures (khong phai bam tay):
  // - File co chu "NormalGL" trong ten  => kieu Normal Map (neu khong, chieu noi se sai).
  // - Moi texture: lap lai (Repeat), loc Trilinear + Aniso 8 de gach khong bi mo khi nhin nghieng.
  // Chi chay khi texture duoc nhap vao (hoac Reimport).
  public class TextureImportRules : AssetPostprocessor
  {
    private const string TextureFolder = "Assets/_Project/Textures/";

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
  }
}
#endif