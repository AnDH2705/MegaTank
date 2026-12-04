using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MegaTanks
{
    // A durable redo record makes interrupted multi-key PlayerPrefs writes recoverable.
    public static class LocalGachaTransaction
    {
        public const string JournalKey = "MegaTanks.Gacha.PendingTransaction";
        [Serializable] public sealed class Entry { public string key, value; }
        [Serializable] sealed class Journal { public Entry[] entries; }
        public static void Recover()
        {
            if (!PlayerPrefs.HasKey(JournalKey)) return;
            var journal = JsonUtility.FromJson<Journal>(PlayerPrefs.GetString(JournalKey));
            if (journal?.entries == null || journal.entries.Any(e => e == null || string.IsNullOrWhiteSpace(e.key) || e.key == JournalKey || e.value == null))
                throw new InvalidOperationException("Invalid pending gacha transaction; save has been preserved.");
            foreach (var entry in journal.entries) PlayerPrefs.SetString(entry.key, entry.value);
            PlayerPrefs.Save();
            PlayerPrefs.DeleteKey(JournalKey);
            PlayerPrefs.Save();
        }
        public static void Commit(IEnumerable<Entry> entries)
        {
            Recover();
            var journal = new Journal { entries = entries.ToArray() };
            if (journal.entries.Select(e => e.key).Distinct().Count() != journal.entries.Length) throw new ArgumentException("Duplicate transaction keys.");
            PlayerPrefs.SetString(JournalKey, JsonUtility.ToJson(journal));
            PlayerPrefs.Save();
            Recover();
        }
        public static Entry Write(string key, string value) => new Entry { key = key, value = value };
    }
}
