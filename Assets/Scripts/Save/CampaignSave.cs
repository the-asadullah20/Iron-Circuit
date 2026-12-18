using System;
using System.IO;
using UnityEngine;

namespace IronCircuit.Save
{
    /// <summary>
    /// Versioned campaign snapshot. Writes to a temp file and keeps the previous save as
    /// a backup so a crash mid-write cannot erase progress. Settings live in the same file.
    /// </summary>
    [Serializable]
    public class CampaignData
    {
        public int version = CampaignSave.CurrentVersion;
        public int stageIndex;
        public int wins;
        public int losses;
        public int unlockBits;
        public int achievementBits;
        public int difficulty = 1;
        public float music = 0.7f;
        public float sfx = 0.9f;
        public float shake = 0.65f;
        public int quality = 2;
        public bool fullscreen = true;
        public int controlScheme;
    }

    public static class CampaignSave
    {
        public const int CurrentVersion = 2;
        public const int StageCount = 4;

        public static readonly string[] StageScenes =
        {
            "Arena_ScrapRing",
            "Arena_Catwalks",
            "Arena_FurnaceDeck",
            "Arena_OverseersRing"
        };

        public static CampaignData Data { get; private set; } = new CampaignData();

        public static int Difficulty => Mathf.Clamp(Data.difficulty, 0, 2);

        static string PathPrimary => Path.Combine(Application.persistentDataPath, "iron_circuit_save.json");
        static string PathBackup => PathPrimary + ".bak";
        static string PathTemp => PathPrimary + ".tmp";

        public static string SceneForStage(int stage)
        {
            if (stage < 0) stage = 0;
            if (stage >= StageScenes.Length) stage = StageScenes.Length - 1;
            return StageScenes[stage];
        }

        public static void Load()
        {
            CampaignData loaded = ReadFile(PathPrimary) ?? ReadFile(PathBackup);
            if (loaded == null)
            {
                Data = MigratePlayerPrefs(new CampaignData());
            }
            else
            {
                Data = Migrate(loaded);
            }
            Apply();
        }

        public static bool HasProgress()
        {
            if (Data == null) Load();
            return Data.stageIndex > 0 || Data.wins > 0 || Data.losses > 0 || File.Exists(PathPrimary);
        }

        public static void ResetCampaign()
        {
            int difficulty = Data.difficulty;
            float music = Data.music;
            float sfx = Data.sfx;
            float shake = Data.shake;
            int quality = Data.quality;
            bool fullscreen = Data.fullscreen;
            int scheme = Data.controlScheme;
            Data = new CampaignData
            {
                difficulty = difficulty,
                music = music,
                sfx = sfx,
                shake = shake,
                quality = quality,
                fullscreen = fullscreen,
                controlScheme = scheme
            };
            Write();
            Apply();
        }

        public static void RecordVictory(int clearedStage)
        {
            Data.wins++;
            Data.stageIndex = Mathf.Clamp(clearedStage + 1, 0, StageCount);
            Data.unlockBits |= 1 << Mathf.Clamp(clearedStage, 0, 15);
            Data.achievementBits |= 1;
            if (Data.stageIndex >= StageCount) Data.achievementBits |= 2;
            Write();
        }

        public static void RecordDefeat()
        {
            Data.losses++;
            Write();
        }

        public static void RecordParry()
        {
            if ((Data.achievementBits & 4) != 0) return;
            Data.achievementBits |= 4;
            Write();
        }

        public static void Write()
        {
            Data.version = CurrentVersion;
            WriteAtomic(PathPrimary, Data);
        }

        public static void Apply()
        {
            int q = Mathf.Clamp(Data.quality, 0, QualitySettings.names.Length - 1);
            QualitySettings.SetQualityLevel(q, true);
            Screen.fullScreen = Data.fullscreen;
            ScreenShake.UserScale = Mathf.Clamp01(Data.shake);
            IronCircuit.Audio.ProceduralAudio.SetMusicVolume(Data.music);
            IronCircuit.Audio.ProceduralAudio.SetSfxVolume(Data.sfx);
            PlayerController.ActiveScheme = (PlayerController.ControlScheme)Mathf.Clamp(Data.controlScheme, 0, 1);
        }

        public static string SelfCheck(string directory)
        {
            Directory.CreateDirectory(directory);
            string primary = Path.Combine(directory, "save_test.json");
            var sample = new CampaignData { version = 1, stageIndex = 2, wins = 3, music = 0.4f };
            WriteAtomic(primary, sample);
            var loaded = ReadFile(primary);
            if (loaded == null) return "Save file could not be read back.";
            loaded = Migrate(loaded);
            if (loaded.version != CurrentVersion) return "Save did not migrate to the current version.";
            if (loaded.stageIndex != 2 || loaded.wins != 3) return "Save round-trip changed campaign fields.";

            WriteAtomic(primary, sample);
            File.WriteAllText(primary, "{ not json");
            var fallback = ReadFile(primary) ?? ReadFile(primary + ".bak");
            if (fallback == null || fallback.stageIndex != 2) return "Corrupt save did not fall back to the backup.";
            return null;
        }

        static CampaignData MigratePlayerPrefs(CampaignData data)
        {
            if (PlayerPrefs.HasKey("CampaignProgress"))
            {
                int step = PlayerPrefs.GetInt("CampaignProgress", 0);
                data.stageIndex = Mathf.Clamp(step / 2, 0, StageCount);
            }
            return data;
        }

        static CampaignData Migrate(CampaignData data)
        {
            if (data.version > CurrentVersion)
            {
                Debug.LogWarning("Iron Circuit save is from a newer build. Starting from the stored stage anyway.");
                data.version = CurrentVersion;
            }
            while (data.version < CurrentVersion)
            {
                if (data.version <= 1)
                {
                    if (data.music <= 0f) data.music = 0.7f;
                    if (data.sfx <= 0f) data.sfx = 0.9f;
                    if (data.shake <= 0f) data.shake = 0.65f;
                }
                data.version++;
            }
            data.stageIndex = Mathf.Clamp(data.stageIndex, 0, StageCount);
            data.difficulty = Mathf.Clamp(data.difficulty, 0, 2);
            return data;
        }

        static CampaignData ReadFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json) || json[0] != '{') return null;
                var data = JsonUtility.FromJson<CampaignData>(json);
                if (data == null || data.version <= 0) return null;
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Iron Circuit could not read save '" + path + "': " + e.Message);
                return null;
            }
        }

        static void WriteAtomic(string path, CampaignData data)
        {
            string tmp = path + ".tmp";
            string bak = path + ".bak";
            try
            {
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(path))
                {
                    File.Copy(path, bak, true);
                }
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogError("Iron Circuit failed to save: " + e.Message);
            }
        }
    }
}
