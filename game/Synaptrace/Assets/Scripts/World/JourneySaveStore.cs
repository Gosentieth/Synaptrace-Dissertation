using System;
using System.IO;
using UnityEngine;

namespace Synaptrace.World
{
    [Serializable]
    public sealed class JourneySave
    {
        public int version = 1;
        public string checkpointId = "";
        public string[] discovered = Array.Empty<string>();
        public string[] checkpoints = Array.Empty<string>();
        public string[] relays = Array.Empty<string>();
        public string[] fragments = Array.Empty<string>();
        public bool bossDefeated;
        public bool completed;
        public float playSeconds;
        public string savedUtc;
    }

    public static class JourneySaveStore
    {
        public static string SavePath => Path.Combine(Synaptrace.Core.GameDataPath.Root, "journey-v1.json");
        public static bool HasSave => TryRead(SavePath, out _);

        public static bool TryRead(string path, out JourneySave save)
        {
            save = null;
            foreach (string candidate in new[] { path, path + ".bak" })
            {
                try
                {
                    if (!File.Exists(candidate)) continue;
                    JourneySave data = JsonUtility.FromJson<JourneySave>(File.ReadAllText(candidate));
                    if (data == null || data.version != 1 || data.discovered == null || data.checkpoints == null
                        || data.relays == null || data.fragments == null || string.IsNullOrEmpty(data.checkpointId)
                        || float.IsNaN(data.playSeconds) || float.IsInfinity(data.playSeconds)) continue;
                    save = data;
                    return true;
                }
                catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
                { Debug.LogWarning("[Synaptrace] Could not read journey: " + e.Message); }
            }
            return false;
        }

        public static bool Write(string path, JourneySave save)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                save.savedUtc = DateTime.UtcNow.ToString("O");
                string temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(save, true));
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
                else File.Move(temporary, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            { Debug.LogWarning("[Synaptrace] Journey save failed: " + e.Message); return false; }
        }
    }
}
