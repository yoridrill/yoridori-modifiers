using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Dynamics.PhysBone.Components;
using VRC.SDKBase.Validation.Performance;
using VRC.SDKBase.Validation.Performance.Stats;
using Object = UnityEngine.Object;

namespace YoridoriModifiers.VRoidSkirtRefine
{
    internal static class SkirtRefineMobile
    {
        internal readonly struct Metric
        {
            public readonly string Name;
            public readonly int Before;
            public readonly int After;
            public readonly int Limit;

            public Metric(string name, int before, int after, int limit)
            {
                Name = name;
                Before = before;
                After = after;
                Limit = limit;
            }

            public bool Exceeded => After > Limit;
            public bool Worsened => Exceeded && After > Before;
            public override string ToString() => $"{Name}  {Before} → {After} / {Limit}";
        }

        internal static bool IsMobile(GameObject root, BuildTarget target)
        {
            // VQT also sets this override for "Build and Test for PC with Mobile Settings".
            foreach (var component in root.GetComponents<Component>())
            {
                if (!component || component.GetType().FullName != "KRT.VRCQuestTools.Components.PlatformTargetSettings")
                    continue;

                switch (component.GetType().GetField("buildTarget")?.GetValue(component)?.ToString())
                {
                    case "PC": return false;
                    case "Android":
                    case "iOS":
                    case "Mobile": return true;
                }
            }

            return target == BuildTarget.Android || target == BuildTarget.iOS;
        }

        internal static bool ShouldBuild(GameObject root, YMVRoidSkirtRefine component)
        {
            if (!IsMobile(root, EditorUserBuildSettings.activeBuildTarget)) return true;
            if (component.mobileMode == SkirtRefineMobileMode.Never) return false;
            if (!component.enableOnePieceRefine && !component.enableLongCoatRefine) return true;

            bool auto = component.mobileMode == SkirtRefineMobileMode.Auto;
            Metric[] metrics;
            try
            {
                metrics = Estimate(root, component);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[YM VRoid Skirt Refine] Mobile estimate failed. " +
                    $"{(auto ? "Skipping" : "Applying")} refinement. {e.Message}", component);
                return !auto;
            }

            bool skip = auto && metrics.Any(m => m.Worsened);
            if (metrics.Any(m => m.Exceeded))
            {
                var details = string.Join(", ", metrics.Where(m => skip ? m.Worsened : m.Exceeded));
                Debug.LogWarning($"[YM VRoid Skirt Refine] Mobile limits exceeded with refinement. " +
                    $"{(skip ? "Skipping" : "Applying")} refinement. {details}", component);
            }
            return !skip;
        }

        internal static Metric[] Estimate(GameObject root, YMVRoidSkirtRefine component)
        {
            // Use the same hierarchy operations as the real pass, including shared chains,
            // deleted components and floor constraints. Never modify the build or scene avatar.
            int index = Array.IndexOf(root.GetComponentsInChildren<YMVRoidSkirtRefine>(true), component);
            if (index < 0) throw new InvalidOperationException("Component is outside the avatar.");

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                // An inactive parent keeps ExecuteAlways scripts from running on the copy.
                var parent = new GameObject("Skirt Refine estimate");
                parent.SetActive(false);
                SceneManager.MoveGameObjectToScene(parent, scene);
                var clone = Object.Instantiate(root, parent.transform, true);
                var settings = clone.GetComponentsInChildren<YMVRoidSkirtRefine>(true)[index];
                settings.verboseLog = false;
                ValidateTargets(clone.transform, settings);

                var before = Measure(clone);
                YMVRoidSkirtRefineNdmfPlugin.BuildDynamicsOnly(clone, settings);
                var after = Measure(clone);
                var limit = AvatarPerformanceStats.GetStatLevelForRating(PerformanceRating.Poor, true);
                return new[]
                {
                    new Metric("PhysBone Components", before.physBone?.componentCount ?? 0,
                        after.physBone?.componentCount ?? 0, limit.physBone.componentCount),
                    new Metric("Affected Transforms", before.physBone?.transformCount ?? 0,
                        after.physBone?.transformCount ?? 0, limit.physBone.transformCount),
                    new Metric("PhysBone Colliders", before.physBone?.colliderCount ?? 0,
                        after.physBone?.colliderCount ?? 0, limit.physBone.colliderCount),
                    new Metric("Collision Check Count", before.physBone?.collisionCheckCount ?? 0,
                        after.physBone?.collisionCheckCount ?? 0, limit.physBone.collisionCheckCount),
                    new Metric("Constraint Count", before.constraintsCount ?? 0, after.constraintsCount ?? 0, limit.constraintsCount),
                    new Metric("Constraint Depth", before.constraintDepth ?? 0, after.constraintDepth ?? 0, limit.constraintDepth)
                };
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static AvatarPerformanceStats Measure(GameObject avatar)
        {
            var stats = new AvatarPerformanceStats(true);
            AvatarPerformance.CalculatePerformanceStats(avatar.name, avatar, stats, true);
            return stats;
        }

        private static void ValidateTargets(Transform root, YMVRoidSkirtRefine settings)
        {
            // Instantiate leaves references to transforms outside the hierarchy pointing at originals.
            void Check(Transform bone)
            {
                if (bone && !bone.IsChildOf(root))
                    throw new InvalidOperationException($"Bone outside the avatar: {bone.name}");
            }

            void CheckGroup(SkirtRefineBoneTargets group)
            {
                if (group == null) return;
                Check(group.frontLeft);
                Check(group.frontRight);
                Check(group.sideLeft);
                Check(group.sideRight);
                Check(group.backLeft);
                Check(group.backRight);
            }

            if (settings.enableOnePieceRefine) CheckGroup(settings.onePieceBones);
            if (settings.enableLongCoatRefine) CheckGroup(settings.longCoatBones);
            foreach (var pb in root.GetComponentsInChildren<VRCPhysBone>(true)) Check(pb.rootTransform);
        }
    }
}
