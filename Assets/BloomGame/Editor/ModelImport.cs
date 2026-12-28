using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BloomGame.EditorTools
{
    /// <summary>Import rules for models written by ArtSource scripts. Clips are sliced from the sidecar table.</summary>
    public sealed class ModelImport : AssetPostprocessor
    {
        [Serializable] public sealed class Clip { public string name; public int start, end; public bool loop; public int[] marks; }
        [Serializable] public sealed class Table { public int fps; public Clip[] clips; }

        public const string Folder = "Assets/BloomGame/Art/Models/";
        public static Table Read(string model) { var p = Path.ChangeExtension(model, ".clips.json"); return File.Exists(p) ? JsonUtility.FromJson<Table>(File.ReadAllText(p)) : null; }
        public override uint GetVersion() => 5;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var m = (ModelImporter)assetImporter; bool rigged = Read(assetPath) != null;
            m.materialImportMode = ModelImporterMaterialImportMode.None; m.bakeAxisConversion = true; m.isReadable = true; m.importBlendShapes = false; m.importCameras = m.importLights = false; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None;
            m.animationType = rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None; m.importAnimation = rigged; m.avatarSetup = rigged ? ModelImporterAvatarSetup.CreateFromThisModel : ModelImporterAvatarSetup.NoAvatar; m.animationCompression = ModelImporterAnimationCompression.Off; m.optimizeGameObjects = false;
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Folder) || Read(assetPath) is not { } t) return;
            var m = (ModelImporter)assetImporter; var take = m.importedTakeInfos[0]; float off = take.bakeStartTime * take.sampleRate;
            m.clipAnimations = Array.ConvertAll(t.clips, c => new ModelImporterClipAnimation { name = c.name, takeName = take.name, firstFrame = off + c.start, lastFrame = off + c.end, loopTime = c.loop, lockRootRotation = true, lockRootHeightY = true, lockRootPositionXZ = true, keepOriginalOrientation = true, keepOriginalPositionXZ = true, keepOriginalPositionY = true });
        }

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(Folder)) { var p = (TextureImporter)assetImporter; p.textureType = TextureImporterType.Default; p.mipmapEnabled = true; p.mipMapBias = -.5f; p.anisoLevel = 4; p.textureCompression = TextureImporterCompression.CompressedHQ; return; }
            bool painting = assetPath.StartsWith(PaintingImport.Folder); if (!painting && !assetPath.StartsWith("Assets/BloomGame/Art/UI/")) return;
            var t = (TextureImporter)assetImporter; t.textureType = TextureImporterType.Default; t.alphaIsTransparency = true; t.mipmapEnabled = true; t.wrapMode = painting && assetPath.Contains("/Paper") ? TextureWrapMode.Mirror : TextureWrapMode.Clamp; t.textureCompression = TextureImporterCompression.CompressedHQ; t.npotScale = painting ? TextureImporterNPOTScale.ToNearest : TextureImporterNPOTScale.None;      // odd sizes with mipmaps cannot be compressed
        }
    }
}
