/*
First Date: 12/11/2026
Date: 1/12/2026
Author: Tony
Use by: The Player. Tools > Effects > Build Punch Wind Burst puts it there and fills it in.
        By hand: drag this script onto the Player, then drag Assets/Prefabs/Effects/PunchWindBurst.prefab into Burst Prefab.
Unity Editor: Testing: Play, then hit an enemy, a tree, a stone or an animal: with an empty hand (a punch) or with any
              tool (sword, axe, pickaxe). Or click the ⋮ on this component > "Test: Burst In Front".
              To change the look, open the prefab and change its parts (Puff, Streaks, Ring, Dust):
              see Docs/Punch Effect Setup.md. Untick this component to switch the burst off.
Purpose: A grey burst of wind (dust clouds, wind lines, a shock ring and a few specks) where a punch or a tool hits
         something with health, and the timing of every swing: a hit lands when the fist or tool does, not at the
         click (Impact Delay for the right jab, Left Jab / Left Hook / Heavy Punch Delay for PunchCombo's other punches,
         Swing Delay for a sword or axe, Mine Delay for a pickaxe). Every hit bursts wind: a heavy punch a bigger burst,
         a tool hit Tool Burst Size.
         Marko's PlayerCombat calls PunchEffect.Hit(target, hit, hurt, swing) when an attack hits an enemy
         (EnemyCombat) or a tree, stone or animal (ResourceNode). When the swing lands, the target is hurt (a tree or
         stone may break right then, not before) and the wind bursts on the spot that was hit, even if the target moved
         (a running deer). The burst removes itself when its particles are gone.
         Any script can make a burst: PunchEffect.Play(where, whichWayOut);
         A critical hit (the Critical Strike perk: Marko's PlayerCombat passes critical = true) bursts in Critical Color
         (red), even from a tool. A punch that lands on a monster pushes it away (Knockback; a heavy punch harder, the
         Brawler perk farther: PerkEffects.KnockbackMultiplier). With the Vampire perk the player heals a share of the
         damage each hit really does (PerkEffects.WithVampire).
         When the hit lands, the damage it really did pops up as a number there (DamageNumbers, if the player has damage
         numbers on: DISPLAY page); a critical hit's number is big, orange-red and says CRITICAL.
         A swing that lands on a turtle hiding in its shell (ShellDefense.Blocks) bounces off: no damage, no wind burst,
         no push; the shell hurts the player instead, with sparks and "BLOCKED!" (ShellDefense.Deflect).
         Walking into reach: Marko's PlayerCombat looks Look Ahead farther than its reach when the player clicks. A
         target found past the reach is hit as soon as the spot aimed at is within the reach (+ Reach Slack) and in
         front of the camera, any time from when the blow lands until Hit Window seconds later (the rest of the swing):
         click first, then walk (or let the monster walk) into reach, and the swing still hits when you get there;
         never close enough = a miss (no damage, no burst). A target in reach at the click is hit as before, when the
         blow lands. (1/12/2026: before, it was checked only at the moment the blow landed, 3 m ahead, so walking in
         a moment late missed.)
Requirement: PunchEffect.cs x-> PlayerAnimator.cs, PunchCombo.cs, Knockback.cs, DamageNumbers.cs
             PunchEffect.cs o-> PerkEffects.cs, ShellDefense.cs, PlayerCombat.cs
             PunchEffect.cs <-x PlayerAnimationSetup.cs, PlayerCombat.cs, PunchEffectBuilder.cs, TierToolBuilder.cs
*/

using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class PunchEffect : MonoBehaviour
{
    // ===== Fields =====
    [Header("Burst")]
    [Tooltip("The grey wind burst: Assets/Prefabs/Effects/PunchWindBurst.prefab (Tools > Effects > Build Punch Wind Burst). Empty = no burst.")]
    [SerializeField] GameObject burstPrefab;

    [Tooltip("How big the burst is. 1 = as built (about 1.5 m across at its widest), 2 = twice as big.")]
    [Range(0.25f, 3f)]
    [SerializeField] float size = 1f;

    [Header("When and where")]
    [Tooltip("Seconds from the click to the burst, so it pops when the fist is fully out. The tool measures it from the first-person punch animation. 0 = at the click.")]
    [Range(0f, 1f)]
    [SerializeField] float impactDelay = 0.25f;

    [Tooltip("How far in front of the hit spot the burst starts (meters), so the enemy or tree doesn't cover half of it.")]
    [Range(0f, 0.5f)]
    [SerializeField] float pushOut = 0.15f;

    [Header("Punch combo (PunchCombo)")]
    [Tooltip("Seconds from the click until the left jab lands. Tools > Player > Set Up Player Animations measures it.")]
    [Range(0f, 1f)]
    [SerializeField] float leftJabDelay = 0.25f;

    [Tooltip("Seconds from the right click until the heavy left hook lands. Set Up Player Animations measures it.")]
    [Range(0f, 1.5f)]
    [SerializeField] float hookDelay = 0.4f;

    [Tooltip("Seconds from the right click until the heavy right punch lands. Set Up Player Animations measures it.")]
    [Range(0f, 1.5f)]
    [SerializeField] float heavyPunchDelay = 0.4f;

    [Tooltip("How much bigger a heavy punch's burst is (1.5 = one and a half times).")]
    [Range(1f, 3f)]
    [SerializeField] float heavyBurstSize = 1.5f;

    [Header("Tool swings")]
    [Tooltip("How big the burst is when a tool hits (sword, axe, pickaxe): 1 = like a jab, 0 = no burst for tools.")]
    [Range(0f, 3f)]
    [SerializeField] float toolBurstSize = 1f;

    [Tooltip("Seconds from the click until a sword or axe swing (Attack) lands. Tools > Items > Build Tier Tools measures it from the animation.")]
    [Range(0f, 1f)]
    [SerializeField] float swingDelay = 0.3f;

    [Tooltip("Seconds from the click until a pickaxe swing (Mine) lands. Tools > Items > Build Tier Tools measures it from the animation.")]
    [Range(0f, 1f)]
    [SerializeField] float mineDelay = 0.35f;

    [Header("Knockback (punches on monsters)")]
    [Tooltip("How fast a jab pushes a monster away, in m/s (it slides about this x Knockback Seconds meters). 0 = no push. The Brawler perk adds to it.")]
    [Range(0f, 15f)]
    [SerializeField] float knockback = 3f;

    [Tooltip("The same for a heavy punch (right click).")]
    [Range(0f, 20f)]
    [SerializeField] float heavyKnockback = 6f;

    [Tooltip("Seconds the monster is pushed (it doesn't walk meanwhile).")]
    [Range(0.05f, 1f)]
    [SerializeField] float knockbackSeconds = 0.25f;

    [Tooltip("How much of the push goes upward (0.15 = a little hop), so it slides instead of sticking to the ground.")]
    [Range(0f, 1f)]
    [SerializeField] float knockbackLift = 0.15f;

    [Header("Critical Strike")]
    [Tooltip("The burst's color on a critical hit (the Critical Strike perk: double damage).")]
    [SerializeField] Color criticalColor = new Color(1f, 0.15f, 0.1f);

    [Header("Walking into reach")]
    // Was "lungeReach" (3 m) until 1/12/2026: a new name, so the scenes get the new 6 m (they had saved 3).
    [Tooltip("How much farther than the attack's reach a swing looks for its target when you click (meters). Walk (or let it walk) into reach during the swing and it still hits; never close enough, it misses. 0 = only what's in reach at the click (as before 23/11/2026).")]
    [Range(0f, 10f)]
    [SerializeField] float lookAhead = 6f;

    [Tooltip("Such a target can be hit from the moment the blow lands until this many seconds later (the rest of the swing), as soon as you're close enough. 0 = only at the moment the blow lands (as before 1/12/2026).")]
    [Range(0f, 1.5f)]
    [SerializeField] float hitWindow = 0.35f;

    [Tooltip("Such a target is close enough when the spot it was aimed at is within the attack's reach plus this many meters (the fist or tool sweeps a little).")]
    [Range(0f, 1.5f)]
    [SerializeField] float reachSlack = 0.3f;

    [Tooltip("... and no more than this many degrees off the middle of the view (turned away from it = a miss).")]
    [Range(10f, 90f)]
    [SerializeField] float lungeAngle = 60f;

    float lifetime;          // seconds until a burst's last particle is gone (worked out from the prefab)
    PlayerCombat combat;     // Marko's attack script on the same Player: its reach and camera (found when first needed)
    GameObject lifetimeOf;   // the prefab that lifetime belongs to (worked out again if Burst Prefab changes)

    // The one on the Player (null if none), so Play works without searching.
    public static PunchEffect Current { get; private set; }

    // How much farther than its reach Marko's PlayerCombat looks for a target (Look Ahead). 0 without a working
    // PunchEffect: then a hit lands at once and can't be checked again when the blow lands.
    public static float LungeReach => Current != null && Current.isActiveAndEnabled ? Current.lookAhead : 0f;

    // ===== Unity messages (Unity calls these) =====

    void Awake()
    {
        Current = this;
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    // Statics outlive Play sessions when Unity skips reloading scripts, so start clean every time.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        Current = null;
    }

    // ===== My methods =====

    // A punch that lands after Impact Delay. Then it hurts the target (hurt, e.g. () => enemy.TakeDamage(10)) and the
    // wind bursts on the spot that was hit, even if the target moved or turned meanwhile (a running deer, a walking
    // slime). So a tree or stone this punch breaks stays until the fist lands, and breaks with the burst.
    // Without a PunchEffect on the Player (or when it's switched off) hurt happens at once and nothing bursts.
    public static void Punch(Component target, RaycastHit hit, System.Action hurt)
    {
        Hit(target, hit, hurt, PlayerAction.Punch);
    }

    // Any swing: it lands after that swing's delay (Punch = Impact Delay, Attack = Swing Delay, Mine = Mine Delay), then
    // hurts the target and bursts wind (a heavy punch bigger, a tool Tool Burst Size; red when critical). A punch also
    // pushes a monster away. Without a PunchEffect on the Player, hurt happens at once.
    public static void Hit(Component target, RaycastHit hit, System.Action hurt, PlayerAction swing, bool critical = false)
    {
        hurt = PerkEffects.WithVampire(target, hurt);   // the Vampire perk: the damage it really does heals the player
        if (Current != null && Current.isActiveAndEnabled)
        {
            float burst = PunchCombo.IsHeavy(swing) ? Current.heavyBurstSize : PunchCombo.IsPunch(swing) ? 1f : Current.toolBurstSize;   // 0 = no burst
            if (critical && burst <= 0f) burst = 1f;   // a critical hit always shows
            bool lunge = Current.PastReach(hit);   // found past the reach: it lands only if the player gets close enough first
            Current.StartCoroutine(Current.Land(target, hit.point, hit.normal, hurt, Current.DelayFor(swing), burst, swing, critical, lunge));
        }
        else if (ShellDefense.Blocks(target))
        {
            ShellDefense.Deflect(target, hit.point, hit.normal);   // a turtle in its shell: the hit bounces off
        }
        else
        {
            float before = DamageNumbers.HealthOf(target, out bool creature);
            hurt?.Invoke();
            DamageNumbers.ShowDealt(target, before, creature, hit.point, critical);   // the damage it did, as a number
        }
    }

    // A burst at this point. normal = the way out of the surface that was hit (RaycastHit.normal), so the burst
    // flies out of it, not into it. Does nothing if the Player has no PunchEffect (or it's switched off).
    public static void Play(Vector3 point, Vector3 normal)
    {
        if (Current != null) Current.Burst(point, normal);
    }

    public void Burst(Vector3 point, Vector3 normal)
    {
        if (burstPrefab == null || !isActiveAndEnabled) return;

        if (impactDelay > 0f) StartCoroutine(BurstLater(point, normal));
        else Spawn(point, normal);
    }

    IEnumerator BurstLater(Vector3 point, Vector3 normal)
    {
        yield return new WaitForSeconds(impactDelay);   // the fist is on its way
        Spawn(point, normal);
    }

    // How long a swing takes to land.
    float DelayFor(PlayerAction swing)
    {
        switch (swing)
        {
            case PlayerAction.Attack: return swingDelay;
            case PlayerAction.Mine: return mineDelay;
            case PlayerAction.PunchLeft: return leftJabDelay;
            case PlayerAction.HeavyHook: return hookDelay;
            case PlayerAction.HeavyPunch: return heavyPunchDelay;
            default: return impactDelay;
        }
    }

    // burst = the size of the wind burst (1 = normal, 0 = none: a tool swing). critical = a red burst. lunge = aimed at
    // from past the reach: it lands once the player is close enough, from the blow until Hit Window seconds later.
    IEnumerator Land(Component target, Vector3 point, Vector3 normal, System.Action hurt, float delay, float burst,
                     PlayerAction swing = PlayerAction.Punch, bool critical = false, bool lunge = false)
    {
        // Where on the target it was hit, in the target's own space, so the burst stays on it if it moves or turns.
        Transform body = target != null ? target.transform : null;
        Vector3 spot = body != null ? body.InverseTransformPoint(point) : point;
        Vector3 facing = body != null ? body.InverseTransformDirection(normal) : normal;

        if (delay > 0f) yield return new WaitForSeconds(delay);   // the fist or tool is on its way

        // Aimed at from past the reach: it lands as soon as the player is close enough, any time until Hit Window
        // seconds after the blow (the rest of the swing), so clicking first and then walking in still hits.
        if (lunge)
        {
            float until = Time.time + hitWindow;
            while (true)
            {
                if (target == null) yield break;   // gone meanwhile (killed, broken, despawned)
                if (InReach(body.TransformPoint(spot))) break;
                if (Time.time >= until) yield break;   // never close enough: the swing hits air
                yield return null;
            }
        }

        if (body != null)   // still there (once it's destroyed, Unity treats it as null)
        {
            point = body.TransformPoint(spot);
            normal = body.TransformDirection(facing);
        }
        // A turtle in its shell (ShellDefense): the hit bounces off. No damage, no wind burst, no push: sparks,
        // "BLOCKED!" and the shell hurts the player instead.
        if (target != null && ShellDefense.Blocks(target))
        {
            ShellDefense.Deflect(target, point, normal);
            yield break;
        }
        if (target != null)
        {
            float before = DamageNumbers.HealthOf(target, out bool creature);
            hurt?.Invoke();   // it lands: now it's hurt (a tree or stone may break right here)
            DamageNumbers.ShowDealt(target, before, creature, point, critical);   // the damage it did, as a number
            if (PunchCombo.IsPunch(swing)) PushAway(target, swing);
        }
        if (burst > 0f) Spawn(point, normal, burst, critical);   // the wind bursts where it landed
    }

    // True if the click found it past the attack's reach (Marko's PlayerCombat looked Lunge Reach farther).
    bool PastReach(RaycastHit hit)
    {
        PlayerCombat attack = Combat();
        return attack != null && hit.distance > attack.AttackReach;
    }

    // The spot is within the attack's reach (+ Reach Slack) of the camera and in front of it (within Lunge Angle).
    bool InReach(Vector3 point)
    {
        PlayerCombat attack = Combat();
        if (attack == null || attack.playerCamera == null) return true;   // can't tell: let it land
        Transform eye = attack.playerCamera.transform;
        Vector3 to = point - eye.position;
        float reach = attack.AttackReach + reachSlack;
        return to.sqrMagnitude <= reach * reach && Vector3.Angle(eye.forward, to) <= lungeAngle;
    }

    PlayerCombat Combat()
    {
        if (combat == null) combat = GetComponent<PlayerCombat>();
        return combat;
    }

    // A punch pushes a monster straight away from the player (Knockback): a heavy punch harder, Brawler farther.
    // Only bodies that physics moves get pushed (Knockback checks), so trees, rocks and deer stay put.
    void PushAway(Component target, PlayerAction swing)
    {
        if (target == null) return;   // the punch destroyed it (a broken tree or rock)
        float speed = (PunchCombo.IsHeavy(swing) ? heavyKnockback : knockback) * PerkEffects.KnockbackMultiplier;
        if (speed <= 0f) return;

        Vector3 away = target.transform.position - transform.position;
        away.y = 0f;
        if (away.sqrMagnitude < 0.0001f) away = transform.forward;
        Vector3 push = away.normalized * speed + Vector3.up * (speed * knockbackLift);
        Knockback.Push(target, push, knockbackSeconds);
    }

    void Spawn(Vector3 point, Vector3 normal, float sizeScale = 1f, bool critical = false)
    {
        if (burstPrefab == null) return;
        if (normal.sqrMagnitude < 0.0001f) normal = Vector3.up;   // no direction given: burst upward
        normal.Normalize();

        if (lifetimeOf != burstPrefab)
        {
            lifetime = Lifetime(burstPrefab);
            lifetimeOf = burstPrefab;
        }

        // The prefab's front (blue arrow) points out of the surface, so its wind flies out toward the puncher.
        GameObject burst = Instantiate(burstPrefab, point + normal * pushOut, Quaternion.LookRotation(normal));
        burst.transform.localScale = Vector3.one * (size * sizeScale);   // its parts scale with it (Scaling Mode: Hierarchy)
        if (critical) Tint(burst, criticalColor);
        Destroy(burst, lifetime);
    }

    // Colors every part of a burst (grey wind becomes red wind): each part's start color times "color", its
    // see-through amount kept. Done before its first particles come out.
    static void Tint(GameObject burst, Color color)
    {
        foreach (ParticleSystem part in burst.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = part.main;
            ParticleSystem.MinMaxGradient start = main.startColor;
            switch (start.mode)
            {
                case ParticleSystemGradientMode.Color:
                    start.color = Times(start.color, color);
                    break;
                case ParticleSystemGradientMode.TwoColors:
                    start.colorMin = Times(start.colorMin, color);
                    start.colorMax = Times(start.colorMax, color);
                    break;
                default:
                    start = new ParticleSystem.MinMaxGradient(color);
                    break;
            }
            main.startColor = start;
        }
    }

    static Color Times(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a);

    // The longest any part of the burst lasts: its start delay + how long it emits + how long its particles live.
    static float Lifetime(GameObject prefab)
    {
        float longest = 0.5f;
        if (prefab == null) return longest;

        foreach (ParticleSystem part in prefab.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (!part.emission.enabled) continue;   // makes no particles (e.g. the top, which only groups the parts)
            ParticleSystem.MainModule main = part.main;
            float life = Mathf.Max(main.startLifetime.constantMax, main.startLifetime.curveMultiplier);
            longest = Mathf.Max(longest, main.startDelay.constantMax + main.duration + life);
        }
        return Mathf.Min(longest + 0.1f, 10f);   // a little spare time; never kept longer than 10 s
    }

    // Right-click the component title in the Inspector (or click its ⋮) while playing.
    [ContextMenu("Test: Burst In Front")]
    void TestBurst()
    {
        Camera cam = Camera.main;
        if (!Application.isPlaying || cam == null || burstPrefab == null) return;

        Transform view = cam.transform;
        Spawn(view.position + view.forward * 1.5f, -view.forward);   // 1.5 m in front, facing the camera, no delay
    }
}
