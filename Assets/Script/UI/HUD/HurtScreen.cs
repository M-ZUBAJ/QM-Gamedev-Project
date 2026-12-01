/*
First Date: 1/12/2026
Date: 1/12/2026
Author: Tony
Use by: HUDCanvas > HurtScreen: a full-screen Image showing Assets/UI/HUD/HurtVignette.png (clear in the middle, solid at
        the edges), the first child of HUDCanvas so the bars and the hotbar draw over it. Tools > UI > Add Hurt Screen To
        HUD puts it into HUDCanvas.prefab (Tools > UI > Build HUD makes it too).
Unity Editor: Nothing to connect: it finds the player's PlayerHealth by itself.
              Flash Color = the red. Small Hit / Big Hit Share = how strong a hit's flash is (a hit taking Big Hit Share
              of the max health or more flashes fully). Fade Seconds = how long the flash takes to go. Smallest Damage =
              tiny losses (hunger) are added up to this much before they flash. Low Health Share / Strength / Beats Per
              Minute = the heartbeat pulse while health is low.
              Testing: Play, select the Player, PlayerHealth ⋮ > Test: Take Damage: the screen's edges flash red. Take
              damage until health is under a quarter: the edges pulse like a heartbeat. Let hunger run out: a soft
              red flash about every second while it eats your health.
Purpose: Shows the player they're being hurt: when health goes down, the screen's edges flash red and fade (a bigger
         hit = a stronger flash), and while health is low (under a quarter) they keep pulsing like a heartbeat, faster
         and stronger near the end. Health lost in tiny bits (starving) is added up, so it flashes now and then instead
         of every frame. A change of the max health (a perk, Night Power, the reset after dying) is not a hit: no
         flash. Real time, so the flash also fades while the game is paused.
Requirement: HurtScreen.cs x-> PlayerHealth.cs, Image (Unity)
             HurtScreen.cs <-x HUDBuilder.cs
*/
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
[DisallowMultipleComponent]   // one hurt screen
public class HurtScreen : MonoBehaviour
{
    // ===== Fields =====
    [Header("Hit flash")]
    [Tooltip("The flash's color (the picture is white: this tints it).")]
    [SerializeField] Color flashColor = new Color(0.85f, 0.04f, 0.04f);
    [Tooltip("How strong the smallest hit's flash is (0 = invisible, 1 = fully solid edges).")]
    [Range(0f, 1f)]
    [SerializeField] float smallHit = 0.35f;
    [Tooltip("A hit taking this share of the max health or more flashes at full strength (0.25 = a quarter).")]
    [Range(0.05f, 1f)]
    [SerializeField] float bigHitShare = 0.25f;
    [Tooltip("Seconds a full flash takes to fade away.")]
    [Range(0.1f, 3f)]
    [SerializeField] float fadeSeconds = 0.7f;
    [Tooltip("Health lost in tiny bits (starving takes a little every frame) is added up to this much before it " +
             "flashes, so the screen doesn't flicker.")]
    [SerializeField] float smallestDamage = 1f;

    [Header("Low health")]
    [Tooltip("Under this share of the max health the edges pulse like a heartbeat (0.25 = a quarter; 0 = never).")]
    [Range(0f, 1f)]
    [SerializeField] float lowHealthShare = 0.25f;
    [Tooltip("How strong the heartbeat is at its strongest, near death (0 - 1).")]
    [Range(0f, 1f)]
    [SerializeField] float lowHealthStrength = 0.45f;
    [Tooltip("Heartbeats a minute at the top of low health; it gets faster (x1.6) near death.")]
    [SerializeField] float beatsPerMinute = 70f;

    Image image;
    PlayerHealth health;
    bool known;          // lastHealth / lastMax hold real values
    float lastHealth, lastMax;
    float pending;       // health lost in tiny bits, not flashed yet
    float flash;         // the hit flash now (0 - 1), fading
    float beatClock;     // how far the heartbeat has gone (in beats)

    // ===== Unity messages (Unity calls these) =====
    void Awake()
    {
        image = GetComponent<Image>();
        image.raycastTarget = false;   // never in the way of a click
        Show(0f);
    }

    void Update()
    {
        if (health == null)
        {
            health = FindFirstObjectByType<PlayerHealth>();
            known = false;
            if (health == null)
            {
                Show(0f);
                return;
            }
        }

        WatchHealth(health.Health, health.MaxHealth);
        flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime / fadeSeconds);
        Show(Mathf.Max(flash, Heartbeat(health.Health, health.MaxHealth)));
    }

    // ===== My methods =====
    // Turns a health drop into a flash (a bigger share of the max = stronger). Tiny drops are added up first.
    void WatchHealth(float now, float max)
    {
        if (!known || !Mathf.Approximately(max, lastMax))   // the first look, or the max changed: not a hit
        {
            known = true;
            lastHealth = now;
            lastMax = max;
            pending = 0f;
            return;
        }
        if (now >= lastHealth)   // healed, respawned or unchanged
        {
            if (now > lastHealth) pending = 0f;
            lastHealth = now;
            return;
        }

        pending += lastHealth - now;
        lastHealth = now;
        if (pending < smallestDamage && now > 0f) return;   // tiny bits: wait until they add up (dying always flashes)
        float share = pending / Mathf.Max(1f, max);
        flash = Mathf.Max(flash, Mathf.Lerp(smallHit, 1f, Mathf.Clamp01(share / bigHitShare)));
        pending = 0f;
    }

    // While health is low: a double beat ("lub-dub") again and again, stronger and faster near death.
    float Heartbeat(float now, float max)
    {
        if (lowHealthShare <= 0f || max <= 0f || now <= 0f) return 0f;
        float share = now / max;
        if (share >= lowHealthShare) return 0f;
        float danger = 1f - share / lowHealthShare;   // 0 just under the line, 1 near death
        beatClock += Time.unscaledDeltaTime * beatsPerMinute / 60f * Mathf.Lerp(1f, 1.6f, danger);
        float phase = Mathf.Repeat(beatClock, 1f);
        float beat = Mathf.Max(Bump(phase, 0.06f, 0.1f), 0.6f * Bump(phase, 0.3f, 0.1f));
        return beat * lowHealthStrength * Mathf.Lerp(0.5f, 1f, danger);
    }

    // 1 at "middle", falling smoothly to 0 at "width" away.
    static float Bump(float x, float middle, float width)
    {
        float t = Mathf.Clamp01(1f - Mathf.Abs(x - middle) / width);
        return t * t;
    }

    // The red edges at this strength (switched off when invisible: a full-screen picture costs a little to draw).
    void Show(float strength)
    {
        bool visible = strength > 0.003f;
        if (image.enabled != visible) image.enabled = visible;
        if (!visible) return;
        Color c = flashColor;
        c.a = strength;
        image.color = c;
    }
}
