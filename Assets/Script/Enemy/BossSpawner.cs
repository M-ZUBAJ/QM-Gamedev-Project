
using System.Collections;
using UnityEngine;

public class BossSpawner : MonoBehaviour
{
    [Header("Boss")]
    [SerializeField] GameObject bossPrefab;
    [SerializeField] Transform player;

    [Header("Boss Arena")]
    [Tooltip("Where the player appears when the boss fight begins.")]
    [SerializeField] Transform arenaPlayerSpawn;

    [Tooltip("Where the boss appears when the boss fight begins.")]
    [SerializeField] Transform arenaBossSpawn;

    // The player's position and rotation before entering the arena.
    Vector3 playerReturnPosition;
    Quaternion playerReturnRotation;

    bool playerIsInArena;

    [Header("Spawn Timing")]
    [Tooltip("How many real seconds before dawn the boss should spawn.")]
    [Min(0f)]
    [SerializeField] float spawnSecondsBeforeDawn = 45f;

    [Header("Spawn Location")]
    [Tooltip("On: spawn randomly around the player. Off: use the Fixed Spawn Point.")]
    [SerializeField] bool useRandomSpawnLocation = true;

    [Min(1f)]
    [SerializeField] float randomSpawnDistance = 25f;

    [Tooltip("Height above the detected ground. Matches the normal EnemySpawner's 0.5m offset.")]
    [SerializeField] float groundSpawnOffset = 0.5f;

    [Tooltip("Used only when Use Random Spawn Location is off.")]
    [SerializeField] Transform fixedSpawnPoint;

    [Header("Escape Rule")]
    [Tooltip("On nights other than Night 5, the boss disappears if the player gets farther away than this distance.")]
    [Min(1f)]
    [SerializeField] float escapeDistance = 60f;

    [Header("Boss Health")]
    [Min(1f)]
    [SerializeField] float bossMaxHealth = 500f;

    [Range(0f, 15f)]
    [SerializeField] float bossMissChance = 5f;

    [Header("Boss Movement")]
    [Min(0f)]
    [SerializeField] float bossMoveSpeed = 3f;

    [Min(0f)]
    [SerializeField] float bossStopDistance = 2.5f;

    [Min(0f)]
    [SerializeField] float bossTurnSpeed = 360f;

    [Header("Boss Attack")]
    [Min(0f)]
    [SerializeField] float bossAttackDamage = 25f;

    [Min(0f)]
    [SerializeField] float bossAttackRange = 3f;

    [Min(0.1f)]
    [SerializeField] float bossAttackCooldown = 1.5f;

    [Header("Boss Reward")]
    [Tooltip("Extra coins awarded when the boss is defeated.")]
    [Min(0)]
    [SerializeField] int bossCoinReward = 10;

    GameObject currentBoss;
    Coroutine spawnRoutine;


    EnemyCombat currentBossCombat;
    int currentBossNight;
    bool nightFiveBossDefeated;

    public bool NightFiveBossDefeated => nightFiveBossDefeated;


    void Update()
    {
        // No boss, no player, or no combat component: nothing to check.
        if (currentBoss == null || currentBossCombat == null || player == null)
            return;

        // Night 5 is mandatory: the player cannot escape this boss.
        if (currentBossNight == 5)
            return;

        // Measure distance across the ground, ignoring height.
        Vector3 difference = player.position - currentBoss.transform.position;
        difference.y = 0f;

        if (difference.sqrMagnitude < escapeDistance * escapeDistance)
            return;

        // The player has escaped. Stop listening for this boss's death.
        currentBossCombat.Died -= OnBossDefeated;

        GameObject escapedBoss = currentBoss;

        currentBoss = null;
        currentBossCombat = null;

        Destroy(escapedBoss);
        ReturnPlayerFromArena();

        // Let dawn continue.
        if (DaylightCycle.Current != null)
            DaylightCycle.Current.SetBossDawnHold(false);

        Debug.Log("Player escaped from the boss on night " + currentBossNight + ".");
    }

    void Awake()
    {
        if (player == null)
        {
            PlayerController controller =
                FindFirstObjectByType<PlayerController>();

            if (controller != null)
                player = controller.transform;
        }
    }

    void OnEnable()
    {
        DaylightCycle.NightStarted += OnNightStarted;
    }

    void OnDisable()
    {
        DaylightCycle.NightStarted -= OnNightStarted;

        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }
    }

    void OnNightStarted(int night)
    {
        if (currentBoss != null)
        {
            Debug.LogWarning("A boss is already alive. No new boss spawned.");
            return;
        }

        if (spawnRoutine != null)
            StopCoroutine(spawnRoutine);

        spawnRoutine = StartCoroutine(WaitForBossSpawn(night));
    }

    IEnumerator WaitForBossSpawn(int night)
    {
        while (DaylightCycle.Current != null &&
               DaylightCycle.Current.IsNight)
        {
            if (DaylightCycle.Current.SecondsUntilMorning <=
                spawnSecondsBeforeDawn)
            {
                SpawnBoss(night);
                spawnRoutine = null;
                yield break;
            }

            yield return null;
        }

        spawnRoutine = null;
    }

    void SpawnBoss(int night)
    {
        if (bossPrefab == null)
        {
            Debug.LogWarning("BossSpawner: Boss Prefab has not been assigned.");
            return;
        }

        if (player == null)
        {
            PlayerController controller =
                FindFirstObjectByType<PlayerController>();

            if (controller != null)
                player = controller.transform;
        }

        if (player == null)
        {
            Debug.LogWarning("BossSpawner: Player could not be found.");
            return;
        }

        // Check that both arena positions have been assigned.
        if (arenaPlayerSpawn == null || arenaBossSpawn == null)
        {
            Debug.LogWarning("BossSpawner: Assign both arena spawn points.");
            return;
        }

        // Get the player's movement controller.
        PlayerController playerController = player.GetComponent<PlayerController>();

        if (playerController == null)
        {
            Debug.LogWarning("BossSpawner: Player is missing PlayerController.");
            return;
        }

        // Remember where the player was before entering the arena.
        playerReturnPosition = player.position;
        playerReturnRotation = player.rotation;

        // Teleport the player into the arena.
        playerController.TeleportTo(
            arenaPlayerSpawn.position,
            arenaPlayerSpawn.rotation
        );

        playerIsInArena = true;

        // Spawn the boss at its arena position.
        currentBoss = Instantiate(
            bossPrefab,
            arenaBossSpawn.position,
            arenaBossSpawn.rotation
        );

        currentBossNight = night;

        ConfigureBoss(currentBoss);

        // Hold the daylight clock while this boss encounter is active.
        if (DaylightCycle.Current != null)
            DaylightCycle.Current.SetBossDawnHold(true);

        Debug.Log("Boss spawned for night " + night + "!");
    }



    // Return the player to where they were before the boss fight.
    void ReturnPlayerFromArena()
    {
        if (!playerIsInArena || player == null)
            return;

        PlayerController playerController = player.GetComponent<PlayerController>();

        if (playerController == null)
        {
            Debug.LogWarning("BossSpawner: Could not return player because PlayerController was not found.");
            return;
        }

        playerController.TeleportTo(
            playerReturnPosition,
            playerReturnRotation
        );

        playerIsInArena = false;

        Debug.Log("Player returned to their original position.");
    }

    Vector3 GetRandomSpawnPosition()
    {
        Vector3 direction = Random.insideUnitSphere;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector3.forward;

        direction.Normalize();

        Vector3 position =
            player.position + direction * randomSpawnDistance;

        // Keep the boss inside the world barrier.
        if (!WorldBarrier.Inside(position, 2f))
            position = player.position - direction * randomSpawnDistance;


        return position;
    }

    void ConfigureBoss(GameObject boss)
    {
        // Connect the existing enemy animation system to the boss.
        EnemyAnimator enemyAnimator = boss.GetComponent<EnemyAnimator>();

        if (enemyAnimator == null)
        {
            enemyAnimator = boss.AddComponent<EnemyAnimator>();
            Debug.Log("EnemyAnimator was added to the boss.");
        }

        Animator modelAnimator = boss.GetComponentInChildren<Animator>();

        if (modelAnimator == null)
        {
            Debug.LogError("Boss model has no Animator component.");
        }
        else if (modelAnimator.runtimeAnimatorController == null)
        {
            Debug.LogError("Boss Animator has no Animator Controller assigned.");
        }

        // Boss health: independent of normal enemy health scaling.
        EnemyCombat combat = boss.GetComponent<EnemyCombat>();

        if (combat != null)
        {
            combat.maxHealth = bossMaxHealth;
            combat.currentHealth = bossMaxHealth;
            combat.missChance = bossMissChance;

            currentBossCombat = combat;
            currentBossCombat.Died -= OnBossDefeated;
            currentBossCombat.Died += OnBossDefeated;
        }
        else
        {
            Debug.LogWarning("Boss prefab is missing EnemyCombat.");
        }
        // Boss movement: uses the same movement logic as normal enemies.
        EnemyMovement movement = boss.GetComponent<EnemyMovement>();

        if (movement != null)
        {
            movement.target = player;
            movement.moveSpeed = bossMoveSpeed;
            movement.stopDistance = bossStopDistance;
            movement.turnSpeed = bossTurnSpeed;
        }
        else
        {
            Debug.LogWarning("Boss prefab is missing EnemyMovement.");
        }

        // Boss attacks: uses the same attack logic as normal enemies.
        EnemyAttack attack = boss.GetComponent<EnemyAttack>();

        if (attack != null)
        {
            attack.target = player;
            attack.attackDamage = bossAttackDamage;
            attack.attackRange = bossAttackRange;
            attack.attackCooldown = bossAttackCooldown;
        }
        else
        {
            Debug.LogWarning("Boss prefab is missing EnemyAttack.");
        }
    }


    void OnBossDefeated()
    {
        if (currentBossCombat != null)
            currentBossCombat.Died -= OnBossDefeated;
        ReturnPlayerFromArena();

        if (currentBossNight == 5)
            nightFiveBossDefeated = true;

        // Give the player the special boss reward.
        if (PlayerCoins.Instance != null)
        {
            PlayerCoins.Instance.AddBossCoins(bossCoinReward);
            Debug.Log("Boss reward: " + bossCoinReward + " coins!");
        }
        else
        {
            Debug.LogWarning("Boss defeated, but PlayerCoins was not found.");
        }

        currentBoss = null;
        currentBossCombat = null;

        // Let dawn continue now that the boss is defeated.
        if (DaylightCycle.Current != null)
            DaylightCycle.Current.SetBossDawnHold(false);

        Debug.Log("Boss defeated on night " + currentBossNight + "!");
    }



    float GroundHeight(Vector3 spot)
    {
        Vector3 from = new Vector3(
            spot.x,
            spot.y + 500f,
            spot.z
        );

        if (Physics.Raycast(
            from,
            Vector3.down,
            out RaycastHit hit,
            1000f,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            return hit.point.y + groundSpawnOffset;
        }

        return 0.5f;
    }
}
