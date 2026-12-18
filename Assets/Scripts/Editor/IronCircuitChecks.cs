#if UNITY_EDITOR
using System.IO;
using IronCircuit.AI;
using IronCircuit.Save;
using UnityEditor;
using UnityEngine;

public static class IronCircuitChecks
{
    public static void Run()
    {
        string utility = FightUtility.SelfCheck();
        string save = CampaignSave.SelfCheck(Path.Combine(Path.GetTempPath(), "iron_circuit_check"));
        if (!string.IsNullOrEmpty(utility) || !string.IsNullOrEmpty(save))
        {
            Debug.LogError("Iron Circuit check failed. " + utility + " " + save);
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("Iron Circuit checks passed.");
        EditorApplication.Exit(0);
    }

    public static void Play()
    {
        string flag = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "playcheck.flag");
        Directory.CreateDirectory(Path.GetDirectoryName(flag));
        File.WriteAllText(flag, "1");
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Arena_ScrapRing.unity");
        EditorApplication.EnterPlaymode();
    }
}
#endif
