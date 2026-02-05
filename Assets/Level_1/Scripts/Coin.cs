using UnityEngine;
using System.Collections;

namespace Level_1
{
    public class Coin : MonoBehaviour
    {
    [SerializeField] SoundData coinSound;
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            GameManager.Instance.AddCoin(1);
            StartCoroutine(RespawnAfterDelay());
            gameObject.SetActive(false);
            AudioManager.Instance.PlaySFX(coinSound);

            // Start respawn timer
        }
    }

    IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(2f);
        gameObject.SetActive(true);
    }
    }
}
