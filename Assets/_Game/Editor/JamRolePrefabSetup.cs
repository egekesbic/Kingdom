using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class JamRolePrefabSetup
{
    static JamRolePrefabSetup() { EditorApplication.delayCall += Setup; }

    private static void Setup()
    {
        const string path = "Assets/_Game/Prefabs/Gameplay/Player.prefab";
        try
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent<PlayerCharacterRole>() == null)
                    root.AddComponent<PlayerCharacterRole>();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            File.WriteAllText("Temp/JamRoleSetupReport.txt", "SUCCESS");
        }
        catch (Exception ex)
        {
            File.WriteAllText("Temp/JamRoleSetupReport.txt", "ERROR " + ex);
            Debug.LogException(ex);
        }
    }
}