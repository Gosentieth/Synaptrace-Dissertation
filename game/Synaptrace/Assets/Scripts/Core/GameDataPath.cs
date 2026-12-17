using System;
using System.IO;
using UnityEngine;

namespace Synaptrace.Core
{
    public static class GameDataPath
    {
        private static string root;
        public static string Root
        {
            get
            {
                if (root != null) return root;
                root = Application.persistentDataPath;
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++)
                    if (args[i] == "-synaptrace-data")
                    {
                        try { root = Path.GetFullPath(args[i + 1]); }
                        catch (Exception e) when (e is ArgumentException || e is NotSupportedException)
                        { Debug.LogWarning("[Synaptrace] Invalid data directory: " + e.Message); }
                        break;
                    }
                return root;
            }
        }
    }
}
