/*
First Date: 7/12/2026
Date: 7/12/2026
Author: Turki
Use by: Drag this script onto the Player (the same object as ItemConsumer).
Unity Editor: "Message" is how the line is written: {0} is the item's name, so "Ate {0}" shows "Ate Stew".
              Nothing to connect: it finds the Player's ItemConsumer by itself.
              Testing: Play, put food in the hotbar and right click to eat it. "Ate Stew" shows on the side
              with the item's picture, next to the "+3 Wood" messages.
Purpose: Tells the player when they have eaten something, through Tony's NotificationFeed. Without it, eating
         gives no message at all: the hunger bar moves, but nothing says which item was used up, which made
         players unsure whether the food had worked.
Requirement: ConsumeNotifier.cs o-> ItemConsumer.cs, ItemData.cs, NotificationFeed.cs
*/

using UnityEngine;

[DisallowMultipleComponent]
public class ConsumeNotifier : MonoBehaviour
{
    // ===== Fields =====
    [Tooltip("How the message is written. {0} = the item's name, e.g. \"Ate {0}\" shows \"Ate Stew\".")]
    [SerializeField] string message = "Ate {0}";

    ItemConsumer consumer;

    // ===== Unity messages (Unity calls these) =====

    void Awake()
    {
        consumer = GetComponent<ItemConsumer>();
    }

    // Listen to the event instead of editing Tony's ItemConsumer.
    void OnEnable()
    {
        if (consumer != null) consumer.Consumed += OnConsumed;
    }

    void OnDisable()
    {
        if (consumer != null) consumer.Consumed -= OnConsumed;
    }

    // ===== My methods =====

    // Called every time the player eats something.
    void OnConsumed(ItemData item)
    {
        if (item == null) return;

        // Show, not ShowGain: eating is not a gain, so it must not add up into "+2 Stew".
        NotificationFeed.Show(Text(item.DisplayName), item.GetIcon());
    }

    // The line to show, written the way "Message" says.
    string Text(string itemName)
    {
        try
        {
            return string.Format(message, itemName);
        }
        catch (System.FormatException)
        {
            return "Ate " + itemName;   // a typo in Message (e.g. "{2}"): the normal way
        }
    }
}