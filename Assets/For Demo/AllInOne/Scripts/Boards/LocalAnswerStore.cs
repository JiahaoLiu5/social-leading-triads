using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Keeps survey answers as CSV files on this device. The files contain the answers and the role, no names, rooms, or
    /// device ids, and nothing is sent anywhere.
    /// </summary>
    public static class LocalAnswerStore
    {
        private const string Pattern = "answers_*.csv";

        private static string folder;

        /// <summary>Where the files are. Tests use a temporary folder.</summary>
        public static string Folder
        {
            get => folder ?? Path.Combine(Application.persistentDataPath, "AllInOne");
            set => folder = value;
        }

        public static int Count => Directory.Exists(Folder) ? Directory.GetFiles(Folder, Pattern).Length : 0;

        public static bool Save(TriadRole role, string panel, List<string> header, List<string> values)
        {
            string time = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            string path = Path.Combine(Folder, $"answers_{time}_{role.ToString().ToLowerInvariant()}_{panel}.csv");
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(path, string.Join(",", header) + "\n" + string.Join(",", values) + "\n", new UTF8Encoding(false));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[LocalAnswerStore] The answers could not be saved: " + e.Message);
                return false;
            }
        }

        /// <summary>Deletes the files this class has written. Returns how many there were.</summary>
        public static int DeleteAll()
        {
            if (!Directory.Exists(Folder)) return 0;
            int deleted = 0;
            foreach (string file in Directory.GetFiles(Folder, Pattern))
            {
                try
                {
                    File.Delete(file);
                    deleted++;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[LocalAnswerStore] A file could not be deleted: " + e.Message);
                }
            }
            return deleted;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => folder = null;
    }
}
