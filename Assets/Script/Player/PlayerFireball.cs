using UnityEngine;

public class PlayerFireball : MonoBehaviour
{
    [Header("Fireball Cooldown")]
    [SerializeField] float startingCooldown = 3f;

    [SerializeField, Range(0f, 1f)]
    float cooldownReductionPerPerk = 0.20f;

    [SerializeField] float minimumCooldown = 1f;

    [Header("Automatic Targeting")]
    [Tooltip("How close an enemy must be for the fireball to attack.")]
    [Min(1f)]
    [SerializeField] float detectionRadius = 12f;

    [Tooltip("How often the player checks for nearby enemies.")]
    [Min(0.05f)]
    [SerializeField] float targetCheckInterval = 0.2f;

    [Header("Fireball Damage")]
    [SerializeField] GameObject fireballPrefab;
    [SerializeField] Transform firePoint;

    [Tooltip("Base damage multiplier for the fireball.")]
    [SerializeField] float damageMultiplier = 1.2f;

    [Tooltip("Extra damage multiplier per additional perk stack. 0.2 = 20%.")]
    [Min(0f)]
    [SerializeField] float damageIncreasePerPerk = 0.2f;

    [Header("Testing")]
    [SerializeField] bool startWithFireballPerk = false;

    int perkStacks;
    float nextFireTime;
    float nextTargetCheckTime;

    PlayerCombat playerCombat;

    public int PerkStacks => perkStacks;
    public bool HasFireballPerk => perkStacks > 0;

    public float CurrentCooldown
    {
        get
        {
            float cooldown = startingCooldown;

            for (int i = 1; i < perkStacks; i++)
                cooldown *= 1f - cooldownReductionPerPerk;

            return Mathf.Max(minimumCooldown, cooldown);
        }
    }

    void Awake()
    {
        playerCombat = GetComponent<PlayerCombat>();

        if (startWithFireballPerk)
        {
            perkStacks = 1;
            Debug.Log("Fireball perk enabled at game start for testing.");
        }
    }

    void Update()
    {
        if (!HasFireballPerk) return;

        // No firing while a menu is open.
        if (MenuState.AnyOpen) return;

        // Keep the existing requirement: the player must have a sword equipped.
        PlayerInventory inventory = PlayerInventory.Instance;

        if (inventory == null ||
            inventory.ActiveItem == null ||
            inventory.ActiveItem.IsEmpty ||
            !ToolRules.IsSword(inventory.ActiveItem))
            return;

        if (Time.time < nextFireTime ||
            Time.time < nextTargetCheckTime)
            return;

        nextTargetCheckTime = Time.time + targetCheckInterval;

        EnemyCombat target = FindNearestEnemy();

        // Nothing nearby: wait for another target check.
        if (target == null) return;

        if (fireballPrefab == null || firePoint == null)
        {
            Debug.LogWarning(
                "Fireball prefab or Fire Point has not been assigned."
            );
            return;
        }

        if (playerCombat == null)
        {
            Debug.LogWarning("PlayerCombat was not found on the player.");
            return;
        }

        // Calculate damage. The first stack uses the base multiplier.
        // Each additional stack increases damage.
        float stackDamageMultiplier =
            1f + (perkStacks - 1) * damageIncreasePerPerk;

        float damage =
            playerCombat.swordDamage *
            damageMultiplier *
            stackDamageMultiplier;

        // Aim the new projectile at the enemy.
        Vector3 direction = target.transform.position - firePoint.position;

        Quaternion rotation = direction.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(direction)
            : firePoint.rotation;

        GameObject projectile = Instantiate(
            fireballPrefab,
            firePoint.position,
            rotation
        );

        FireballProjectile fireball =
            projectile.GetComponent<FireballProjectile>();

        if (fireball == null)
        {
            Debug.LogError(
                "Fireball prefab is missing FireballProjectile."
            );

            Destroy(projectile);
            return;
        }

        // Give the projectile its damage and target.
        fireball.Initialize(damage, target.transform);

        nextFireTime = Time.time + CurrentCooldown;
    }

    EnemyCombat FindNearestEnemy()
    {
        Collider[] nearby = Physics.OverlapSphere(
            transform.position,
            detectionRadius
        );

        EnemyCombat nearestEnemy = null;
        float nearestDistance = float.MaxValue;

        foreach (Collider nearbyCollider in nearby)
        {
            EnemyCombat enemy =
                nearbyCollider.GetComponentInParent<EnemyCombat>();

            if (enemy == null || enemy.currentHealth <= 0f)
                continue;

            float distance =
                (enemy.transform.position - transform.position).sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestEnemy = enemy;
            }
        }

        return nearestEnemy;
    }

    public void AddFireballPerk()
    {
        perkStacks++;

        Debug.Log(
            "Fireball perk stacks: " + perkStacks +
            " | Cooldown: " + CurrentCooldown.ToString("F2") +
            " seconds"
        );
    }

    public void ResetFireballPerk()
    {
        perkStacks = 0;
        nextFireTime = 0f;
        nextTargetCheckTime = 0f;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}