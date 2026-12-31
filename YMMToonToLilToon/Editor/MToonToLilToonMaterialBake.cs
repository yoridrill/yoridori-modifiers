using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YoridoriModifiers.MToonToLilToon
{
    public static class MToonToLilToonMaterialBake
    {
        public static Material[] ConvertMaterials(Material[] sources, int[] slots, MToonToLilToonComponent settings)
        {
            if (sources == null) throw new ArgumentNullException(nameof(sources));
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            var result = (Material[])sources.Clone();
            var converted = new Dictionary<Material, Material>();
            try
            {
                foreach (var slot in slots)
                {
                    if (slot < 0 || slot >= sources.Length) throw new ArgumentOutOfRangeException(nameof(slots));
                    var source = sources[slot];
                    if (!MToonDetector.IsMToonLike(source)) continue;
                    if (!converted.TryGetValue(source, out var material))
                    {
                        material = Convert(source, settings);
                        converted.Add(source, material);
                    }
                    result[slot] = material;
                }
                MToonToLilToonProcessor.ApplyBakeRenderQueues(sources, result);
                return result;
            }
            catch
            {
                var sourceTextures = new HashSet<Texture>(sources.Where(source => source != null)
                    .SelectMany(source => source.GetTexturePropertyNames().Select(source.GetTexture)));
                foreach (var texture in converted.Values.SelectMany(material => material.GetTexturePropertyNames().Select(material.GetTexture)).Distinct())
                    if (texture != null && !sourceTextures.Contains(texture) && !UnityEditor.EditorUtility.IsPersistent(texture)) UnityEngine.Object.DestroyImmediate(texture);
                foreach (var material in converted.Values) UnityEngine.Object.DestroyImmediate(material);
                throw;
            }
        }

        public static Material Convert(Material source, MToonToLilToonComponent settings)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (settings == null || !settings.enabled) throw new ArgumentException("An enabled YM converter is required.", nameof(settings));
            if (settings.enableSilhouetteTransparency &&
                (source == settings.silhouetteClothingMaterial || source == settings.silhouetteBodyMaterial))
                throw new InvalidOperationException("Silhouette transparency requires renderer-level processing and cannot be baked as a single material.");
            return MToonToLilToonProcessor.BakeMaterial(source, settings);
        }
    }
}
