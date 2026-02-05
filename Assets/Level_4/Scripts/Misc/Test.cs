using UnityEngine;

namespace Level_4
{
    public class Test : MonoBehaviour
    {
        [SerializeField] private ObraDinnFeatureToggler obraDinnFeatureToggler;

        void Start()
        {
            obraDinnFeatureToggler.EnableFeature();
            Invoke(nameof(DisableObraDinn), 5f);
        }

        void Update()
        {
        }

        private void DisableObraDinn()
        {
            obraDinnFeatureToggler.DisableFeature();
        }
    }
}