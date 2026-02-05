using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EasyTransition
{
    public class Transition : MonoBehaviour
    {
        public TransitionSettings transitionSettings;
        
        public Transform transitionPanelIN;
        public Transform transitionPanelOUT;

        public CanvasScaler transitionCanvas;

        public Material multiplyColorMaterial;
        public Material additiveColorMaterial;

        bool hasTransitionTriggeredOnce;

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoad;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoad;
        }

        private void OnDestroy()
        {
            // Safety: ensure we don't keep a dangling subscription
            SceneManager.sceneLoaded -= OnSceneLoad;
        }

        private void Start()
        {
            Debug.Log("[Transition] Start()");

            // initialize flag so this instance can run its sequence
            hasTransitionTriggeredOnce = false;

            // Make sure this transition survives scene loads
            DontDestroyOnLoad(gameObject);

            // Setting the resolution of the transition canvas (guard null)
            if (transitionCanvas != null && transitionSettings != null)
                transitionCanvas.referenceResolution = transitionSettings.refrenceResolution;

            // Ensure panels are clean
            if (transitionPanelIN != null) transitionPanelIN.gameObject.SetActive(false);
            if (transitionPanelOUT != null) transitionPanelOUT.gameObject.SetActive(false);

            // --- Setup and play IN ---
            if (transitionPanelIN != null && transitionSettings != null && transitionSettings.transitionIn != null)
            {
                transitionPanelIN.gameObject.SetActive(true);
                GameObject transitionIn = Instantiate(transitionSettings.transitionIn, transitionPanelIN);
                var cg = transitionIn.AddComponent<CanvasGroup>();
                cg.blocksRaycasts = transitionSettings.blockRaycasts;

                // materials
                multiplyColorMaterial = transitionSettings.multiplyColorMaterial;
                additiveColorMaterial = transitionSettings.addColorMaterial;
                if (multiplyColorMaterial == null || additiveColorMaterial == null)
                    Debug.LogWarning("[Transition] Color materials missing.");

                if (!transitionSettings.isCutoutTransition)
                {
                    if (transitionIn.TryGetComponent<Image>(out Image parentImage))
                        ApplyTint(parentImage);

                    for (int i = 0; i < transitionIn.transform.childCount; i++)
                    {
                        if (transitionIn.transform.GetChild(i).TryGetComponent<Image>(out Image childImage))
                            ApplyTint(childImage);
                    }
                }

                // flip scale
                if (transitionSettings.flipX)
                    transitionIn.transform.localScale = new Vector3(-transitionIn.transform.localScale.x, transitionIn.transform.localScale.y, transitionIn.transform.localScale.z);
                if (transitionSettings.flipY)
                    transitionIn.transform.localScale = new Vector3(transitionIn.transform.localScale.x, -transitionIn.transform.localScale.y, transitionIn.transform.localScale.z);

                // animator speed & trigger
                if (transitionIn.TryGetComponent<Animator>(out Animator parentAnim) && transitionSettings.transitionSpeed != 0)
                {
                    parentAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                    parentAnim.speed = transitionSettings.transitionSpeed;
                    parentAnim.SetTrigger("In");
                }
                else
                {
                    for (int c = 0; c < transitionIn.transform.childCount; c++)
                    {
                        if (transitionIn.transform.GetChild(c).TryGetComponent<Animator>(out Animator childAnim) && transitionSettings.transitionSpeed != 0)
                        {
                            childAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                            childAnim.speed = transitionSettings.transitionSpeed;
                            childAnim.SetTrigger("In");
                        }
                    }
                }
            }
            else
            {
                Debug.LogWarning("[Transition] transitionPanelIN or transitionSettings.transitionIn is null");
            }
        }

        void ApplyTint(Image img)
        {
            if (img == null || transitionSettings == null) return;

            if (transitionSettings.colorTintMode == ColorTintMode.Multiply)
            {
                img.material = multiplyColorMaterial;
                img.material.SetColor("_Color", transitionSettings.colorTint);
            }
            else if (transitionSettings.colorTintMode == ColorTintMode.Add)
            {
                img.material = additiveColorMaterial;
                img.material.SetColor("_Color", transitionSettings.colorTint);
            }
        }

        public void OnSceneLoad(Scene scene, LoadSceneMode mode)
        {
            Debug.Log("[Transition] OnSceneLoad: " + scene.name);

            // Checking if this transition instance has already played
            if (hasTransitionTriggeredOnce)
            {
                Debug.Log("[Transition] Already triggered once, ignoring.");
                return;
            }

            // turn off IN panel and prepare OUT
            if (transitionPanelIN != null) transitionPanelIN.gameObject.SetActive(false);

            if (transitionPanelOUT != null && transitionSettings != null && transitionSettings.transitionOut != null)
            {
                transitionPanelOUT.gameObject.SetActive(true);
                GameObject transitionOut = Instantiate(transitionSettings.transitionOut, transitionPanelOUT);
                var cg = transitionOut.AddComponent<CanvasGroup>();
                cg.blocksRaycasts = transitionSettings.blockRaycasts;

                // apply tint
                if (!transitionSettings.isCutoutTransition)
                {
                    if (transitionOut.TryGetComponent<Image>(out Image parentImage))
                        ApplyTint(parentImage);

                    for (int i = 0; i < transitionOut.transform.childCount; i++)
                    {
                        if (transitionOut.transform.GetChild(i).TryGetComponent<Image>(out Image childImage))
                            ApplyTint(childImage);
                    }
                }

                // flip scale
                if (transitionSettings.flipX)
                    transitionOut.transform.localScale = new Vector3(-transitionOut.transform.localScale.x, transitionOut.transform.localScale.y, transitionOut.transform.localScale.z);
                if (transitionSettings.flipY)
                    transitionOut.transform.localScale = new Vector3(transitionOut.transform.localScale.x, -transitionOut.transform.localScale.y, transitionOut.transform.localScale.z);

                // animator speed & trigger for OUT
                if (transitionOut.TryGetComponent<Animator>(out Animator parentAnim) && transitionSettings.transitionSpeed != 0)
                {
                    parentAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                    parentAnim.speed = transitionSettings.transitionSpeed;
                    parentAnim.SetTrigger("Out");
                }
                else
                {
                    for (int c = 0; c < transitionOut.transform.childCount; c++)
                    {
                        if (transitionOut.transform.GetChild(c).TryGetComponent<Animator>(out Animator childAnim) && transitionSettings.transitionSpeed != 0)
                        {
                            childAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                            childAnim.speed = transitionSettings.transitionSpeed;
                            childAnim.SetTrigger("Out");
                        }
                    }
                }
            }
            else
            {
                Debug.LogWarning("[Transition] transitionPanelOUT or transitionSettings.transitionOut is null");
            }

            hasTransitionTriggeredOnce = true;

            //Adjusting destroy time
            float destroyTime = transitionSettings != null ? transitionSettings.destroyTime : 0f;
            if (transitionSettings != null && transitionSettings.autoAdjustTransitionTime && transitionSettings.transitionSpeed != 0)
                destroyTime = destroyTime / transitionSettings.transitionSpeed;

            // Destroy this transition object after the OUT animation is expected to finish
            Destroy(gameObject, destroyTime);
        }
    }
}
