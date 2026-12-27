using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Workshop.Assembly
{
    [DisallowMultipleComponent, RequireComponent(typeof(Canvas), typeof(TrackedDeviceGraphicRaycaster))]
    public sealed class WorkshopUI : MonoBehaviour
    {
        [SerializeField] BuildManager manager;
        [SerializeField] Camera eventCamera;
        [SerializeField] string projectTitle;
        [SerializeField] string[] memberNames;
        [SerializeField] GameObject opening, order, result;
        [SerializeField] Text title, members, stage, progress, instruction, knowledge, summary;
        [SerializeField] Button begin, hint, recall, reset, replay;
        [SerializeField] Image[] dots;
        [SerializeField] Sprite empty, filled;
        Font regular, headline;
        static readonly string[] Names = { "安台基", "立朱柱", "连四柱", "架斗栱", "盖重檐顶", "安正脊" };
        static readonly string[] Tasks =
        {
            "取左架的石座，对准案心放下。", "把四根朱柱分别立在台基四角。",
            "哪一件能把四根柱子横向连起来？", "把成组的斗栱放在额枋上。",
            "放上黄瓦屋顶，让两层屋檐向外挑。", "将正脊和两端的正吻安在屋顶。"
        };
        static readonly string[] Notes =
        {
            "台基托起整座殿宇，也标出了柱子的位置。", "柱子支撑上部构架，四根柱子可以互换。",
            "看右架，找一件能连起四个柱头的构件。", "额枋连起柱头，斗栱向外出挑承托屋檐。",
            "重檐有上下两层屋檐，脊饰留到最后。", "正脊沿屋顶最高处横贯，两端饰以正吻。"
        };

        public void Configure(BuildManager manager, Camera eventCamera, string projectTitle, string[] memberNames)
        {
            this.manager = manager;
            this.eventCamera = eventCamera;
            this.projectTitle = projectTitle;
            this.memberNames = memberNames;
        }

        void Awake()
        {
            if (!manager || !eventCamera)
            {
                Debug.LogError("WorkshopUI 缺少 BuildManager 或 XR 主相机", this);
                enabled = false;
                return;
            }
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eventCamera;
            regular = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC" }, 54);
            headline = Font.CreateDynamicFontFromOSFont(new[] { "SimSun", "Microsoft YaHei", "Noto Serif CJK SC", "PingFang SC" }, 96);
            foreach (var label in GetComponentsInChildren<Text>(true))
                label.font = label.fontStyle == FontStyle.Bold ? headline : regular;

            title.text = string.IsNullOrWhiteSpace(projectTitle) ? "紫禁营造师" : projectTitle;
            string names = string.Join("　", (memberNames ?? Array.Empty<string>())
                .Where(n => !string.IsNullOrWhiteSpace(n) && !n.Contains("待填")));
            members.text = names.Length == 0 ? "六步拼成一座殿宇" : names;
        }

        void OnEnable()
        {
            manager.ProgressChanged += ShowProgress;
            manager.Completed += ShowResult;
            manager.ResetPerformed += ShowOpening;
            begin.onClick.AddListener(manager.StartBuild);
            hint.onClick.AddListener(manager.ShowHint);
            recall.onClick.AddListener(manager.RecallLoosePieces);
            reset.onClick.AddListener(manager.ResetBuild);
            replay.onClick.AddListener(Replay);
            if (manager.Total == 9) ShowResult(manager.Elapsed);
            else if (manager.Building) ShowProgress((int)manager.Stage + 1, manager.InStep, manager.Required, manager.Total);
            else ShowOpening();
        }

        void OnDisable()
        {
            if (!manager) return;
            manager.ProgressChanged -= ShowProgress;
            manager.Completed -= ShowResult;
            manager.ResetPerformed -= ShowOpening;
            begin.onClick.RemoveListener(manager.StartBuild);
            hint.onClick.RemoveListener(manager.ShowHint);
            recall.onClick.RemoveListener(manager.RecallLoosePieces);
            reset.onClick.RemoveListener(manager.ResetBuild);
            replay.onClick.RemoveListener(Replay);
        }

        void OnDestroy()
        {
            if (regular) Destroy(regular);
            if (headline) Destroy(headline);
        }

        void Replay()
        {
            if (manager.Total != 9) return;
            manager.ResetBuild();
            manager.StartBuild();
        }

        void Show(GameObject page)
        {
            opening.SetActive(page == opening);
            order.SetActive(page == order);
            result.SetActive(page == result);
        }

        void ShowOpening()
        {
            foreach (var dot in dots) dot.sprite = empty;
            progress.text = summary.text = "";
            Show(opening);
        }

        void ShowProgress(int step, int count, int required, int total)
        {
            stage.text = Names[step - 1];
            progress.text = $"第 {step}/6 步　 本步 {count}/{required}　 已装 {total}/9";
            for (int i = 0; i < dots.Length; i++) dots[i].sprite = i < total ? filled : empty;
            instruction.text = Tasks[step - 1];
            knowledge.text = Notes[step - 1];
            Show(order);
        }

        void ShowResult(float seconds)
        {
            int time = Mathf.FloorToInt(seconds);
            summary.text = $"已装 9/9　　 用时 {time / 60:00}:{time % 60:00}";
            Show(result);
        }
    }
}
