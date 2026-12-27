using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Workshop.Art
{
    // Run explicitly in batch mode only. No import or scene callbacks.
    public static class MeshyArtPreview
    {
        const string Source = "Assets/Workshop/Art/Meshy/";
        const string Prefabs = "Assets/Workshop/Prefabs/Art/";
        const string Output = "Deliverables/Art/Meshy_B/";
        const string SceneFile = "Assets/Workshop/Scenes/ArtPreview.unity";
        const string Roof = "Roof_01";
        const string Bracket = "Bracket_01";
        const string Studio = "MeshyPreview_Studio";
        static readonly Vector3 RoofSize = new(.600f, .106f, .420f);
        static readonly Vector3 BracketSize = new(.507f, .048f, .355f);

        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("[ArtPreview] " + message);
        }

        static Texture2D GetChannel(ZipArchive zip, string suffix)
        {
            var file = zip.Entries.Single(e => e.Name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
            using var input = file.Open();
            using var bytes = new MemoryStream();
            input.CopyTo(bytes);
            var map = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            Check(map.LoadImage(bytes.ToArray()), file.Name);
            return map;
        }

        // Meshy separates the two data channels. URP Lit expects R = metal, A = smoothness.
        static void PackMask(string id, string target)
        {
            using var zip = ZipFile.OpenRead(Output + id + "/" + id + ".fbx.zip");
            var metal = GetChannel(zip, "_metallic.png");
            var rough = GetChannel(zip, "_roughness.png");
            Check(metal.width == rough.width && metal.height == rough.height, "Inconsistent PBR dimensions");
            var tex = new Texture2D(metal.width, metal.height, TextureFormat.RGBA32, false, true);
            try
            {
                var m = metal.GetPixels32();
                var r = rough.GetPixels32();
                for (int i = 0; i < m.Length; i++) m[i] = new Color32(m[i].r, 0, 0, (byte)(255 - r[i].r));
                tex.SetPixels32(m);
                tex.Apply(false);
                File.WriteAllBytes(target, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            }
            finally
            {
                Object.DestroyImmediate(metal);
                Object.DestroyImmediate(rough);
                Object.DestroyImmediate(tex);
            }
        }

        static Texture2D Map(string file, bool srgb = false, bool normal = false)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(file);
            Check(imp, "Missing " + file);
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = srgb;
            imp.maxTextureSize = 2048;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 4;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.alphaIsTransparency = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }

        static Material Lit(string path, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Check(shader, "URP Lit is not available");
            var mat = new Material(shader) { color = color };
            mat.SetFloat("_Smoothness", .17f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Bounds GetBounds(GameObject go)
        {
            var meshes = go.GetComponentsInChildren<MeshRenderer>();
            Check(meshes.Length > 0, "No mesh in " + go.name);
            var bounds = meshes[0].bounds;
            foreach (var r in meshes.Skip(1)) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        static void BuildPiece(string id, Vector3 size)
        {
            var path = Source + id + "/" + id;
            var fbx = (ModelImporter)AssetImporter.GetAtPath(path + ".fbx");
            Check(fbx, "Missing " + id);
            fbx.importAnimation = fbx.importCameras = fbx.importLights = false;
            fbx.materialImportMode = ModelImporterMaterialImportMode.None;
            fbx.importTangents = ModelImporterTangents.CalculateMikk;
            fbx.addCollider = false;
            fbx.SaveAndReimport();
            PackMask(id, path + "_MetallicSmoothness.png");
            var mat = Lit(path + ".mat", Color.white);
            mat.SetTexture("_BaseMap", Map(path + "_BaseColor.png", true));
            mat.SetTexture("_BumpMap", Map(path + "_Normal.png", false, true));
            mat.SetTexture("_MetallicGlossMap", Map(path + "_MetallicSmoothness.png"));
            mat.SetFloat("_Smoothness", 1);
            mat.SetFloat("_BumpScale", 1);
            mat.SetFloat("_Metallic", 1);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(mat);

            var root = new GameObject(id);
            var holder = new GameObject("Visual").transform;
            holder.SetParent(root.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path + ".fbx"), holder);
            // Keep the original source mesh reference, without a nested FBX overriding the URP material.
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Geometry";
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
            var b = GetBounds(root);
            Debug.Log("[ArtPreview] " + id + " FBX input size " + b.size.ToString("F5"));
            if (b.size.y > b.size.z) model.transform.Rotate(Vector3.right, -90, Space.World);
            if (GetBounds(root).size.z > GetBounds(root).size.x) model.transform.Rotate(Vector3.up, 90, Space.World);
            b = GetBounds(root);
            holder.localScale = new Vector3(size.x / b.size.x, size.y / b.size.y, size.z / b.size.z);
            b = GetBounds(root);
            holder.localPosition = -new Vector3(b.center.x, b.min.y, b.center.z);
            Check(PrefabUtility.SaveAsPrefabAsset(root, Prefabs + id + ".prefab"), "Could not save " + id);
            Object.DestroyImmediate(root);
        }

        static GameObject Piece(string id, Vector3 position)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + id + ".prefab"));
            piece.transform.position = position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(piece.transform);
            return piece;
        }

        static Light Lamp(Transform parent, string name, Vector3 euler, float intensity, Color color)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent);
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
            light.transform.rotation = Quaternion.Euler(euler);
            return light;
        }

        static void Frame(Camera camera, Vector3 center, float yaw, float pitch, float height)
        {
            var rot = Quaternion.Euler(pitch, yaw, 0);
            camera.transform.SetPositionAndRotation(center - rot * Vector3.forward * 1.6f, rot);
            camera.orthographicSize = height * .5f;
        }

        // Never run implicitly in an open editor or replace another artist's scene.
        public static void Build()
        {
            Check(Application.isBatchMode, "Build is batch only");
            Check(!File.Exists(SceneFile) && !File.Exists(Prefabs + Roof + ".prefab") &&
                  !File.Exists(Prefabs + Bracket + ".prefab"), "Preview assets already exist. Use Capture instead.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildPiece(Bracket, BracketSize);
            BuildPiece(Roof, RoofSize);
            Piece(Bracket, Vector3.zero);
            Piece(Roof, Vector3.up * .159f);
            var studio = new GameObject(Studio).transform;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Backdrop";
            floor.transform.SetParent(studio);
            floor.transform.localScale = new Vector3(12, .01f, 12);
            floor.transform.position = new Vector3(0, -.0052f, 0);
            Object.DestroyImmediate(floor.GetComponent<BoxCollider>());
            floor.GetComponent<Renderer>().sharedMaterial = Lit(Source + "Backdrop.mat", new Color(.78f, .80f, .83f));
            var sun = Lamp(studio, "Key", new Vector3(54, 32, 0), .66f, new Color(1, .955f, .87f));
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .72f;
            sun.shadowNormalBias = .2f;
            sun.shadowBias = .05f;
            Lamp(studio, "Fill", new Vector3(24, -53, 0), .44f, new Color(.85f, .91f, 1f));
            Lamp(studio, "Rim", new Vector3(42, -147, 0), .33f, new Color(1, .96f, .89f));
            RenderSettings.sun = sun;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.44f, .46f, .5f);
            RenderSettings.reflectionIntensity = .3f;
            RenderSettings.fog = false;
            var cam = new GameObject("PreviewCamera").AddComponent<Camera>();
            cam.transform.SetParent(studio);
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.nearClipPlane = .015f;
            cam.farClipPlane = 6;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.81f, .82f, .81f);
            cam.allowHDR = true;
            var extra = cam.GetUniversalAdditionalCameraData();
            extra.allowXRRendering = false;
            extra.renderPostProcessing = false;
            Frame(cam, Vector3.up * .128f, -21, 11.5f, .465f);
            AssetDatabase.SaveAssets();
            Check(EditorSceneManager.SaveScene(scene, SceneFile), "Cannot save preview");
            Capture();
        }

        static void Verify(GameObject go, Vector3 expected, int count)
        {
            Check(go && go.transform.localScale == Vector3.one && go.transform.parent == null,
                  "Missing root or unexpected scale");
            Check(go.GetComponentsInChildren<Transform>().Count(t => t.name == go.name) == 1,
                  "Duplicate piece ID");
            var bounds = GetBounds(go);
            Check((bounds.size - expected).magnitude < .0005f && Mathf.Abs(bounds.min.y - go.transform.position.y) < .0002f,
                  "Incorrect part extents " + bounds);
            Check(go.GetComponentsInChildren<Component>(true).All(c => c is MeshRenderer || c is MeshFilter || c is Transform), "Visual model contains behaviour");
            var triangles = go.GetComponentsInChildren<MeshFilter>().Sum(x => (int)x.sharedMesh.GetIndexCount(0)/3);
            var mat = go.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Check(triangles == count && mat && mat.shader.isSupported, "Mesh or material check failed");
            foreach (var slot in new [] { "_BaseMap", "_MetallicGlossMap", "_BumpMap" })
            {
                var tex = mat.GetTexture(slot);
                Check(tex && tex.name.StartsWith(go.name + "_", StringComparison.Ordinal) && tex.width == 2048,
                    "Incorrect texture in " + slot + " on " + go.name);
            }
            Debug.Log($"[ArtPreview] Verified {go.name}, {triangles} triangles, size {bounds.size:F4}, texture {mat.GetTexture("_BaseMap").width}, shader {mat.shader.name}");
        }

        static void Render(Camera camera, string name, int w = 1800, int h = 1000)
        {
            var aa = RenderTexture.GetTemporary(2*w, 2*h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var final = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var before = RenderTexture.active;
            var image = new Texture2D(w, h, TextureFormat.RGB24, false, false);
            try
            {
                camera.aspect = w/(float)h;
                var req = new UniversalRenderPipeline.SingleCameraRequest { destination = aa };
                // Warm up the camera and SRP material bindings before reading back the frame.
                RenderPipeline.SubmitRenderRequest(camera, req);
                RenderPipeline.SubmitRenderRequest(camera, req);
                aa.filterMode = FilterMode.Bilinear;
                Graphics.Blit(aa, final);
                RenderTexture.active = final;
                image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                image.Apply();
                var path = Output + "Unity/" + name + ".png";
                File.WriteAllBytes(path, image.EncodeToPNG());
                Debug.Log("[ArtPreview] Rendered " + path);
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(final);
                RenderTexture.ReleaseTemporary(aa);
                Object.DestroyImmediate(image);
            }
        }

        public static void VerifyAndPack()
        {
            Capture();
            // Only include the two visual prefabs, scene and their art. No project settings or packages.
            var paths = AssetDatabase.GetDependencies(SceneFile, true)
                .Where(p => p == SceneFile || p == Prefabs + Roof + ".prefab" ||
                            p == Prefabs + Bracket + ".prefab" || p.StartsWith(Source, StringComparison.Ordinal))
                .Where(p => !p.EndsWith(".cs", StringComparison.Ordinal)).ToArray();
            Check(paths.Count(p => p.EndsWith(".png")) == 6 && paths.Count(p => p.EndsWith(".fbx")) == 2
                && paths.Count(p => p.EndsWith(".prefab")) == 2 && paths.Contains(SceneFile), "Missing dependencies");
            UnityEditor.AssetPackage.Package.Export(new UnityEditor.AssetPackage.ExportPackageParameters(
                paths, Output + "Meshy_B_URP.unitypackage", "", ExportPackageOptions.Default));
            Debug.Log("[ArtPreview] Exported " + paths.Length + " assets");
        }

        public static void Capture()
        {
            Check(Application.isBatchMode, "Capture is batch only");
            EditorSceneManager.OpenScene(SceneFile, OpenSceneMode.Single);
            var roof = GameObject.Find(Roof);
            var bracket = GameObject.Find(Bracket);
            Verify(roof, RoofSize, 32000);
            Verify(bracket, BracketSize, 24000);
            var camera = GameObject.Find("PreviewCamera").GetComponent<Camera>();
            var old = ShaderUtil.allowAsyncCompilation;
            Directory.CreateDirectory(Output + "Unity");
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                Render(camera, "Exploded");
                roof.transform.position = Vector3.up * .048f;
                Frame(camera, Vector3.up * .072f, -24, 11, .45f);
                Render(camera, "Together");
                var ground = GameObject.Find(Studio).transform.Find("Backdrop").gameObject;
                ground.SetActive(false);
                Frame(camera, Vector3.up * .077f, 0, 0, .234f);
                Render(camera, "Together_Front", 1800, 640);
                ground.SetActive(true);
                bracket.SetActive(false);
                roof.transform.position = Vector3.zero;
                Frame(camera, Vector3.up * .045f, -29, 22, .47f);
                Render(camera, Roof);
                roof.SetActive(false);
                bracket.SetActive(true);
                Frame(camera, Vector3.up * .022f, -31, 21, .396f);
                Render(camera, Bracket);
                ground.SetActive(false);
                Frame(camera, Vector3.up * .022f, 0, 7, .21f);
                Render(camera, "Bracket_Front", 1800, 640);
                Debug.Log("[ArtPreview] PASS");
            }
            finally { ShaderUtil.allowAsyncCompilation = old; }
        }
    }
}
