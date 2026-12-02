using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PerkChest))]
public class PerkChestEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        PerkChest chest = (PerkChest)target;

        EditorGUILayout.Space(10);

        GUI.backgroundColor = Color.green;

        if (GUILayout.Button("APPLY ALL PERKS (TESTING)", GUILayout.Height(35)))
        {
            if (EditorApplication.isPlaying)
            {
                chest.ApplyAllPerksForTesting();
            }
            else
            {
                Debug.LogWarning("Enter Play Mode before applying test perks.");
            }
        }

        GUI.backgroundColor = Color.white;
    }
}