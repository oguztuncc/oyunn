using UnityEngine;

/// <summary>
/// Boss projectile: glows red, damages player on hit, self-destructs on impact.
/// </summary>
public class BossProjectile : MonoBehaviour
{
    public float damage = 10f;
    public GameObject hitEffectPrefab; // optional

    // Visual pulse
    private Renderer rend;
    private float pulseTimer;

    void Start()
    {
        rend = GetComponent<Renderer>();
        if (rend != null && rend.material.HasProperty("_EmissionColor"))
        {
            rend.material.EnableKeyword("_EMISSION");
        }
    }

    void Update()
    {
        // Pulsing red glow
        if (rend != null && rend.material.HasProperty("_EmissionColor"))
        {
            pulseTimer += Time.deltaTime * 6f;
            float intensity = 1.5f + Mathf.Sin(pulseTimer) * 0.8f;
            rend.material.SetColor("_EmissionColor", new Color(intensity, 0.1f, 0.1f));
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        // Hit player?
        if (collision.gameObject.name == "Player" || collision.gameObject.CompareTag("Player"))
        {
            Debug.Log("Player hit by boss projectile!");
            // TODO: call player health system here
        }

        // Spawn hit effect if available
        if (hitEffectPrefab != null)
            Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }
}
