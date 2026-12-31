using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerLife : MonoBehaviour
{
    [SerializeField] AudioSource deathSound;
    [SerializeField] float fallDeathY = -1f;
    [SerializeField] DimCharacterAnimator characterAnimator;

    bool dead = false;

    private void Awake()
    {
        if (characterAnimator == null)
        {
            characterAnimator = GetComponent<DimCharacterAnimator>();
        }
    }

    private void Update()
    {
        if (transform.position.y < fallDeathY && !dead)
        {
            Die();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (dead) return;

        if (collision.gameObject.CompareTag("Enemy Body") || collision.gameObject.CompareTag("Traps"))
        {
            HandleHazardDeath();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (dead) return;

        if (other.gameObject.CompareTag("Traps"))
        {
            HandleHazardDeath();
        }
    }

    private void HandleHazardDeath()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.velocity = Vector3.zero;
            }
            rb.isKinematic = true;
        }

        PlayerMovement movement = GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.enabled = false;
        }

        Die();

        if (characterAnimator != null)
        {
            characterAnimator.TriggerDeath();
            Invoke(nameof(HideVisuals), 0.55f);
        }
        else
        {
            HideVisuals();
        }
    }

    private void HideVisuals()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            r.enabled = false;
        }
    }

    private void Die()
    {
        if (dead) return;
        dead = true;
        Invoke(nameof(ReloadLevel), 1.3f);
        if (deathSound != null)
        {
            deathSound.Play();
        }
    }

    private void ReloadLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
