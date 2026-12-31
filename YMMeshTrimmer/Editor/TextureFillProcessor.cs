using System;
using System.Collections.Generic;
using nadena.dev.ndmf;
using UnityEditor;
using UnityEngine;
using YoridoriModifiers.Core.Editor;

namespace YoridoriModifiers.MeshTrimmer
{
public static class TexturePostProcessProcessor
{
    private const string ToolName = "YM Mesh Trimmer";
    private const float SolidifyMinimumSeedAlpha = 0.25f;

    public static void ApplyBuildTimeReplacement(MeshTrimmerComponent trimmer, BuildContext context = null)
    {
        ApplyBuildTimeReplacement(trimmer, context, null);
    }

    internal static void ApplyBuildTimeReplacement(MeshTrimmerComponent trimmer, BuildContext context,
        Dictionary<SkinnedMeshRenderer, int[]> materialRemaps)
    {
        if (trimmer == null)
        {
            return;
        }

        var processedTextureCache = new Dictionary<Texture2D, Texture2D>();
        var materialCache = new Dictionary<int, Material>();

        foreach (var target in trimmer.targets)
        {
            if (target == null || !target.enabled || target.mainTexture == null ||
                !target.enableTextureFill ||
                target.texturePostProcessMode == MeshTrimmerComponent.TexturePostProcessMode.None)
            {
                continue;
            }

            foreach (var usage in target.usages)
            {
                if (usage == null || usage.renderer == null)
                {
                    continue;
                }

                int slot = usage.subMeshIndex;
                if (materialRemaps != null && materialRemaps.TryGetValue(usage.renderer, out var remap))
                {
                    if (slot < 0 || slot >= remap.Length) continue;
                    slot = remap[slot];
                }

                Material[] sharedMaterials = usage.renderer.sharedMaterials;
                if (slot < 0 || slot >= sharedMaterials.Length)
                {
                    continue;
                }

                var currentMaterial = sharedMaterials[slot];
                if (currentMaterial == null)
                {
                    continue;
                }

                if (!processedTextureCache.TryGetValue(target.mainTexture, out Texture2D processedTexture))
                {
                    if (!TryCreateProcessedTexture(target.mainTexture, target.texturePostProcessMode, target.fillColor, trimmer, out processedTexture))
                        break;

                    NdmfObjectRegistry.RegisterReplacement(target.mainTexture, processedTexture);
                    YMTextureRegistry.Register(processedTexture, target.mainTexture,
                        YMTextureUsage.ColorWithAlpha, ToolName);
                    processedTextureCache[target.mainTexture] = processedTexture;
                }

                int key = HashMaterialKey(currentMaterial, processedTexture);
                if (!materialCache.TryGetValue(key, out Material replacement))
                {
                    if (!MaterialMainTextureResolver.TryGetMainTexture(currentMaterial, out Texture2D sourceMainTexture, out string textureProperty))
                    {
                        continue;
                    }

                    replacement = NdmfObjectRegistry.CreateReplacement(
                        currentMaterial,
                        () => new Material(currentMaterial)
                        {
                            name = currentMaterial.name + "_YMMeshTrimmerProcessed"
                        });
                    replacement.SetTexture(textureProperty, processedTexture);
                    ReplaceAllMatchingTextureSlots(replacement, sourceMainTexture, processedTexture);
                    context?.AssetSaver.SaveAsset(replacement);
                    materialCache[key] = replacement;
                }

                if (sharedMaterials[slot] != replacement)
                {
                    sharedMaterials[slot] = replacement;
                    usage.renderer.sharedMaterials = sharedMaterials;
                }
            }

            LogUtility.Verbose(
                ToolName,
                trimmer != null && trimmer.debugEdgeCrossingRoutes,
                "TextureFill",
                $"Build-time replacement applied. Texture={target.mainTexture.name}, Mode={target.texturePostProcessMode}");
        }
    }

    private static int HashMaterialKey(Material material, Texture2D texture)
    {
        unchecked
        {
            return (material.GetInstanceID() * 397) ^ texture.GetInstanceID();
        }
    }

    private static bool TryCreateProcessedTexture(
        Texture2D source,
        MeshTrimmerComponent.TexturePostProcessMode mode,
        Color fillColor,
        MeshTrimmerComponent trimmer,
        out Texture2D processed)
    {
        processed = null;

        bool linear = false;
#if UNITY_2020_1_OR_NEWER
        linear = !source.isDataSRGB;
#endif

        Color[] pixels;
        Texture2D readable = null;
        try
        {
            readable = TextureReadUtility.ToReadableTexture(source, linear);
            pixels = readable.GetPixels();
        }
        catch (Exception ex) when (ex is UnityException || ex is ArgumentException)
        {
            LogUtility.Warning(ToolName, "TextureFill", $"Texture post-process skipped (non-readable): {source.name}");
            return false;
        }
        finally
        {
            if (readable != null && readable != source)
            {
                UnityEngine.Object.DestroyImmediate(readable);
            }
        }

        int width = source.width;
        int height = source.height;

        if (mode == MeshTrimmerComponent.TexturePostProcessMode.FillColor)
        {
            ApplyFillColorComposite(pixels, width, height, fillColor);
        }
        else if (mode == MeshTrimmerComponent.TexturePostProcessMode.Solidify)
        {
            ApplySolidify(pixels, width, height, trimmer != null ? trimmer.alphaThreshold : 0f);
        }

        processed = CreateWritableTexture(width, height, source, linear);
        if (processed == null)
        {
            LogUtility.Warning(ToolName, "TextureFill", $"Texture post-process skipped (failed to create writable texture): {source.name}");
            return false;
        }

        try
        {
            processed.SetPixels(pixels);
            processed.Apply(true, false);
            return true;
        }
        catch (UnityException ex)
        {
            LogUtility.Warning(ToolName, "TextureFill", $"Texture post-process skipped (SetPixels failed): {source.name} - {ex.Message}");
            UnityEngine.Object.DestroyImmediate(processed);
            processed = null;
            return false;
        }
    }

    public static bool TryCreateProcessedTextureForPreview(
        Texture2D source,
        MeshTrimmerComponent.TexturePostProcessMode mode,
        Color fillColor,
        MeshTrimmerComponent trimmer,
        out Texture2D processed)
    {
        return TryCreateProcessedTexture(source, mode, fillColor, trimmer, out processed);
    }

    private static Texture2D CreateWritableTexture(int width, int height, Texture2D source, bool linear)
    {
        Texture2D tex = null;

        // 圧縮/非対応フォーマットで SetPixels が失敗するケースがあるため、常に書き込み可能な標準フォーマットで作成する。
        TextureFormat[] formats =
        {
            TextureFormat.RGBA32,
            TextureFormat.ARGB32
        };

        foreach (var format in formats)
        {
            try
            {
                tex = new Texture2D(width, height, format, true, linear)
                {
                    name = source.name + "_YMMeshTrimmerProcessed",
                    wrapMode = source.wrapMode,
                    filterMode = source.filterMode,
                    anisoLevel = source.anisoLevel
                };
                GeneratedTextureUtility.ConfigureRuntimeGeneratedTexture(tex);
                return tex;
            }
            catch (UnityException)
            {
                if (tex != null)
                {
                    UnityEngine.Object.DestroyImmediate(tex);
                    tex = null;
                }
            }
        }

        return null;
    }

    private static void ReplaceAllMatchingTextureSlots(Material material, Texture2D sourceTexture, Texture2D processedTexture)
    {
        if (material == null || sourceTexture == null || processedTexture == null || material.shader == null)
        {
            return;
        }

        int count = ShaderUtil.GetPropertyCount(material.shader);
        for (int i = 0; i < count; i++)
        {
            if (ShaderUtil.GetPropertyType(material.shader, i) != ShaderUtil.ShaderPropertyType.TexEnv)
            {
                continue;
            }

            string propName = ShaderUtil.GetPropertyName(material.shader, i);
            if (!material.HasProperty(propName))
            {
                continue;
            }

            if (material.GetTexture(propName) == sourceTexture)
            {
                material.SetTexture(propName, processedTexture);
            }
        }
    }

    private static void ApplyFillColorComposite(Color[] pixels, int width, int height, Color fillColor)
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                Color src = pixels[index];
                float a = Mathf.Clamp01(src.a);
                Color outColor = new Color
                {
                    r = fillColor.r * (1f - a) + src.r * a,
                    g = fillColor.g * (1f - a) + src.g * a,
                    b = fillColor.b * (1f - a) + src.b * a,
                    a = src.a
                };
                pixels[index] = outColor;
            }
        }
    }

    private static void ApplySolidify(Color[] pixels, int width, int height, float configuredAlphaThreshold)
    {
        int size = width * height;
        bool[] isSeed = new bool[size];
        int[] nearest = new int[size];
        Queue<int> queue = new Queue<int>(size);
        float maxAlpha = 0f;

        for (int i = 0; i < size; i++)
        {
            nearest[i] = -1;
            maxAlpha = Mathf.Max(maxAlpha, pixels[i].a);
        }

        if (maxAlpha <= 0f) return;

        // Block compression can turn transparent black texels into dark pixels with a
        // small non-zero alpha. Treating every alpha > 0 pixel as a source spreads those
        // artifacts across the transparent area. Use only sufficiently opaque pixels as
        // color sources, while retaining a fallback for textures that are translucent
        // throughout.
        float requestedSeedAlpha = Mathf.Max(SolidifyMinimumSeedAlpha, configuredAlphaThreshold);
        float seedAlpha = maxAlpha >= requestedSeedAlpha
            ? requestedSeedAlpha
            : maxAlpha * 0.5f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                if (pixels[index].a >= seedAlpha)
                {
                    isSeed[index] = true;
                    nearest[index] = index;
                    queue.Enqueue(index);
                }
            }
        }

        if (queue.Count == 0)
        {
            return;
        }

        int[] nx = { 1, -1, 0, 0 };
        int[] ny = { 0, 0, 1, -1 };

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            int cx = current % width;
            int cy = current / width;

            for (int i = 0; i < 4; i++)
            {
                int tx = cx + nx[i];
                int ty = cy + ny[i];
                if (tx < 0 || ty < 0 || tx >= width || ty >= height)
                {
                    continue;
                }

                int tIndex = ty * width + tx;
                if (nearest[tIndex] >= 0)
                {
                    continue;
                }

                nearest[tIndex] = nearest[current];
                queue.Enqueue(tIndex);
            }
        }

        for (int i = 0; i < size; i++)
        {
            if (isSeed[i])
            {
                continue;
            }

            int n = nearest[i];
            if (n < 0)
            {
                continue;
            }

            Color src = pixels[n];
            Color dst = pixels[i];
            dst.r = src.r;
            dst.g = src.g;
            dst.b = src.b;
            pixels[i] = dst;
        }
    }
}

}
