using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using UnityEditor;
using UnityEngine;
using YoridoriModifiers.Core.Editor;

namespace YoridoriModifiers.MToonToLilToon
{
    internal static class MToonToLilToonProcessor
    {
        private const string ToolName = "YM MToon to lilToon";

        internal static void ApplyBakeRenderQueues(Material[] sources, Material[] materials)
        {
            var ranks = BuildTransparentRanks(sources);
            foreach (var index in ranks.Keys.ToArray())
                if (sources[index] == materials[index]) ranks.Remove(index);
            ReindexTransparentQueues(materials, Enumerable.Range(0, sources.Length).ToArray(), ranks, null);
        }

        internal static Material BakeMaterial(Material source, MToonToLilToonComponent settings)
        {
            var shader = settings.lilToonShader != null ? settings.lilToonShader : Shader.Find("lilToon");
            if (shader == null) throw new System.InvalidOperationException("lilToon shader was not found.");
            var report = new ConversionReport();
            Material converted = null;
            try
            {
                if (!MToonToLilToonMapper.TryConvert(source, shader, settings.globalOverrides, settings.useToonStandardFallback, out converted, report))
                    throw new System.InvalidOperationException("YM material conversion failed: " + source.name);
                ApplyMToon10ShadingShiftStrengthMask(source, converted, report);
                if (source == settings.faceShadowFaceMaterial)
                {
                    if (settings.enableFaceShadowTuning)
                        ApplyFaceShadowMaskSettings(converted, settings.faceShadowSdfTexture, settings.faceShadowMaskType, settings.shadowStrengthMaskLod);
                    ApplyFaceGlobalExclusionSettings(converted, settings.disableShadowReceiveForFace,
                        settings.disableRimShadeForFace, settings.disableBacklightStrengthForFace);
                }
                if (settings.useToonStandardFallback) ApplyToonStandardFallbackRampToMaterials(new[] { converted });
                ApplyBacklightExclusionToMouthMaterials(new[] { converted });
                return converted;
            }
            catch
            {
                if (converted != null) Object.DestroyImmediate(converted);
                throw;
            }
        }

        internal enum ConversionRoute
        {
            Preview,
            Build,
        }

        private static GameObject ResolveProcessingRoot(MToonToLilToonComponent component)
        {
            if (component == null) return null;

            var avatarRoot = PreviewCoordinator.FindAvatarRoot(component.gameObject);
            return avatarRoot != null ? avatarRoot : component.gameObject;
        }

        internal static void ApplyGlobalOverridesToConvertedMaterials(
            MToonToLilToonComponent component,
            LilToonGlobalOverrides overrides,
            bool disableShadowReceiveForFace = false,
            bool disableRimShadeForFace = false,
            bool disableBacklightStrengthForFace = false)
        {
            if (component == null || overrides == null) return;

            var materials = ResolveProcessingRoot(component).GetComponentsInChildren<Renderer>(true)
                .SelectMany(renderer => renderer != null ? renderer.sharedMaterials : System.Array.Empty<Material>())
                .Where(material => material != null
                    && material.shader != null
                    && material.shader.name.IndexOf("liltoon", System.StringComparison.OrdinalIgnoreCase) >= 0)
                .Distinct()
                .ToList();

            for (var i = 0; i < materials.Count; i++)
            {
                MToonToLilToonMapper.ApplyGlobalOverridesToMaterial(materials[i], overrides);
            }

            ApplyBacklightExclusionToMouthMaterials(materials);

            if (!disableShadowReceiveForFace && !disableRimShadeForFace && !disableBacklightStrengthForFace) return;

            var faceMaterial = ResolveCurrentMaterialReference(component.faceShadowFaceMaterial, materials);
            ApplyFaceGlobalExclusionSettings(
                faceMaterial,
                disableShadowReceiveForFace,
                disableRimShadeForFace,
                disableBacklightStrengthForFace);
        }

        internal static void ApplyOnBuild(
            MToonToLilToonComponent component,
            System.Action<string> onProgress = null,
            ConversionRoute route = ConversionRoute.Build,
            BuildContext buildContext = null,
            AnimatorServicesContext animatorServices = null)
        {
            if (component == null) return;
            var processingRoot = ResolveProcessingRoot(component);
            if (processingRoot == null) return;
            var currentMaterials = CollectCurrentMaterials(processingRoot);
            var faceShadowFaceMaterial = ResolveCurrentMaterialReference(component.faceShadowFaceMaterial, currentMaterials);
            var silhouetteClothingMaterial = ResolveCurrentMaterialReference(component.silhouetteClothingMaterial, currentMaterials);
            var silhouetteBodyMaterial = ResolveCurrentMaterialReference(component.silhouetteBodyMaterial, currentMaterials);
            var meshSettingsTargets = CollectMToonRenderers(processingRoot);

            if (component.isPreviewing)
            {
                component.isPreviewing = false;
                if (component.verboseLog)
                {
                    LogUtility.Warning(ToolName, "Preview state was active on this component and has been reset before conversion.", component);
                }
            }

            var report = new ConversionReport();
            var lilToonShader = ResolveLilToonShader(component);
            if (lilToonShader == null)
            {
                component.warnings = new List<string> { "lilToon shader was not found in this project. Conversion skipped." };
                component.scannedMaterialCount = 0;
                component.convertedMaterialCount = 0;
                component.skippedMaterialCount = 0;
                component.unsupportedProperties = new List<string>();
                if (component.verboseLog)
                {
                    LogUtility.Warning(ToolName, "lilToon shader was not found. Conversion skipped.", component);
                }
                return;
            }

            var materialState = new MaterialConversionState(processingRoot, buildContext);
            onProgress?.Invoke("Converting materials...");
            foreach (var renderer in processingRoot.GetComponentsInChildren<Renderer>(true))
            {
                ProcessRenderer(
                    renderer,
                    lilToonShader,
                    component.globalOverrides,
                    component.useToonStandardFallback,
                    materialState,
                    report);
            }

            ApplyMeshSettingsOverrides(component, processingRoot, meshSettingsTargets, report);

            var resolvedFaceShadowMaterial = materialState.Resolve(faceShadowFaceMaterial);

            var shouldMutateFaceMaterial = resolvedFaceShadowMaterial != null
                && (component.enableFaceShadowTuning
                    || component.disableShadowReceiveForFace
                    || component.disableRimShadeForFace
                    || component.disableBacklightStrengthForFace);
            if (shouldMutateFaceMaterial)
            {
                resolvedFaceShadowMaterial = materialState.EnsureMutable(resolvedFaceShadowMaterial, "FaceShadow");
            }

            if (resolvedFaceShadowMaterial != null && component.enableFaceShadowTuning)
            {
                ApplyFaceShadowMaskSettings(
                    resolvedFaceShadowMaterial,
                    component.faceShadowSdfTexture,
                    component.faceShadowMaskType,
                    component.shadowStrengthMaskLod);
            }

            if (component.disableShadowReceiveForFace || component.disableRimShadeForFace || component.disableBacklightStrengthForFace)
            {
                ApplyFaceGlobalExclusionSettings(
                    resolvedFaceShadowMaterial,
                    component.disableShadowReceiveForFace,
                    component.disableRimShadeForFace,
                    component.disableBacklightStrengthForFace);
            }

            if (component.useToonStandardFallback)
            {
                ApplyToonStandardFallbackRampToMaterials(materialState.OwnedMaterials);
            }

            ApplyBacklightExclusionToMouthMaterials(materialState.OwnedMaterials);

            var shouldApplySilhouetteTransparency = component.enableSilhouetteTransparency
                && (route == ConversionRoute.Preview
                    || MToonToLilToonBuildTargetUtility.IsPcBuildTarget(processingRoot));
            if (shouldApplySilhouetteTransparency)
            {
                var resolvedClothingMaterial = materialState.Resolve(silhouetteClothingMaterial);
                var resolvedBodyMaterial = materialState.Resolve(silhouetteBodyMaterial);
                var canModifyBodyMaterial = resolvedBodyMaterial != null
                    && resolvedBodyMaterial != silhouetteBodyMaterial;
                onProgress?.Invoke("Creating silhouette transparency materials...");
                SilhouetteTransparencyProcessor.Apply(
                    processingRoot,
                    resolvedClothingMaterial,
                    resolvedBodyMaterial,
                    canModifyBodyMaterial,
                    component.silhouetteShadowColor,
                    component.silhouetteOpacity,
                    component.useSilhouetteRefractionBlur,
                    component.silhouetteBlur,
                    report,
                    buildContext,
                    animatorServices);
            }

            component.scannedMaterialCount = report.ScannedMaterialCount;
            component.convertedMaterialCount = report.ConvertedMaterialCount;
            component.skippedMaterialCount = report.SkippedMaterialCount;
            component.warnings = report.Warnings.Select(w => w.Message).ToList();
            component.unsupportedProperties = report.UnsupportedPropertySummary.Select(kv => $"{kv.Key}:{kv.Value}").ToList();
            ValidateRendererMaterialTextureReferencesBeforeAao(component, report);
            LogVerboseReportIfNeeded(component, report);
        }

        private static IReadOnlyList<Material> CollectCurrentMaterials(GameObject processingRoot)
        {
            if (processingRoot == null) return System.Array.Empty<Material>();

            return processingRoot.GetComponentsInChildren<Renderer>(true)
                .SelectMany(renderer => renderer != null ? renderer.sharedMaterials : System.Array.Empty<Material>())
                .Where(material => material != null)
                .Distinct()
                .ToList();
        }

        private static IReadOnlyList<Renderer> CollectMToonRenderers(GameObject processingRoot)
        {
            if (processingRoot == null) return System.Array.Empty<Renderer>();

            return processingRoot.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer != null
                    && renderer.sharedMaterials.Any(MToonDetector.IsMToonLike))
                .ToList();
        }

        private static void ApplyMeshSettingsOverrides(
            MToonToLilToonComponent component,
            GameObject processingRoot,
            IReadOnlyList<Renderer> targets,
            ConversionReport report)
        {
            if (component == null
                || processingRoot == null
                || targets == null
                || targets.Count == 0
                || (!component.overrideBounds && !component.overrideAnchor))
            {
                return;
            }

            Transform boundsRootBone = null;
            if (component.overrideBounds)
            {
                boundsRootBone = ResolveMeshSettingTransform(
                    component.boundsRootBone,
                    component.ResolveAutomaticBoundsRootBone(),
                    processingRoot.transform,
                    "Bounds root bone",
                    report);
            }

            Transform anchorOverride = null;
            if (component.overrideAnchor)
            {
                anchorOverride = ResolveMeshSettingTransform(
                    component.anchorOverride,
                    component.ResolveAutomaticAnchorOverride(),
                    processingRoot.transform,
                    "Anchor Override",
                    report);
            }

            var extents = new Vector3(
                Mathf.Max(0f, component.boundsExtents.x),
                Mathf.Max(0f, component.boundsExtents.y),
                Mathf.Max(0f, component.boundsExtents.z));
            var bounds = new Bounds(Vector3.zero, extents * 2f);

            for (var i = 0; i < targets.Count; i++)
            {
                var renderer = targets[i];
                if (renderer == null) continue;

                if (component.overrideAnchor && anchorOverride != null)
                {
                    renderer.probeAnchor = anchorOverride;
                }

                if (component.overrideBounds
                    && boundsRootBone != null
                    && renderer is SkinnedMeshRenderer skinnedMeshRenderer)
                {
                    skinnedMeshRenderer.rootBone = boundsRootBone;
                    skinnedMeshRenderer.localBounds = bounds;
                }
            }
        }

        private static Transform ResolveMeshSettingTransform(
            Transform configured,
            Transform automatic,
            Transform processingRoot,
            string settingName,
            ConversionReport report)
        {
            var resolved = configured != null ? configured : automatic;
            if (resolved == null)
            {
                report?.Warnings.Add(new ConversionWarning(
                    $"Mesh settings: {settingName} could not be resolved from the Humanoid avatar; this override was skipped."));
                return null;
            }

            if (!IsDescendantOrSelf(resolved, processingRoot))
            {
                report?.Warnings.Add(new ConversionWarning(
                    $"Mesh settings: {settingName} points outside the avatar; this override was skipped."));
                return null;
            }

            return resolved;
        }

        private static bool IsDescendantOrSelf(Transform target, Transform root)
        {
            if (target == null || root == null) return false;
            for (var current = target; current != null; current = current.parent)
            {
                if (current == root) return true;
            }

            return false;
        }

        private static Material ResolveCurrentMaterialReference(Material configuredMaterial, IReadOnlyList<Material> currentMaterials)
        {
            if (configuredMaterial == null || currentMaterials == null) return configuredMaterial;
            if (currentMaterials.Count == 0 || currentMaterials.Contains(configuredMaterial)) return configuredMaterial;

            var configuredName = configuredMaterial.name;
            if (string.IsNullOrEmpty(configuredName)) return configuredMaterial;

            return currentMaterials.FirstOrDefault(material => IsCurrentVersionOfConfiguredMaterial(material, configuredName))
                ?? configuredMaterial;
        }

        private static bool IsCurrentVersionOfConfiguredMaterial(Material candidate, string sourceName)
        {
            if (candidate == null || string.IsNullOrEmpty(sourceName)) return false;

            return candidate.name == sourceName
                || candidate.name.StartsWith($"{sourceName}_", System.StringComparison.Ordinal)
                || candidate.name.StartsWith($"{sourceName} ", System.StringComparison.Ordinal)
                || candidate.name.StartsWith($"{sourceName}(", System.StringComparison.Ordinal);
        }

        private static void LogVerboseReportIfNeeded(MToonToLilToonComponent component, ConversionReport report)
        {
            if (component == null || report == null || !component.verboseLog) return;

            var unsupportedSummary = report.UnsupportedPropertySummary.Count > 0
                ? string.Join(", ", report.UnsupportedPropertySummary.Select(kv => $"{kv.Key}:{kv.Value}"))
                : "none";
            var warnings = report.Warnings.Count > 0
                ? string.Join(" | ", report.Warnings.Select(w => w.Message))
                : "none";

            LogUtility.Info(
                ToolName,
                $"scanned={report.ScannedMaterialCount}, converted={report.ConvertedMaterialCount}, skipped={report.SkippedMaterialCount}, warnings={warnings}, unsupported={unsupportedSummary}",
                component);
        }

        private sealed class MaterialConversionState
        {
            private readonly GameObject _root;
            private readonly BuildContext _buildContext;
            private readonly Dictionary<Material, Material> _currentBySource = new Dictionary<Material, Material>();
            private readonly HashSet<Material> _ownedMaterials = new HashSet<Material>();

            public MaterialConversionState(GameObject root, BuildContext buildContext)
            {
                _root = root;
                _buildContext = buildContext;
            }

            public IEnumerable<Material> OwnedMaterials => _ownedMaterials;

            public Material Resolve(Material source)
            {
                if (source == null) return null;
                return _currentBySource.TryGetValue(source, out var current) ? current : source;
            }

            public bool IsOwned(Material material)
            {
                return material != null && _ownedMaterials.Contains(material);
            }

            public bool TryGetCurrent(Material source, out Material current)
            {
                if (source == null)
                {
                    current = null;
                    return false;
                }

                return _currentBySource.TryGetValue(source, out current);
            }

            public void RegisterConverted(Material source, Material converted)
            {
                if (source == null || converted == null) return;
                _currentBySource[source] = converted;
                RegisterOwned(converted);
            }

            public void RegisterSkipped(Material source)
            {
                if (source == null || _currentBySource.ContainsKey(source)) return;
                _currentBySource[source] = source;
            }

            public Material EnsureMutable(Material material, string suffix)
            {
                if (material == null || IsOwned(material)) return material;

                // Some source materials are already lilToon and are not converted above.
                // Clone them only at the point where a later option needs to mutate them.
                var replacement = NdmfObjectRegistry.CreateReplacement(
                    material,
                    () => new Material(material) { name = $"{material.name}_{suffix}" });
                RegisterOwned(replacement);
                ReplaceRendererReferences(material, replacement);
                RebindCurrentMaterials(material, replacement);
                return replacement;
            }

            private void RegisterOwned(Material material)
            {
                if (material == null || !_ownedMaterials.Add(material)) return;
                _buildContext?.AssetSaver.SaveAsset(material);
            }

            private void RebindCurrentMaterials(Material previous, Material replacement)
            {
                var keys = _currentBySource
                    .Where(pair => pair.Value == previous)
                    .Select(pair => pair.Key)
                    .ToArray();
                foreach (var key in keys)
                {
                    _currentBySource[key] = replacement;
                }

                if (!_currentBySource.ContainsKey(previous))
                {
                    _currentBySource[previous] = replacement;
                }
            }

            private void ReplaceRendererReferences(Material previous, Material replacement)
            {
                if (_root == null || previous == null || replacement == null) return;
                foreach (var renderer in _root.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer == null) continue;
                    var materials = renderer.sharedMaterials;
                    var changed = false;
                    for (var i = 0; i < materials.Length; i++)
                    {
                        if (materials[i] != previous) continue;
                        materials[i] = replacement;
                        changed = true;
                    }

                    if (changed) renderer.sharedMaterials = materials;
                }
            }
        }

        private static void ProcessRenderer(
            Renderer renderer,
            Shader lilToonShader,
            LilToonGlobalOverrides globalOverrides,
            bool useToonStandardFallback,
            MaterialConversionState materialState,
            ConversionReport report)
        {
            if (renderer == null) return;

            var original = renderer.sharedMaterials;
            var result = new List<Material>(original.Length);
            var resultSourceIndices = new List<int>(original.Length);
            var transparentRanks = BuildTransparentRanks(original);
            report.ScannedMaterialCount += original.Length;

            for (var i = 0; i < original.Length; i++)
            {
                var source = original[i];
                if (source == null)
                {
                    result.Add(null);
                    resultSourceIndices.Add(i);
                    report.SkippedMaterialCount++;
                    continue;
                }

                if (materialState != null && materialState.TryGetCurrent(source, out var cached))
                {
                    result.Add(cached);
                    resultSourceIndices.Add(i);
                    if (cached != source)
                    {
                        report.ConvertedMaterialCount++;
                    }
                    else
                    {
                        report.SkippedMaterialCount++;
                    }
                    continue;
                }

                if (MToonToLilToonMapper.TryConvert(source, lilToonShader, globalOverrides, useToonStandardFallback, out var converted, report))
                {
                    NdmfObjectRegistry.RegisterReplacement(source, converted);
                    materialState?.RegisterConverted(source, converted);
                    ApplyMToon10ShadingShiftStrengthMask(source, converted, report);
                    result.Add(converted);
                    resultSourceIndices.Add(i);
                    report.ConvertedMaterialCount++;
                }
                else
                {
                    result.Add(source);
                    resultSourceIndices.Add(i);
                    report.SkippedMaterialCount++;
                    report.Warnings.Add(new ConversionWarning($"{source.name}: skipped (not convertible)"));
                    materialState?.RegisterSkipped(source);
                }
            }
            ReindexTransparentQueues(result, resultSourceIndices, transparentRanks, materialState);
            renderer.sharedMaterials = result.ToArray();
        }

        private static Shader ResolveLilToonShader(MToonToLilToonComponent component)
        {
            if (component.lilToonShader != null) return component.lilToonShader;

            var resolved = Shader.Find("lilToon");
            if (resolved == null)
            {
                var guids = AssetDatabase.FindAssets("lilToon t:Shader");
                resolved = guids
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Select(AssetDatabase.LoadAssetAtPath<Shader>)
                    .FirstOrDefault(shader => shader != null && shader.name == "lilToon")
                    ?? guids
                        .Select(AssetDatabase.GUIDToAssetPath)
                        .Select(AssetDatabase.LoadAssetAtPath<Shader>)
                        .FirstOrDefault(shader => shader != null && shader.name.IndexOf("liltoon", System.StringComparison.OrdinalIgnoreCase) >= 0);
            }

            component.lilToonShader = resolved;
            return resolved;
        }

        private static Dictionary<int, int> BuildTransparentRanks(IReadOnlyList<Material> materials)
        {
            var ranked = new List<(int index, int queue)>();
            for (var i = 0; i < materials.Count; i++)
            {
                var material = materials[i];
                if (material == null) continue;
                if (RenderTypeResolver.ResolveFromMaterial(material) != RenderType.Transparent) continue;
                ranked.Add((i, material.renderQueue));
            }

            ranked = ranked.OrderBy(pair => pair.queue).ThenBy(pair => pair.index).ToList();
            var result = new Dictionary<int, int>(ranked.Count);
            for (var i = 0; i < ranked.Count; i++)
            {
                result[ranked[i].index] = i;
            }
            return result;
        }

        private static void ReindexTransparentQueues(
            IReadOnlyList<Material> materials,
            IReadOnlyList<int> sourceIndices,
            IReadOnlyDictionary<int, int> transparentRanks,
            MaterialConversionState materialState)
        {
            for (var i = 0; i < materials.Count; i++)
            {
                var material = materials[i];
                if (material == null) continue;
                if (materialState != null && !materialState.IsOwned(material)) continue;
                if (i >= sourceIndices.Count) continue;
                var sourceIndex = sourceIndices[i];
                if (sourceIndex < 0) continue;
                if (!transparentRanks.TryGetValue(sourceIndex, out var rank)) continue;
                material.renderQueue = 2460 + rank;
            }
        }

        private static void SetFloatIfAnyExists(Material material, IReadOnlyList<string> propertyNames, float value)
        {
            if (material == null || propertyNames == null) return;

            for (var i = 0; i < propertyNames.Count; i++)
            {
                var propertyName = propertyNames[i];
                if (!material.HasProperty(propertyName)) continue;
                material.SetFloat(propertyName, value);
            }
        }

        private static void SetTextureIfAnyExists(Material material, IReadOnlyList<string> propertyNames, Texture texture)
        {
            if (material == null || propertyNames == null) return;

            for (var i = 0; i < propertyNames.Count; i++)
            {
                var propertyName = propertyNames[i];
                if (!material.HasProperty(propertyName)) continue;
                material.SetTexture(propertyName, texture);
            }
        }

        private static void ApplyFaceShadowMaskSettings(
            Material faceMaterial,
            Texture sdfTexture,
            MToonToLilToonComponent.FaceShadowMaskType maskType,
            float shadowStrengthMaskLod)
        {
            if (faceMaterial == null) return;

            SetFloatIfAnyExists(faceMaterial, new[] { "_UseShadowMask", "_UseShadowStrengthMask" }, 1f);
            var shadowMaskTypeValue = maskType switch
            {
                MToonToLilToonComponent.FaceShadowMaskType.Strength => 0f,
                MToonToLilToonComponent.FaceShadowMaskType.Flat => 1f,
                MToonToLilToonComponent.FaceShadowMaskType.Sdf => 2f,
                _ => 1f
            };
            SetFloatIfAnyExists(faceMaterial, new[] { "_ShadowMaskType" }, shadowMaskTypeValue);
            SetTextureIfAnyExists(faceMaterial, new[] { "_ShadowStrengthMask" }, sdfTexture);
            SetFloatIfAnyExists(faceMaterial, new[] { "_ShadowStrengthMaskLOD" }, Mathf.Clamp01(shadowStrengthMaskLod));
        }

        private static void ApplyFaceGlobalExclusionSettings(
            Material faceMaterial,
            bool disableShadowReceiveForFace,
            bool disableRimShadeForFace,
            bool disableBacklightStrengthForFace)
        {
            if (faceMaterial == null) return;
            if (disableShadowReceiveForFace)
            {
                SetFloatIfAnyExists(faceMaterial, new[] { "_ShadowReceive" }, 0f);
            }

            if (disableRimShadeForFace)
            {
                SetFloatIfAnyExists(faceMaterial, new[] { "_UseRimShade" }, 0f);
            }

            if (disableBacklightStrengthForFace)
            {
                DisableBacklightOnMaterial(faceMaterial);
            }
        }

        private static void ApplyBacklightExclusionToMouthMaterials(IEnumerable<Material> materials)
        {
            if (materials == null) return;

            foreach (var material in materials)
            {
                if (material == null) continue;
                if (material.name.IndexOf("mouth", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                DisableBacklightOnMaterial(material);
            }
        }

        private static void DisableBacklightOnMaterial(Material material)
        {
            if (material == null) return;

            SetFloatIfAnyExists(material, new[] { "_UseBacklight", "_BacklightMainStrength" }, 0f);
            if (!material.HasProperty("_BacklightColor")) return;

            var backlightColor = material.GetColor("_BacklightColor");
            backlightColor.a = 0f;
            material.SetColor("_BacklightColor", backlightColor);
        }

        private static void ApplyToonStandardFallbackRampToMaterials(IEnumerable<Material> materials)
        {
            if (materials == null) return;

            var path = AssetDatabase.GUIDToAssetPath("348500adef1d2da428abc7b720b8b699");
            var ramp = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (ramp == null)
            {
                LogUtility.Warning(ToolName, "Toon Standard Realistic ramp was not found.");
                return;
            }

            foreach (var material in materials)
            {
                if (material == null) continue;
                if (!material.HasProperty("_Ramp")) continue;

                material.SetTexture("_Ramp", ramp);
                EditorUtility.SetDirty(material);
            }
        }

        private static bool IsLikelyDummyTexture(Texture texture)
        {
            if (texture == null) return false;
            return texture.width <= 8 && texture.height <= 8;
        }

        private static void ApplyMToon10ShadingShiftStrengthMask(Material source, Material destination, ConversionReport report)
        {
            if (!IsMToon10Material(source) || destination == null) return;
            if (!source.HasProperty("_ShadingShiftTex") || !destination.HasProperty("_ShadowStrengthMask")) return;

            var texture = source.GetTexture("_ShadingShiftTex");
            if (texture == null || IsLikelyDummyTexture(texture)) return;

            var readable = TextureReadUtility.ToReadableTextureWithTransform(
                texture,
                source.GetTextureScale("_ShadingShiftTex"),
                source.GetTextureOffset("_ShadingShiftTex"));
            if (readable == null)
            {
                report?.Warnings.Add(new ConversionWarning($"{source.name}: _ShadingShiftTex could not be baked as an inverted _ShadowStrengthMask."));
                return;
            }

            var scale = source.HasProperty("_ShadingShiftTexScale") ? source.GetFloat("_ShadingShiftTexScale") : 1f;
            BakeShadingShiftMask(readable, scale);
            destination.SetTexture("_ShadowStrengthMask", PrepareGeneratedAtlas(readable, "_ShadowStrengthMask", texture as Texture2D));
            destination.SetTextureScale("_ShadowStrengthMask", Vector2.one);
            destination.SetTextureOffset("_ShadowStrengthMask", Vector2.zero);
            SetFloatIfAnyExists(destination, new[] { "_UseShadowMask", "_UseShadowStrengthMask" }, 1f);
            SetFloatIfAnyExists(destination, new[] { "_ShadowMaskType" }, 0f);
        }

        private static bool IsMToon10Material(Material material)
        {
            if (material == null || material.shader == null) return false;
            var shaderName = material.shader.name;
            return shaderName == "VRM10/MToon10"
                || shaderName == "VRM10/Universal Render Pipeline/MToon10";
        }

        private static void BakeShadingShiftMask(Texture2D texture, float scale)
        {
            if (texture == null) return;
            var pixels = texture.GetPixels();
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                // MToon uses only R, while lilToon consumes the RGB strength mask.
                var strength = 1f - Mathf.Clamp01(p.r * scale);
                pixels[i] = new Color(strength, strength, strength, p.a);
            }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
        }

        private static Texture2D PrepareGeneratedAtlas(Texture2D atlas, string propertyName,
            Texture2D sourceTexture = null)
        {
            var isNormal = string.Equals(propertyName, "_BumpMap", System.StringComparison.OrdinalIgnoreCase);
            return GeneratedTextureUtility.PrepareGeneratedTexture(atlas, propertyName, isNormal,
                sourceTexture, "YM MToon to lilToon",
                isNormal ? YMTextureUsage.NormalMap : YMTextureUsage.Mask);
        }

        private static void ValidateRendererMaterialTextureReferencesBeforeAao(MToonToLilToonComponent component, ConversionReport report)
        {
            if (component == null) return;
            var verbose = component.verboseLog;

            foreach (var renderer in ResolveProcessingRoot(component).GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null) continue;
                var materials = renderer.sharedMaterials ?? System.Array.Empty<Material>();
                var mesh = renderer switch
                {
                    SkinnedMeshRenderer skinned => skinned.sharedMesh,
                    MeshRenderer meshRenderer => meshRenderer.GetComponent<MeshFilter>()?.sharedMesh,
                    _ => null
                };

                var hasDitherClothingOverflow = mesh != null
                    && materials.Length == mesh.subMeshCount + 1
                    && materials[materials.Length - 1] != null
                    && materials[materials.Length - 1].name.EndsWith("_SilhouetteDither", System.StringComparison.Ordinal);
                var hasBodyStencilOverflow = mesh != null
                    && materials.Length == mesh.subMeshCount + 1
                    && materials[materials.Length - 1] != null
                    && materials[materials.Length - 1].name.EndsWith("_SilhouetteBodyStencil", System.StringComparison.Ordinal);
                var hasRefractionClothingOverflow = mesh != null
                    && materials.Length == mesh.subMeshCount + 2
                    && materials[materials.Length - 2] != null
                    && materials[materials.Length - 1] != null
                    && materials[materials.Length - 2].name.EndsWith("_SilhouetteClothingOverlay", System.StringComparison.Ordinal)
                    && materials[materials.Length - 1].name.EndsWith("_SilhouetteRefractionBlur", System.StringComparison.Ordinal);
                var isExpectedSilhouetteOverflow = hasDitherClothingOverflow
                    || hasBodyStencilOverflow
                    || hasRefractionClothingOverflow;
                if (mesh != null && mesh.subMeshCount != materials.Length && !isExpectedSilhouetteOverflow)
                {
                    var message = $"{renderer.name}: subMeshCount({mesh.subMeshCount}) != sharedMaterials.Length({materials.Length})";
                    report?.Warnings.Add(new ConversionWarning(message));
                    if (verbose)
                    {
                        LogUtility.Warning(ToolName, "AAO-precheck", message, renderer);
                    }
                }
                else if (verbose)
                {
                    var suffix = isExpectedSilhouetteOverflow ? " (expected silhouette overflow)" : string.Empty;
                    LogUtility.Info(ToolName, "AAO-precheck", $"{renderer.name}: subMeshCount/materialCount OK ({materials.Length}){suffix}", renderer);
                }

                for (var i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (material == null)
                    {
                        var message = $"{renderer.name}: material slot[{i}] is null";
                        report?.Warnings.Add(new ConversionWarning(message));
                        if (verbose)
                        {
                            LogUtility.Warning(ToolName, "AAO-precheck", message, renderer);
                        }
                        continue;
                    }

                    var mainTexture = material.mainTexture;
                    var mainTex = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
                    var resolvedMainTexture = mainTexture != null ? mainTexture : mainTex;

                    if (resolvedMainTexture == null)
                    {
                        var message = $"{renderer.name}: material[{i}] {material.name} has null mainTexture/_MainTex";
                        report?.Warnings.Add(new ConversionWarning(message));
                        if (verbose)
                        {
                            LogUtility.Warning(ToolName, "AAO-precheck", message, renderer);
                        }
                        continue;
                    }

                    if (verbose)
                    {
                        var textureName = resolvedMainTexture != null ? resolvedMainTexture.name : "(null)";
                        LogUtility.Info(ToolName, "AAO-precheck", $"{renderer.name}: material[{i}] {material.name} -> texture {textureName}", renderer);
                    }
                }
            }
        }
    }
}
