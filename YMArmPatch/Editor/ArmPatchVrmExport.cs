using System;
using System.Collections.Generic;
using System.Reflection;
using nadena.dev.ndmf;
using UnityEngine;
using UnityEngine.Animations;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.Constraint.Components;
using Object = UnityEngine.Object;

namespace YoridoriModifiers.ArmPatch
{
    // Per-build state. Only keep references to bones created by this Arm Patch pass.
    internal sealed class ArmPatchVrmExport
    {
        internal const string Platform = "com.github.hkrn.ndmf-vrm-exporter";
        private static readonly Type Description = Type.GetType(
            "com.github.hkrn.NdmfVrmExporterComponent, NDMFVRMExporter");
        internal static bool Installed => Description != null;

        private readonly List<Action> _prepare = new();
        private readonly Stack<Action> _restore = new();

        internal static void Prepare(BuildContext context)
        {
            var state = context.GetState<ArmPatchVrmExport>();
            if (state._prepare.Count == 0 || !Installed) return;
            var description = context.AvatarRootObject.GetComponent(Description) as Behaviour;
            if (!description) return;

            // The console can explicitly export a disabled description. VRMA-only builds
            // use the same platform, but the exporter suppresses avatar file generation.
            var provider = context.PlatformProvider;
            if (provider.QualifiedName == Platform)
            {
                var skip = provider.GetType().GetProperty("SkipExportingVrmFile",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (skip?.GetValue(provider) is true) return;
            }
            else if (provider.QualifiedName != WellKnownPlatforms.VRChatAvatar30 || !description.enabled)
            {
                return;
            }

            try
            {
                foreach (var apply in state._prepare) apply();
            }
            catch
            {
                state.Restore();
                throw;
            }
        }

        internal static void Finish(BuildContext context)
        {
            // A dedicated VRM build serializes the clone again after ProcessAvatar returns.
            // Only the simultaneous VRChat build needs the original rig back.
            if (context.PlatformProvider.QualifiedName != Platform)
                context.GetState<ArmPatchVrmExport>().Restore();
        }

        private void Restore()
        {
            while (_restore.Count != 0) _restore.Pop()();
        }

        internal void TrackAim(Transform target)
        {
            _prepare.Add(() =>
            {
                if (!target) return;
                if (target.TryGetComponent<VRCAimConstraint>(out var vrc))
                {
                    var axis = vrc.AimAxis;
                    _restore.Push(() => vrc.AimAxis = axis);
                    vrc.AimAxis = CardinalAxis(axis);
                }
                else if (target.TryGetComponent<AimConstraint>(out var unity))
                {
                    var axis = unity.aimVector;
                    _restore.Push(() => unity.aimVector = axis);
                    unity.aimVector = CardinalAxis(axis);
                }
            });
        }

        // The exporter drops non-cardinal axes, even for small bind-pose deviations.
        private static Vector3 CardinalAxis(Vector3 direction)
        {
            var x = Mathf.Abs(direction.x);
            var y = Mathf.Abs(direction.y);
            var z = Mathf.Abs(direction.z);
            if (x >= y && x >= z) return Vector3.right * Mathf.Sign(direction.x);
            return y >= z ? Vector3.up * Mathf.Sign(direction.y) : Vector3.forward * Mathf.Sign(direction.z);
        }

        internal void TrackForearm(Transform lowerArm, Transform hand, Transform extractor, Transform twistAim,
            IReadOnlyList<Transform> bones, TwistAxis axis, float elbowOffset)
        {
            if (twistAim) TrackAim(twistAim);
            _prepare.Add(() =>
            {
                if (!lowerArm || !hand) return;
                for (int i = 0; i < bones.Count; i++)
                {
                    var bone = bones[i];
                    if (!bone) continue;
                    // VRM applies a local delta on top of the exported rest pose.
                    float t = bones.Count == 1 ? 1f : (float)i / (bones.Count - 1);
                    if (twistAim && t > 0f) AddLowerArmRoll(bone, lowerArm, axis, t);
                    SetHandRoll(bone, hand, axis, elbowOffset * (1f - t));
                }

                // The extractor computes a world-space orientation. VRM roll reads Hand directly.
                if (extractor && extractor.gameObject.activeSelf)
                {
                    _restore.Push(() => extractor.gameObject.SetActive(true));
                    extractor.gameObject.SetActive(false);
                }
            });
        }

        private void AddLowerArmRoll(Transform bone, Transform lowerArm, TwistAxis axis, float weight)
        {
            // Skip LowerArm puts the twist chain beside LowerArm, so its roll is not inherited.
            // VRM allows one constraint per node. Split the two rolls across parent and child.
            var parent = bone.parent;
            var index = bone.GetSiblingIndex();
            var position = bone.localPosition;
            var helper = new GameObject(bone.name + "_LowerArmRoll").transform;
            _restore.Push(() =>
            {
                bone.SetParent(parent, false);
                bone.localPosition = position;
                bone.SetSiblingIndex(index);
                Object.DestroyImmediate(helper.gameObject);
            });
            helper.SetParent(parent, false);
            helper.localPosition = position;
            bone.SetParent(helper, false);
            bone.localPosition = Vector3.zero;
            var roll = helper.gameObject.AddComponent<RotationConstraint>();
            roll.rotationAxis = ArmPatchNdmfPlugin.GetUnityRotationAxis(axis);
            roll.AddSource(new ConstraintSource { sourceTransform = lowerArm, weight = 1f });
            roll.weight = weight;
            roll.locked = true;
            roll.constraintActive = true;
        }

        private void SetHandRoll(Transform bone, Transform hand, TwistAxis axis, float offset)
        {
            var rotation = bone.localRotation;
            _restore.Push(() => bone.localRotation = rotation);

            // Both exporter paths encode single-axis Rotation as VRMC_node_constraint.roll.
            if (bone.TryGetComponent<VRCRotationConstraint>(out var vrc) && vrc.Sources.Count == 1)
            {
                var source = vrc.Sources[0];
                var x = vrc.AffectsRotationX;
                var y = vrc.AffectsRotationY;
                var z = vrc.AffectsRotationZ;
                _restore.Push(() =>
                {
                    vrc.Sources[0] = source;
                    vrc.AffectsRotationX = x;
                    vrc.AffectsRotationY = y;
                    vrc.AffectsRotationZ = z;
                });
                vrc.Sources[0] = new VRCConstraintSource(hand, 1f);
                vrc.AffectsRotationX = axis == TwistAxis.X;
                vrc.AffectsRotationY = axis == TwistAxis.Y;
                vrc.AffectsRotationZ = axis == TwistAxis.Z;
            }
            else if (bone.TryGetComponent<RotationConstraint>(out var unity) && unity.sourceCount == 1)
            {
                var source = unity.GetSource(0);
                var axes = unity.rotationAxis;
                _restore.Push(() =>
                {
                    unity.SetSource(0, source);
                    unity.rotationAxis = axes;
                });
                unity.SetSource(0, new ConstraintSource { sourceTransform = hand, weight = 1f });
                unity.rotationAxis = ArmPatchNdmfPlugin.GetUnityRotationAxis(axis);
            }

            bone.localRotation = Quaternion.AngleAxis(offset, ArmPatchNdmfPlugin.ToAxisVector(axis));
        }
    }
}
