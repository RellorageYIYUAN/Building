using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Workshop.Round2.Editor
{
    // Builds C's standalone world-space R2Panel.prefab and gray placeholder art. No scene is saved here.
    public static class R2PanelBuilder
    {
        public const string PanelPath = "Assets/Workshop/Prefabs/UI/Round2/R2Panel.prefab";
        public const string BaseUiPath = "Assets/Workshop/Prefabs/UI/WorkshopUI.prefab";
        const string UiFolder = "Assets/Workshop/Art/UI/";
        const string Round2Art = "Assets/Workshop/Art/UI/Round2/";
        const string PlaceholderFolder = "Assets/Workshop/Prefabs/UI/Round2/Placeholder/";

        static readonly Color Ink = new Color(0.098f, 0.247f, 0.255f, 1f);
        static readonly Color Brown = new Color(0.537f, 0.227f, 0.161f, 1f);
        static readonly Color Jade = new Color(0.08f, 0.42f, 0.36f, 1f);
        static readonly Color White = Color.white;
        static readonly Color Body = new Color(0.34f, 0.17f, 0.11f, 1f);
        static Font builtin;

        static Font Builtin
        {
            get
            {
                if (!builtin) builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return builtin;
            }
        }

        [MenuItem("Workshop/Round 2/Generate R2Panel")]
        public static void Build()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode before building R2Panel.");
            EnsureFolders();
            AdjustBaseUi();
            BuildPanel();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[R2] PANEL_BUILD_PASS " + PanelPath);
        }

        static void EnsureFolders()
        {
            Directory.CreateDirectory("Assets/Workshop/Prefabs/UI/Round2/Placeholder");
            AssetDatabase.Refresh();
        }

        // Adds the knowledge-card backing used by WorkshopUI on the ordinary completion page. Runner text is moved at runtime.
        static void AdjustBaseUi()
        {
            var root = PrefabUtility.LoadPrefabContents(BaseUiPath);
            try
            {
                var complete = root.transform.Find("PanelComplete");
                Require(complete != null, "WorkshopUI.prefab is missing PanelComplete.");
                var observe = complete.Find("Observe");
                Require(observe != null, "WorkshopUI.prefab is missing Observe.");
                var existing = complete.Find("ResultCard");
                if (!existing)
                {
                    var go = new GameObject("ResultCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    var rt = (RectTransform)go.transform;
                    rt.SetParent(complete, false);
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(0, -118);
                    rt.sizeDelta = new Vector2(1000, 164);
                    rt.localScale = Vector3.one;
                    var image = go.GetComponent<Image>();
                    image.sprite = UiSprite("KnowledgeCard");
                    image.type = Image.Type.Sliced;
                    image.color = Color.white;
                    image.raycastTarget = false;
                    rt.SetSiblingIndex(observe.GetSiblingIndex());
                    PrefabUtility.SaveAsPrefabAsset(root, BaseUiPath);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ---------- placeholder / delivered art ----------
        static Sprite UiSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(UiFolder + name + ".png");

        static Sprite Art(string name, int w, int h, Func<int, int, Color32> draw)
        {
            string real = Round2Art + name + ".png";
            if (File.Exists(real))
            {
                var delivered = AssetDatabase.LoadAssetAtPath<Sprite>(real);
                if (delivered) return delivered;
                Debug.LogWarning("[R2] " + real + " exists but is not imported as a Sprite. Using gray placeholder.");
            }
            string rel = PlaceholderFolder + name + ".png";
            if (!File.Exists(rel)) WritePng(rel, w, h, draw);
            return ImportSprite(rel);
        }

        static void WritePng(string rel, int w, int h, Func<int, int, Color32> draw)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            try
            {
                var pixels = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        pixels[y * w + x] = draw(x, y);
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(rel, tex.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
            AssetDatabase.ImportAsset(rel, ImportAssetOptions.ForceUpdate);
        }

        static Sprite ImportSprite(string rel)
        {
            var importer = AssetImporter.GetAtPath(rel) as TextureImporter;
            if (importer && (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled || importer.isReadable))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.isReadable = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(rel);
            Require(sprite != null, "Cannot load sprite " + rel);
            return sprite;
        }

        static Color32 Rgb(byte r, byte g, byte b, byte a = 255) => new Color32(r, g, b, a);

        // Derives the disabled plate from the delivered Normal art: same silhouette, 9-slice border and transparency,
        // but desaturated to neutral grey and softened so it cannot be mistaken for an available jade/red button.
        static Sprite DisabledSprite(string style)
        {
            string sourcePath = UiFolder + style + "_Normal.png";
            string rel = PlaceholderFolder + style + "_Disabled.png";
            Require(File.Exists(sourcePath), "Missing button art " + sourcePath);
            Vector4 border = Vector4.zero;
            if (AssetImporter.GetAtPath(sourcePath) is TextureImporter sourceImporter) border = sourceImporter.spriteBorder;
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            Texture2D output = null;
            try
            {
                Require(source.LoadImage(File.ReadAllBytes(sourcePath)), "Cannot decode " + sourcePath);
                output = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, false);
                var pixels = source.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    var c = pixels[i];
                    float luma = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                    byte grey = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(luma, 118f, 0.85f)), 0, 255);
                    pixels[i] = new Color32(grey, grey, grey, (byte)Mathf.RoundToInt(c.a * 0.74f));
                }
                output.SetPixels32(pixels);
                output.Apply(false, false);
                File.WriteAllBytes(rel, output.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
                if (output) UnityEngine.Object.DestroyImmediate(output);
            }
            AssetDatabase.ImportAsset(rel, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(rel) as TextureImporter;
            Require(importer != null, "Cannot import disabled plate " + rel);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
                importer.mipmapEnabled || !importer.alphaIsTransparency || importer.isReadable ||
                importer.textureCompression != TextureImporterCompression.Uncompressed || importer.spriteBorder != border)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.isReadable = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(rel);
            Require(sprite != null, "Cannot load disabled plate " + rel);
            return sprite;
        }

        static Sprite CodexPlaceholder(int index)
        {
            string name = new[] { "Codex_Base", "Codex_Pillar", "Codex_Frame", "Codex_Bracket", "Codex_Roof", "Codex_Ridge" }[index];
            byte shade = (byte)(186 - index * 4);
            return Art(name, 512, 512, (x, y) =>
            {
                int border = Mathf.Min(Mathf.Min(x, 511 - x), Mathf.Min(y, 511 - y));
                if (border < 10) return Rgb((byte)(shade - 70), (byte)(shade - 70), (byte)(shade - 70), 255);
                if (border < 16) return Rgb((byte)(shade + 24), (byte)(shade + 24), (byte)(shade + 24), 255);
                // Soft diagonal markers keep the six gray placeholders distinguishable without showing any answer art.
                int stripe = (x + y + index * 37) % 96;
                byte v = (byte)(shade + (stripe < 6 ? -12 : 0));
                return Rgb(v, v, v, 255);
            });
        }

        static Sprite Backdrop(string name, int w, int h, Func<int, int, bool> inside, Color32 fill, Color32 line)
        {
            return Art(name, w, h, (x, y) => inside(x, y) ? fill : Rgb(0, 0, 0, 0));
        }

        static void BuildPlaceholders()
        {
            for (int i = 0; i < 6; i++) CodexPlaceholder(i);
            // Finish every asset import before the in-memory panel root exists; importing mid-build invalidates its component script references.
            DisabledSprite("ButtonJade");
            DisabledSprite("ButtonRed");

            Art("BadgeLocked", 128, 128, (x, y) =>
            {
                float dx = x - 63.5f, dy = y - 63.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                bool ring = r <= 54 && r >= 44;
                bool shackle = y >= 52 && y <= 102 && Mathf.Abs(dx) >= 16 && Mathf.Abs(dx) <= 24;
                bool top = y > 86 && y <= 102 && dx * dx + (y - 86) * (y - 86) <= 24 * 24;
                bool body = y >= 30 && y <= 74 && Mathf.Abs(dx) <= 34;
                bool keyhole = (dx * dx + (y - 56) * (y - 56) <= 7 * 7) || (Mathf.Abs(dx * 0.6f + (y - 62) * 0.35f) <= 3 && y <= 60 && y >= 40);
                if (keyhole) return Rgb(0, 0, 0, 0);
                return (ring || shackle || top || body) ? Rgb(104, 92, 82) : Rgb(0, 0, 0, 0);
            });

            Art("SealPassed", 160, 160, (x, y) =>
            {
                float dx = x - 79.5f, dy = y - 79.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 72) return Rgb(0, 0, 0, 0);
                if (r > 62) return Rgb(168, 42, 32);
                bool diamond = Mathf.Abs(dx) + Mathf.Abs(dy) <= 44 && Mathf.Abs(dx) + Mathf.Abs(dy) >= 34;
                bool inner = Mathf.Abs(dx) <= 25 && Mathf.Abs(dy) <= 25 && Mathf.Abs(dx) > 16 && Mathf.Abs(dy) > 16;
                bool cross = (Mathf.Abs(dx) <= 4 && Mathf.Abs(dy) <= 22) || (Mathf.Abs(dy) <= 4 && Mathf.Abs(dx) <= 22);
                return (diamond || inner || cross) ? Rgb(168, 42, 32, 235) : Rgb(168, 42, 32, 30);
            });

            Art("TimeMorning", 96, 96, (x, y) =>
            {
                float dx = x - 47.5f, dy = y - 58f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                bool sun = y >= 58 && r <= 22;
                bool horizon = y >= 56 && y <= 60 && Mathf.Abs(x - 47.5f) <= 38;
                bool ray = Mathf.Abs(dx) >= 28 && Mathf.Abs(dx) <= 37 && Mathf.Abs(dy) <= 3 && dy >= -2;
                bool rayDiag = y >= 58 && Mathf.Abs(Mathf.Abs(dx) - (y - 58) * 1.0f) <= 2.2f && r >= 27 && r <= 36 && dy <= 26;
                return (sun || rayDiag) ? Rgb(232, 132, 36) : (horizon || ray) ? Rgb(160, 84, 32) : Rgb(0, 0, 0, 0);
            });

            Art("TimeNoon", 96, 96, (x, y) =>
            {
                float dx = x - 47.5f, dy = y - 47.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r <= 18) return Rgb(240, 176, 44);
                if (r >= 26 && r <= 37)
                {
                    float angle = Mathf.Atan2(dy, dx);
                    float sector = Mathf.Repeat(angle, Mathf.PI / 4f) - Mathf.PI / 8f;
                    if (Mathf.Abs(sector) <= 0.16f) return Rgb(232, 150, 36);
                }
                return Rgb(0, 0, 0, 0);
            });

            Art("TimeNight", 96, 96, (x, y) =>
            {
                float dx = x - 47.5f, dy = y - 47.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float dx2 = x - 59f, dy2 = y - 56f;
                float r2 = Mathf.Sqrt(dx2 * dx2 + dy2 * dy2);
                bool moon = r <= 25 && r2 > 21;
                bool star1 = Mathf.Abs(x - 70) + Mathf.Abs(y - 72) <= 4;
                bool star2 = Mathf.Abs(x - 77) + Mathf.Abs(y - 30) <= 3;
                return (moon || star1 || star2) ? Rgb(196, 210, 250) : Rgb(0, 0, 0, 0);
            });
        }

        // ---------- R2Panel ----------
        static void BuildPanel()
        {
            ResetState();
            BuildPlaceholders();
            var root = (RectTransform)new GameObject("R2Panel", typeof(RectTransform)).transform;
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = new Vector2(1100, 800);
            root.localScale = new Vector3(0.001f, 0.001f, 0.001f);
            try
            {
                var canvas = root.gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.sortingOrder = 40;
                var graphic = root.gameObject.AddComponent<GraphicRaycaster>();
                graphic.ignoreReversedGraphics = true;
                var tracked = root.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
                tracked.ignoreReversedGraphics = true;
                var flow = root.gameObject.AddComponent<R2Flow>();

                var pageOpening = BuildOpening(root);
                var pageResult = BuildResult(root);
                var pageMore = BuildMore(root);
                var pageStudy = BuildStudy(root, out var studySlider, out var studyFeedback, out var studyStatus, out var studyExit);
                BuildCodex(root, out var pageCodexList, out var pageCodexDetail, out var codexBack, out var codexCount,
                    out var codexCells, out var codexThumbs, out var codexLocks, out var codexLabels,
                    out var codexPrev, out var codexNext, out var codexDetailBack, out var codexDetailThumb, out var codexDetailTitle, out var codexDetailBody);
                BuildCompare(root, out var pageCompare, out var comparePrompt, out var compareProgress, out var compareFeedback, out var compareRevealLabel,
                    out var compareReveal, out var compareAgain, out var compareExit);
                BuildRace(root, out var pageRaceConfirm, out var pageRacePreview, out var pageRaceResult,
                    out var raceConfirmStart, out var raceConfirmCancel, out var raceCountdown, out var racePreviewCancel,
                    out var raceResultTime, out var raceResultHints, out var raceResultBest, out var raceResultBadge, out var raceAgain, out var raceToWorkshop);
                BuildGate(root, out var pageGate, out var gateInstruction, out var gateSubtext, out var gateStatus, out var gateReturn);
                BuildHall(root, flow, out var pageHall, out var hallTitle, out var hallPrompt, out var hallFeedback, out var hallHoldNote,
                    out var hallClaim, out var hallReturn, out var hallHold, out var repairFrame, out var repairRidge, out var repairBracket, out var hallSeal);
                var timeBar = BuildTimeBar(root, out var timeIcon, out var timeState, out var timeSlider, out var timeNoon, out var raceQuit);

                var so = new SerializedObject(flow);
                Ref(so, "pageOpening", pageOpening); Ref(so, "pageResult", pageResult); Ref(so, "pageMore", pageMore); Ref(so, "pageStudy", pageStudy);
                Ref(so, "pageCodexList", pageCodexList); Ref(so, "pageCodexDetail", pageCodexDetail); Ref(so, "pageCompare", pageCompare);
                Ref(so, "pageRaceConfirm", pageRaceConfirm); Ref(so, "pageRacePreview", pageRacePreview); Ref(so, "pageRaceResult", pageRaceResult);
                Ref(so, "pageGate", pageGate); Ref(so, "pageHall", pageHall); Ref(so, "timeBar", timeBar);

                Ref(so, "openingStudy", buttons["OpeningStudy"]); Ref(so, "openingCodex", buttons["OpeningCodex"]);
                Ref(so, "openingRace", buttons["OpeningRace"]); Ref(so, "openingCompare", buttons["OpeningCompare"]);
                Ref(so, "openingSwitchPlayer", buttons["OpeningSwitchPlayer"]); Ref(so, "openingHint", namedText["OpeningHint"]);

                Ref(so, "resultEnterHall", buttons["ResultEnterHall"]); Ref(so, "resultMore", buttons["ResultMore"]); Ref(so, "resultHint", namedText["ResultHint"]);

                Ref(so, "moreStudy", buttons["MoreStudy"]); Ref(so, "moreCodex", buttons["MoreCodex"]); Ref(so, "moreRace", buttons["MoreRace"]);
                Ref(so, "moreCompare", buttons["MoreCompare"]); Ref(so, "moreClose", buttons["MoreClose"]);

                Ref(so, "studySlider", studySlider); Ref(so, "studyFeedback", studyFeedback); Ref(so, "studyStatus", studyStatus); Ref(so, "studyExit", studyExit);

                Ref(so, "codexBack", codexBack); Ref(so, "codexCount", codexCount);
                ArrayRefs(so, "codexCells", codexCells); ArrayRefs(so, "codexThumbs", codexThumbs); ArrayRefs(so, "codexLocks", codexLocks); ArrayRefs(so, "codexLabels", codexLabels);
                Ref(so, "codexPrev", codexPrev); Ref(so, "codexNext", codexNext); Ref(so, "codexDetailBack", codexDetailBack);
                Ref(so, "codexDetailThumb", codexDetailThumb); Ref(so, "codexDetailTitle", codexDetailTitle); Ref(so, "codexDetailBody", codexDetailBody);

                Ref(so, "comparePrompt", comparePrompt); Ref(so, "compareProgress", compareProgress); Ref(so, "compareFeedback", compareFeedback); Ref(so, "compareRevealLabel", compareRevealLabel);
                Ref(so, "compareReveal", compareReveal); Ref(so, "compareAgain", compareAgain); Ref(so, "compareExit", compareExit);

                Ref(so, "raceConfirmStart", raceConfirmStart); Ref(so, "raceConfirmCancel", raceConfirmCancel); Ref(so, "raceCountdown", raceCountdown);
                Ref(so, "racePreviewCancel", racePreviewCancel); Ref(so, "raceResultTime", raceResultTime); Ref(so, "raceResultHints", raceResultHints);
                Ref(so, "raceResultBest", raceResultBest); Ref(so, "raceResultBadge", raceResultBadge); Ref(so, "raceAgain", raceAgain); Ref(so, "raceToWorkshop", raceToWorkshop);

                Ref(so, "gateInstruction", gateInstruction); Ref(so, "gateSubtext", gateSubtext); Ref(so, "gateStatus", gateStatus); Ref(so, "gateReturn", gateReturn);

                Ref(so, "hallTitle", hallTitle); Ref(so, "hallPrompt", hallPrompt); Ref(so, "hallFeedback", hallFeedback); Ref(so, "hallHoldNote", hallHoldNote);
                Ref(so, "hallClaim", hallClaim); Ref(so, "hallReturn", hallReturn); Ref(so, "hallHold", hallHold);
                Ref(so, "repairFrame", repairFrame); Ref(so, "repairRidge", repairRidge); Ref(so, "repairBracket", repairBracket); Ref(so, "hallSeal", hallSeal);

                Ref(so, "timeIcon", timeIcon); Ref(so, "timeState", timeState); Ref(so, "timeSlider", timeSlider); Ref(so, "timeNoon", timeNoon); Ref(so, "raceQuit", raceQuit);
                ArrayRefs(so, "timeIcons", new UnityEngine.Object[] { timeIcons[0], timeIcons[1], timeIcons[2] });
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(flow);

                foreach (var page in new[] { pageOpening, pageResult, pageMore, pageStudy.gameObject, pageCodexList, pageCodexDetail, pageCompare,
                             pageRaceConfirm, pageRacePreview, pageRaceResult, pageGate, pageHall, timeBar.gameObject })
                    if (page) page.SetActive(false);

                var asset = PrefabUtility.SaveAsPrefabAsset(root.gameObject, PanelPath);
                Require(asset != null, "Could not save " + PanelPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
        }

        // ---------- shared builder state ----------
        static readonly Dictionary<string, Button> buttons = new Dictionary<string, Button>();
        static readonly Dictionary<string, Text> namedText = new Dictionary<string, Text>();
        static Sprite[] timeIcons;

        static void ResetState() { buttons.Clear(); namedText.Clear(); }

        static void Ref(SerializedObject so, string name, UnityEngine.Object value)
        {
            var p = so.FindProperty(name);
            Require(p != null, "R2Flow has no serialized field " + name);
            p.objectReferenceValue = value;
            Require(value != null || name == "xrCamera" || name == "courtUI" || name == "gateUI" || name == "hallUI", "Null view reference for " + name);
        }

        static void ArrayRefs(SerializedObject so, string name, UnityEngine.Object[] values)
        {
            var p = so.FindProperty(name);
            Require(p != null && p.isArray, "R2Flow has no serialized array " + name);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        static void Require(object condition, string message)
        {
            if (condition is bool ok && !ok) throw new InvalidOperationException("[R2Panel] " + message);
        }

        static RectTransform Node(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = Vector3.one;
            return rt;
        }

        static Image Picture(Transform parent, string name, Sprite sprite, Color color, float x, float y, float w, float h,
            bool raycast = false, bool sliced = false, bool preserve = false)
        {
            var rt = Node(name, parent, x, y, w, h);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = preserve;
            return image;
        }

        static Text Label(Transform parent, string name, string text, float x, float y, float w, float h, int max, int min, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, bool bold = false)
        {
            var rt = Node(name, parent, x, y, w, h);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = Builtin;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.color = color;
            label.fontSize = max;
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = max;
            label.resizeTextMinSize = min;
            label.alignment = align;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.supportRichText = false;
            label.lineSpacing = 1f;
            label.raycastTarget = false;
            label.text = text;
            namedText[name] = label;
            return label;
        }

        static RectTransform Page(string name, Transform root, string background)
        {
            var page = Node(name, root, 0, 0, 1100, 800);
            if (!string.IsNullOrEmpty(background))
            {
                var bg = Picture(page, "Background", UiSprite(background), White, 0, 0, 1100, 800, true, true);
                bg.name = "Background";
            }
            return page;
        }

        static Button Make(string key, Transform parent, string caption, float x, float y, float w, float h, bool red, int max, int min, Color? textColor = null)
        {
            string style = red ? "ButtonRed" : "ButtonJade";
            var rt = Node(key, parent, x, y, w, h);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = UiSprite(style + "_Normal");
            image.type = Image.Type.Sliced;
            image.color = White;
            image.raycastTarget = true;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            var state = button.spriteState;
            state.highlightedSprite = UiSprite(style + "_Highlighted");
            state.pressedSprite = UiSprite(style + "_Pressed");
            state.selectedSprite = UiSprite(style + "_Highlighted");
            // SpriteSwap ignores tint colors, so a disabled control needs its own neutral-grey plate to read as unavailable.
            // Both plates were generated and imported by BuildPlaceholders before the panel root was created.
            var disabledPlate = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderFolder + style + "_Disabled.png");
            Require(disabledPlate != null, "Missing disabled plate for " + style);
            state.disabledSprite = disabledPlate;
            button.spriteState = state;
            var colors = button.colors;
            colors.normalColor = White;
            colors.highlightedColor = White;
            colors.pressedColor = White;
            colors.selectedColor = White;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.5f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var label = Label(rt, "Caption", caption, 0, 0, w, h, max, min, textColor ?? White);
            buttons[key] = button;
            return button;
        }

        static Slider MakeSlider(Transform parent, string name, float x, float y, float w, float h, Color background, Color fill, float value)
        {
            var root = Node(name, parent, x, y, w, h);
            var slider = root.gameObject.AddComponent<Slider>();
            float bar = Mathf.Max(14f, h * 0.28f);
            float handleSize = Mathf.Min(h, 48f);

            var bg = Node("Background", root, 0, 0, w, bar);
            bg.anchorMin = new Vector2(0f, 0.5f);
            bg.anchorMax = new Vector2(1f, 0.5f);
            bg.pivot = new Vector2(0.5f, 0.5f);
            bg.anchoredPosition = Vector2.zero;
            bg.sizeDelta = new Vector2(0, bar);
            var bgImage = bg.gameObject.AddComponent<Image>();
            bgImage.color = background;
            bgImage.raycastTarget = true;

            var fillArea = Node("Fill Area", root, 0, 0, w, bar);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.offsetMin = new Vector2(handleSize * 0.5f, -bar * 0.5f);
            fillArea.offsetMax = new Vector2(-handleSize * 0.5f, bar * 0.5f);
            var fillRt = Node("Fill", fillArea, 0, 0, w - handleSize, bar);
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.pivot = new Vector2(0.5f, 0.5f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImage = fillRt.gameObject.AddComponent<Image>();
            fillImage.color = fill;
            fillImage.raycastTarget = false;

            var slideArea = Node("Handle Slide Area", root, 0, 0, w, h);
            slideArea.anchorMin = new Vector2(0f, 0f);
            slideArea.anchorMax = new Vector2(1f, 1f);
            slideArea.pivot = new Vector2(0.5f, 0.5f);
            slideArea.offsetMin = new Vector2(handleSize * 0.5f, 0f);
            slideArea.offsetMax = new Vector2(-handleSize * 0.5f, 0f);
            var handleRt = Node("Handle", slideArea, 0, 0, handleSize, h);
            handleRt.anchorMin = new Vector2(0f, 0f);
            handleRt.anchorMax = new Vector2(1f, 1f);
            handleRt.pivot = new Vector2(0.5f, 0.5f);
            handleRt.anchoredPosition = Vector2.zero;
            handleRt.sizeDelta = new Vector2(handleSize, 0);
            var handleImage = handleRt.gameObject.AddComponent<Image>();
            handleImage.sprite = UiSprite("StepFilled");
            handleImage.color = White;
            handleImage.raycastTarget = true;
            handleImage.preserveAspect = true;

            slider.targetGraphic = handleImage;
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = Mathf.Clamp01(value);
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            return slider;
        }

        static Button Cell(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = Node(name, parent, x, y, w, h);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = UiSprite("KnowledgeCard");
            image.type = Image.Type.Sliced;
            image.color = White;
            image.raycastTarget = true;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = White;
            colors.highlightedColor = new Color(1f, 0.97f, 0.88f, 1f);
            colors.pressedColor = new Color(0.9f, 0.86f, 0.76f, 1f);
            colors.selectedColor = White;
            colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.75f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        // ---------- pages ----------
        static GameObject BuildOpening(Transform root)
        {
            var page = Page("OpeningPage", root, "PanelOpening");
            Label(page, "Title", "体验入口", 0, 258, 900, 120, 88, 56, Ink, TextAnchor.MiddleCenter, true);
            Label(page, "Subtitle", "先开始营造，也可以先看看这座殿宇的奥秘。", 0, 158, 920, 60, 42, 28, Brown);
            Make("OpeningStudy", page, "观察结构", -238, 42, 420, 124, false, 52, 30);
            Make("OpeningCodex", page, "古建图鉴", 238, 42, 420, 124, false, 52, 30);
            Make("OpeningRace", page, "工匠竞速", -238, -108, 420, 124, false, 52, 30);
            Make("OpeningCompare", page, "找不同", 238, -108, 420, 124, false, 52, 30);
            Label(page, "OpeningHint", "先完成一次营造，解锁工匠竞速与找不同。", -112, -218, 770, 64, 36, 24, Brown);
            Make("OpeningSwitchPlayer", page, "换人", 385, -218, 200, 72, false, 38, 24);
            return page.gameObject;
        }

        static GameObject BuildResult(Transform root)
        {
            var page = Page("ResultPage", root, "PanelComplete");
            Label(page, "Title", "接下来", 0, 258, 900, 120, 88, 56, Ink, TextAnchor.MiddleCenter, true);
            Label(page, "Subtitle", "推门入殿，或从更多体验里继续探索。", 0, 158, 920, 60, 42, 28, Brown);
            Make("ResultEnterHall", page, "入殿验收", 0, 48, 560, 132, true, 60, 36);
            Make("ResultMore", page, "更多体验", 0, -104, 460, 112, false, 52, 32);
            Label(page, "ResultHint", "", 0, -218, 920, 66, 38, 26, Brown);
            return page.gameObject;
        }

        static GameObject BuildMore(Transform root)
        {
            var page = Page("MorePage", root, "PanelOpening");
            Label(page, "Title", "更多体验", 0, 258, 900, 120, 88, 56, Ink, TextAnchor.MiddleCenter, true);
            Label(page, "Subtitle", "选择一项附加玩法，随时可以返回当前页面。", 0, 160, 920, 60, 42, 28, Brown);
            Make("MoreStudy", page, "观察结构", -238, 48, 420, 120, false, 52, 30);
            Make("MoreCodex", page, "古建图鉴", 238, 48, 420, 120, false, 52, 30);
            Make("MoreRace", page, "工匠竞速", -238, -98, 420, 120, false, 52, 30);
            Make("MoreCompare", page, "找不同", 238, -98, 420, 120, false, 52, 30);
            Make("MoreClose", page, "收起", 0, -246, 360, 104, true, 52, 30);
            return page.gameObject;
        }

        static GameObject BuildStudy(Transform root, out Slider slider, out Text feedback, out Text status, out Button exit)
        {
            var page = Page("StudyPage", root, "PanelOrder");
            Label(page, "Title", "分层观察", 0, 262, 900, 110, 84, 56, Ink, TextAnchor.MiddleCenter, true);
            Label(page, "Question", "请拉开各层，点出托住外伸屋檐的那一层。", 0, 170, 960, 80, 46, 30, Brown);
            Label(page, "SliderLabel", "拖尺分开六层", -325, 86, 310, 70, 40, 28, Ink, TextAnchor.MiddleRight);
            slider = MakeSlider(page, "StudySlider", 108, 86, 520, 56, new Color(0.78f, 0.68f, 0.50f, 0.9f), new Color(0.10f, 0.42f, 0.38f, 1f), 0f);
            feedback = Label(page, "StudyFeedback", "", 0, -78, 960, 140, 48, 30, Ink);
            status = Label(page, "StudyStatus", "", 0, -192, 960, 64, 42, 28, Jade, TextAnchor.MiddleCenter, true);
            exit = Make("StudyExit", page, "合拢退出", 0, -270, 380, 108, true, 52, 30);
            return page.gameObject;
        }

        static void BuildCodex(Transform root, out GameObject list, out GameObject detail, out Button back, out Text count,
            out Button[] cells, out Image[] thumbs, out Image[] locks, out Text[] labels,
            out Button prev, out Button next, out Button detailBack, out Image detailThumb, out Text detailTitle, out Text detailBody)
        {
            var page = Page("CodexListPage", root, "PanelOpening");
            Label(page, "Title", "古建图鉴", 0, 282, 900, 104, 88, 56, Ink, TextAnchor.MiddleCenter, true);
            count = Label(page, "CodexCount", "已收集 0/6", 0, 205, 900, 48, 42, 28, Brown);
            var lockSprite = Art("BadgeLocked", 128, 128, (x, y) => Rgb(0, 0, 0, 0));
            cells = new Button[6]; thumbs = new Image[6]; locks = new Image[6]; labels = new Text[6];
            string[] keys = { "Base", "Pillar", "Frame", "Bracket", "Roof", "Ridge" };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                float x = (col - 1) * 310f;
                float y = row == 0 ? 80f : -112f;
                cells[i] = Cell(page, "CodexCell_" + keys[i], x, y, 280, 176);
                var thumb = Picture(cells[i].transform, "Thumb", CodexPlaceholder(i), White, 0, 24, 108, 108, false, false, true);
                thumbs[i] = thumb;
                var lockImage = Picture(cells[i].transform, "Lock", lockSprite, White, 0, 24, 72, 72, false, false, true);
                locks[i] = lockImage;
                labels[i] = Label(cells[i].transform, "Name", WorkshopKnowledge.Entries[i].CodexName, 0, -52, 260, 46, 38, 22, Ink);
            }
            back = Make("CodexBack", page, "返回", 0, -282, 360, 100, false, 52, 30);
            list = page.gameObject;

            var det = Page("CodexDetailPage", root, "PanelOrder");
            detailTitle = Label(det, "CodexTitle", "", 0, 282, 900, 108, 84, 52, Ink, TextAnchor.MiddleCenter, true);
            detailThumb = Picture(det, "CodexThumb", CodexPlaceholder(0), White, 0, 112, 196, 196, false, false, true);
            Picture(det, "Card", UiSprite("KnowledgeCard"), White, 0, -116, 1000, 164, false, true);
            detailBody = Label(det, "CodexBody", "", 0, -116, 930, 142, 40, 26, Body);
            prev = Make("CodexPrev", det, "上一条", -360, -282, 260, 96, false, 46, 28);
            detailBack = Make("CodexDetailBack", det, "返回", 0, -282, 240, 96, true, 46, 28);
            next = Make("CodexNext", det, "下一条", 360, -282, 260, 96, false, 46, 28);
            detail = det.gameObject;
        }

        static void BuildCompare(Transform root, out GameObject page, out Text prompt, out Text progress, out Text feedback, out Text revealLabel,
            out Button reveal, out Button again, out Button exit)
        {
            var p = Page("ComparePage", root, "PanelOrder");
            Label(p, "Title", "找不同", 0, 272, 900, 110, 88, 56, Ink, TextAnchor.MiddleCenter, true);
            prompt = Label(p, "Question", "左边是原样，右边有三处变化。请在右边逐一点出。", 0, 176, 960, 84, 46, 28, Brown);
            progress = Label(p, "Progress", "已找到 0/3", 0, 92, 900, 72, 54, 32, Ink, TextAnchor.MiddleCenter, true);
            feedback = Label(p, "Feedback", "请在右侧模型上，逐一点出与原样不同的地方。", 0, -30, 960, 144, 46, 28, Ink);
            reveal = Make("CompareReveal", p, "查看对照", -350, -282, 260, 96, false, 44, 28);
            again = Make("CompareAgain", p, "再来一次", 0, -282, 260, 96, false, 44, 28);
            exit = Make("CompareExit", p, "返回", 350, -282, 260, 96, false, 44, 28);
            revealLabel = reveal.GetComponentInChildren<Text>(true);
            page = p.gameObject;
        }

        static void BuildRace(Transform root, out GameObject confirm, out GameObject preview, out GameObject result,
            out Button start, out Button cancel, out Text countdown, out Button previewCancel,
            out Text time, out Text hints, out Text best, out Text badge, out Button again, out Button toWorkshop)
        {
            var c = Page("RaceConfirmPage", root, "PanelOpening");
            Label(c, "Title", "工匠竞速", 0, 262, 900, 116, 88, 56, Ink, TextAnchor.MiddleCenter, true);
            Label(c, "Message", "开始挑战将收回九件积木，\n取消看样会回到开场。", 0, 72, 920, 220, 50, 30, Brown);
            Label(c, "Warning", "确认前不会改动当前的工坊与成绩。", 0, -70, 900, 56, 38, 26, Ink);
            start = Make("RaceConfirmStart", c, "开始挑战", -210, -178, 360, 120, true, 54, 32);
            cancel = Make("RaceConfirmCancel", c, "取消", 210, -178, 360, 120, false, 54, 32);
            confirm = c.gameObject;

            var p = Page("RacePreviewPage", root, "PanelOrder");
            Label(p, "Title", "看样 10 秒", 0, 238, 900, 108, 76, 48, Ink, TextAnchor.MiddleCenter, true);
            Label(p, "Subtitle", "看清九件的位置、方向与叠放次序。", 0, 156, 920, 60, 42, 28, Brown);
            countdown = Label(p, "Countdown", "10", 0, 20, 900, 200, 150, 72, Brown, TextAnchor.MiddleCenter, true);
            Label(p, "Note", "时间一到，参照与讲解将收起，看样结束即开始计时。", 0, -118, 920, 72, 42, 28, Ink);
            previewCancel = Make("RacePreviewCancel", p, "取消看样", 0, -252, 400, 112, false, 52, 30);
            preview = p.gameObject;

            var r = Page("RaceResultPage", root, "PanelComplete");
            Label(r, "Title", "竞速成绩", 0, 264, 900, 112, 86, 54, Ink, TextAnchor.MiddleCenter, true);
            badge = Label(r, "Badge", "新纪录！", 0, 178, 900, 70, 52, 32, Brown, TextAnchor.MiddleCenter, true);
            time = Label(r, "Time", "本次用时 0.0 秒", 0, 92, 940, 100, 72, 42, Ink, TextAnchor.MiddleCenter, true);
            hints = Label(r, "Hints", "主动提示 0 次", 0, 10, 900, 64, 48, 30, Brown);
            best = Label(r, "Best", "个人最佳 暂无", 0, -68, 940, 66, 46, 28, Jade);
            Label(r, "Rule", "用时更短者优先；用时相同，提示更少者优先。", 0, -128, 900, 46, 34, 24, Ink);
            again = Make("RaceAgain", r, "再赛", -205, -244, 360, 116, true, 54, 32);
            toWorkshop = Make("RaceToWorkshop", r, "回工坊", 205, -244, 360, 116, false, 52, 32);
            result = r.gameObject;
        }

        static void BuildGate(Transform root, out GameObject page, out Text instruction, out Text subtext, out Text status, out Button back)
        {
            var p = Page("GatePage", root, "PanelOrder");
            Label(p, "Title", "宫门前", 0, 268, 900, 112, 88, 56, Ink, TextAnchor.MiddleCenter, true);
            instruction = Label(p, "Instruction", "靠近门环，握住向前推", 0, 136, 960, 124, 58, 34, Brown, TextAnchor.MiddleCenter, true);
            subtext = Label(p, "Subtext", "", 0, 32, 920, 88, 42, 28, Ink);
            status = Label(p, "Status", "", 0, -82, 920, 70, 44, 28, Brown);
            back = Make("GateReturn", p, "返回工坊", 0, -238, 400, 116, true, 54, 32);
            page = p.gameObject;
        }

        static void BuildHall(Transform root, R2Flow flow, out GameObject page, out Text title, out Text prompt, out Text feedback, out Text holdNote,
            out Button claim, out Button back, out Button hold, out Button frame, out Button ridge, out Button bracket, out Image seal)
        {
            var p = Page("HallPage", root, "PanelOrder");
            title = Label(p, "Title", "入殿验收", 0, 290, 900, 100, 84, 52, Ink, TextAnchor.MiddleCenter, true);
            prompt = Label(p, "Prompt", "", 0, 194, 960, 108, 50, 30, Brown, TextAnchor.MiddleCenter, true);
            feedback = Label(p, "Feedback", "", 0, 96, 960, 78, 42, 26, Ink);
            frame = Make("RepairFrame", p, "补横连柱头的额枋", 0, 6, 600, 92, false, 42, 28);
            ridge = Make("RepairRidge", p, "补屋面顶端的正脊", 0, -90, 600, 92, false, 42, 28);
            bracket = Make("RepairBracket", p, "补托住外檐的斗栱", 0, -186, 600, 92, false, 42, 28);
            claim = Make("HallClaim", p, "领取查验工单", 0, -120, 500, 124, true, 54, 32);
            holdNote = Label(p, "HoldNote", "按住查看修复前样貌，松手恢复修复后。", 0, -42, 940, 46, 36, 24, Ink);
            hold = Make("HallHold", p, "按住查看修复前", 0, -140, 480, 116, true, 46, 28);
            hold.gameObject.AddComponent<R2HoldButton>().Configure(flow);
            back = Make("HallReturn", p, "返回工坊", 0, -288, 380, 78, false, 42, 28);
            seal = Picture(p, "Seal", Art("SealPassed", 160, 160, (x, y) => Rgb(0, 0, 0, 0)), White, 392, 286, 112, 112, false, false, true);
            page = p.gameObject;
        }

        static GameObject BuildTimeBar(Transform root, out Image icon, out Text state, out Slider slider, out Button noon, out Button quit)
        {
            var bar = Node("TimeBar", root, 0, -364, 1000, 56);
            var bg = bar.gameObject.AddComponent<Image>();
            bg.color = new Color(0.98f, 0.92f, 0.78f, 0.97f);
            bg.raycastTarget = true;
            timeIcons = new[]
            {
                Art("TimeMorning", 96, 96, (x, y) => Rgb(0, 0, 0, 0)),
                Art("TimeNoon", 96, 96, (x, y) => Rgb(0, 0, 0, 0)),
                Art("TimeNight", 96, 96, (x, y) => Rgb(0, 0, 0, 0))
            };
            icon = Picture(bar, "TimeIcon", timeIcons[1], White, -462, 0, 40, 40, false, false, true);
            state = Label(bar, "TimeState", "时辰 · 午", -368, 0, 170, 48, 32, 20, Ink);
            slider = MakeSlider(bar, "TimeSlider", -88, 0, 380, 50, new Color(0.76f, 0.66f, 0.46f, 0.95f), new Color(0.10f, 0.42f, 0.38f, 1f), 0.5f);
            noon = Make("TimeNoon", bar, "回到正午", 300, 0, 240, 48, false, 34, 22);
            quit = Make("RaceQuit", bar, "退赛", 300, 0, 240, 48, true, 36, 22);
            quit.gameObject.SetActive(false);
            return bar.gameObject;
        }
    }
}
