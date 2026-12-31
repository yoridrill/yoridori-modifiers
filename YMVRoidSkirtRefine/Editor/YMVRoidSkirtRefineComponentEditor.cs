using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using YoridoriModifiers.Core.Editor;

namespace YoridoriModifiers.VRoidSkirtRefine
{
    [CustomEditor(typeof(YMVRoidSkirtRefine))]
    public sealed class YMVRoidSkirtRefineComponentEditor : UnityEditor.Editor
    {
        private enum Language
        {
            Japanese,
            English
        }

        private enum BoneTargetKind
        {
            FrontLeft,
            FrontRight,
            SideLeft,
            SideRight,
            BackLeft,
            BackRight
        }

        private SkirtRefineMobile.Metric[] mobileEstimate;
        private string estimateError;
        private double estimateDue;

        private static readonly string[] ConstraintModeJa =
        {
            "VRChat Constraints",
            "Unity Constraints"
        };

        private static readonly string[] ConstraintModeEn =
        {
            "VRChat Constraints",
            "Unity Constraints"
        };

        private const string PrefKeyLanguage = "YMVRoidSkirtRefineComponentEditor.Language";
        private const string PrefKeyAdvancedFoldout = "YMVRoidSkirtRefineComponentEditor.AdvancedFoldout";
        private const string PrefKeyOnePieceSettingsFoldout = "YMVRoidSkirtRefineComponentEditor.OnePieceSettingsFoldout";
        private const string PrefKeyLongCoatSettingsFoldout = "YMVRoidSkirtRefineComponentEditor.LongCoatSettingsFoldout";
        private const float SettingsLabelWidth = 190.0f;

        private static readonly GUIContent[] OnePiecePresetLabelsJa =
        {
            new GUIContent("ショートスカート軽め"),
            new GUIContent("ショートスカート重め"),
            new GUIContent("スリムロングスカート軽め"),
            new GUIContent("スリムロングスカート重め"),
            new GUIContent("ロングスカート軽め"),
            new GUIContent("ロングスカート重め"),
            new GUIContent("ロングコートに合わせる"),
        };

        private static readonly GUIContent[] LongCoatPresetLabelsJa =
        {
            new GUIContent("ショートスカート軽め"),
            new GUIContent("ショートスカート重め"),
            new GUIContent("ロングスカート軽め"),
            new GUIContent("ロングスカート重め"),
            new GUIContent("前開き"),
            new GUIContent("ワンピースに合わせる"),
        };

        private SerializedProperty enableOnePieceRefineProp;
        private SerializedProperty onePiecePresetProp;
        private SerializedProperty enableOnePieceBoneExtensionProp;
        private SerializedProperty onePieceBoneExtensionModeProp;
        private SerializedProperty onePieceTargetBoneCountProp;
        private SerializedProperty onePieceEnableTwoHandedGrabbingProp;
        private SerializedProperty onePieceRootHeightOffsetMultiplierProp;
        private SerializedProperty onePieceBonesProp;
        private SerializedProperty onePieceSpineWeightReductionProp;
        private SerializedProperty onePieceMatchLongCoatProp;
        private SerializedProperty onePieceUseUpperLegCollidersProp;
        private SerializedProperty onePieceUseLowerLegCollidersProp;
        private SerializedProperty onePieceUseFloorColliderProp;
        private SerializedProperty onePieceUseFrontRootRotationConstraintsProp;
        private SerializedProperty onePieceFrontRootRotationConstraintWeightProp;
        private SerializedProperty onePieceMoveFrontRootsTowardUpperLegProp;
        private SerializedProperty onePiecePhysBoneProp;
        private SerializedProperty enableLongCoatRefineProp;
        private SerializedProperty longCoatPresetProp;
        private SerializedProperty enableLongCoatBoneExtensionProp;
        private SerializedProperty longCoatBoneExtensionModeProp;
        private SerializedProperty longCoatTargetBoneCountProp;
        private SerializedProperty longCoatShortSkirtUsePrependedRootsOnlyProp;
        private SerializedProperty longCoatRootHeightOffsetMultiplierProp;
        private SerializedProperty longCoatHipWeightReductionProp;
        private SerializedProperty longCoatSpineWeightReductionProp;
        private SerializedProperty longCoatMoveFrontBonesOutwardProp;
        private SerializedProperty longCoatUseRotationConstraintsProp;
        private SerializedProperty longCoatUseFrontRootRotationConstraintsProp;
        private SerializedProperty longCoatFrontRootRotationConstraintWeightProp;
        private SerializedProperty longCoatFrontUpperRotationConstraintWeightProp;
        private SerializedProperty longCoatSideUpperRotationConstraintWeightProp;
        private SerializedProperty longCoatBackUpperRotationConstraintWeightProp;
        private SerializedProperty longCoatMoveConstrainedRootsTowardUpperLegProp;
        private SerializedProperty longCoatAimFrontLimitsForwardProp;
        private SerializedProperty longCoatBonesProp;
        private SerializedProperty longCoatMatchOnePieceProp;
        private SerializedProperty longCoatUseUpperLegCollidersProp;
        private SerializedProperty longCoatUseLowerLegCollidersProp;
        private SerializedProperty longCoatUseFloorColliderProp;
        private SerializedProperty longCoatPhysBoneProp;
        private SerializedProperty constraintModeProp;
        private SerializedProperty mobileModeProp;
        private SerializedProperty verboseLogProp;

        private Language language;
        private bool mobileEstimateFoldout;
        private bool advancedFoldout;
        private bool onePieceSettingsFoldout;
        private bool longCoatSettingsFoldout;
        private string onePieceSettingsFoldoutKey;
        private string longCoatSettingsFoldoutKey;
        private bool previewFailed;

        private void OnEnable()
        {
            enableOnePieceRefineProp = serializedObject.FindProperty("enableOnePieceRefine");
            onePiecePresetProp = serializedObject.FindProperty("onePiecePreset");
            enableOnePieceBoneExtensionProp = serializedObject.FindProperty("enableOnePieceBoneExtension");
            onePieceBoneExtensionModeProp = serializedObject.FindProperty("onePieceBoneExtensionMode");
            onePieceTargetBoneCountProp = serializedObject.FindProperty("onePieceTargetBoneCount");
            onePieceEnableTwoHandedGrabbingProp = serializedObject.FindProperty("onePieceEnableTwoHandedGrabbing");
            onePieceRootHeightOffsetMultiplierProp = serializedObject.FindProperty("onePieceRootHeightOffsetMultiplier");
            onePieceBonesProp = serializedObject.FindProperty("onePieceBones");
            onePieceSpineWeightReductionProp = serializedObject.FindProperty("onePieceSpineWeightReduction");
            onePieceMatchLongCoatProp = serializedObject.FindProperty("onePieceMatchLongCoat");
            onePieceUseUpperLegCollidersProp = serializedObject.FindProperty("onePieceUseUpperLegColliders");
            onePieceUseLowerLegCollidersProp = serializedObject.FindProperty("onePieceUseLowerLegColliders");
            onePieceUseFloorColliderProp = serializedObject.FindProperty("onePieceUseFloorCollider");
            onePieceUseFrontRootRotationConstraintsProp = serializedObject.FindProperty("onePieceUseFrontRootRotationConstraints");
            onePieceFrontRootRotationConstraintWeightProp = serializedObject.FindProperty("onePieceFrontRootRotationConstraintWeight");
            onePieceMoveFrontRootsTowardUpperLegProp = serializedObject.FindProperty("onePieceMoveFrontRootsTowardUpperLeg");
            onePiecePhysBoneProp = serializedObject.FindProperty("onePiecePhysBone");
            enableLongCoatRefineProp = serializedObject.FindProperty("enableLongCoatRefine");
            longCoatPresetProp = serializedObject.FindProperty("longCoatPreset");
            enableLongCoatBoneExtensionProp = serializedObject.FindProperty("enableLongCoatBoneExtension");
            longCoatBoneExtensionModeProp = serializedObject.FindProperty("longCoatBoneExtensionMode");
            longCoatTargetBoneCountProp = serializedObject.FindProperty("longCoatTargetBoneCount");
            longCoatShortSkirtUsePrependedRootsOnlyProp = serializedObject.FindProperty("longCoatShortSkirtUsePrependedRootsOnly");
            longCoatRootHeightOffsetMultiplierProp = serializedObject.FindProperty("longCoatRootHeightOffsetMultiplier");
            longCoatHipWeightReductionProp = serializedObject.FindProperty("longCoatHipWeightReduction");
            longCoatSpineWeightReductionProp = serializedObject.FindProperty("longCoatSpineWeightReduction");
            longCoatMoveFrontBonesOutwardProp = serializedObject.FindProperty("longCoatMoveFrontBonesOutward");
            longCoatUseRotationConstraintsProp = serializedObject.FindProperty("longCoatUseRotationConstraints");
            longCoatUseFrontRootRotationConstraintsProp = serializedObject.FindProperty("longCoatUseFrontRootRotationConstraints");
            longCoatFrontRootRotationConstraintWeightProp = serializedObject.FindProperty("longCoatFrontRootRotationConstraintWeight");
            longCoatFrontUpperRotationConstraintWeightProp = serializedObject.FindProperty("longCoatFrontUpperRotationConstraintWeight");
            longCoatSideUpperRotationConstraintWeightProp = serializedObject.FindProperty("longCoatSideUpperRotationConstraintWeight");
            longCoatBackUpperRotationConstraintWeightProp = serializedObject.FindProperty("longCoatBackUpperRotationConstraintWeight");
            longCoatMoveConstrainedRootsTowardUpperLegProp = serializedObject.FindProperty("longCoatMoveConstrainedRootsTowardUpperLeg");
            longCoatAimFrontLimitsForwardProp = serializedObject.FindProperty("longCoatAimFrontLimitsForward");
            longCoatBonesProp = serializedObject.FindProperty("longCoatBones");
            longCoatMatchOnePieceProp = serializedObject.FindProperty("longCoatMatchOnePiece");
            longCoatUseUpperLegCollidersProp = serializedObject.FindProperty("longCoatUseUpperLegColliders");
            longCoatUseLowerLegCollidersProp = serializedObject.FindProperty("longCoatUseLowerLegColliders");
            longCoatUseFloorColliderProp = serializedObject.FindProperty("longCoatUseFloorCollider");
            longCoatPhysBoneProp = serializedObject.FindProperty("longCoatPhysBone");
            constraintModeProp = serializedObject.FindProperty("constraintMode");
            mobileModeProp = serializedObject.FindProperty("mobileMode");
            verboseLogProp = serializedObject.FindProperty("verboseLog");

            language = (Language)EditorPrefs.GetInt(PrefKeyLanguage, 0);
            advancedFoldout = EditorPrefs.GetBool(PrefKeyAdvancedFoldout, false);
            var foldoutKeyComponent = YMVRoidSkirtRefinePreviewUtility.FindSourceComponentForPreview() ?? (YMVRoidSkirtRefine)target;
            var foldoutKeySuffix = GetComponentPrefsKeySuffix(foldoutKeyComponent);
            onePieceSettingsFoldoutKey = $"{PrefKeyOnePieceSettingsFoldout}.{foldoutKeySuffix}";
            longCoatSettingsFoldoutKey = $"{PrefKeyLongCoatSettingsFoldout}.{foldoutKeySuffix}";
            onePieceSettingsFoldout = EditorPrefs.GetBool(onePieceSettingsFoldoutKey, false);
            longCoatSettingsFoldout = EditorPrefs.GetBool(longCoatSettingsFoldoutKey, false);

            SceneIconUtility.HideComponentIcon<YMVRoidSkirtRefine>();
            AutoDetectBonesAndAutoEnableIfNeeded((YMVRoidSkirtRefine)target);
            Undo.undoRedoPerformed += ScheduleEstimate;
            ScheduleEstimate();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= ScheduleEstimate;
            EditorApplication.update -= RefreshEstimate;
        }

        public override void OnInspectorGUI()
        {
            var component = (YMVRoidSkirtRefine)target;
            var isPreviewing = YMVRoidSkirtRefinePreviewUtility.IsPreviewing(component);

            serializedObject.Update();
            onePieceBoneExtensionModeProp.enumValueIndex = (int)BoneExtensionMode.AppendToTip;
            longCoatBoneExtensionModeProp.enumValueIndex = (int)BoneExtensionMode.PrependToRoot;

            var previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Max(previousLabelWidth, SettingsLabelWidth);
            bool changed;
            try
            {
                DrawTopRow(component, isPreviewing || YMVRoidSkirtRefinePreviewUtility.IsStarting(component));
                EditorGUILayout.Space(4);

                DrawMatchTargetWarning();
                DrawPlacementStatus(component);
                if (!isPreviewing)
                {
                    DrawMultipleComponentsWarning(component);
                }
                EditorGUILayout.Space(4);

                EditorGUI.BeginChangeCheck();
                DrawOnePieceSection(isPreviewing);
                EditorGUILayout.Space(6);
                DrawLongCoatSection(isPreviewing);
                changed = EditorGUI.EndChangeCheck();

                EditorGUILayout.Space(6);
                DrawMobileSettings(component, isPreviewing);
                EditorGUILayout.Space(4);

                EditorGUI.BeginChangeCheck();
                DrawAdvancedSection(isPreviewing);
                changed |= EditorGUI.EndChangeCheck();
            }
            finally
            {
                EditorGUIUtility.labelWidth = previousLabelWidth;
            }

            if (serializedObject.ApplyModifiedProperties() || changed) ScheduleEstimate();

            if (changed)
            {
                EditorUtility.SetDirty(component);
                YMVRoidSkirtRefinePreviewUtility.SyncPhysBonesIfPreviewing(component);
            }
        }

        private void DrawTopRow(YMVRoidSkirtRefine component, bool isPreviewing)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (PreviewInspectorGui.DrawPreviewButton(isPreviewing, isPreviewing ? "Save" : "Preview"))
                {
                    serializedObject.ApplyModifiedProperties();
                    previewFailed = !YMVRoidSkirtRefinePreviewUtility.TogglePreview(component);
                    GUIUtility.ExitGUI();
                }

                PreviewInspectorGui.DrawStatus(false, previewFailed || YMVRoidSkirtRefinePreviewUtility.HasPreviewFailed());

                GUILayout.FlexibleSpace();
                EditorGUI.BeginChangeCheck();
                var newLanguage = (Language)EditorGUILayout.EnumPopup(language, GUILayout.Width(90f));
                if (EditorGUI.EndChangeCheck())
                {
                    language = newLanguage;
                    EditorPrefs.SetInt(PrefKeyLanguage, (int)language);
                }
            }
        }

        private void DrawPlacementStatus(YMVRoidSkirtRefine component)
        {
            if (component == null) return;

            var parentDescriptor = component.GetComponentInParent<VRCAvatarDescriptor>(true);
            if (parentDescriptor == null)
            {
                EditorGUILayout.HelpBox(
                    T(
                        "アバター配下に追加してください。 VRCAvatarDescriptorが見つかりません。",
                        "Add this component under an avatar. VRCAvatarDescriptor was not found."),
                    MessageType.Warning);
            }
        }

        private void DrawMultipleComponentsWarning(YMVRoidSkirtRefine component)
        {
            if (component == null) return;

            var avatarRoot = PreviewCoordinator.FindAvatarRoot(component.gameObject);
            if (avatarRoot == null) return;

            var components = avatarRoot.GetComponentsInChildren<YMVRoidSkirtRefine>(true);
            if (components == null || components.Length <= 1) return;

            var selected = SelectPreferredComponentForBuild(components, avatarRoot);
            var thisWillBeUsed = selected == component;
            var message = thisWillBeUsed
                ? T(
                    "複数箇所で設定されています。このコンポーネントの設定値が使用されます。",
                    "This component is configured in multiple places. The values on this component will be used.")
                : T(
                    "複数箇所で設定されています。このコンポーネントでの設定は無視されます。",
                    "This component is configured in multiple places. The values on this component will be ignored.");

            EditorGUILayout.HelpBox(message, MessageType.Warning);
        }

        private static YMVRoidSkirtRefine SelectPreferredComponentForBuild(
            YMVRoidSkirtRefine[] components,
            GameObject avatarRoot)
        {
            YMVRoidSkirtRefine best = components[0];
            var bestScore = int.MinValue;
            var root = avatarRoot != null ? avatarRoot.transform : null;

            for (var i = 0; i < components.Length; i++)
            {
                var c = components[i];
                if (c == null) continue;

                var depth = PreviewCoordinator.GetDepthFromRoot(c.transform, root);
                var score = -depth * 10000 - i;
                if (score > bestScore)
                {
                    best = c;
                    bestScore = score;
                }
            }

            return best;
        }

        private void DrawMatchTargetWarning()
        {
            var onePieceMatches = enableOnePieceRefineProp.boolValue && onePieceMatchLongCoatProp.boolValue;
            var longCoatMatches = enableLongCoatRefineProp.boolValue && longCoatMatchOnePieceProp.boolValue;
            var missingTarget = (onePieceMatches && !enableLongCoatRefineProp.boolValue)
                || (longCoatMatches && !enableOnePieceRefineProp.boolValue)
                || (onePieceMatches && longCoatMatches);
            if (!missingTarget) return;

            EditorGUILayout.HelpBox(
                T(
                    "揺れを合わせる対象がありません。今の設定では動作しません。",
                    "There is no target to match swing bones. This configuration will not run."),
                MessageType.Warning);
        }

        // Run once after editing settles, never while drawing the Inspector or dragging a slider.
        private void ScheduleEstimate()
        {
            estimateDue = EditorApplication.timeSinceStartup + 0.3;
            EditorApplication.update -= RefreshEstimate;
            EditorApplication.update += RefreshEstimate;
        }

        private void RefreshEstimate()
        {
            if (EditorApplication.timeSinceStartup < estimateDue || GUIUtility.hotControl != 0) return;
            EditorApplication.update -= RefreshEstimate;
            if (!this || !target || EditorApplication.isPlayingOrWillChangePlaymode) return;

            var component = (YMVRoidSkirtRefine)target;
            var root = PreviewCoordinator.FindAvatarRoot(component.gameObject);
            mobileEstimate = null;
            estimateError = null;
            try
            {
                if (root && (component.enableOnePieceRefine || component.enableLongCoatRefine))
                    mobileEstimate = SkirtRefineMobile.Estimate(root, component);
            }
            catch (Exception e)
            {
                estimateError = e.Message;
            }
            Repaint();
        }

        private void DrawMobileSettings(YMVRoidSkirtRefine component, bool isPreviewing)
        {
            EditorGUILayout.LabelField(T("モバイル向けビルド時の動作", "Mobile build behavior"), EditorStyles.boldLabel);
            using var indent = new EditorGUI.IndentLevelScope();
            using (new EditorGUI.DisabledScope(isPreviewing))
            {
                var choices = new[]
                {
                    T("制限を超える場合は無効", "Skip if overage increases"),
                    T("常に有効", "Always enable"),
                    T("常に無効", "Always disable")
                };
                var rect = EditorGUILayout.GetControlRect();
                EditorGUI.BeginProperty(rect, GUIContent.none, mobileModeProp);
                EditorGUI.BeginChangeCheck();
                var next = EditorGUI.Popup(rect, mobileModeProp.enumValueIndex, choices);
                if (EditorGUI.EndChangeCheck()) mobileModeProp.enumValueIndex = next;
                EditorGUI.EndProperty();
            }

            if (isPreviewing || EditorApplication.isPlayingOrWillChangePlaymode ||
                (!component.enableOnePieceRefine && !component.enableLongCoatRefine)) return;

            mobileEstimateFoldout = EditorGUILayout.Foldout(mobileEstimateFoldout,
                T("アバター全体の使用数（推定）", "Estimated avatar totals"), true);
            if (mobileEstimateFoldout) DrawMobileEstimate();

            var mode = (SkirtRefineMobileMode)mobileModeProp.enumValueIndex;
            if (mobileEstimate == null)
            {
                if (estimateError != null)
                {
                    var action = mode == SkirtRefineMobileMode.Always
                        ? T("モバイルでも処理を続行します。", "Refinement will run on mobile.")
                        : T("モバイルでは処理をスキップします。", "Refinement will be skipped on mobile.");
                    EditorGUILayout.HelpBox(T("使用数を推定できません。", "Estimate unavailable. ") +
                        action + "\n" + estimateError, MessageType.Warning);
                }
                return;
            }

            if (mode == SkirtRefineMobileMode.Never)
            {
                EditorGUILayout.HelpBox(T("モバイルでは処理をスキップします。", "Refinement is disabled on mobile."), MessageType.Info);
                return;
            }

            var skip = mode == SkirtRefineMobileMode.Auto && mobileEstimate.Any(m => m.Worsened);
            var reasons = mobileEstimate.Where(m => skip ? m.Worsened : m.Exceeded).Select(m => m.Name);
            var names = string.Join(", ", reasons);
            if (names.Length == 0) return;
            EditorGUILayout.HelpBox(skip
                ? T($"{names} が上限を超え、適用前より増えるため、モバイルでは処理をスキップする見込みです。",
                    $"Refinement would exceed or worsen mobile limits for {names} and will likely be skipped.")
                : T($"{names} が上限を超えます。モバイルでも処理は続行します。",
                    $"{names} exceeds the mobile limit. Refinement will still run."), MessageType.Warning);
        }

        private void DrawMobileEstimate()
        {
            using var indent = new EditorGUI.IndentLevelScope();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(T("適用前 → 適用後 / モバイル上限", "Before → After / Mobile limit"),
                    EditorStyles.miniLabel, GUILayout.MinWidth(0));
                if (GUILayout.Button(T("再計算", "Refresh"), EditorStyles.miniButton, GUILayout.Width(64)))
                    ScheduleEstimate();
            }

            if (mobileEstimate == null)
            {
                if (estimateError == null) EditorGUILayout.LabelField(T("計算中…", "Calculating…"));
                return;
            }

            foreach (var metric in mobileEstimate)
                EditorGUILayout.LabelField(metric.Name, $"{metric.Before} → {metric.After} / {metric.Limit}",
                    metric.Exceeded ? EditorStyles.boldLabel : EditorStyles.label);
        }

        private void DrawOnePieceSection(bool isPreviewing)
        {
            DrawRefineSectionHeader(
                enableOnePieceRefineProp,
                T("One-Piece Refine", "One-Piece Refine"),
                isPreviewing);

            using (new EditorGUI.IndentLevelScope())
            using (new EditorGUI.DisabledScope(!enableOnePieceRefineProp.boolValue))
            {
                using (new EditorGUI.DisabledScope(isPreviewing))
                {
                    DrawPresetPopup(
                        onePiecePresetProp,
                        TT(
                            "プリセット",
                            "ワンピースの裾まわりを整える設定です。ロングスカートでは先端側へボーンを足し、丈を伸ばしたVRoid衣装でも自然に揺れやすくします。",
                            "Preset",
                            "Refines one-piece skirt hems. Long skirt presets append tip-side bones so lengthened VRoid outfits can swing more naturally."),
                        OnePiecePresetLabelsJa,
                        () =>
                        {
                            var preset = (OnePiecePreset)onePiecePresetProp.enumValueIndex;
                            ApplyOnePiecePhysBonePreset(onePiecePhysBoneProp, preset);
                            onePieceMatchLongCoatProp.boolValue = preset == OnePiecePreset.MatchLongCoat;
                            enableOnePieceBoneExtensionProp.boolValue = !IsShortOnePiecePreset(preset);
                            onePieceEnableTwoHandedGrabbingProp.boolValue = UsesOnePieceSplitRoots(preset);
                            onePieceUseUpperLegCollidersProp.boolValue = UsesOnePieceUpperLegColliders(preset);
                            onePieceUseLowerLegCollidersProp.boolValue = UsesOnePieceLowerLegColliders(preset);
                            onePieceUseFloorColliderProp.boolValue = UsesOnePieceFloorCollider(preset);
                            onePieceUseFrontRootRotationConstraintsProp.boolValue = preset != OnePiecePreset.MatchLongCoat;
                            ApplyRotationConstraintWeightDefaults(preset);
                            onePieceMoveFrontRootsTowardUpperLegProp.floatValue = YMVRoidSkirtRefine.OnePieceMoveFrontRootsTowardUpperLegDefault;
                            onePieceRootHeightOffsetMultiplierProp.floatValue = 0.35f;
                            onePieceSpineWeightReductionProp.floatValue = 0.7f;
                        });
                }

                if (enableOnePieceRefineProp.boolValue
                    && !YMVRoidSkirtRefinePreviewUtility.IsActivePlayPreview
                    && HasMissingBone(onePieceBonesProp))
                {
                    EditorGUILayout.HelpBox(
                        T(
                            "ボーンが指定されていないため、実行されません。",
                            "Bones are not assigned, so this will not run."),
                        MessageType.Warning);
                }

                DrawSettingsFoldout(
                    ref onePieceSettingsFoldout,
                    onePieceSettingsFoldoutKey,
                    () =>
                    {
                        using (new EditorGUI.DisabledScope(isPreviewing))
                        {
                            DrawMatchSettings(
                                onePieceMatchLongCoatProp,
                                TT(
                                    "ロングコートに合わせる",
                                    "ワンピースのウェイトをロングコートの揺れボーンへ移し、元のワンピース揺れボーンを削除します。",
                                    "Match Long Coat",
                                    "Binds one-piece weights to the long coat swing bones and removes original one-piece swing bones."));
                        }

                        using (new EditorGUI.DisabledScope(onePieceMatchLongCoatProp.boolValue))
                        {
                            using (new EditorGUI.DisabledScope(isPreviewing))
                            {
                                DrawBoneExtension(
                                    onePieceBonesProp,
                                    enableOnePieceBoneExtensionProp,
                                    onePieceBoneExtensionModeProp,
                                    onePieceTargetBoneCountProp,
                                    onePieceSpineWeightReductionProp,
                                    onePieceRootHeightOffsetMultiplierProp,
                                    onePieceEnableTwoHandedGrabbingProp,
                                    null,
                                    null,
                                    null,
                                    false,
                                    true,
                                    !isPreviewing);
                                DrawOnePieceRotationConstraintSettings();
                                DrawLegColliderSettings(onePieceUseUpperLegCollidersProp, onePieceUseLowerLegCollidersProp, onePieceUseFloorColliderProp);
                            }

                            DrawPhysBoneSettings(onePiecePhysBoneProp);
                        }
                    });
            }
        }

        private void DrawLongCoatSection(bool isPreviewing)
        {
            DrawRefineSectionHeader(
                enableLongCoatRefineProp,
                T("Long Coat Refine", "Long Coat Refine"),
                isPreviewing);

            using (new EditorGUI.IndentLevelScope())
            using (new EditorGUI.DisabledScope(!enableLongCoatRefineProp.boolValue))
            {
                using (new EditorGUI.DisabledScope(isPreviewing))
                {
                    DrawPresetPopup(
                        longCoatPresetProp,
                        TT(
                            "プリセット",
                            "ロングコートの裾まわりを整える設定です。膝下から始まるVRoidの揺れボーンに根本側のボーンを足し、脚の動きに追従しやすい揺れへ調整します。",
                            "Preset",
                            "Refines long coat hems. Presets prepend root-side bones to VRoid coat chains that start below the knee, improving swing that follows leg motion."),
                        LongCoatPresetLabelsJa,
                        () =>
                        {
                            var preset = (LongCoatPreset)longCoatPresetProp.enumValueIndex;
                            ApplyLongCoatPhysBonePreset(longCoatPhysBoneProp, preset);
                            longCoatMatchOnePieceProp.boolValue = preset == LongCoatPreset.MatchOnePiece;
                            enableLongCoatBoneExtensionProp.boolValue = true;
                            longCoatShortSkirtUsePrependedRootsOnlyProp.boolValue = IsShortLongCoatPreset(preset);
                            longCoatMoveFrontBonesOutwardProp.boolValue = preset == LongCoatPreset.OpenFront;
                            longCoatUseRotationConstraintsProp.boolValue = IsLongCoatLongSkirtPreset(preset);
                            longCoatUseFrontRootRotationConstraintsProp.boolValue = IsShortLongCoatPreset(preset) || preset == LongCoatPreset.OpenFront;
                            ApplyRotationConstraintWeightDefaults(onePiecePresetProp);
                            longCoatMoveConstrainedRootsTowardUpperLegProp.floatValue = preset == LongCoatPreset.OpenFront ? 0.0f : 0.8f;
                            longCoatAimFrontLimitsForwardProp.boolValue = IsShortLongCoatPreset(preset) || IsLongCoatLongSkirtPreset(preset);
                            longCoatUseUpperLegCollidersProp.boolValue = UsesLongCoatUpperLegColliders(preset);
                            longCoatUseLowerLegCollidersProp.boolValue = UsesLongCoatLowerLegColliders(preset);
                            longCoatUseFloorColliderProp.boolValue = UsesLongCoatFloorCollider(preset);
                            longCoatRootHeightOffsetMultiplierProp.floatValue = preset == LongCoatPreset.OpenFront ? 2.0f : 0.6f;
                            longCoatHipWeightReductionProp.floatValue = preset == LongCoatPreset.OpenFront ? 0.4f : 0.5f;
                            longCoatSpineWeightReductionProp.floatValue = preset == LongCoatPreset.OpenFront ? 0.4f : 0.0f;
                        });
                }

                if (enableLongCoatRefineProp.boolValue
                    && !YMVRoidSkirtRefinePreviewUtility.IsActivePlayPreview
                    && HasMissingBone(longCoatBonesProp))
                {
                    EditorGUILayout.HelpBox(
                        T(
                            "ボーンが指定されていないため、実行されません。",
                            "Bones are not assigned, so this will not run."),
                        MessageType.Warning);
                }

                DrawSettingsFoldout(
                    ref longCoatSettingsFoldout,
                    longCoatSettingsFoldoutKey,
                    () =>
                    {
                        using (new EditorGUI.DisabledScope(isPreviewing))
                        {
                            DrawMatchSettings(
                                longCoatMatchOnePieceProp,
                                TT(
                                    "ワンピースに合わせる",
                                    "ロングコートのウェイトをワンピースの揺れボーンへ移し、元のロングコート揺れボーンを削除します。",
                                    "Match One-Piece",
                                    "Binds long coat weights to the one-piece swing bones and removes original long coat swing bones."));
                        }

                        using (new EditorGUI.DisabledScope(longCoatMatchOnePieceProp.boolValue))
                        {
                            using (new EditorGUI.DisabledScope(isPreviewing))
                            {
                                DrawBoneExtension(
                                    longCoatBonesProp,
                                    enableLongCoatBoneExtensionProp,
                                    longCoatBoneExtensionModeProp,
                                    longCoatTargetBoneCountProp,
                                    longCoatHipWeightReductionProp,
                                    longCoatRootHeightOffsetMultiplierProp,
                                    null,
                                    longCoatSpineWeightReductionProp,
                                    longCoatShortSkirtUsePrependedRootsOnlyProp,
                                    longCoatMoveFrontBonesOutwardProp,
                                    false,
                                    false,
                                    !isPreviewing);
                                DrawLongCoatRotationConstraintSettings();
                                DrawLegColliderSettings(longCoatUseUpperLegCollidersProp, longCoatUseLowerLegCollidersProp, longCoatUseFloorColliderProp);
                            }

                            DrawPhysBoneSettings(longCoatPhysBoneProp);
                        }
                    });
            }
        }

        private static void DrawRefineSectionHeader(SerializedProperty enabledProp, string title, bool disableToggle = false)
        {
            var rect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
            var toggleRect = new Rect(rect.x, rect.y, 18f, rect.height);
            var labelRect = new Rect(toggleRect.xMax + 2f, rect.y, rect.width - 20f, rect.height);

            using (new EditorGUI.DisabledScope(disableToggle))
            {
                enabledProp.boolValue = EditorGUI.Toggle(toggleRect, enabledProp.boolValue);
            }
            EditorGUI.LabelField(labelRect, title, EditorStyles.boldLabel);
        }

        private static void DrawPresetPopup(
            SerializedProperty prop,
            GUIContent label,
            GUIContent[] labels,
            Action onChanged = null)
        {
            var next = EditorGUILayout.Popup(label, prop.enumValueIndex, labels);
            if (next >= 0 && next < prop.enumNames.Length)
            {
                var changed = prop.enumValueIndex != next;
                prop.enumValueIndex = next;
                if (changed) onChanged?.Invoke();
            }
        }

        private void DrawSettingsFoldout(ref bool foldout, string prefKey, Action drawContent)
        {
            EditorGUI.BeginChangeCheck();
            foldout = EditorGUILayout.Foldout(foldout, T("Settings", "Settings"), true);
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetBool(prefKey, foldout);
            }

            if (!foldout) return;

            using (new EditorGUI.IndentLevelScope())
            {
                drawContent?.Invoke();
            }
        }

        private static string GetComponentPrefsKeySuffix(YMVRoidSkirtRefine component)
        {
            if (component == null) return "Missing";

            var globalId = GlobalObjectId.GetGlobalObjectIdSlow(component).ToString();
            if (!string.IsNullOrEmpty(globalId) && globalId != "GlobalObjectId_V1-0-00000000000000000000000000000000-0-0")
            {
                return globalId;
            }

            return $"Instance-{component.GetInstanceID()}";
        }

        private void DrawBoneExtension(
            SerializedProperty bonesProp,
            SerializedProperty enableProp,
            SerializedProperty modeProp,
            SerializedProperty targetCountProp,
            SerializedProperty hipWeightReductionProp = null,
            SerializedProperty rootHeightOffsetMultiplierProp = null,
            SerializedProperty twoHandedGrabbingProp = null,
            SerializedProperty spineWeightReductionProp = null,
            SerializedProperty rootsOnlyProp = null,
            SerializedProperty moveFrontBonesOutwardProp = null,
            bool showFixedExtensionControls = true,
            bool useOnePieceRootHeightOffset = false,
            bool showBoneFields = true)
        {
            EditorGUILayout.LabelField(T("Bone Extension", "Bone Extension"), EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                if (showBoneFields && enableProp != null)
                {
                    DrawBoneField(bonesProp, "frontLeft", T("Front-Left", "Front-Left"));
                    DrawBoneField(bonesProp, "frontRight", T("Front-Right", "Front-Right"));
                    DrawBoneField(bonesProp, "sideLeft", T("Side-Left", "Side-Left"));
                    DrawBoneField(bonesProp, "sideRight", T("Side-Right", "Side-Right"));
                    DrawBoneField(bonesProp, "backLeft", T("Back-Left", "Back-Left"));
                    DrawBoneField(bonesProp, "backRight", T("Back-Right", "Back-Right"));
                }

                if (enableProp != null)
                {
                    EditorGUILayout.PropertyField(
                        enableProp,
                        TT(
                            "ボーン追加",
                            "既存チェーンに不足分のボーンを追加します。ワンピースは先端側、ロングコートは根本側へ追加します。OFFでもPhysBone統合は行います。",
                            "Add Bones",
                            "Adds missing bones to existing chains. One-piece skirts append to the tip side; long coats prepend to the root side. PhysBone integration still runs when this is disabled."));
                }

                if (showFixedExtensionControls && modeProp != null)
                {
                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUILayout.PropertyField(
                            modeProp,
                            TT(
                                "延長方式",
                                "ワンピースでは先端側へ追加します。",
                                "Extension Mode",
                                "One-piece skirts append bones to the tip side."));
                    }
                }

                if (showFixedExtensionControls && targetCountProp != null)
                {
                    EditorGUILayout.PropertyField(
                        targetCountProp,
                        TT(
                            "目標段数",
                            "揺れボーンチェーンをこの段数に揃えます。",
                            "Target Bone Count",
                            "Normalizes skirt chains to this bone count."));
                }

                if (twoHandedGrabbingProp != null)
                {
                    EditorGUILayout.PropertyField(
                        twoHandedGrabbingProp,
                        TT(
                            "左右に分ける",
                            "左右でPhysBoneを分け、両手で同時にスカートを掴めるようにします。",
                            "Split Left and Right",
                            "Splits the PhysBones into left and right sides, allowing the skirt to be grabbed with both hands at the same time."));
                }

                if (rootsOnlyProp != null)
                {
                    EditorGUILayout.PropertyField(
                        rootsOnlyProp,
                        TT(
                            "下3段のボーンを除く",
                            "追加Rootだけを残し、既存のロングコート揺れボーンを削除します。",
                            "Remove Lower 3 Bones",
                            "Keeps only prepended roots and removes the original long coat swing bones."));
                }

                if (moveFrontBonesOutwardProp != null)
                {
                    EditorGUILayout.PropertyField(
                        moveFrontBonesOutwardProp,
                        TT(
                            "Frontを外側へずらす",
                            "前開きコート向けにFrontの揺れボーンを外側かつ少し後ろへずらします。",
                            "Move Front Outward",
                            "Moves front swing bones slightly outward and backward for open-front coats."));
                }

                if (rootHeightOffsetMultiplierProp != null)
                {
                    if (useOnePieceRootHeightOffset)
                    {
                        EditorGUILayout.Slider(
                            rootHeightOffsetMultiplierProp,
                            0.0f,
                            1.0f,
                            TT(
                                "付け根を上にずらす",
                                "1段目から2段目へ向かう方向の逆向きに、布に沿って付け根を上へ移動します。2段目と3段目も段階的に補間します。0で元位置、1で推定収束点付近まで移動します。",
                                "Raise Roots",
                                "Moves roots upward along the reverse direction from the first bone to the second bone. The second and third bones are blended progressively. 0 keeps original positions; 1 moves near the estimated convergence point."));
                    }
                    else
                    {
                        EditorGUILayout.Slider(
                            rootHeightOffsetMultiplierProp,
                            -1.0f,
                            2.0f,
                            TT(
                                "付け根を上へずらす",
                                "追加Rootの高さをUpperLeg付近へ補正します。-1で補正なし、0でUpperLegの高さ、1でUpperLegよりコライダー半径分上、2でその2倍上へ揃えます。",
                                "Raise Root Height",
                                "Raises generated root bones toward UpperLeg. -1 keeps the extended height, 0 aligns to UpperLeg height, 1 aligns one collider radius above UpperLeg, and 2 aligns two radii above."));
                    }
                }

                if (hipWeightReductionProp != null)
                {
                    EditorGUILayout.Slider(
                        hipWeightReductionProp,
                        0.0f,
                        1.0f,
                        TT(
                            useOnePieceRootHeightOffset ? "Spineのウェイトを弱める" : "Hipのウェイトを弱める",
                            useOnePieceRootHeightOffset
                                ? "1段目より上では元ウェイトを維持し、遷移領域ではSpineウェイトをこの割合だけ揺れボーン側へ移します。1でSpineウェイトを完全に移します。"
                                : "揺れボーン/脚ボーンを置き換える頂点で、Hipウェイトをこの割合だけ揺れボーン側へ移します。1でHipウェイトを完全に移します。",
                            useOnePieceRootHeightOffset ? "Reduce Spine Weight" : "Reduce Hip Weight",
                            useOnePieceRootHeightOffset
                                ? "Preserves source weights above the first bone and moves this fraction of Spine weight to swing bones in the transition region. 1 fully removes Spine weight there."
                                : "Moves this fraction of Hip weight to swing bones on vertices affected by skirt/leg reweighting. 1 fully removes Hip weight there."));
                }

                if (spineWeightReductionProp != null)
                {
                    EditorGUILayout.Slider(
                        spineWeightReductionProp,
                        0.0f,
                        1.0f,
                        TT(
                            "Spineのウェイトを弱める",
                            "揺れボーン/脚ボーンを置き換える頂点で、Spineウェイトをこの割合だけ揺れボーン側へ移します。1でSpineウェイトを完全に移します。",
                            "Reduce Spine Weight",
                            "Moves this fraction of Spine weight to swing bones on vertices affected by skirt/leg reweighting. 1 fully removes Spine weight there."));
                }
            }
        }

        private static void DrawBoneField(SerializedProperty bonesProp, string propertyName, string label)
        {
            EditorGUILayout.PropertyField(
                bonesProp.FindPropertyRelative(propertyName),
                new GUIContent(label));
        }

        private static void DrawPlaceholderLabel(string label)
        {
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        }

        private static void DrawMatchSettings(SerializedProperty matchProp, GUIContent label)
        {
            EditorGUILayout.LabelField("Match", EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.PropertyField(matchProp, label);
            }
        }

        private void DrawLegColliderSettings(
            SerializedProperty upperLegEnableProp,
            SerializedProperty lowerLegEnableProp,
            SerializedProperty floorEnableProp)
        {
            EditorGUILayout.LabelField(T("PhysBone Collider", "PhysBone Collider"), EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.PropertyField(
                    upperLegEnableProp,
                    TT(
                        "UpperLegに追加",
                        "左右UpperLeg配下の既存PhysBoneColliderを削除し、このツールのカプセルコライダーを追加します。",
                        "Add to UpperLeg",
                        "Removes existing PhysBoneColliders under both UpperLeg bones and adds generated capsule colliders."));
                EditorGUILayout.PropertyField(
                    lowerLegEnableProp,
                    TT(
                        "LowerLegに追加",
                        "左右LowerLeg配下の既存PhysBoneColliderを削除し、このツールのカプセルコライダーを追加します。",
                        "Add to LowerLeg",
                        "Removes existing PhysBoneColliders under both LowerLeg bones and adds generated capsule colliders."));
                if (floorEnableProp != null)
                {
                    EditorGUILayout.PropertyField(
                        floorEnableProp,
                        TT(
                            "床を追加",
                            "Hipsと同階層（Armature直下）にPlane形状の床コライダーを追加し、対象の揺れボーンに設定します。",
                            "Add Floor",
                            "Adds a shared raycast-driven Plane floor collider and assigns it to the target swing PhysBones."));
                }
            }
        }

        private void DrawPhysBoneSettings(SerializedProperty settingsProp)
        {
            EditorGUILayout.LabelField(T("PhysBone", "PhysBone"), EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.LabelField(T("Forces", "Forces"), EditorStyles.boldLabel);
                using (new EditorGUI.IndentLevelScope())
                {
                    DrawClampedFloatWithCurve(settingsProp, "pull", "pullCurve", TT("Pull", "引き戻しの強さです。", "Pull", "Pull strength."), 0f, 1f);
                    DrawClampedFloatWithCurve(settingsProp, "spring", "springCurve", TT("Spring", "ばねの強さです。", "Spring", "Spring strength."), 0f, 1f);
                    DrawClampedFloatWithCurve(settingsProp, "gravity", "gravityCurve", TT("Gravity", "重力の強さです。", "Gravity", "Gravity strength."), -1f, 1f);
                    DrawClampedFloatWithCurve(settingsProp, "gravityFalloff", "gravityFalloffCurve", TT("Gravity Falloff", "根本から先端への重力減衰です。", "Gravity Falloff", "Gravity falloff from root to tip."), 0f, 1f);
                    EditorGUILayout.PropertyField(
                        settingsProp.FindPropertyRelative("immobileType"),
                        TT("Immobile Type", "Immobileの基準です。", "Immobile Type", "Reference used by Immobile."));
                    DrawClampedFloatWithCurve(settingsProp, "immobile", "immobileCurve", TT("Immobile", "根本側のImmobile値です。", "Immobile", "Root immobile value."), 0f, 1f);
                }

                EditorGUILayout.LabelField(T("Limits", "Limits"), EditorStyles.boldLabel);
                using (new EditorGUI.IndentLevelScope())
                {
                    DrawLimitSettings(settingsProp);
                }

                EditorGUILayout.LabelField(T("Collision", "Collision"), EditorStyles.boldLabel);
                using (new EditorGUI.IndentLevelScope())
                {
                    DrawClampedFloatWithCurve(settingsProp, "radius", "radiusCurve", TT("Radius", "PhysBoneの当たり判定半径です。", "Radius", "PhysBone collision radius."), 0f, 1f);
                    DrawCollisionPermissionSettings(settingsProp);
                }

                EditorGUILayout.LabelField(T("Stretch & Squish", "Stretch & Squish"), EditorStyles.boldLabel);
                using (new EditorGUI.IndentLevelScope())
                {
                    DrawClampedFloatWithCurve(settingsProp, "stretchMotion", "stretchMotionCurve", TT("Stretch Motion", "Stretch & Squishの動き量です。", "Stretch Motion", "Stretch motion amount."), 0f, 1f);
                    DrawClampedFloatWithCurve(settingsProp, "maxStretch", "maxStretchCurve", TT("Max Stretch", "Stretch & Squishの伸び量です。", "Max Stretch", "Stretch amount."), 0f, 1f);
                    DrawClampedFloatWithCurve(settingsProp, "maxSquish", "maxSquishCurve", TT("Max Squish", "Stretch & Squishの縮み量です。", "Max Squish", "Squish amount."), 0f, 1f);
                }

                EditorGUILayout.LabelField(T("Grab & Pose", "Grab & Pose"), EditorStyles.boldLabel);
                using (new EditorGUI.IndentLevelScope())
                {
                    DrawPermissionSettings(
                        settingsProp,
                        "allowGrabbing",
                        "grabAllowSelf",
                        "grabAllowOthers",
                        TT("Allow Grabbing", "Grabを許可します。", "Allow Grabbing", "Allows grabbing."));
                    DrawPermissionSettings(
                        settingsProp,
                        "allowPosing",
                        "poseAllowSelf",
                        "poseAllowOthers",
                        TT("Allow Posing", "Poseを許可します。", "Allow Posing", "Allows posing."));
                    DrawClampedFloat(settingsProp, "grabMovement", TT("Grab Movement", "Grab時の追従量です。", "Grab Movement", "Grab movement amount."), 0f, 1f);
                    EditorGUILayout.PropertyField(
                        settingsProp.FindPropertyRelative("snapToHand"),
                        TT("Snap To Hand", "Grab時に手へスナップします。", "Snap To Hand", "Snaps to the hand while grabbed."));
                }
            }
        }

        private void DrawLimitSettings(SerializedProperty settingsProp)
        {
            var limitTypeProp = settingsProp.FindPropertyRelative("limitType");
            EditorGUILayout.PropertyField(
                limitTypeProp,
                TT("Limit Type", "揺れの制限方式です。Noneでは角度制限を使いません。", "Limit Type", "Motion limit type. None disables angular limits."));

            var limitType = (SkirtRefinePhysBoneLimitType)limitTypeProp.enumValueIndex;
            switch (limitType)
            {
                case SkirtRefinePhysBoneLimitType.Angle:
                case SkirtRefinePhysBoneLimitType.Hinge:
                    DrawClampedFloatWithCurve(
                        settingsProp,
                        "maxAngle",
                        "maxAngleCurve",
                        TT("Max Angle", "角度制限の大きさです。", "Max Angle", "Angular limit amount."),
                        0f,
                        180f);
                    DrawLimitRotation(settingsProp);
                    break;
                case SkirtRefinePhysBoneLimitType.Polar:
                    DrawClampedFloatWithCurve(
                        settingsProp,
                        "maxAngle",
                        "maxAngleCurve",
                        TT("Max Pitch", "Pitch方向の角度制限です。", "Max Pitch", "Pitch angular limit."),
                        0f,
                        180f);
                    DrawClampedFloatWithCurve(
                        settingsProp,
                        "maxYaw",
                        "maxYawCurve",
                        TT("Max Yaw", "Yaw方向の角度制限です。", "Max Yaw", "Yaw angular limit."),
                        0f,
                        90f);
                    DrawLimitRotation(settingsProp);
                    break;
            }
        }

        private void DrawLimitRotation(SerializedProperty settingsProp)
        {
            EditorGUILayout.PropertyField(
                settingsProp.FindPropertyRelative("limitRotation"),
                TT("Rotation", "Limit Rotationです。PitchはXです。", "Rotation", "Limit rotation. Pitch is X."));
        }

        private void DrawCollisionPermissionSettings(SerializedProperty settingsProp)
        {
            var allowCollisionProp = settingsProp.FindPropertyRelative("allowCollision");
            EditorGUILayout.PropertyField(
                allowCollisionProp,
                TT("Allow Collision", "PhysBoneのコライダー判定を有効にします。", "Allow Collision", "Enables PhysBone collider checks."));

            if ((SkirtRefinePhysBonePermission)allowCollisionProp.enumValueIndex != SkirtRefinePhysBonePermission.Other) return;

            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.PropertyField(
                    settingsProp.FindPropertyRelative("collisionContentTypes"),
                    TT("Content Types", "判定対象のDynamics種別です。", "Content Types", "Dynamics content types to collide with."));
                EditorGUILayout.PropertyField(
                    settingsProp.FindPropertyRelative("collisionAllowSelf"),
                    new GUIContent("Allow Self"));
                EditorGUILayout.PropertyField(
                    settingsProp.FindPropertyRelative("collisionAllowOthers"),
                    new GUIContent("Allow Others"));
            }
        }

        private static void DrawPermissionSettings(
            SerializedProperty settingsProp,
            string permissionPropertyName,
            string allowSelfPropertyName,
            string allowOthersPropertyName,
            GUIContent label)
        {
            var permissionProp = settingsProp.FindPropertyRelative(permissionPropertyName);
            EditorGUILayout.PropertyField(permissionProp, label);
            if ((SkirtRefinePhysBonePermission)permissionProp.enumValueIndex != SkirtRefinePhysBonePermission.Other) return;

            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.PropertyField(
                    settingsProp.FindPropertyRelative(allowSelfPropertyName),
                    new GUIContent("Allow Self"));
                EditorGUILayout.PropertyField(
                    settingsProp.FindPropertyRelative(allowOthersPropertyName),
                    new GUIContent("Allow Others"));
            }
        }

        private static void DrawClampedFloat(
            SerializedProperty settingsProp,
            string propertyName,
            GUIContent label,
            float min,
            float max)
        {
            var prop = settingsProp.FindPropertyRelative(propertyName);
            EditorGUILayout.Slider(prop, min, max, label);
            prop.floatValue = Mathf.Clamp(prop.floatValue, min, max);
        }

        private static void DrawClampedFloatWithCurve(
            SerializedProperty settingsProp,
            string propertyName,
            string curvePropertyName,
            GUIContent label,
            float min,
            float max)
        {
            DrawClampedFloat(settingsProp, propertyName, label, min, max);
            DrawCurveWithoutLabel(settingsProp.FindPropertyRelative(curvePropertyName));
        }

        private static void DrawCurveWithoutLabel(SerializedProperty curveProp)
        {
            var curve = curveProp.animationCurveValue ?? AnimationCurve.Constant(0.0f, 1.0f, 1.0f);
            curve = EditorGUILayout.CurveField(new GUIContent(" "), curve, Color.green, new Rect(0.0f, 0.0f, 1.0f, 1.0f));
            ClampCurve01(curve);
            curveProp.animationCurveValue = curve;
        }

        private static void ClampCurve01(AnimationCurve curve)
        {
            if (curve == null) return;

            var keys = curve.keys;
            for (var i = 0; i < keys.Length; i++)
            {
                keys[i].time = Mathf.Clamp01(keys[i].time);
                keys[i].value = Mathf.Clamp01(keys[i].value);
            }

            curve.keys = keys;
        }

        private static void ApplyOnePiecePhysBonePreset(SerializedProperty settingsProp, OnePiecePreset preset)
        {
            if (preset == OnePiecePreset.ShortSkirtLight)
            {
                ApplyShortLightPhysBonePreset(
                    settingsProp,
                    YMVRoidSkirtRefine.OnePieceShortSkirtRadiusDefault,
                    limitType: SkirtRefinePhysBoneLimitType.Polar,
                    maxYaw: 30.0f);
            }
            else if (preset == OnePiecePreset.ShortSkirtHeavy)
            {
                ApplyShortHeavyPhysBonePreset(
                    settingsProp,
                    YMVRoidSkirtRefine.OnePieceShortSkirtRadiusDefault,
                    limitType: SkirtRefinePhysBoneLimitType.Polar,
                    maxYaw: 30.0f);
            }
            else if (preset == OnePiecePreset.SlimLongSkirtLight)
            {
                ApplySlimLongSkirtLightPhysBonePreset(settingsProp);
            }
            else if (preset == OnePiecePreset.SlimLongSkirtHeavy)
            {
                ApplySlimLongSkirtHeavyPhysBonePreset(settingsProp);
            }
            else if (preset == OnePiecePreset.LongSkirtLight)
            {
                ApplyLongSkirtLightPhysBonePreset(settingsProp);
            }
            else if (preset == OnePiecePreset.LongSkirtHeavy)
            {
                ApplyLongSkirtHeavyPhysBonePreset(settingsProp);
            }
            else
            {
                ApplyInitialPhysBonePreset(settingsProp);
            }
        }

        private static void ApplyLongCoatPhysBonePreset(SerializedProperty settingsProp, LongCoatPreset preset)
        {
            if (preset == LongCoatPreset.ShortSkirtLight)
            {
                ApplyShortLightPhysBonePreset(settingsProp);
            }
            else if (preset == LongCoatPreset.LongSkirtLight)
            {
                ApplyLongCoatLongSkirtLightPhysBonePreset(settingsProp);
            }
            else if (preset == LongCoatPreset.ShortSkirtHeavy)
            {
                ApplyShortHeavyPhysBonePreset(settingsProp);
            }
            else if (preset == LongCoatPreset.LongSkirtHeavy)
            {
                ApplyLongCoatLongSkirtHeavyPhysBonePreset(settingsProp);
            }
            else if (preset == LongCoatPreset.OpenFront)
            {
                ApplyOpenFrontPhysBonePreset(settingsProp, 0.08f);
            }
            else
            {
                ApplyInitialPhysBonePreset(settingsProp);
            }
        }

        private static void ApplyShortLightPhysBonePreset(
            SerializedProperty settingsProp,
            float radius = 0.05f,
            AnimationCurve radiusCurve = null,
            SkirtRefinePhysBoneLimitType limitType = SkirtRefinePhysBoneLimitType.Hinge,
            float maxYaw = 0.0f)
        {
            ApplyPhysBoneValues(settingsProp, 0.1f, 0.6f, 0.0f, 0.0f, 0.8f, 0.7f, limitType, 45.0f, -45.0f, SkirtRefinePhysBonePermission.False, SkirtRefinePhysBonePermission.Other, 0.0f, maxYaw, radius, radiusCurve);
        }

        private static void ApplyShortHeavyPhysBonePreset(
            SerializedProperty settingsProp,
            float radius = 0.05f,
            AnimationCurve radiusCurve = null,
            SkirtRefinePhysBoneLimitType limitType = SkirtRefinePhysBoneLimitType.Hinge,
            float maxYaw = 0.0f)
        {
            ApplyPhysBoneValues(settingsProp, 0.18f, 0.45f, 0.25f, 0.35f, 0.9f, 0.7f, limitType, 45.0f, -45.0f, SkirtRefinePhysBonePermission.False, SkirtRefinePhysBonePermission.Other, 0.0f, maxYaw, radius, radiusCurve);
        }

        private static void ApplySlimLongSkirtLightPhysBonePreset(SerializedProperty settingsProp)
        {
            ApplyShortLightPhysBonePreset(settingsProp, 0.1f, CreateConvexRadiusCurve());
        }

        private static void ApplySlimLongSkirtHeavyPhysBonePreset(SerializedProperty settingsProp)
        {
            ApplyShortHeavyPhysBonePreset(settingsProp, 0.1f, CreateConvexRadiusCurve());
            settingsProp.FindPropertyRelative("gravity").floatValue = 0.0f;
            settingsProp.FindPropertyRelative("gravityFalloff").floatValue = 0.0f;
        }

        private static void ApplyLongSkirtLightPhysBonePreset(SerializedProperty settingsProp)
        {
            ApplyPhysBoneValues(settingsProp, 0.15f, 0.6f, 0.0f, 0.0f, 0.8f, 0.7f, SkirtRefinePhysBoneLimitType.Polar, 50.0f, -30.0f, SkirtRefinePhysBonePermission.False, SkirtRefinePhysBonePermission.Other, 0.0f, 10.0f);
        }

        private static void ApplyLongSkirtHeavyPhysBonePreset(SerializedProperty settingsProp)
        {
            ApplyPhysBoneValues(settingsProp, 0.2f, 0.2f, 0.25f, 0.8f, 0.9f, 0.7f, SkirtRefinePhysBoneLimitType.Polar, 50.0f, -30.0f, SkirtRefinePhysBonePermission.False, SkirtRefinePhysBonePermission.Other, 0.0f, 10.0f);
        }

        private static void ApplyOpenFrontPhysBonePreset(SerializedProperty settingsProp, float radius = 0.05f)
        {
            ApplyPhysBoneValues(settingsProp, 0.18f, 0.45f, 0.25f, 0.35f, 0.9f, 0.7f, SkirtRefinePhysBoneLimitType.Polar, 50.0f, -45.0f, SkirtRefinePhysBonePermission.False, SkirtRefinePhysBonePermission.Other, 0.0f, 30.0f, radius, CreateConvexRadiusCurve(), AnimationCurve.Linear(0.0f, 0.0f, 1.0f, 1.0f));
        }

        private static void ApplyLongCoatLongSkirtLightPhysBonePreset(SerializedProperty settingsProp)
        {
            ApplyShortLightPhysBonePreset(settingsProp, 0.05f, AnimationCurve.Constant(0.0f, 1.0f, 1.0f));
        }

        private static void ApplyLongCoatLongSkirtHeavyPhysBonePreset(SerializedProperty settingsProp)
        {
            ApplyShortHeavyPhysBonePreset(settingsProp, 0.05f, AnimationCurve.Constant(0.0f, 1.0f, 1.0f));
        }

        private static void ApplyInitialPhysBonePreset(SerializedProperty settingsProp)
        {
            ApplyPhysBoneValues(settingsProp, 0.2f, 0.2f, 0.0f, 0.0f, 0.0f, 1.0f, SkirtRefinePhysBoneLimitType.None, 45.0f, 0.0f, SkirtRefinePhysBonePermission.True, SkirtRefinePhysBonePermission.False, 0.0f);
        }

        private static void ApplyPhysBoneValues(
            SerializedProperty settingsProp,
            float pull,
            float spring,
            float gravity,
            float gravityFalloff,
            float immobile,
            float immobileTipMultiplier,
            SkirtRefinePhysBoneLimitType limitType,
            float maxAngle,
            float rotationPitch,
            SkirtRefinePhysBonePermission allowCollision,
            SkirtRefinePhysBonePermission allowGrabbing,
            float stretchAndSquish,
            float maxYaw = 0.0f,
            float radius = 0.05f,
            AnimationCurve radiusCurve = null,
            AnimationCurve maxYawCurve = null)
        {
            settingsProp.FindPropertyRelative("version").enumValueIndex = (int)SkirtRefinePhysBoneVersion.Version1_1;
            settingsProp.FindPropertyRelative("endpointPosition").vector3Value = Vector3.zero;
            settingsProp.FindPropertyRelative("ignoreOtherPhysBones").boolValue = true;
            settingsProp.FindPropertyRelative("multiChildType").enumValueIndex = (int)SkirtRefinePhysBoneMultiChildType.Ignore;
            settingsProp.FindPropertyRelative("pull").floatValue = pull;
            settingsProp.FindPropertyRelative("pullCurve").animationCurveValue = AnimationCurve.Constant(0.0f, 1.0f, 1.0f);
            settingsProp.FindPropertyRelative("spring").floatValue = spring;
            settingsProp.FindPropertyRelative("springCurve").animationCurveValue = AnimationCurve.Constant(0.0f, 1.0f, 1.0f);
            settingsProp.FindPropertyRelative("gravity").floatValue = gravity;
            settingsProp.FindPropertyRelative("gravityCurve").animationCurveValue = AnimationCurve.Constant(0.0f, 1.0f, 1.0f);
            settingsProp.FindPropertyRelative("gravityFalloff").floatValue = gravityFalloff;
            settingsProp.FindPropertyRelative("gravityFalloffCurve").animationCurveValue = AnimationCurve.Constant(0.0f, 1.0f, 1.0f);
            settingsProp.FindPropertyRelative("immobileType").enumValueIndex = (int)SkirtRefinePhysBoneImmobileType.World;
            settingsProp.FindPropertyRelative("immobile").floatValue = immobile;
            settingsProp.FindPropertyRelative("immobileTipMultiplier").floatValue = immobileTipMultiplier;
            settingsProp.FindPropertyRelative("immobileCurve").animationCurveValue = AnimationCurve.Linear(0.0f, 1.0f, 1.0f, immobileTipMultiplier);
            settingsProp.FindPropertyRelative("radius").floatValue = radius;
            settingsProp.FindPropertyRelative("radiusCurve").animationCurveValue = radiusCurve ?? AnimationCurve.Linear(0.0f, 0.0f, 1.0f, 1.0f);
            settingsProp.FindPropertyRelative("limitType").enumValueIndex = (int)limitType;
            settingsProp.FindPropertyRelative("maxAngle").floatValue = maxAngle;
            settingsProp.FindPropertyRelative("maxAngleCurve").animationCurveValue = AnimationCurve.Constant(0.0f, 1.0f, 1.0f);
            settingsProp.FindPropertyRelative("maxYaw").floatValue = maxYaw;
            settingsProp.FindPropertyRelative("maxYawCurve").animationCurveValue = maxYawCurve ?? AnimationCurve.Constant(0.0f, 1.0f, 1.0f);
            settingsProp.FindPropertyRelative("limitRotation").vector3Value = new Vector3(rotationPitch, 0.0f, 0.0f);
            settingsProp.FindPropertyRelative("allowCollision").enumValueIndex = (int)allowCollision;
            settingsProp.FindPropertyRelative("collisionContentTypes").intValue = (int)DynamicsUsageFlags.Everything;
            settingsProp.FindPropertyRelative("collisionAllowSelf").boolValue = true;
            settingsProp.FindPropertyRelative("collisionAllowOthers").boolValue = true;
            settingsProp.FindPropertyRelative("allowGrabbing").enumValueIndex = (int)allowGrabbing;
            settingsProp.FindPropertyRelative("allowPosing").enumValueIndex = (int)SkirtRefinePhysBonePermission.False;
            settingsProp.FindPropertyRelative("grabAllowSelf").boolValue = allowGrabbing == SkirtRefinePhysBonePermission.Other;
            settingsProp.FindPropertyRelative("grabAllowOthers").boolValue = false;
            settingsProp.FindPropertyRelative("poseAllowSelf").boolValue = false;
            settingsProp.FindPropertyRelative("poseAllowOthers").boolValue = false;
            settingsProp.FindPropertyRelative("snapToHand").boolValue = false;
            settingsProp.FindPropertyRelative("grabMovement").floatValue = 0.0f;
            settingsProp.FindPropertyRelative("maxStretch").floatValue = stretchAndSquish;
            settingsProp.FindPropertyRelative("maxStretchCurve").animationCurveValue = AnimationCurve.Constant(0.0f, 1.0f, 1.0f);
            settingsProp.FindPropertyRelative("maxSquish").floatValue = stretchAndSquish;
            settingsProp.FindPropertyRelative("maxSquishCurve").animationCurveValue = AnimationCurve.Constant(0.0f, 1.0f, 1.0f);
            settingsProp.FindPropertyRelative("stretchMotion").floatValue = stretchAndSquish;
            settingsProp.FindPropertyRelative("stretchMotionCurve").animationCurveValue = AnimationCurve.Constant(0.0f, 1.0f, 1.0f);
            settingsProp.FindPropertyRelative("isAnimated").boolValue = false;
            settingsProp.FindPropertyRelative("resetWhenDisabled").boolValue = true;
            settingsProp.FindPropertyRelative("parameter").stringValue = string.Empty;
            settingsProp.FindPropertyRelative("showGizmos").boolValue = true;
            settingsProp.FindPropertyRelative("boneOpacity").floatValue = 0.2f;
            settingsProp.FindPropertyRelative("limitOpacity").floatValue = 0.2f;
        }

        private static AnimationCurve CreateConvexRadiusCurve()
        {
            return new AnimationCurve(
                new Keyframe(0.0f, 0.0f, 0.0f, 0.0f),
                new Keyframe(0.5f, 0.35f, 1.0f, 1.0f),
                new Keyframe(1.0f, 1.0f, 2.0f, 2.0f));
        }

        private static bool IsShortOnePiecePreset(OnePiecePreset preset)
        {
            return preset == OnePiecePreset.ShortSkirtLight
                || preset == OnePiecePreset.ShortSkirtHeavy;
        }

        private static bool IsSlimOnePiecePreset(OnePiecePreset preset)
        {
            return preset == OnePiecePreset.SlimLongSkirtLight
                || preset == OnePiecePreset.SlimLongSkirtHeavy;
        }

        private static bool UsesOnePieceSplitRoots(OnePiecePreset preset)
        {
            return preset == OnePiecePreset.LongSkirtLight
                || preset == OnePiecePreset.LongSkirtHeavy;
        }

        private static bool IsLongCoatLongSkirtPreset(LongCoatPreset preset)
        {
            return preset == LongCoatPreset.LongSkirtLight
                || preset == LongCoatPreset.LongSkirtHeavy;
        }

        private static bool IsShortLongCoatPreset(LongCoatPreset preset)
        {
            return preset == LongCoatPreset.ShortSkirtLight
                || preset == LongCoatPreset.ShortSkirtHeavy;
        }

        private static bool UsesOnePieceUpperLegColliders(OnePiecePreset preset)
        {
            return preset == OnePiecePreset.ShortSkirtLight
                || preset == OnePiecePreset.ShortSkirtHeavy
                || preset == OnePiecePreset.SlimLongSkirtLight
                || preset == OnePiecePreset.SlimLongSkirtHeavy
                || preset == OnePiecePreset.LongSkirtLight
                || preset == OnePiecePreset.LongSkirtHeavy;
        }

        private static bool UsesOnePieceLowerLegColliders(OnePiecePreset preset)
        {
            return preset == OnePiecePreset.SlimLongSkirtLight
                || preset == OnePiecePreset.SlimLongSkirtHeavy
                || preset == OnePiecePreset.LongSkirtLight
                || preset == OnePiecePreset.LongSkirtHeavy;
        }

        private static bool UsesOnePieceFloorCollider(OnePiecePreset preset)
        {
            return preset == OnePiecePreset.SlimLongSkirtLight
                || preset == OnePiecePreset.SlimLongSkirtHeavy
                || preset == OnePiecePreset.LongSkirtLight
                || preset == OnePiecePreset.LongSkirtHeavy;
        }

        private static bool UsesLongCoatUpperLegColliders(LongCoatPreset preset)
        {
            return preset == LongCoatPreset.ShortSkirtLight
                || preset == LongCoatPreset.ShortSkirtHeavy
                || preset == LongCoatPreset.OpenFront;
        }

        private static bool UsesLongCoatLowerLegColliders(LongCoatPreset preset)
        {
            return preset == LongCoatPreset.LongSkirtLight
                || preset == LongCoatPreset.LongSkirtHeavy
                || preset == LongCoatPreset.OpenFront;
        }

        private static bool UsesLongCoatFloorCollider(LongCoatPreset preset)
        {
            return preset == LongCoatPreset.OpenFront;
        }

        private void ApplyRotationConstraintWeightDefaults(SerializedProperty onePiecePresetProperty)
        {
            var onePiecePreset = onePiecePresetProperty != null
                ? (OnePiecePreset)onePiecePresetProperty.enumValueIndex
                : OnePiecePreset.ShortSkirtLight;
            ApplyRotationConstraintWeightDefaults(onePiecePreset);
        }

        private void ApplyRotationConstraintWeightDefaults(OnePiecePreset onePiecePreset)
        {
            onePieceFrontRootRotationConstraintWeightProp.floatValue = GetOnePieceFrontRootRotationConstraintWeightDefault(onePiecePreset);
            longCoatFrontRootRotationConstraintWeightProp.floatValue = YMVRoidSkirtRefine.LongCoatFrontRootRotationConstraintWeightDefault;
            longCoatFrontUpperRotationConstraintWeightProp.floatValue = YMVRoidSkirtRefine.LongCoatFrontUpperRotationConstraintWeightDefault;
            longCoatSideUpperRotationConstraintWeightProp.floatValue = YMVRoidSkirtRefine.LongCoatSideUpperRotationConstraintWeightDefault;
            longCoatBackUpperRotationConstraintWeightProp.floatValue = YMVRoidSkirtRefine.LongCoatBackUpperRotationConstraintWeightDefault;
        }

        private static float GetOnePieceFrontRootRotationConstraintWeightDefault(OnePiecePreset preset)
        {
            return IsSlimOnePiecePreset(preset)
                ? YMVRoidSkirtRefine.OnePieceSlimFrontRootRotationConstraintWeightDefault
                : YMVRoidSkirtRefine.OnePieceFrontRootRotationConstraintWeightDefault;
        }

        private void DrawOnePieceRotationConstraintSettings()
        {
            EditorGUILayout.LabelField(T("Rotation Constraint", "Rotation Constraint"), EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                DrawToggleWithInlineWeights(
                    onePieceUseFrontRootRotationConstraintsProp,
                    TT(
                        "正面の付け根に使用",
                        "ONの場合、Frontの1段目をUpperLegにRotation Constraintで連動させ、Frontの2段目以降は房ごとのPhysBoneで揺らします。Frontは統合Root、または左右RootのPhysBoneから除外されます。",
                        "Use on Front Roots",
                        "When enabled, front first-stage bones follow UpperLeg with Rotation Constraint, while front bones from the second stage use per-chain PhysBones. Front chains are excluded from the unified or split root PhysBones."),
                    new[] { ("F", onePieceFrontRootRotationConstraintWeightProp) });
                using (new EditorGUI.DisabledScope(!onePieceUseFrontRootRotationConstraintsProp.boolValue))
                {
                    EditorGUILayout.PropertyField(
                        onePieceMoveFrontRootsTowardUpperLegProp,
                        TT(
                            "FrontをUpperLegへ寄せる量",
                            "高さ補正後のY位置を維持したまま、Frontの1段目をUpperLegへ寄せる強さです。X方向は設定値どおり、Z方向は設定値の4分の1だけ移動します。1でX位置が一致します。",
                            "Move Roots Toward UpperLeg",
                            "Moves front first-stage roots toward UpperLeg while preserving their adjusted height. X uses the configured amount and Z uses one quarter of it. At 1, X matches the UpperLeg position."));
                }
            }
        }

        private void DrawLongCoatRotationConstraintSettings()
        {
            EditorGUILayout.LabelField(T("Rotation Constraint", "Rotation Constraint"), EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUI.BeginChangeCheck();
                DrawToggleWithInlineWeights(
                    longCoatUseFrontRootRotationConstraintsProp,
                    TT(
                        "正面の付け根に使用",
                        "ONの場合、Frontの1段目をUpperLegにRotation Constraintで連動させ、Frontの2段目以降は房ごとのPhysBoneで揺らします。統合RootのPhysBoneからFrontは除外されます。",
                        "Use on Front Roots",
                        "When enabled, front first-stage bones follow UpperLeg with Rotation Constraint, while front bones from the second stage use per-chain PhysBones. Front chains are ignored by the unified root PhysBone."),
                    new[] { ("F", longCoatFrontRootRotationConstraintWeightProp) });
                if (EditorGUI.EndChangeCheck() && longCoatUseFrontRootRotationConstraintsProp.boolValue)
                {
                    longCoatUseRotationConstraintsProp.boolValue = false;
                }

                EditorGUI.BeginChangeCheck();
                DrawToggleWithInlineWeights(
                    longCoatUseRotationConstraintsProp,
                    TT(
                        "上3段のボーンに使用",
                        "ONの場合、追加された上3段のうち1段目をUpperLeg、3段目をLowerLegにRotation Constraintで連動させ、下3段を房ごとのPhysBoneで揺らします。",
                        "Use on Upper 3 Bones",
                        "When enabled, the first generated upper-stage bone follows UpperLeg and the third follows LowerLeg via Rotation Constraint; the lower three bones use per-chain PhysBones."),
                    new[]
                    {
                        ("F", longCoatFrontUpperRotationConstraintWeightProp),
                        ("S", longCoatSideUpperRotationConstraintWeightProp),
                        ("B", longCoatBackUpperRotationConstraintWeightProp)
                    });
                if (EditorGUI.EndChangeCheck() && longCoatUseRotationConstraintsProp.boolValue)
                {
                    longCoatUseFrontRootRotationConstraintsProp.boolValue = false;
                }

                var canMoveConstrainedRoots = longCoatUseFrontRootRotationConstraintsProp.boolValue
                    || longCoatUseRotationConstraintsProp.boolValue;
                using (new EditorGUI.DisabledScope(!canMoveConstrainedRoots))
                {
                    EditorGUILayout.PropertyField(
                        longCoatMoveConstrainedRootsTowardUpperLegProp,
                        TT(
                            "FrontをUpperLegへ寄せる量",
                            "Frontの付け根側ボーンをUpperLeg寄りへ移動する強さです。0で移動なし、1で従来と同じ移動量になります。",
                            "Move Roots Toward UpperLeg",
                            "Controls how strongly front root-side bones move toward UpperLeg. 0 disables movement, 1 matches the previous amount."));
                }

                var canAimFrontLimits = longCoatUseFrontRootRotationConstraintsProp.boolValue
                    || longCoatUseRotationConstraintsProp.boolValue;
                using (new EditorGUI.DisabledScope(!canAimFrontLimits))
                {
                    EditorGUILayout.PropertyField(
                        longCoatAimFrontLimitsForwardProp,
                        TT(
                            "FrontのLimitsを正面に向ける",
                            "Frontに個別追加されるPhysBoneのLimitsだけを正面寄りに向けます。統合RootのPhysBoneには適用されません。",
                            "Aim Front Limits Forward",
                            "Aims only the per-front-chain PhysBone limits forward. This does not apply to unified-root PhysBones."));
                }
            }
        }

        private static void DrawToggleWithInlineWeights(
            SerializedProperty toggleProp,
            GUIContent label,
            IReadOnlyList<(string Label, SerializedProperty Property)> weights)
        {
            const float fieldGap = 4.0f;
            const float weightLabelWidth = 12.0f;
            const float weightLabelGap = 2.0f;

            var rect = EditorGUILayout.GetControlRect();
            EditorGUI.PropertyField(rect, toggleProp, label);

            if (weights == null) return;

            var previousIndentLevel = EditorGUI.indentLevel;
            EditorGUI.indentLevel++;
            rect = EditorGUILayout.GetControlRect();
            var valueRect = EditorGUI.PrefixLabel(rect, new GUIContent("Weight"));
            var itemWidth = Mathf.Max(1.0f, (valueRect.width - fieldGap * (weights.Count - 1)) / weights.Count);
            var fieldWidth = Mathf.Max(1.0f, itemWidth - weightLabelWidth - weightLabelGap);
            EditorGUI.indentLevel = 0;
            using (new EditorGUI.DisabledScope(!toggleProp.boolValue))
            {
                for (var i = 0; i < weights.Count; i++)
                {
                    var weight = weights[i];
                    var itemRect = new Rect(valueRect.x + i * (itemWidth + fieldGap), valueRect.y, itemWidth, valueRect.height);
                    var labelRect = new Rect(itemRect.x, itemRect.y, weightLabelWidth, itemRect.height);
                    var fieldRect = new Rect(itemRect.x + weightLabelWidth + weightLabelGap, itemRect.y, fieldWidth, itemRect.height);
                    GUI.Label(labelRect, weight.Label, EditorStyles.label);
                    weight.Property.floatValue = Mathf.Clamp01(EditorGUI.FloatField(fieldRect, GUIContent.none, weight.Property.floatValue));
                }
            }
            EditorGUI.indentLevel = previousIndentLevel;
        }

        private void DrawAdvancedSection(bool isPreviewing)
        {
            EditorGUI.BeginChangeCheck();
            advancedFoldout = EditorGUILayout.Foldout(advancedFoldout, T("Advanced", "Advanced"), true);
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetBool(PrefKeyAdvancedFoldout, advancedFoldout);
            }

            if (!advancedFoldout) return;

            using (new EditorGUI.IndentLevelScope())
            using (new EditorGUI.DisabledScope(isPreviewing))
            {
                DrawConstraintModePopup();
                EditorGUILayout.PropertyField(
                    verboseLogProp,
                    TT(
                        "Verbose Log",
                        "ビルド時の検出ログを詳しく出力します。",
                        "Verbose Log",
                        "Outputs detailed detection logs during the build."));
            }
        }

        private void DrawConstraintModePopup()
        {
            var options = language == Language.Japanese ? ConstraintModeJa : ConstraintModeEn;
            var current = constraintModeProp.enumValueIndex;

            EditorGUI.BeginChangeCheck();
            var next = EditorGUILayout.Popup(
                TT(
                    "Constraint Mode",
                    "VRChat ConstraintsとUnity Constraintsを選択します。Unity ConstraintsはVRChat以外用の互換オプションです。",
                    "Constraint Mode",
                    "Choose between VRChat Constraints and Unity Constraints. Unity Constraints is intended for non-VRChat compatibility workflows."),
                current,
                options);
            if (EditorGUI.EndChangeCheck())
            {
                constraintModeProp.enumValueIndex = next;
            }
        }

        private static bool HasMissingBone(SerializedProperty bonesProp)
        {
            return bonesProp.FindPropertyRelative("frontLeft").objectReferenceValue == null
                || bonesProp.FindPropertyRelative("frontRight").objectReferenceValue == null
                || bonesProp.FindPropertyRelative("sideLeft").objectReferenceValue == null
                || bonesProp.FindPropertyRelative("sideRight").objectReferenceValue == null
                || bonesProp.FindPropertyRelative("backLeft").objectReferenceValue == null
                || bonesProp.FindPropertyRelative("backRight").objectReferenceValue == null;
        }

        private static void AutoDetectBonesAndAutoEnableIfNeeded(YMVRoidSkirtRefine component)
        {
            if (component == null) return;

            var avatarRoot = PreviewCoordinator.FindAvatarRoot(component.gameObject);
            var animator = avatarRoot != null
                ? avatarRoot.GetComponentInChildren<Animator>(true)
                : component.GetComponentInParent<Animator>(true);

            if (animator == null) return;

            var changed = false;
            var onePieceDetected = AutoDetectOnePieceBones(component.onePieceBones, animator);
            var longCoatDetected = AutoDetectLongCoatBones(component.longCoatBones, animator);
            changed |= onePieceDetected;
            changed |= longCoatDetected;
            changed |= AutoEnableRefinesIfNewOrCopied(component, onePieceDetected);

            if (changed)
            {
                EditorUtility.SetDirty(component);
            }
        }

        private static bool AutoEnableRefinesIfNewOrCopied(
            YMVRoidSkirtRefine component,
            bool onePieceDetected)
        {
            if (component == null) return false;

            var objectId = GlobalObjectId.GetGlobalObjectIdSlow(component).ToString();
            if (string.IsNullOrEmpty(objectId) || component.autoEnableRefinesObjectId == objectId)
            {
                return false;
            }

            if (onePieceDetected && HasAllBones(component.onePieceBones) && !component.enableOnePieceRefine)
            {
                component.enableOnePieceRefine = true;
                ApplyAutoDetectedOnePiecePreset(component);
            }

            component.enableLongCoatRefine = false;

            component.autoEnableRefinesObjectId = objectId;
            return true;
        }

        private static void ApplyAutoDetectedOnePiecePreset(YMVRoidSkirtRefine component)
        {
            if (component == null) return;

            var serialized = new SerializedObject(component);
            const OnePiecePreset preset = OnePiecePreset.ShortSkirtLight;
            serialized.FindProperty("onePiecePreset").enumValueIndex = (int)preset;
            ApplyOnePiecePhysBonePreset(serialized.FindProperty("onePiecePhysBone"), preset);
            serialized.FindProperty("onePieceMatchLongCoat").boolValue = preset == OnePiecePreset.MatchLongCoat;
            serialized.FindProperty("enableOnePieceBoneExtension").boolValue = !IsShortOnePiecePreset(preset);
            serialized.FindProperty("onePieceEnableTwoHandedGrabbing").boolValue = UsesOnePieceSplitRoots(preset);
            serialized.FindProperty("onePieceUseUpperLegColliders").boolValue = UsesOnePieceUpperLegColliders(preset);
            serialized.FindProperty("onePieceUseLowerLegColliders").boolValue = UsesOnePieceLowerLegColliders(preset);
            serialized.FindProperty("onePieceUseFloorCollider").boolValue = UsesOnePieceFloorCollider(preset);
            serialized.FindProperty("onePieceUseFrontRootRotationConstraints").boolValue = preset != OnePiecePreset.MatchLongCoat;
            ApplySerializedRotationConstraintWeightDefaults(serialized, preset);
            serialized.FindProperty("onePieceMoveFrontRootsTowardUpperLeg").floatValue = YMVRoidSkirtRefine.OnePieceMoveFrontRootsTowardUpperLegDefault;
            serialized.FindProperty("onePieceRootHeightOffsetMultiplier").floatValue = 0.35f;
            serialized.FindProperty("onePieceSpineWeightReduction").floatValue = 0.7f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplySerializedRotationConstraintWeightDefaults(SerializedObject serialized, OnePiecePreset onePiecePreset)
        {
            serialized.FindProperty("onePieceFrontRootRotationConstraintWeight").floatValue = GetOnePieceFrontRootRotationConstraintWeightDefault(onePiecePreset);
            serialized.FindProperty("longCoatFrontRootRotationConstraintWeight").floatValue = YMVRoidSkirtRefine.LongCoatFrontRootRotationConstraintWeightDefault;
            serialized.FindProperty("longCoatFrontUpperRotationConstraintWeight").floatValue = YMVRoidSkirtRefine.LongCoatFrontUpperRotationConstraintWeightDefault;
            serialized.FindProperty("longCoatSideUpperRotationConstraintWeight").floatValue = YMVRoidSkirtRefine.LongCoatSideUpperRotationConstraintWeightDefault;
            serialized.FindProperty("longCoatBackUpperRotationConstraintWeight").floatValue = YMVRoidSkirtRefine.LongCoatBackUpperRotationConstraintWeightDefault;
        }

        private static bool HasAllBones(SkirtRefineBoneTargets bones)
        {
            return bones != null
                && bones.frontLeft != null
                && bones.frontRight != null
                && bones.sideLeft != null
                && bones.sideRight != null
                && bones.backLeft != null
                && bones.backRight != null;
        }

        private static bool AutoDetectOnePieceBones(SkirtRefineBoneTargets bones, Animator animator)
        {
            if (bones == null || animator == null) return false;

            var changed = false;
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var leftUpperLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            var rightUpperLeg = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);

            changed |= AssignIfNull(bones, BoneTargetKind.FrontLeft, FindDescendantByPartialName(leftUpperLeg, "L_SkirtFront"));
            changed |= AssignIfNull(bones, BoneTargetKind.FrontRight, FindDescendantByPartialName(rightUpperLeg, "R_SkirtFront"));
            changed |= AssignIfNull(bones, BoneTargetKind.SideLeft, FindDescendantByPartialName(hips, "L_SkirtSide"));
            changed |= AssignIfNull(bones, BoneTargetKind.SideRight, FindDescendantByPartialName(hips, "R_SkirtSide"));
            changed |= AssignIfNull(bones, BoneTargetKind.BackLeft, FindDescendantByPartialName(leftUpperLeg, "L_SkirtBack"));
            changed |= AssignIfNull(bones, BoneTargetKind.BackRight, FindDescendantByPartialName(rightUpperLeg, "R_SkirtBack"));
            return changed;
        }

        private static bool AutoDetectLongCoatBones(SkirtRefineBoneTargets bones, Animator animator)
        {
            if (bones == null || animator == null) return false;

            var changed = false;
            var leftLowerLeg = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            var rightLowerLeg = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);

            changed |= AssignIfNull(bones, BoneTargetKind.FrontLeft, FindDescendantByPartialName(leftLowerLeg, "L_CoatSkirtFront"));
            changed |= AssignIfNull(bones, BoneTargetKind.FrontRight, FindDescendantByPartialName(rightLowerLeg, "R_CoatSkirtFront"));
            changed |= AssignIfNull(bones, BoneTargetKind.SideLeft, FindDescendantByPartialName(leftLowerLeg, "L_CoatSkirtSide"));
            changed |= AssignIfNull(bones, BoneTargetKind.SideRight, FindDescendantByPartialName(rightLowerLeg, "R_CoatSkirtSide"));
            changed |= AssignIfNull(bones, BoneTargetKind.BackLeft, FindDescendantByPartialName(leftLowerLeg, "L_CoatSkirtBack"));
            changed |= AssignIfNull(bones, BoneTargetKind.BackRight, FindDescendantByPartialName(rightLowerLeg, "R_CoatSkirtBack"));
            return changed;
        }

        private static Transform FindDescendantByPartialName(Transform root, string partialName)
        {
            if (root == null || string.IsNullOrEmpty(partialName)) return null;

            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (transform == null || string.IsNullOrEmpty(transform.name)) continue;
                if (transform.name.IndexOf(partialName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return transform;
                }
            }

            return null;
        }

        private static bool AssignIfNull(SkirtRefineBoneTargets bones, BoneTargetKind kind, Transform value)
        {
            if (bones == null || value == null) return false;

            switch (kind)
            {
                case BoneTargetKind.FrontLeft:
                    if (bones.frontLeft != null) return false;
                    bones.frontLeft = value;
                    return true;
                case BoneTargetKind.FrontRight:
                    if (bones.frontRight != null) return false;
                    bones.frontRight = value;
                    return true;
                case BoneTargetKind.SideLeft:
                    if (bones.sideLeft != null) return false;
                    bones.sideLeft = value;
                    return true;
                case BoneTargetKind.SideRight:
                    if (bones.sideRight != null) return false;
                    bones.sideRight = value;
                    return true;
                case BoneTargetKind.BackLeft:
                    if (bones.backLeft != null) return false;
                    bones.backLeft = value;
                    return true;
                case BoneTargetKind.BackRight:
                    if (bones.backRight != null) return false;
                    bones.backRight = value;
                    return true;
                default:
                    return false;
            }
        }

        private string T(string ja, string en)
        {
            return language == Language.Japanese ? ja : en;
        }

        private GUIContent TT(string ja, string jaTooltip, string en, string enTooltip)
        {
            return language == Language.Japanese
                ? new GUIContent(ja, jaTooltip)
                : new GUIContent(en, enTooltip);
        }
    }
}
