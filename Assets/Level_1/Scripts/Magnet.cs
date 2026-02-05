using System.Collections;
using UnityEngine;

namespace Level_1
{
    public class Magnet : MonoBehaviour
    {
    [SerializeField] GameObject magnetPos;
    [SerializeField] float pullSpeed = 1000f;

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    private void OnTriggerStay(Collider other)
    {
        if(other.gameObject.CompareTag("Coin"))
        {
            Transform coin = other.transform;

            coin.position = Vector3.MoveTowards(
                coin.position,
                magnetPos.transform.position,
                pullSpeed * Time.deltaTime
            );
        }
    }
    
    }
}
