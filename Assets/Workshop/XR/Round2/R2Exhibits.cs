using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Workshop.Round2
{
    [DisallowMultipleComponent]
    public sealed class R2Exhibits : MonoBehaviour, IXRHoverFilter
    {
        [Serializable]
        sealed class Piece
        {
            public Transform root;
            public Vector3 position;
            public Quaternion rotation;
            public int layer;
            public GameObject model, mark;

            public Piece(Transform part)
            {
                root = part;
                position = part.localPosition;
                rotation = part.localRotation;
                layer = part.name switch
                {
                    "Base_01" => 0,
                    "Frame_01" => 2,
                    "Bracket_01" => 3,
                    "Roof_01" => 4,
                    "Ridge_01" => 5,
                    _ => 1 // Four pillars share one course.
                };
                model = part.Find("Model").gameObject;
                mark = part.Find("Mark")?.gameObject;
            }
        }

        [SerializeField] Transform reference, study, left, right, inspection;
        [SerializeField] GameObject bracket, eaveLiner;
        [SerializeField] Piece[] layers, differences;
        [SerializeField] XRSimpleInteractable[] targets;
        public event Action<R2Station, string> Selected;

        Transform viewer;
        readonly List<Renderer> highlighted = new();
        float highlightUntil;
        MaterialPropertyBlock gold;

        // Called after the display and inspection prefabs are connected, never on the art assets.
        public void Configure(Transform source, Transform desk, Transform hall, Transform markers)
        {
            reference = source;
            study = desk.Find("Study");
            left = desk.Find("CompareLeft");
            right = desk.Find("CompareRight");
            inspection = markers;
            bracket = hall.Find("Bracket_01").gameObject;
            eaveLiner = hall.Find("EaveLiner")?.gameObject;
            layers = Snapshot(study);
            differences = Snapshot(right);
            var picks = new List<XRSimpleInteractable>();
            desk.GetComponentsInChildren(true, picks);
            picks.AddRange(inspection.GetComponentsInChildren<XRSimpleInteractable>(true));
            targets = picks.ToArray();

            static Piece[] Snapshot(Transform group)
            {
                var parts = new Piece[group.childCount];
                for (int i = 0; i < parts.Length; ++i)
                    parts[i] = new Piece(group.GetChild(i));
                return parts;
            }
        }

        void OnEnable()
        {
            foreach (var target in targets)
            {
                target.selectEntered.AddListener(Pick);
                if (target.transform.parent == right) target.hoverFilters.Add(this);
            }
        }

        void OnDisable()
        {
            foreach (var target in targets)
            {
                if (!target) continue;
                target.selectEntered.RemoveListener(Pick);
                if (target.transform.parent == right) target.hoverFilters.Remove(this);
            }
            ClearHighlight();
        }

        // The rig's 6-degree cone can otherwise select a right-hand neighbour when aimed
        // at the unregistered left sample. Require an actual contact or ray hit on the right.
        public bool canProcess => isActiveAndEnabled;
        public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable)
        {
            if (interactor is not NearFarInteractor hand) return true;
            var origin = hand.curveOrigin;
            var ray = new Ray(origin.position, origin.forward);
            var near = hand.nearInteractionCaster.effectiveCastOrigin.position;
            foreach (var collider in interactable.colliders)
                if (collider.Raycast(ray, out _, Mathf.Infinity) ||
                    (collider.ClosestPoint(near) - near).sqrMagnitude <= .01f)
                    return true;
            return false;
        }

        public void SetDesk(R2Desk mode)
        {
            ClearHighlight();
            bool compare = mode == R2Desk.Compare;
            bool separate = mode == R2Desk.Study;
            if (!separate) study.gameObject.SetActive(false);
            if (!compare)
            {
                left.gameObject.SetActive(false);
                right.gameObject.SetActive(false);
            }
            reference.gameObject.SetActive(mode is R2Desk.Normal or R2Desk.RaceView);
            foreach (var item in layers)
                item.root.SetLocalPositionAndRotation(item.position, item.rotation);
            foreach (var item in differences)
            {
                var position = item.position;
                var rotation = item.rotation;
                if (compare && item.root.name == "Base_01") rotation *= Quaternion.Euler(0, 180, 0);
                if (compare && item.root.name == "Ridge_01") position.x += .06f;
                item.root.SetLocalPositionAndRotation(position, rotation);
                // Its pick volume lives on the parent, even for the missing pillar.
                item.model.SetActive(!compare || item.root.name != "Pillar_02");
                item.mark.SetActive(false);
            }
            if (separate) study.gameObject.SetActive(true);
            if (compare)
            {
                left.gameObject.SetActive(true);
                right.gameObject.SetActive(true);
            }
        }

        public void SetSeparation(float value01)
        {
            if (!study.gameObject.activeSelf) return;
            float step = .06f * Mathf.Clamp01(value01);
            foreach (var item in layers)
                item.root.localPosition = item.position + Vector3.up * (item.layer * step);
        }

        public void SetInspectionFault(bool missingBracket)
        {
            bracket.SetActive(!missingBracket);
            if (eaveLiner) eaveLiner.SetActive(!missingBracket);
            inspection.gameObject.SetActive(missingBracket);
            if (missingBracket && !viewer) viewer = Camera.main?.transform;
        }

        public void MarkDifference(string partId)
        {
            if (!right.gameObject.activeSelf) return;
            foreach (var item in differences)
                if (item.root.name == partId) item.mark.SetActive(true);
        }

        void Pick(SelectEnterEventArgs args)
        {
            var part = args.interactableObject.transform;
            if (!part.gameObject.activeInHierarchy || args.interactorObject is XRSocketInteractor) return;
            if (part.parent == study)
            {
                ClearHighlight();
                gold ??= new MaterialPropertyBlock();
                gold.SetColor("_BaseColor", new Color(1.8f, .95f, .13f));
                gold.SetTexture("_BaseMap", Texture2D.whiteTexture);
                part.GetComponentsInChildren(false, highlighted);
                foreach (var renderer in highlighted) renderer.SetPropertyBlock(gold);
                highlightUntil = Time.unscaledTime + .55f;
                Selected?.Invoke(R2Station.Study, part.name);
            }
            else if (part.parent == right) Selected?.Invoke(R2Station.Difference, part.name);
            else if (part.parent == inspection) Selected?.Invoke(R2Station.Inspection, part.name);
        }

        void ClearHighlight()
        {
            foreach (var renderer in highlighted)
                if (renderer) renderer.SetPropertyBlock(null);
            highlighted.Clear();
        }

        void LateUpdate()
        {
            if (highlighted.Count != 0 && Time.unscaledTime >= highlightUntil) ClearHighlight();
            if (!viewer || !inspection.gameObject.activeInHierarchy) return;
            for (int i = 0; i < inspection.childCount; i++)
            {
                var marker = inspection.GetChild(i);
                marker.forward = marker.position - viewer.position;
            }
        }
    }
}
