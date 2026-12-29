using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace Workshop.Round2
{
    // The fixed frame is the local coordinate system for both the hand and the hinge.
    public sealed class R2Gate : XRSimpleInteractable
    {
        [SerializeField] Transform leafPivot;
        Transform handOrigin;
        float startZ, startAngle;

        public event Action<bool> PassableChanged;
        public bool IsPassable { get; private set; }
        public float Angle { get; private set; }

        public void Configure(Transform pivot, SphereCollider handle, SphereCollider plate)
        {
            leafPivot = pivot;
            selectMode = InteractableSelectMode.Single;
            interactionLayers = 1;
            colliders.Clear();
            colliders.Add(handle);
            colliders.Add(plate);
        }

        public void SetInteraction(bool active)
        {
            if (!active) Release();
            foreach (var target in colliders) target.enabled = active;
            enabled = active;
        }

        public void ResetGate()
        {
            Release();
            SetAngle(0);
        }

        void Release()
        {
            if (!isSelected) return;
            if (firstInteractorSelecting is XRBaseInteractor hand && hand.isPerformingManualInteraction)
                hand.EndManualInteraction();
            else
                interactionManager.CancelInteractableSelection((IXRSelectInteractable)this);
        }

        // NearFarInteractor also offers far hits. Only accept initial contact with the
        // physical hand sphere, never the ray end or its movable attach transform.
        bool CanGrip(IXRInteractor interactor)
        {
            if (!isActiveAndEnabled || interactor is not NearFarInteractor hand) return false;
            // The assisted swing moves the ring farther than the hand. Retain the owner
            // until release, while preventing another hand from taking over mid-stroke.
            if (isSelected) return ReferenceEquals(firstInteractorSelecting, interactor);
            if (!hand.enableNearCasting || hand.nearInteractionCaster is not SphereInteractionCaster caster ||
                !caster.isActiveAndEnabled) return false;

            var point = caster.effectiveCastOrigin.position;
            float handRadius = caster.castRadius * caster.transform.lossyScale.x;
            // Sample the current pivot pose, including a re-grip between physics steps.
            foreach (var target in colliders)
            {
                if (!target.enabled || target is not SphereCollider grip) continue;
                float reach = handRadius + grip.radius;
                if ((grip.transform.position - point).sqrMagnitude <= reach * reach) return true;
            }
            return false;
        }

        public override bool IsHoverableBy(IXRHoverInteractor interactor)
            => base.IsHoverableBy(interactor) && CanGrip(interactor);

        public override bool IsSelectableBy(IXRSelectInteractor interactor)
            => base.IsSelectableBy(interactor) && CanGrip(interactor);

        public override Transform GetAttachTransform(IXRInteractor interactor)
            => colliders.Count > 0 ? colliders[0].transform : transform;

        protected override void OnSelectEntering(SelectEnterEventArgs args)
        {
            base.OnSelectEntering(args);
            var hand = (NearFarInteractor)args.interactorObject;
            handOrigin = hand.nearInteractionCaster.effectiveCastOrigin;
            startZ = transform.InverseTransformPoint(handOrigin.position).z;
            startAngle = Angle;
        }

        protected override void OnSelectExiting(SelectExitEventArgs args)
        {
            handOrigin = null;
            base.OnSelectExiting(args);
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic || !handOrigin) return;
            float push = transform.InverseTransformPoint(handOrigin.position).z - startZ;
            SetAngle(startAngle + push * (75f / .35f));
        }

        void SetAngle(float angle)
        {
            // Round off world-space float noise at the exact 65° and 55° boundaries.
            Angle = Mathf.Clamp(Mathf.Round(angle * 1000f) / 1000f, 0, 95);
            leafPivot.localRotation = Quaternion.Euler(0, -Angle, 0);
            bool open = IsPassable ? Angle > 55 : Angle >= 65;
            if (open == IsPassable) return;
            IsPassable = open;
            PassableChanged?.Invoke(open);
        }
    }
}
