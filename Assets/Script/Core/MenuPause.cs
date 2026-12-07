/*
First Date: 1/12/2026
Date: 2/12/2026
Author: Turki
Use by: Drag this script onto the Player (anything in the scene works: there should only ever be one).
Unity Editor: "Pause In Menus" off = the game keeps running in menus, like before.
              Testing: Play, press Tab for the inventory and watch an enemy: it stops. Close it and it moves again.
              The same when a chest shows its three perks.
Purpose: Stops the game while a menu is open (inventory, crafting, the chest's perk choice...), so the player is
         not attacked while choosing a perk or moving items. Tony's pause menu, tutorial and victory screen already
         stop time themselves; this does the same for every other menu, through MenuState.
         It only puts time back if IT was the one that stopped it, so it can never un-freeze a screen that another
         script froze on purpose.
Requirement: MenuPause.cs o-> MenuState.cs
*/

using UnityEngine;

[DisallowMultipleComponent]
public class MenuPause : MonoBehaviour
{
    // ===== Fields =====
    [Tooltip("Stop the game while a menu is open. Off = the game keeps running, like before.")]
    [SerializeField] bool pauseInMenus = true;

    bool wasOpen;            // was a menu open last frame (so we only act when it changes)
    bool pausedByThis;       // THIS script stopped time (so we don't put back time somebody else stopped)
    float timeScaleBefore = 1f;

    // ===== Unity messages (Unity calls these) =====

    void Update()
    {
        bool open = pauseInMenus && MenuState.AnyOpen;
        if (open == wasOpen) return;   // nothing changed
        wasOpen = open;

        if (open) Pause();
        else Resume();
    }

    // Leaving Play mode (or this object going away) must never leave the game frozen.
    void OnDisable()
    {
        Resume();
        wasOpen = false;
    }

    // ===== My methods =====

    void Pause()
    {
        if (Time.timeScale <= 0f) return;   // something else already stopped time: leave it alone

        timeScaleBefore = Time.timeScale;
        Time.timeScale = 0f;
        pausedByThis = true;
    }

    void Resume()
    {
        if (!pausedByThis) return;   // we didn't stop it, so it is not ours to start again

        pausedByThis = false;
        Time.timeScale = timeScaleBefore;
    }
}