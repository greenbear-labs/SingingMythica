using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mythica
{
    [Serializable]
    public class OwnedCreature
    {
        public string species;
        public Magic magic;
        public int slot;
        public long lastCollect;   // unix seconds; coins accrue from here, even while the game is closed
        public bool muted;
        public int level = 1;
        public int feeds;          // feeds toward the next level
    }

    [Serializable]
    public class PlacedDecoration
    {
        public string id;
        public int slot;
    }

    [Serializable]
    public class BakeJob
    {
        public bool active;
        public int recipe;
        public long doneAt;
    }

    [Serializable]
    public class Egg
    {
        public string species;
        public Magic magic;
        public long hatchAt;
    }

    [Serializable]
    public class BreedJob
    {
        public bool active;
        public string species;
        public Magic magic;
        public long doneAt;
        public long startedAt;   // for the progress bar
        public string parents;   // display text only
    }

    // Lifetime counters, used by the goals list.
    [Serializable]
    public class Stats
    {
        public int collects;
        public int feeds;
        public int bakes;
        public int buys;
        public int breeds;
        public int hatches;
        public int decorations;
        public int upgrades;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 3;
        public long coins;
        public long food;
        public long crystals;
        public int level = 1;
        public int xp;              // toward the next level
        public List<OwnedCreature> creatures = new List<OwnedCreature>();
        public List<PlacedDecoration> decorations = new List<PlacedDecoration>();
        public List<Egg> eggs = new List<Egg>();
        public BreedJob breeding = new BreedJob();
        public BakeJob bake = new BakeJob();
        public int nurseryLevel = 1;   // each level holds one more egg
        public int groveLevel = 1;     // each level breeds faster
        public List<string> discovered = new List<string>();
        public bool soundOn = true;   // from version 2; replaced by musicOn and sfxOn
        public bool musicOn = true;
        public bool sfxOn = true;
        public Stats stats = new Stats();
        public List<string> goalsClaimed = new List<string>();
        public int giftDay = -1;      // local day number of the last daily gift
        public int giftStreak;
        public long lastSeen;         // unix seconds of the last save
        public bool introSeen;
    }

    // PlayerPrefs maps to IndexedDB on WebGL, so saves survive page reloads on the arcade site.
    // A second copy of the last save that loaded cleanly is kept, so one bad write can't wipe an island,
    // and every load is checked and repaired before the game uses it.
    public static class SaveSystem
    {
        const string Key = "singing_mythica_save_v1";
        const string BackupKey = "singing_mythica_save_backup";

        public static long Now { get { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); } }

        public static bool LoadedFromBackup { get; private set; }

        public static SaveData Load(int slotCount)
        {
            LoadedFromBackup = false;
            var data = Parse(Key, slotCount);
            if (data != null)
            {
                // A good save: keep a copy of it in case a later write goes wrong.
                try { PlayerPrefs.SetString(BackupKey, PlayerPrefs.GetString(Key)); PlayerPrefs.Save(); }
                catch (Exception e) { Debug.LogWarning("Mythica: could not write backup. " + e.Message); }
                return data;
            }
            data = Parse(BackupKey, slotCount);
            if (data != null)
            {
                LoadedFromBackup = true;
                Debug.LogWarning("Mythica: main save was unreadable, restored the backup.");
            }
            return data;
        }

        static SaveData Parse(string key, int slotCount)
        {
            if (!PlayerPrefs.HasKey(key)) return null;
            try
            {
                string json = PlayerPrefs.GetString(key);
                if (string.IsNullOrEmpty(json)) return null;
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null || data.creatures == null) return null;
                Repair(data, slotCount);
                return data.creatures.Count > 0 ? data : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Mythica: could not read save '" + key + "'. " + e.Message);
                return null;
            }
        }

        // Upgrades old saves and fixes anything out of range, so a damaged save still loads.
        static void Repair(SaveData data, int slotCount)
        {
            long now = Now;
            if (data.breeding == null) data.breeding = new BreedJob();
            if (data.bake == null) data.bake = new BakeJob();
            if (data.decorations == null) data.decorations = new List<PlacedDecoration>();
            if (data.eggs == null) data.eggs = new List<Egg>();
            if (data.discovered == null) data.discovered = new List<string>();
            if (data.stats == null) data.stats = new Stats();
            if (data.goalsClaimed == null) data.goalsClaimed = new List<string>();

            if (data.version < 2)
            {
                // Saves from the first version had no food, crystals or levels.
                data.level = 1;
                data.food = Progression.StartFood;
                data.crystals = Progression.StartCrystals;
                foreach (var c in data.creatures) if (c != null) c.level = 1;
            }
            if (data.version < 3)
            {
                // Version 3 split sound into music and effects, and added goals. Old players have seen the intro.
                data.musicOn = data.sfxOn = data.soundOn;
                data.introSeen = true;
            }
            data.version = 3;

            data.coins = Math.Max(0, data.coins);
            data.food = Math.Max(0, data.food);
            data.crystals = Math.Max(0, data.crystals);
            data.level = Mathf.Clamp(data.level, 1, Progression.MaxPlayerLevel);
            data.xp = Mathf.Max(0, data.xp);
            data.nurseryLevel = Mathf.Clamp(data.nurseryLevel, 1, Progression.MaxNurseryLevel);
            data.groveLevel = Mathf.Clamp(data.groveLevel, 1, Progression.MaxGroveLevel);

            // Every creature and decoration needs a real spot of its own.
            var used = new HashSet<int>();
            data.creatures.RemoveAll(c => c == null || MythicaDB.Get(c.species) == null);
            foreach (var c in data.creatures)
            {
                c.level = Mathf.Clamp(c.level, 1, Progression.MaxCreatureLevel);
                c.feeds = Mathf.Clamp(c.feeds, 0, Progression.FeedsPerLevel - 1);
                if (c.lastCollect > now || c.lastCollect <= 0) c.lastCollect = now;   // clock moved back
                c.slot = ClaimSlot(c.slot, used, slotCount);
            }
            data.creatures.RemoveAll(c => c.slot < 0);
            data.decorations.RemoveAll(d => d == null || MythicaDB.GetDecoration(d.id) == null);
            foreach (var d in data.decorations) d.slot = ClaimSlot(d.slot, used, slotCount);
            data.decorations.RemoveAll(d => d.slot < 0);

            data.eggs.RemoveAll(e => e == null || MythicaDB.Get(e.species) == null);
            if (data.breeding.active && MythicaDB.Get(data.breeding.species) == null) data.breeding = new BreedJob();
            if (data.bake.active && (data.bake.recipe < 0 || data.bake.recipe >= MythicaDB.Recipes.Length)) data.bake = new BakeJob();

            var seen = new HashSet<string>();
            data.discovered.RemoveAll(k => string.IsNullOrEmpty(k) || !seen.Add(k));
            foreach (var c in data.creatures)
            {
                string key = MythicaDB.VariantKey(c.species, c.magic);
                if (seen.Add(key)) data.discovered.Add(key);
            }
        }

        static int ClaimSlot(int slot, HashSet<int> used, int slotCount)
        {
            if (slot >= 0 && slot < slotCount && used.Add(slot)) return slot;
            for (int i = 0; i < slotCount; i++) if (used.Add(i)) return i;
            return -1;
        }

        public static bool Save(SaveData data)
        {
            try
            {
                data.lastSeen = Now;
                PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Mythica: save failed. " + e.Message);
                return false;
            }
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }
    }
}
