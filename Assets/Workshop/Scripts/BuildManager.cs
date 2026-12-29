using System;
using System.Collections.Generic;
using UnityEngine;

namespace Workshop.Assembly
{
    [DisallowMultipleComponent]
    public sealed class BuildManager : MonoBehaviour
    {
        [SerializeField] BuildPiece[] pieces;
        [SerializeField] BuildSocket[] slots;
        [SerializeField] AudioSource feedback;
        [SerializeField] AudioClip seated, finished;
        [Tooltip("Only for RulesTest. WorkshopAssembly controls the production light.")]
        [SerializeField] Light testLight;

        readonly Dictionary<string, BuildPiece> piecesById = new(StringComparer.Ordinal);
        readonly Dictionary<string, BuildSocket> slotsById = new(StringComparer.Ordinal);
        readonly Dictionary<BuildSocket, BuildPiece> occupied = new();
        readonly Dictionary<BuildPiece, BuildSocket> installed = new();
        // Active-hint feedback on piece renderers only. Per-renderer property blocks keep shared materials and display copies untouched.
        readonly List<Renderer> highlighted = new();
        MaterialPropertyBlock hintBlock;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly Color PieceHintColor = new(1.8f, 0.95f, 0.13f, 1f);

        public event Action<int, int, int, int> ProgressChanged;
        public event Action<float> Completed;
        public event Action ResetPerformed;

        bool valid, hints;
        double started;
        int generation;
        internal bool Resetting { get; private set; }
        internal bool Building { get; private set; }
        internal int Total => occupied.Count;
        internal float Elapsed { get; private set; }
        internal PartKind Stage => Total switch
        {
            0 => PartKind.Base, <= 4 => PartKind.Pillar, 5 => PartKind.Frame,
            6 => PartKind.Bracket, 7 => PartKind.Roof, _ => PartKind.Ridge
        };
        internal int Required => Stage == PartKind.Pillar ? 4 : 1;
        internal int InStep => Stage == PartKind.Pillar ? Total - 1 : Total == 9 ? 1 : 0;
        internal BuildSocket SeatOf(BuildPiece piece) => installed.GetValueOrDefault(piece);
        internal BuildPiece OccupantOf(BuildSocket slot) => occupied.GetValueOrDefault(slot);

        public void Configure(BuildPiece[] pieces, BuildSocket[] slots)
        {
            this.pieces = pieces;
            this.slots = slots;
        }

        void Awake()
        {
            var errors = new List<string>();
            foreach (var piece in pieces ?? Array.Empty<BuildPiece>())
            {
                if (!piece || string.IsNullOrWhiteSpace(piece.Id)) { errors.Add("积木或 ID 为空"); continue; }
                if (!piecesById.TryAdd(piece.Id, piece)) errors.Add("重复积木 " + piece.Id);
                if (!piece.Grab || piece.Grab.gameObject != piece.gameObject || !piece.GetComponent<Rigidbody>() ||
                    !piece.Home || piece.Home.IsChildOf(piece.transform))
                    errors.Add(piece.Id + " 缺少抓取组件、刚体或独立回位点");
            }
            foreach (var slot in slots ?? Array.Empty<BuildSocket>())
            {
                if (!slot || string.IsNullOrWhiteSpace(slot.Id)) { errors.Add("槽或 ID 为空"); continue; }
                if (!slotsById.TryAdd(slot.Id, slot)) errors.Add("重复槽 " + slot.Id);
                if (!slot.Socket || slot.Socket.gameObject != slot.gameObject || !slot.Socket.attachTransform ||
                    !slot.Hint || slot.transform.IsChildOf(slot.Hint.transform))
                    errors.Add(slot.Id + " 缺少吸附组件、挂点或独立提示物");
            }
            foreach (PartKind kind in Enum.GetValues(typeof(PartKind)))
            {
                int count = kind == PartKind.Pillar ? 4 : 1;
                for (int i = 1; i <= count; i++)
                {
                    string id = $"{kind}_0{i}";
                    if (!piecesById.TryGetValue(id, out var piece) || piece.Kind != kind)
                        errors.Add(id + " 积木缺失或类别错误");
                    if (!slotsById.TryGetValue(id, out var slot) || slot.Kind != kind)
                        errors.Add(id + " 槽缺失或类别错误");
                }
            }
            if (piecesById.Count > 9 || slotsById.Count > 9)
                errors.Add($"多余 ID，请检查积木 [{string.Join(", ", piecesById.Keys)}] 和槽 [{string.Join(", ", slotsById.Keys)}]");
            if (errors.Count > 0)
            {
                Debug.LogError("无法开始营造：" + string.Join("；", errors), this);
                return;
            }
            foreach (var piece in pieces) piece.Manager = this;
            foreach (var slot in slots) { slot.Manager = this; slot.Hint.SetActive(false); }
            valid = true;
        }

        public void StartBuild()
        {
            if (!valid || !isActiveAndEnabled || Building || Resetting || Total != 0) return;
            started = Time.timeAsDouble;
            Building = true;
            ProgressChanged?.Invoke(1, 0, 1, 0);
        }

        public bool CanPlace(string slotId, string pieceId)
            => isActiveAndEnabled && Building && !Resetting && slotId != null && pieceId != null
                && slotsById.TryGetValue(slotId, out var slot) && slot.Kind == Stage && !occupied.ContainsKey(slot)
                && piecesById.TryGetValue(pieceId, out var piece) && piece.Kind == Stage && !installed.ContainsKey(piece);

        public bool OnPlaced(string slotId, string pieceId)
        {
            if (!CanPlace(slotId, pieceId)) return false;
            var slot = slotsById[slotId];
            var piece = piecesById[pieceId];
            if (!slot.Socket.IsSelecting(piece.Grab) || !piece.Grab.IsSelected(slot.Socket)) return false;

            int round = generation;
            occupied.Add(slot, piece);
            installed.Add(piece, slot);
            Building = Total < 9;
            if (!Building) Elapsed = (float)(Time.timeAsDouble - started);
            if (!Building || slot.Kind != Stage) hints = false;
            foreach (var target in slots) RefreshHint(target);
            RefreshPieceHints();
            if (feedback && seated) feedback.PlayOneShot(seated);
            ProgressChanged?.Invoke((int)Stage + 1, InStep, Required, Total);
            // An event subscriber may synchronously reset the round.
            if (round == generation && Total == 9)
            {
                if (testLight) testLight.enabled = true;
                if (feedback && finished) feedback.PlayOneShot(finished);
                Completed?.Invoke(Elapsed);
            }
            return true;
        }

        internal void RefreshHint(BuildSocket slot)
            => slot.Hint.SetActive(Building && slot.Kind == Stage && !occupied.ContainsKey(slot)
                && (hints || slot.Socket.hasHover));

        public void ShowHint()
        {
            if (!Building || hints) return;
            hints = true;
            foreach (var slot in slots) RefreshHint(slot);
            RefreshPieceHints();
        }

        // Withdraws the active hint only (for example when the owning UI is disabled). Socket hover feedback stays with the socket.
        public void DismissHint()
        {
            hints = false;
            if (slots != null) foreach (var slot in slots) if (slot) RefreshHint(slot);
            RefreshPieceHints();
        }

        // Lights each loose, grabbable piece of the current stage independently of which slot will finally hold it.
        void RefreshPieceHints()
        {
            ClearPieceHints();
            if (!Building || !hints || pieces == null) return;
            hintBlock ??= new MaterialPropertyBlock();
            hintBlock.Clear();
            hintBlock.SetTexture(BaseMapId, Texture2D.whiteTexture);
            hintBlock.SetColor(BaseColorId, PieceHintColor);
            foreach (var piece in pieces)
            {
                if (!piece || piece.Kind != Stage || installed.ContainsKey(piece)) continue;
                if (!piece.isActiveAndEnabled || !piece.gameObject.activeInHierarchy) continue;
                if (!piece.Grab || !piece.Grab.enabled) continue;
                foreach (var target in piece.GetComponentsInChildren<Renderer>(false))
                {
                    if (!target || !target.enabled) continue;
                    target.SetPropertyBlock(hintBlock);
                    highlighted.Add(target);
                }
            }
        }

        void ClearPieceHints()
        {
            foreach (var target in highlighted) if (target) target.SetPropertyBlock(null);
            highlighted.Clear();
        }

        public void RecallLoosePieces()
        {
            if (!valid || Resetting) return;
            foreach (var piece in pieces)
                if (!installed.ContainsKey(piece) && !piece.Grab.isSelected) piece.ReturnHome();
            Physics.SyncTransforms();
        }

        public void ResetBuild()
        {
            if (!valid || Resetting) return;
            Resetting = true;
            try
            {
                generation++;
                Building = hints = false;
                if (feedback) feedback.Stop();
                if (testLight) testLight.enabled = false;
                foreach (var piece in pieces) piece.ReturnHome();
                Physics.SyncTransforms();
                occupied.Clear();
                installed.Clear();
                foreach (var slot in slots) RefreshHint(slot);
                RefreshPieceHints();
                started = Elapsed = 0;
                ResetPerformed?.Invoke();
            }
            finally { Resetting = false; }
        }
    }
}
