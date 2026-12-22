using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eldoria
{
    [Serializable]
    public sealed class AccountRecord
    {
        public string username;
        public string email;
        public string authUid;
        public bool emailVerified;
        public string salt;
        public string passwordHash;
        public int passwordHashVersion;
    }

    [Serializable]
    public sealed class AccountFile
    {
        public List<AccountRecord> accounts = new List<AccountRecord>();
    }

    [Serializable]
    public sealed class InventoryEntry
    {
        public string itemId;
        public string displayName;
        public int amount;

        public InventoryEntry() { }
        public InventoryEntry(string id, string name, int count)
        {
            itemId = id;
            displayName = name;
            amount = count;
        }
    }

    [Serializable]
    public sealed class MoneyTransaction
    {
        public long utcTicks;
        public string description;
        public int amount;
        public int balanceAfter;
    }

    [Serializable]
    public sealed class CoinTransaction
    {
        public string transactionId;
        public string description;
        public long utcTicks;
        public int amount;
        public int balanceAfter;
    }

    [Serializable]
    public sealed class VehicleRecord
    {
        public string vehicleId;
        public string displayName;
        public string vehicleType;
        public bool rented;
        public long rentalExpiryUtcTicks;
        public float parkedX;
        public float parkedY;
        public float parkedZ;
    }

    public static class EconomyConfig
    {
        // Change this value to tune the balance granted to new or migrated saves.
        public const int StartingMoney = 650;
    }

    [Serializable]
    public sealed class GameSave
    {
        public int saveVersion = 3;
        public bool characterCreated;
        public string characterName = "Wanderer";
        public int skinTone;
        public int hairStyle;
        public int outfit;
        public int level = 1;
        public int experience;
        public int coins = 25;
        public int money = EconomyConfig.StartingMoney;
        public float health = 100f;
        public float stamina = 100f;
        public float worldX;
        public float worldY;
        public float worldZ;
        public float worldTime = 0.32f;
        public bool questAccepted;
        public bool questCompleted;
        public bool deliveryJobAccepted;
        public bool deliveryJobCompleted;
        public int herbsCollected;
        public List<string> completedMissions = new List<string>();
        public List<MoneyTransaction> transactions = new List<MoneyTransaction>();
        public List<CoinTransaction> coinTransactions = new List<CoinTransaction>();
        public List<VehicleRecord> vehicles = new List<VehicleRecord>();
        public List<InventoryEntry> inventory = new List<InventoryEntry>();

        // The paid fare and route are committed together with the save so a resumed trip
        // never charges a second ticket.
        public int currentBusStop;
        public bool busRideActive;
        public bool busFarePaid;
        public string busRideId;
        public int busDestinationStop = -1;
        public bool busDestinationCancelled;
        public bool busDecisionPending;
        public bool busApproachAnnounced;
        public bool busAtStop = true;
        public int busNextStop = 1;
        public float busSegmentProgress;
        public float busWorldX;
        public float busWorldY;
        public float busWorldZ;

        public void EnsureDefaults()
        {
            // Saves written before the economy upgrade have no money field.
            if (saveVersion < 1)
            {
                if (money <= 0) money = EconomyConfig.StartingMoney;
                saveVersion = 1;
            }
            if (saveVersion < 2)
            {
                currentBusStop = 0;
                busNextStop = 1;
                busDestinationStop = -1;
                busAtStop = true;
                saveVersion = 2;
            }
            if (saveVersion < 3)
            {
                // Put existing players back at the updated Bagan village viewpoint
                // once, while preserving their character, inventory and progress.
                // A paid active bus ride keeps its saved position and route.
                if (!busRideActive)
                {
                    Vector3 scenicStart = GameWorldGenerator.SpawnPoint;
                    worldX = scenicStart.x;
                    worldY = scenicStart.y;
                    worldZ = scenicStart.z;
                }
                saveVersion = 3;
            }
            if (saveVersion < 4)
            {
                // Older prototypes could save the player beneath large photo-card
                // trees or inside a cart. Preserve all gameplay progress and move
                // their first load to the safe Bagan village start point once.
                if (!busRideActive)
                {
                    Vector3 safeStart = GameWorldGenerator.SpawnPoint;
                    worldX = safeStart.x;
                    worldY = safeStart.y;
                    worldZ = safeStart.z;
                }
                saveVersion = 4;
            }
            if (saveVersion < 5)
            {
                // The old center spawn looked straight through the stopped public
                // horse cart. Move existing players to the clear lane while keeping
                // their inventory, currency, missions, and paid rides intact.
                if (!busRideActive)
                {
                    Vector3 safeStart = GameWorldGenerator.SpawnPoint;
                    worldX = safeStart.x;
                    worldY = safeStart.y;
                    worldZ = safeStart.z;
                }
                saveVersion = 5;
            }
            if (saveVersion < 6)
            {
                // Earlier terrain builds had an invalid SmoothStep range that could
                // save enormous negative heights. Re-seat players after the height
                // curve is repaired, while leaving all other progress untouched.
                if (!busRideActive)
                {
                    Vector3 safeStart = GameWorldGenerator.SpawnPoint;
                    worldX = safeStart.x;
                    worldY = safeStart.y;
                    worldZ = safeStart.z;
                }
                saveVersion = 6;
            }
            if (saveVersion < 7)
            {
                // The corrected Bagan opening now starts farther down the open road,
                // with the bazaar wall and horse cart clear of the camera.
                if (!busRideActive)
                {
                    Vector3 safeStart = GameWorldGenerator.SpawnPoint;
                    worldX = safeStart.x;
                    worldY = safeStart.y;
                    worldZ = safeStart.z;
                }
                saveVersion = 7;
            }
            if (inventory == null) inventory = new List<InventoryEntry>();
            if (completedMissions == null) completedMissions = new List<string>();
            if (transactions == null) transactions = new List<MoneyTransaction>();
            if (coinTransactions == null) coinTransactions = new List<CoinTransaction>();
            if (vehicles == null) vehicles = new List<VehicleRecord>();
            if (inventory.Count == 0)
            {
                inventory.Add(new InventoryEntry("potion", "Healing tonic", 2));
                inventory.Add(new InventoryEntry("coin", "Silver coin", coins));
            }
            SyncCoinItem();
            level = Mathf.Max(1, level);
            money = Mathf.Max(0, money);
            coins = Mathf.Max(0, coins);
            currentBusStop = Mathf.Clamp(currentBusStop, 0, 2);
            busNextStop = Mathf.Clamp(busNextStop, 0, 2);
            busDestinationStop = busDestinationStop < 0 ? -1 : Mathf.Clamp(busDestinationStop, 0, 2);
            busSegmentProgress = Mathf.Clamp01(busSegmentProgress);
            health = Mathf.Clamp(health, 0f, 100f);
            stamina = Mathf.Clamp(stamina, 0f, 100f);
        }

        public int Count(string id)
        {
            if (inventory == null) return 0;
            for (int i = 0; i < inventory.Count; i++)
                if (inventory[i].itemId == id) return inventory[i].amount;
            return 0;
        }

        public void SetCoinBalance(int value)
        {
            coins = Mathf.Max(0, value);
            SyncCoinItem();
        }

        private void SyncCoinItem()
        {
            if (inventory == null) inventory = new List<InventoryEntry>();
            for (int i = 0; i < inventory.Count; i++)
            {
                if (inventory[i].itemId != "coin") continue;
                if (coins <= 0) inventory.RemoveAt(i);
                else inventory[i].amount = coins;
                return;
            }
            if (coins > 0) inventory.Add(new InventoryEntry("coin", "Silver coin", coins));
        }

        public void AddItem(string id, string name, int amount)
        {
            if (amount <= 0) return;
            if (inventory == null) inventory = new List<InventoryEntry>();
            for (int i = 0; i < inventory.Count; i++)
            {
                if (inventory[i].itemId == id)
                {
                    inventory[i].amount += amount;
                    return;
                }
            }
            inventory.Add(new InventoryEntry(id, name, amount));
        }

        public bool RemoveItem(string id, int amount)
        {
            if (inventory == null) return false;
            for (int i = 0; i < inventory.Count; i++)
            {
                if (inventory[i].itemId != id || inventory[i].amount < amount) continue;
                inventory[i].amount -= amount;
                if (inventory[i].amount == 0) inventory.RemoveAt(i);
                return true;
            }
            return false;
        }
    }

    public static class GameSettings
    {
        private const string SensitivityKey = "Eldoria.MouseSensitivity";
        private const string VolumeKey = "Eldoria.MasterVolume";
        private const string QualityKey = "Eldoria.HighQuality";
        private const string TimeOfDayKey = "Eldoria.TimeOfDayMode";

        public enum LightingMode { Cycle = 0, Day = 1, Night = 2, Sunset = 3 }

        public static float Sensitivity
        {
            get { return ReadFloat(SensitivityKey, 2.2f); }
            set { WriteFloat(SensitivityKey, Mathf.Clamp(value, 0.5f, 6f)); }
        }
        public static float Volume
        {
            get { return ReadFloat(VolumeKey, 0.8f); }
            set
            {
                float clamped = Mathf.Clamp01(value);
                WriteFloat(VolumeKey, clamped);
                AudioListener.volume = clamped;
            }
        }
        public static bool HighQuality
        {
            get { return ReadInt(QualityKey, 1) == 1; }
            set
            {
                WriteInt(QualityKey, value ? 1 : 0);
                ApplyQuality(value);
            }
        }

        public static LightingMode TimeOfDay
        {
            // The first visit opens at the golden hour shown in the Bagan reference.
            // Keep a player's saved Day, Night, Cycle, or Sunset choice on later visits.
            get { return (LightingMode)Mathf.Clamp(ReadInt(TimeOfDayKey, (int)LightingMode.Sunset), 0, 3); }
            set { WriteInt(TimeOfDayKey, Mathf.Clamp((int)value, 0, 3)); }
        }

        public static void Apply()
        {
            AudioListener.volume = Volume;
            ApplyQuality(HighQuality);
        }

        public static void Save()
        {
            try { PlayerPrefs.Save(); }
            catch (PlayerPrefsException) { }
        }

        private static float ReadFloat(string key, float fallback)
        {
            try { return PlayerPrefs.GetFloat(key, fallback); }
            catch (PlayerPrefsException) { return fallback; }
        }

        private static int ReadInt(string key, int fallback)
        {
            try { return PlayerPrefs.GetInt(key, fallback); }
            catch (PlayerPrefsException) { return fallback; }
        }

        private static void WriteFloat(string key, float value)
        {
            try { PlayerPrefs.SetFloat(key, value); }
            catch (PlayerPrefsException) { }
        }

        private static void WriteInt(string key, int value)
        {
            try { PlayerPrefs.SetInt(key, value); }
            catch (PlayerPrefsException) { }
        }

        private static void ApplyQuality(bool highQuality)
        {
            QualitySettings.SetQualityLevel(highQuality ? Mathf.Min(2, QualitySettings.names.Length - 1) : 0, true);
            QualitySettings.vSyncCount = highQuality ? 1 : 0;
        }
    }
}
