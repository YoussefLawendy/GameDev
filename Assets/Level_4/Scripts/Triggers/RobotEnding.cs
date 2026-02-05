using UnityEngine;
using TMPro; 
using UnityEngine.UI; 
using UnityEngine.SceneManagement; 
using Unity.Cinemachine; 
using System.Collections;

namespace Level_4
{
    public class RobotEnding : MonoBehaviour, IInteractable
    {
        [Header("UI References")]
        [SerializeField] private GameObject dialogueCanvas;
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private Image blackScreenFade;
        
        [Header("Cinematic")]
        [SerializeField] private CinemachineCamera endingCamera;
        [SerializeField] private Transform pivotTarget; 
        
        [Header("Cinematic Movement")]
        [Tooltip("How fast the camera moves away from the robot")]
        [SerializeField] private float pullBackSpeed = 2.0f;
        [Tooltip("How long the camera pulls back before starting to rotate")]
        [SerializeField] private float pullBackDuration = 2.5f;
        [Tooltip("How fast the camera orbits around the robot")]
        [SerializeField] private float rotationSpeed = 15f;
        
        [Header("Settings")]
        [SerializeField] private string finalMessage = "Thank you for finding my memories... I am whole again.";
        [SerializeField] private float typingSpeed = 0.05f;

        private bool _isPlayingEnding = false;
        private bool _isPullingBack = false;
        private bool _isRotating = false;

        public string GetInteractionPrompt()
        {
            return "Press E to Talk";
        }

        public void OnInteract()
        {
            if (_isPlayingEnding) return;
            StartCoroutine(PlayEndingSequence());
        }
        
        private void Update()
        {
            if (_isPlayingEnding && endingCamera != null && pivotTarget != null)
            {
                endingCamera.transform.LookAt(pivotTarget.position);

                if (_isPullingBack)
                {
                    endingCamera.transform.Translate(Vector3.back * pullBackSpeed * Time.deltaTime, Space.Self);
                }

                if (_isRotating)
                {
                    endingCamera.transform.RotateAround(pivotTarget.position, Vector3.up, rotationSpeed * Time.deltaTime);
                }
            }
        }

        IEnumerator PlayEndingSequence()
        {
            _isPlayingEnding = true;

            DisablePlayer();

            if (endingCamera != null)
            {
                endingCamera.gameObject.SetActive(true);
                endingCamera.Priority = 100;
            }

            _isPullingBack = true;

            dialogueCanvas.SetActive(true);
            dialogueText.text = "";

            Coroutine typingRoutine = StartCoroutine(TypeDialogue());

            yield return new WaitForSeconds(pullBackDuration);

            _isPullingBack = false;
            _isRotating = true;

            yield return new WaitForSeconds(4.0f);
            
            if (blackScreenFade != null)
            {
                blackScreenFade.gameObject.SetActive(true);
                float timer = 0f;
                float duration = 2.0f;
                
                while (timer < duration)
                {
                    timer += Time.deltaTime;
                    float alpha = Mathf.Lerp(0f, 1f, timer / duration);
                    blackScreenFade.color = new Color(0, 0, 0, alpha);
                    yield return null;
                }
                blackScreenFade.color = Color.black;
            }

            if (GameSessionManager.Instance != null)
            {
                GameSessionManager.Instance.ResetGameProgress();
            }

            yield return new WaitForSeconds(5.0f);

            // SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            SceneManager.LoadScene(0); // Load Main Menu instead of restarting the level
        }

        IEnumerator TypeDialogue()
        {
            foreach (char c in finalMessage)
            {
                dialogueText.text += c;
                yield return new WaitForSeconds(typingSpeed);
            }
        }

        private void DisablePlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player)
            {
                var input = player.GetComponent<StarterAssetsInputs>();
                if (input) input.enabled = false;

                var move = player.GetComponent<ThirdPersonController>();
                if (move) move.enabled = false;
                
                var interact = player.GetComponent<PlayerInteraction>();
                if (interact) interact.enabled = false;

                var anim = player.GetComponent<Animator>();
                if (anim) anim.SetFloat("Speed", 0);
            }
            
            if (UIManager.Instance != null)
            {
                UIManager.Instance.HideInteractionPrompt();
                UIManager.Instance.HideTutorialMessage();
            }
        }
    }
}