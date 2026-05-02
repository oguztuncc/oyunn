using UnityEngine;

/// <summary>
/// Boss AI: chases the player, floats/bobs procedurally, and fires projectiles.
/// </summary>
public class BossAI : MonoBehaviour
{
    [Header("Chase Settings")]
    public Transform player;
    public float chaseSpeed = 3.5f;
    public float stopDistance = 3.5f;     // stops charging when this close
    public float chargeDistance = 12f;    // starts chasing when player is this close

    [Header("Projectile Settings")]
    public GameObject projectilePrefab;
    public float fireInterval = 2.2f;     // seconds between shots
    public float projectileSpeed = 12f;
    public Transform firePoint;           // where projectiles spawn (set to boss center)

    [Header("Procedural Animation")]
    public float bobAmplitude = 0.35f;
    public float bobSpeed = 1.8f;
    public float rotationSpeed = 5f;
    public float pulseSizeAmount = 0.08f; // scale pulse on attack
    public float pulseSpeed = 4f;

    // Internal state
    private enum BossState { Idle, Chase, Attack }
    private BossState state = BossState.Idle;

    private Vector3 startPos;
    private Vector3 baseScale;
    private float fireTimer;
    private float pulseTimer;
    private bool isAttacking;
    private float attackPulseDuration = 0.4f;
    private float attackPulseTimer;
    private Renderer[] renderers;

    // Emission flash
    private Color baseEmission;
    private Color attackEmission = new Color(3f, 0.1f, 0.1f);  // red flash

    void Start()
    {
        startPos = transform.position;
        baseScale = transform.localScale;
        fireTimer = fireInterval;

        // Cache renderers for emission effects
        renderers = GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
        {
            if (r.material.HasProperty("_EmissionColor"))
                baseEmission = r.material.GetColor("_EmissionColor");
        }

        // Auto-find player if not assigned
        if (player == null)
        {
            var go = GameObject.FindGameObjectWithTag("Player");
            if (go == null) go = GameObject.Find("Player");
            if (go != null) player = go.transform;
        }

        // Use self as fire point if not set
        if (firePoint == null) firePoint = transform;
    }

    void Update()
    {
        if (player == null) return;

        float distToPlayer = Vector3.Distance(transform.position, player.position);
        UpdateState(distToPlayer);

        switch (state)
        {
            case BossState.Idle:   DoIdle();   break;
            case BossState.Chase:  DoChase();  break;
            case BossState.Attack: DoAttack(); break;
        }

        ApplyBob();
        ApplyAttackPulse();

        // Fire timer (always fires when in range)
        if (distToPlayer <= chargeDistance + 2f)
        {
            fireTimer -= Time.deltaTime;
            if (fireTimer <= 0f)
            {
                FireProjectile();
                fireTimer = fireInterval;
            }
        }
    }

    void UpdateState(float dist)
    {
        if (dist > chargeDistance)
            state = BossState.Idle;
        else if (dist <= stopDistance)
            state = BossState.Attack;
        else
            state = BossState.Chase;
    }

    void DoIdle()
    {
        // Slowly rotate in place
        transform.Rotate(Vector3.up, 30f * Time.deltaTime, Space.World);
    }

    void DoChase()
    {
        // Face player (y-axis only)
        FacePlayer();

        // Move toward player horizontally
        Vector3 dir = (player.position - transform.position);
        dir.y = 0;
        dir.Normalize();
        transform.position += dir * chaseSpeed * Time.deltaTime;
    }

    void DoAttack()
    {
        // Hover in place and strafe slowly
        FacePlayer();
        float strafe = Mathf.Sin(Time.time * 0.8f) * 1.5f * Time.deltaTime;
        transform.position += transform.right * strafe;
    }

    void FacePlayer()
    {
        Vector3 lookTarget = player.position;
        lookTarget.y = transform.position.y; // don't tilt up/down
        Quaternion targetRot = Quaternion.LookRotation(lookTarget - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
    }

    void ApplyBob()
    {
        // Float up and down
        float bobOffset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        Vector3 pos = transform.position;
        pos.y = startPos.y + bobOffset + (state == BossState.Chase ? 0.3f : 0f);
        // Only modify y
        transform.position = new Vector3(pos.x, Mathf.Lerp(transform.position.y, pos.y, Time.deltaTime * 4f), pos.z);
    }

    void ApplyAttackPulse()
    {
        if (isAttacking)
        {
            attackPulseTimer += Time.deltaTime;
            float t = attackPulseTimer / attackPulseDuration;
            float pulse = Mathf.Sin(t * Mathf.PI); // 0 → 1 → 0
            transform.localScale = baseScale + Vector3.one * (pulseSizeAmount * pulse);

            // Flash red emission
            Color emissionColor = Color.Lerp(baseEmission, attackEmission, pulse);
            foreach (var r in renderers)
            {
                if (r.material.HasProperty("_EmissionColor"))
                    r.material.SetColor("_EmissionColor", emissionColor);
            }

            if (attackPulseTimer >= attackPulseDuration)
            {
                isAttacking = false;
                attackPulseTimer = 0f;
                transform.localScale = baseScale;
                foreach (var r in renderers)
                {
                    if (r.material.HasProperty("_EmissionColor"))
                        r.material.SetColor("_EmissionColor", baseEmission);
                }
            }
        }
    }

    void FireProjectile()
    {
        if (projectilePrefab == null || player == null) return;

        isAttacking = true;
        attackPulseTimer = 0f;

        // Aim slightly ahead of player (lead shot)
        Vector3 targetPos = player.position + Vector3.up * 0.5f; // aim at chest
        Vector3 dir = (targetPos - firePoint.position).normalized;

        GameObject proj = Instantiate(projectilePrefab, firePoint.position + dir * 1.2f, Quaternion.LookRotation(dir));
        Rigidbody rb = proj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = dir * projectileSpeed;
        }

        // Destroy projectile after 5 seconds
        Destroy(proj, 5f);
    }

    // Draw gizmo in editor
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, stopDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chargeDistance);
    }
}
