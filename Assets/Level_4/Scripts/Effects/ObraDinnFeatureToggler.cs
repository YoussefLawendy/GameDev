using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Level_4
{
    public class ObraDinnFeatureToggler : MonoBehaviour
    {
        [Header("Renderer Feature Source")]
        [Tooltip("Assign the renderer data asset that contains ObraDinnRenderFeature (e.g. PC_Renderer).")]
        [SerializeField]
        private UniversalRendererData rendererData;

        [Tooltip("Optional: Match a custom feature name if it differs from the default.")] [SerializeField]
        private string[] featureNames = { "ObraDinnRenderFeature", "Posterization", "EdgeDetection" };

        private ScriptableRendererFeature[] cachedFeatures;

        private void Awake()
        {
            TryCacheFeature();
        }

        private void OnDisable()
        {
            // Ensure the feature is disabled when this component is disabled
            foreach (var feature in cachedFeatures)
            {
                SetFeatureActive(feature, false);
            }
        }

        public void EnableFeature() => SetFeaturesActive(true);

        public void DisableFeature() => SetFeaturesActive(false);
        
        
        public void ToggleFeature()
        {
            if (!TryCacheFeature())
            {
                return;
            }

            foreach (var cachedFeature in cachedFeatures)
            {
                if (cachedFeature != null)
                {
                    cachedFeature.SetActive(!cachedFeature.isActive);
                }
            }
        }

        public void SetFeatureActive(bool active)
        {
            foreach (var feature in cachedFeatures)
            {
                feature.SetActive(active);
            }
        }
        
        public void SetFeatureActive(ScriptableRendererFeature feature, bool active)
        {
            if (feature != null)
            {
                feature.SetActive(active);
            }
        }

        public void SetFeaturesActive(bool active)
        {
            if (!TryCacheFeature())
            {
                return;
            }

            foreach (var feature in cachedFeatures)
            {
                if (feature != null)
                {
                    feature.SetActive(active);
                }
            }
        }

        private bool TryCacheFeature()
        {
            if (rendererData == null)
            {
                Debug.LogWarning(
                    "ObraDinnFeatureToggler: Renderer Data not assigned. Drag PC_Renderer (or the renderer containing ObraDinnRenderFeature) into the field.");
                return false;
            }

            cachedFeatures = new ScriptableRendererFeature[featureNames.Length];
            int foundCount = 0;

            foreach (var featureName in featureNames)
            {
                foreach (var feature in rendererData.rendererFeatures)
                {
                    if (feature == null)
                    {
                        continue;
                    }

                    if (feature.name == featureName)
                    {
                        cachedFeatures[foundCount++] = feature;
                        break;
                    }
                }
            }

            if (foundCount == 0)
            {
                Debug.LogWarning(
                    $"ObraDinnFeatureToggler: Could not find any features on renderer data '{rendererData.name}'.");
                return false;
            }

            // Trim the array to only include found features
            System.Array.Resize(ref cachedFeatures, foundCount);
            return true;
        }
    }
}