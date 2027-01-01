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
            Directory.CreateDirectory(Generated); Directory.CreateDirectory("Assets/BloomGame/Resources"); PaintingImport.Run(); SoundImport.Copy(); AssetDatabase.Refresh(); Settings();
            const string path = "Assets/BloomGame/Resources/ArtCatalog.asset";
            var c = AssetDatabase.LoadAssetAtPath<ArtCatalog>(path); if (!c) { c = ScriptableObject.CreateInstance<ArtCatalog>(); AssetDatabase.CreateAsset(c, path); }
            c.girl = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Girl.fbx"); c.girlClips = Clips("Girl", 0, false); c.deer = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Deer.fbx"); c.ribbon = Mat("Ribbon", "Ribbon"); c.trail = Mat("Trail", "Trail"); c.birth = Mat("Birth", "Birth"); c.backdrop = Mat("Backdrop", "Backdrop"); c.light = Mat("Light", "Fx", m => m.SetFloat("_Kind", 3));
            c.crowd = File.ReadAllLines("Assets/BloomGame/Resources/Data/Enemies.csv").Skip(1).Where(l => l != "").Select(l => l.Split(',')[0]).Append("General").Select(Bake).ToArray();
            c.props = Directory.GetFiles(Models, "*.fbx").Select(Path.GetFileNameWithoutExtension).Where(n => ModelImport.Read(Models + n + ".fbx") == null && !n.StartsWith("Tabi")).Select(n => new NamedMesh { name = n, mesh = Flatten(n) }).ToArray();
            c.ink = Mat("Ink", "Ink"); c.inkGirl = Mat("InkGirl", "Ink", m => m.SetTexture("_Paint", AssetDatabase.LoadAssetAtPath<Texture2D>(Models + "Girl.jpg"))); c.inkTwoSided = Mat("InkTwoSided", "Ink", m => m.SetFloat("_Cull", 0)); c.inkCrowd = Mat("InkCrowd", "Ink", m => { m.EnableKeyword("_CROWD"); m.SetFloat("_Mode", 1); m.SetFloat("_Outline", .014f); }); c.inkFlora = Mat("InkFlora", "Ink", m => { m.EnableKeyword("_FLORA"); m.SetFloat("_Mode", 2); m.SetFloat("_Cull", 0); });
            c.tabi = System.Enum.GetNames(typeof(TabiForm)).Select(Fold).ToArray(); c.paper = Mat("Paper", "Paper"); c.ground = Mat("Ground", "Ground"); c.stroke = Mat("Stroke", "Stroke"); c.drop = Mat("Drop", "Fx"); c.petal = Mat("Petal", "Fx", m => m.SetFloat("_Kind", 1)); c.warning = Mat("Warning", "Fx", m => { m.SetFloat("_Kind", 2); m.renderQueue = 3050; }); c.sky = Mat("Sky", "Sky");
            c.ui = Pieces(); c.uiInk = Mat("UiInk", "UiInk"); c.uiBubbles = Mat("UiBubbles", "UiBubbles"); Fonts(); c.sounds = SoundImport.Groups(); c.stems = SoundImport.Stems(); c.painting = Mat("Painting", "Painting"); c.sign = Mat("Sign", "Sign"); Material Goo(string name, string mode, int n) => Mat(name, "Goo", m => { if (n > 0) m.EnableKeyword(mode); m.SetFloat("_Mode", n); }); c.goo = Goo("Goo", "", 0); c.gooCrowd = Goo("GooCrowd", "_CROWD", 1); c.gooStrand = Goo("GooStrand", "_STRAND", 2); c.gooEye = Goo("GooEye", "_EYE", 3); c.flock = Mat("Flock", "Flock");
            c.paintings = Directory.GetFiles(PaintingImport.Folder, "*.png").OrderBy(f => f, System.StringComparer.Ordinal).Select(f => { ((TextureImporter)AssetImporter.GetAtPath(f)).GetSourceTextureWidthAndHeight(out int w, out int h); return new PaintImage { name = Path.GetFileNameWithoutExtension(f), aspect = (float)w / h }; }).ToArray();
            foreach (var n in new[] { "Girl", "Ashigaru", "Parasol", "Tengu", "Oni", "General" }) CheckFacing(n); foreach (var n in new[] { "SerpentHead", "SerpentJaw", "WolfHead", "WolfJaw" }) if (c.props.First(p => p.name == n).mesh.bounds.center.z <= 0) Debug.LogError($"BLOOM {n} faces the wrong way: {c.props.First(p => p.name == n).mesh.bounds}");
            EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); Scene(); Debug.Log($"BLOOM rebuilt: {c.girlClips.Length} hero clips, {c.crowd.Length} soldiers, {c.props.Length} props, {c.paintings.Length} painting images, {c.sounds.Sum(s => s.clips.Length)} sounds, {c.stems.Length} layers of music");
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

        /// <summary>The painted pieces of the interface. They are drawn at many sizes, so they keep every pixel and have smaller copies.</summary>
        static Texture2D[] Pieces() => Directory.GetFiles(Art + "UI/", "*.png").OrderBy(f => f, System.StringComparer.Ordinal).Select(f =>
        {
            var i = (TextureImporter)AssetImporter.GetAtPath(f); if (i.textureCompression != TextureImporterCompression.Uncompressed || !i.mipmapEnabled || !i.alphaIsTransparency || i.npotScale != TextureImporterNPOTScale.None) { i.textureCompression = TextureImporterCompression.Uncompressed; i.mipmapEnabled = i.alphaIsTransparency = true; i.npotScale = TextureImporterNPOTScale.None; i.wrapMode = f.EndsWith("Ground.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; i.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(f);
        }).ToArray();

        /// <summary>The three display fonts hold only basic letters. Whatever they lack comes from the text font. Rounded letter widths would close the gaps between small words.</summary>
        static void Fonts()
        {
            const string at = "Assets/BloomGame/Resources/Fonts/"; var text = AssetDatabase.LoadAssetAtPath<Font>(at + "AlegreyaSans-Medium.ttf");
            foreach (var f in Directory.GetFiles(at, "*.ttf"))
            {
                var i = (TrueTypeFontImporter)AssetImporter.GetAtPath(f); bool own = Path.GetFileName(f).StartsWith("Bloom"); if (!i.shouldRoundAdvanceValue && (!own || i.fontReferences?.FirstOrDefault() == text)) continue;
                i.shouldRoundAdvanceValue = false; if (own) i.fontReferences = new[] { text }; i.SaveAndReimport();
            }
        }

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
            var model = new CrowdModel { name = name, bones = bones.Length, boneNames = bones.Select(b => b.name).ToArray(), clips = Clips(name, 0, true), mesh = Save(mesh, "Crowd" + name) }; var rows = new List<Vector4>();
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

        /// <summary>A form of Tabi: the mesh, its paint and the hinges between its facets. The outline needs normals that ignore the cuts between them.</summary>
        static PaperForm Fold(string name)
        {
            var f = JsonUtility.FromJson<PaperForm>(File.ReadAllText(Models + "Tabi" + name + ".folds.json")); f.name = name; f.paint = AssetDatabase.LoadAssetAtPath<Texture2D>(Models + "Tabi" + name + ".jpg"); var m = Object.Instantiate(Flatten("Tabi" + name)); var v = m.vertices; var n = m.normals; var facet = m.uv2; var whole = new Dictionary<Vector3Int, Vector3>();
            // the axis change on import may turn a model round: take the arrangement in which every facet lies where its hinge table says
            float Off(float sx, float sz) { var mid = new Vector3[f.facets.Length]; var many = new int[mid.Length]; for (int k = 0; k < v.Length; k++) { mid[(int)facet[k].x] += new Vector3(v[k].x * sx, v[k].y, v[k].z * sz); many[(int)facet[k].x]++; } float off = 0; for (int k = 0; k < mid.Length; k++) off += (mid[k] / Mathf.Max(1, many[k]) - f.facets[k].mid).magnitude; return off / mid.Length; }
            float asIs = Off(1, 1), round = Off(-1, -1); if (round < asIs) { for (int k = 0; k < v.Length; k++) { v[k] = new Vector3(-v[k].x, v[k].y, -v[k].z); n[k] = new Vector3(-n[k].x, n[k].y, -n[k].z); } m.vertices = v; m.normals = n; m.RecalculateBounds(); }
            if (Mathf.Min(asIs, round) > .06f) Debug.LogError($"BLOOM Tabi {name}: hinges and mesh disagree, as is {asIs:0.000}, round {round:0.000}, mirrored {Off(-1, 1):0.000} {Off(1, -1):0.000}, facets {facet.Min(q => q.x)}..{facet.Max(q => q.x)} of {f.facets.Length}, box {m.bounds}");
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 2000); for (int k = 0; k < v.Length; k++) { whole.TryGetValue(Key(v[k]), out var s); whole[Key(v[k])] = s + n[k]; } m.SetUVs(2, v.Select(p => whole[Key(p)].normalized).ToList()); f.mesh = Save(m, "Tabi" + name); return f;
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
