

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    public float attackRange = 2f;
    public float attackDamage = 10f;
    public float attackCooldown = 1.5f;

    // [Turki] added (7/12/2026): the wind-up, so the player can hit first or back away.
    [Tooltip("Seconds between the enemy starting its swing and the hit landing. 0 = hits at once, like before.")]
    [Min(0f)]
    public float attackWindUp = 0.8f;

    public Transform target;

    private float nextAttackTime = 0f; // tracks when next attack is allowed
    // this makes sure enemy cant attack every frame and thus kill player 
    // within a second

    private bool swinging;   // [Turki] added: a swing is already on its way, so don't start another one

    void Update()
    {
        // Dont attack if no target is assigned
        if (target == null)
        {
            return;
        }

        if (swinging) return;   // [Turki] added: wait for the swing in the air to finish

        // else work out distance to target.
        float distance = Vector3.Distance(
            transform.position,
            target.position
        );

        // if enemy is close enough and 
        if (distance <= attackRange && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            StartCoroutine(Swing());   // [Turki] changed: was Attack() straight away, with no warning for the player
        }
    }

    // [Turki] added (7/12/2026): the swing. The animation plays now, the damage lands after Attack Wind Up seconds,
    // and only if nothing has stopped the enemy in the meantime. WaitForSeconds follows game time, so a paused
    // menu pauses the swing too.
    IEnumerator Swing()
    {
        swinging = true;

        // [Tony] added (10/11/2026): play the attack animation, if the enemy has Tony's EnemyAnimator (the SlimeEnemy does).
        // [Turki] moved it here (7/12/2026), so the player SEES the swing start before it hurts them.
        // To undo: delete the lines marked [Tony]. Log: Docs/TonyEditMate/Marko/10-11-2026 Slime Enemy With Animations.md
        EnemyAnimator animator = GetComponent<EnemyAnimator>();                      // [Tony] added
        if (animator != null) animator.PlayAttack();                                  // [Tony] added

        if (attackWindUp > 0f) yield return new WaitForSeconds(attackWindUp);

        // [Turki] added: a bear trap (Tony's EnemyStun) switches this component off to hold the monster still, and
        // dying switches it off too. A coroutine that has already started keeps running either way, so the hit has
        // to be checked here, or a held monster would still hurt the player.
        if (!enabled || EnemyStun.IsStunned(this))
        {
            swinging = false;
            yield break;
        }

        // The player may have stepped out of reach while the swing was in the air: then it misses.
        if (target != null &&
            Vector3.Distance(transform.position, target.position) <= attackRange)
        {
            Attack();
        }

        swinging = false;
    }

    void Attack()
    {   // line below will be replaced once player sphere is in the game.
        PlayerHealth playerHealth =
            target.GetComponent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage);

            // [Tony] added (21/11/2026): the Thorns perk (Tony's PerkEffects): this enemy takes a share of its hit back
            // (+10 % per pick). To undo: delete this line. Log: Docs/TonyEditMate/Marko/21-11-2026 New Chest System.md
            PerkEffects.Reflect(this, attackDamage);                                  // [Tony] added
        }
    }
}