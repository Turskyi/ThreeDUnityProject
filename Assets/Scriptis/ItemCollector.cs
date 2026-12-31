using UnityEngine;
using UnityEngine.UI;

public class ItemCollector : MonoBehaviour
{
    int coins = 0;
    [SerializeField] Text coinsText;

    [SerializeField] AudioSource collectionSound;

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Coin"))
        {
            Destroy(other.gameObject);
            coins++;
            if (coinsText != null)
            {
                coinsText.text = "Coins: " + coins;
            }
            if (collectionSound != null)
            {
                collectionSound.Play();
            }
        }
    }
}
