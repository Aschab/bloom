using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BloomGame.EditorTools
{
    /// <summary>Collects models, sounds and materials into one catalog and builds the arena scene. Safe to run any time.</summary>
    public static class ArtBaker
    {
        const string Models = ModelImport.Folder, Art = "Assets/BloomGame/Art/", Generated = Art + "Generated/", ScenePath = "Assets/BloomGame/Scenes/Arena.unity";

        [MenuItem("Bloom/Rebuild art and arena")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Generated); Directory.CreateDirectory("Assets/BloomGame/Resources"); PaintingImport.Run(); AssetDatabase.Refresh(); Settings();
            const string path = "Assets/BloomGame/Resources/ArtCatalog.asset";
            var c = AssetDatabase.LoadAssetAtPath<ArtCatalog>(path); if (!c) { c = ScriptableObject.CreateInstance<ArtCatalog>(); AssetDatabase.CreateAsset(c, path); }
            c.girl = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Girl.fbx"); c.girlClips = Clips("Girl", 0, false);
            c.crowd = new[] { "Ashigaru", "Parasol", "Tengu", "Oni", "General" }.Select(Bake).ToArray();
            c.props = Directory.GetFiles(Models, "*.fbx").Select(Path.GetFileNameWithoutExtension).Where(n => ModelImport.Read(Models + n + ".fbx") == null).Select(n => new NamedMesh { name = n, mesh = Flatten(n) }).ToArray();
            c.ink = Mat("Ink", "Ink"); c.inkTwoSided = Mat("InkTwoSided", "Ink", m => m.SetFloat("_Cull", 0)); c.inkCrowd = Mat("InkCrowd", "Ink", m => { m.EnableKeyword("_CROWD"); m.SetFloat("_Mode", 1); m.SetFloat("_Outline", .014f); }); c.inkFlora = Mat("InkFlora", "Ink", m => { m.EnableKeyword("_FLORA"); m.SetFloat("_Mode", 2); m.SetFloat("_Cull", 0); });
            c.ground = Mat("Ground", "Ground"); c.stroke = Mat("Stroke", "Stroke"); c.drop = Mat("Drop", "Fx"); c.petal = Mat("Petal", "Fx", m => m.SetFloat("_Kind", 1)); c.warning = Mat("Warning", "Fx", m => { m.SetFloat("_Kind", 2); m.renderQueue = 3050; }); c.sky = Mat("Sky", "Sky");
            c.uiBlob = Tex("Blob"); c.uiBar = Tex("Bar"); c.uiRing = Tex("Ring"); c.sounds = Sounds(); c.painting = Mat("Painting", "Painting");
            c.paintings = Directory.GetFiles(PaintingImport.Folder, "*.png").OrderBy(f => f, System.StringComparer.Ordinal).Select(f => { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(f); return new PaintImage { name = Path.GetFileNameWithoutExtension(f), image = t, aspect = (float)t.width / t.height }; }).ToArray();
            foreach (var n in new[] { "Girl", "Ashigaru", "Parasol", "Tengu", "Oni", "General" }) CheckFacing(n);
            EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); Scene(); Debug.Log($"BLOOM rebuilt: {c.girlClips.Length} hero clips, {c.crowd.Length} soldiers, {c.props.Length} props, {c.paintings.Length} painting images, {c.sounds.Sum(s => s.clips.Length)} sounds");
        }

        /// <summary>Characters must look along +Z with their right hand on +X, or every attack reads backwards.</summary>
        static void CheckFacing(string model)
        {
            var path = Models + model + ".fbx"; var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => c.name == "Idle").SampleAnimation(go, 0);
            var bones = go.GetComponentsInChildren<Transform>(); Vector3 At(string n) => bones.First(b => b.name == n).position;
            var side = At("RightUpperArm") - At("LeftUpperArm"); var front = Vector3.Cross(side, At("Head") - At("Hips"));
            if (side.x < 0 || front.z < 0) Debug.LogError($"BLOOM {model} faces the wrong way: right side {side}, front {front.normalized}");
            Object.DestroyImmediate(go);
        }

        static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "UI/" + n + ".png");

        static ClipInfo[] Clips(string model, int framesBefore, bool baked)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(Models + model + ".fbx").OfType<AnimationClip>().ToArray(); int at = framesBefore;
            return ModelImport.Read(Models + model + ".fbx").clips.Select(t =>
            {
                var i = new ClipInfo { name = t.name, start = at, count = t.end - t.start + 1, loop = t.loop, marks = t.marks, clip = baked ? null : all.First(a => a.name == t.name) }; at += i.count; return i;
            }).ToArray();
        }

        /// <summary>Samples every frame of every clip into bone matrices. Mesh vertices carry their single bone index in UV1.</summary>
        static CrowdModel Bake(string name)
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Models + name + ".fbx")); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var skin = go.GetComponentInChildren<SkinnedMeshRenderer>(); var bones = skin.bones; var bind = skin.sharedMesh.bindposes; var clips = AssetDatabase.LoadAllAssetsAtPath(Models + name + ".fbx").OfType<AnimationClip>().ToArray();
            var mesh = Object.Instantiate(skin.sharedMesh); mesh.SetUVs(1, mesh.boneWeights.Select(w => new Vector2(w.boneIndex0, 0)).ToList()); mesh.boneWeights = null; mesh.bindposes = null; mesh.ClearBlendShapes();
            var model = new CrowdModel { name = name, bones = bones.Length, clips = Clips(name, 0, true), mesh = Save(mesh, "Crowd" + name) }; var rows = new List<Vector4>();
            foreach (var info in model.clips)
            {
                var clip = clips.First(x => x.name == info.name);
                for (int f = 0; f < info.count; f++)
                {
                    clip.SampleAnimation(go, Mathf.Min(f / 30f, clip.length));
                    for (int b = 0; b < bones.Length; b++) { var m = bones[b].localToWorldMatrix * bind[b]; rows.Add(m.GetRow(0)); rows.Add(m.GetRow(1)); rows.Add(m.GetRow(2)); }
                }
            }
            model.rows = rows.ToArray(); Object.DestroyImmediate(go); return model;
        }

        static Mesh Flatten(string name)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Models + name + ".fbx"); var f = go.GetComponentInChildren<MeshFilter>(); var m = Object.Instantiate(f.sharedMesh); var t = f.transform.localToWorldMatrix;
            m.vertices = m.vertices.Select(t.MultiplyPoint3x4).ToArray(); m.normals = m.normals.Select(n => t.MultiplyVector(n).normalized).ToArray(); if (t.determinant < 0) m.triangles = m.triangles.Reverse().ToArray(); m.RecalculateBounds(); return Save(m, "Prop" + name);
        }

        static Mesh Save(Mesh m, string name)
        {
            m.name = name; string p = Generated + name + ".asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (!old) { AssetDatabase.CreateAsset(m, p); return m; }
            EditorUtility.CopySerialized(m, old); Object.DestroyImmediate(m); return old;
        }

        static Material Mat(string name, string shader, System.Action<Material> set = null)
        {
            string p = Generated + name + ".mat"; var s = Shader.Find("BloomGame/" + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); }
            m.shader = s; set?.Invoke(m); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>Music streams from disk; the pack's own settings would hold every track uncompressed in memory.</summary>
        static void Stream()
        {
            foreach (var f in Directory.GetFiles("Assets/ThirdParty/UltimateGameMusic", "*.wav")) { var i = (AudioImporter)AssetImporter.GetAtPath(f); var s = i.defaultSampleSettings; if (s.loadType == AudioClipLoadType.Streaming) continue; s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .6f; i.defaultSampleSettings = s; i.SaveAndReimport(); }
        }

        static SoundGroup[] Sounds()
        {
            Stream();
            var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/ThirdParty" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
            SoundGroup G(string name, float vol, params string[] starts) => new() { name = name, volume = vol, clips = clips.Where(c => starts.Any(c.name.StartsWith)).ToArray() };
            return new[]
            {
                G("swing_red", .8f, "WHOOSH_Air_Slow"), G("swing_green", .75f, "WHOOSH_Air_Fast_Wind"), G("swing_blue", .7f, "WHOOSH_Air_Very_Fast"), G("swing_big", 1, "WHOOSH_Wide_Deep", "WHOOSH_Deep_Smooth"), G("dodge", .8f, "WHOOSH_Air_Super_Fast"), G("enemy", .6f, "WHOOSH_Short"),
                G("hit", .55f, "IMPACT_Punch_0"), G("hit_big", .75f, "IMPACT_Punch_1", "IMPACT_Generic_14", "IMPACT_Generic_15"), G("body", .5f, "IMPACT_Generic_03", "IMPACT_Generic_08"), G("splat", .6f, "GORE_"), G("water", .5f, "IMPACT_Water_Whoosh"), G("slam", .9f, "IMPACT_Stone_Deep", "IMPACT_Stone_On_Stone"), G("blast", .8f, "IMPACT_Generic_17", "IMPACT_Water_Thump"),
                G("block", .8f, "IMPACT_Wood"), G("hurt", .9f, "IMPACT_Punch_16"), G("fallen", .7f, "MUSIC_EFFECT_Orchestral"), G("perfect", .7f, "MUSIC_EFFECT_Bell_Voice_Positive_05"), G("charge", .6f, "MUSIC_EFFECT_Bell_Voice_Positive_08"), G("ascend", 1, "MAGIC_SPELL_Attacking"), G("white", .7f, "MAGIC_SPELL_Dark"),
                G("jump", .7f, "FABRIC_Flap"), G("land", .7f, "IMPACT_Generic_Soft"), G("arrow", .6f, "BOW_"), G("surf", .55f, "SWIM_"), G("wind", .5f, "AMBIENCE_"), G("drums", .42f, "Combat Drums"),
                G("roar_general", .8f, "MONSTER_Effort"), G("roar_serpent", 1, "ANIMAL_Dragon"), G("roar_wolf", .9f, "ANIMAL_Tiger"), G("howl", 1, "ANIMAL_Wolf_Howl"), G("wolf_end", 1, "ANIMAL_Wolf_Death"), G("ui_move", .35f, "BUTTON_Click_Organic"), G("ui_go", .5f, "BOOK_Turn"), G("ui_back", .4f, "BUTTON_Deep"),
                G("music.title", .7f, "Calm Ambient"), G("music.valley", .55f, "Surface Exploration"), G("music.painting", .7f, "Very Sparse"), G("music.general", .6f, "Boss Battle 3"), G("music.serpent", .6f, "Boss Battle 1"), G("music.wolf", .7f, "Epic Combat")
            };
        }

        static void Settings()
        {
            PlayerSettings.companyName = "Bloom"; PlayerSettings.productName = "Bloom"; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.runInBackground = false;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Direct3D11 });
            var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); pipe.supportsCameraOpaqueTexture = false; pipe.supportsCameraDepthTexture = false; pipe.shadowDistance = 60; pipe.shadowCascadeCount = 2; pipe.msaaSampleCount = 4; EditorUtility.SetDirty(pipe);
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset"); foreach (var f in data.rendererFeatures) if (f) { f.SetActive(false); EditorUtility.SetDirty(f); }
            data.renderingMode = RenderingMode.Forward; EditorUtility.SetDirty(data);
        }

        static void Scene()
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }; cam.transform.SetPositionAndRotation(new Vector3(0, 4, -9), Quaternion.Euler(18, 0, 0)); var c = cam.GetComponent<Camera>(); c.farClipPlane = 420; c.nearClipPlane = .15f; c.clearFlags = CameraClearFlags.Skybox; c.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var sun = new GameObject("Sun", typeof(Light)); sun.transform.rotation = Quaternion.Euler(47, 152, 0); var l = sun.GetComponent<Light>(); l.type = LightType.Directional; l.shadows = LightShadows.Soft; l.shadowBias = .05f; l.shadowNormalBias = .4f;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(Generated + "Sky.mat"); RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.white;
            new GameObject("Game", typeof(Game)); EditorSceneManager.SaveScene(s, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        public static void BuildMac()
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = "Builds/Mac/Bloom.app", target = BuildTarget.StandaloneOSX, options = BuildOptions.Development });
            Debug.Log("BLOOM build " + r.summary.result + " errors " + r.summary.totalErrors); if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(3);
        }

        /// <summary>Batch entry: rebuild, then build a Mac player.</summary>
        public static void RebuildAndBuild() { Rebuild(); BuildMac(); }
    }
}
