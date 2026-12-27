using System;
using System.Collections.Generic;
using UnityEngine;

namespace Workshop.Integration.Preview
{
    // Temporary implementation of C's public contract, used only by the integration scene.
    [DisallowMultipleComponent]
    public sealed class BuildManager : MonoBehaviour
    {
        [SerializeField] BuildPiece[] pieces;
        [SerializeField] BuildSocket[] slots;
        readonly Dictionary<string, BuildPiece> piecesById = new();
        readonly Dictionary<string, BuildSocket> slotsById = new();

        public event Action<int, int, int, int> ProgressChanged;
        public event Action<float> Completed;
        public event Action ResetPerformed;

        bool ready, building, showingHints;
        float startTime;
        int placed;
        PartKind Stage => placed switch
        {
            0 => PartKind.Base,
            <= 4 => PartKind.Pillar,
            5 => PartKind.Frame,
            6 => PartKind.Bracket,
            7 => PartKind.Roof,
            _ => PartKind.Ridge
        };

        public void Configure(BuildPiece[] pieces, BuildSocket[] slots)
        {
            this.pieces = pieces;
            this.slots = slots;
        }

        void Awake()
        {
            if (pieces?.Length != 9 || slots?.Length != 9)
            {
                Debug.LogError("Preview requires nine pieces and nine sockets.", this);
                return;
            }

            foreach (var piece in pieces)
            {
                if (!piece || !piece.Grab || !piece.Home || piece.Home.IsChildOf(piece.transform) ||
                    !ValidId(piece.Id, piece.Kind) || !piecesById.TryAdd(piece.Id, piece))
                {
                    Debug.LogError($"Invalid preview piece: {(piece ? piece.Id : "<missing>")}", this);
                    return;
                }
                piece.Manager = this;
            }
            foreach (var slot in slots)
            {
                if (!slot || !slot.Socket || !slot.Hint || string.IsNullOrEmpty(slot.Id) ||
                    !piecesById.TryGetValue(slot.Id, out var piece) || piece.Kind != slot.Kind ||
                    !slotsById.TryAdd(slot.Id, slot))
                {
                    Debug.LogError($"Invalid preview socket: {(slot ? slot.Id : "<missing>")}", this);
                    return;
                }
                slot.Manager = this;
                slot.Hint.SetActive(false);
            }
            ready = true;
        }

        static bool ValidId(string id, PartKind kind) => kind switch
        {
            PartKind.Pillar => id is "Pillar_01" or "Pillar_02" or "Pillar_03" or "Pillar_04",
            PartKind.Base or PartKind.Frame or PartKind.Bracket or PartKind.Roof or PartKind.Ridge
                => id == kind + "_01",
            _ => false
        };

        public void StartBuild()
        {
            if (!ready || building || placed != 0) return;
            building = true;
            startTime = Time.time;
            ProgressChanged?.Invoke(1, 0, 1, 0);
        }

        public bool CanPlace(string slotId, string pieceId)
            => isActiveAndEnabled && building && slotId != null && pieceId != null
                && slotsById.TryGetValue(slotId, out var slot) && !slot.Occupant && slot.Kind == Stage
                && piecesById.TryGetValue(pieceId, out var piece) && !piece.Seat && piece.Kind == Stage;

        public bool OnPlaced(string slotId, string pieceId)
        {
            if (!CanPlace(slotId, pieceId)) return false;
            var slot = slotsById[slotId];
            var piece = piecesById[pieceId];
            if (!slot.Socket.IsSelecting(piece.Grab) || !piece.Grab.IsSelected(slot.Socket)) return false;

            slot.Occupant = piece;
            piece.Seat = slot;
            placed++;
            building = placed < 9;
            if (Stage != slot.Kind || !building) showingHints = false;
            foreach (var other in slots) RefreshHint(other);
            int count = Stage == PartKind.Pillar ? placed - 1 : building ? 0 : 1;
            ProgressChanged?.Invoke((int)Stage + 1, count, Stage == PartKind.Pillar ? 4 : 1, placed);
            if (placed == 9) Completed?.Invoke(Time.time - startTime);
            return true;
        }

        internal void RefreshHint(BuildSocket slot)
            => slot.Hint.SetActive(building && !slot.Occupant && slot.Kind == Stage &&
                                   (showingHints || slot.Socket.hasHover));

        public void ShowHint()
        {
            if (!building) return;
            showingHints = true;
            foreach (var slot in slots) RefreshHint(slot);
        }

        public void RecallLoosePieces()
        {
            if (!ready) return;
            foreach (var piece in pieces)
                if (!piece.Seat && !piece.Grab.isSelected) piece.ReturnHome();
        }

        public void ResetBuild()
        {
            if (!ready) return;
            building = showingHints = false;
            foreach (var piece in pieces) piece.ReturnHome();
            foreach (var slot in slots)
            {
                slot.Occupant = null;
                RefreshHint(slot);
            }
            placed = 0;
            ResetPerformed?.Invoke();
        }
    }
}
