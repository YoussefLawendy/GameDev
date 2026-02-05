using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Level_4
{
    public class PostProcessingEffectsController : MonoBehaviour
    {
        [Header("Renderer Feature Source")]
        [Tooltip("Assign the renderer data asset that contains the features (e.g. PC_Renderer).")]
        [SerializeField]
        private UniversalRendererData rendererData;

        [Header("Feature Names")]
        [Tooltip("List of renderer feature names to enable/disable.")]
        [SerializeField]
        private string[] featureNames = { "Posterization", "EdgeDetection" };

        private ScriptableRendererFeature[] cachedFeatures;

        private void Start()
        {
            if (!TryCacheFeatures())
            {
                return;
            }

            SetFeaturesActive(true);
        }

        private void OnDisable()
        {
            SetFeaturesActive(false);
        }

        private void OnDestroy()
        {
            SetFeaturesActive(false);
        }

        private void SetFeaturesActive(bool active)
        {
            if (cachedFeatures == null)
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

        private bool TryCacheFeatures()
        {
            if (rendererData == null)
            {
                Debug.LogWarning(
                    "PostProcessingEffectsController: Renderer Data not assigned. Drag your renderer asset into the field.");
                return false;
            }

            if (featureNames == null || featureNames.Length == 0)
            {
                Debug.LogWarning("PostProcessingEffectsController: No feature names specified.");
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
                    $"PostProcessingEffectsController: Could not find any of the specified features on renderer data '{rendererData.name}'.");
                return false;
            }

            // Trim the array to only include found features
            System.Array.Resize(ref cachedFeatures, foundCount);
            return true;
        }
    }
}
