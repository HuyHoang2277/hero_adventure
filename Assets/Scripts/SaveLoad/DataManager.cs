using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DataManager : Singleton<DataManager>
{
    public SecureGameData GameData { get; private set; }

    protected override void Awake()
    {
        base.KeepActive(true);
        base.Awake();
        GameData = new SecureGameData();
        GameData.Load();
    }

    public void ResetAllProgress(bool preserveAudioSettings = true)
    {
        float prevMusic = GameData != null ? GameData.MusicVolume : 0.5f;
        float prevSound = GameData != null ? GameData.SoundVolume : 0.5f;
        bool prevVib = GameData != null ? GameData.Vibration : true;

        SaveGameManager.DeleteAllSave();
        PlayerPrefs.DeleteKey("HeroAdventure_LastAnimatedChapter");
        PlayerPrefs.Save();

        SecureGameData fresh = new SecureGameData();
        if (preserveAudioSettings)
        {
            fresh.MusicVolume = prevMusic;
            fresh.SoundVolume = prevSound;
            fresh.Vibration = prevVib;
        }
        fresh.EnsureInstanceBagMigratedAndValid();
        fresh.Save();

        GameData = fresh;
        ObserverManager<EventID>.PostEvent(EventID.OnResourcesChanged);
        ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
    }

    private void OnApplicationQuit()
    {
        GameData.Save();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && GameData != null)
        {
            GameData.Save();
        }
    }
}

[System.Serializable]
public struct EquipmentInstance
{
    public int uid;
    public int itemId;
    public int level;
}

[System.Serializable]
public class SecureGameData
{
    [SerializeField] private float _musicVolume = 0.5f;
    [SerializeField] private float _soundVolume = 0.5f;
    [SerializeField] private bool _vibration = true;

    [Header("Player Progression")]
    [SerializeField] private int _gold = 0;
    [SerializeField] private int _diamond = 0;
    [SerializeField] private int _playerLevel = 1;
    [SerializeField] private int _currentExp = 0;
    [SerializeField] private int _maxUnlockedLevel = 1;
    [SerializeField] private int[] _levelStars = new int[100];

    [Header("Meta Progression (Legacy Fields for Migration)")]
    [SerializeField] private int _bestEndlessRound = 0;
    [SerializeField] private int[] _talentLevels = new int[3];
    [SerializeField] private int[] _ownedEquipmentLevels = new int[12];
    [SerializeField] private int[] _equippedItemIds = new int[6] { -1, -1, -1, -1, -1, -1 };
    [SerializeField] private int _claimedRewardMask = 0;
    [SerializeField] private bool _starterGearGranted = false;

    [Header("Equipment Bag (24 Separate Instance Slots)")]
    [SerializeField] private List<EquipmentInstance> _inventoryItems = new List<EquipmentInstance>();
    [SerializeField] private int[] _equippedInstanceUids = new int[6] { -1, -1, -1, -1, -1, -1 };
    [SerializeField] private int _nextEquipmentUid = 1;
    [SerializeField] private bool _migratedToInstanceBag = false;
    [SerializeField] private int _diamondChestPity = 0;
    [SerializeField] private int _seenStoryFlags = 0;

    public const int STORY_FLAG_PROLOGUE = 0;
    public const int STORY_FLAG_BOSS_L05 = 1;
    public const int STORY_FLAG_BOSS_L10 = 2;
    public const int STORY_FLAG_BOSS_L15 = 3;
    public const int STORY_FLAG_BOSS_L20 = 4;
    public const int STORY_FLAG_EPILOGUE = 5;
    public const int STORY_FLAG_TUTORIAL_L01 = 6;

    public const int TALENT_COUNT = 3;
    public const int EQUIPMENT_COUNT = 24;
    public const int EQUIPMENT_SLOT_COUNT = 6;
    public const int MAX_BAG_CAPACITY = 24;

    // Ánh xạ 12 ID trang bị cũ sang 24 ID mới (Iron=0..5, Frost=6..11, Paladin=12..17, Dragon=18..23)
    private static readonly int[] LegacyToNewItemIdMap = new int[12]
    {
        0,  // 0: Iron Sword -> Iron Sword
        18, // 1: Dragon Blade -> Dragonflame Sword
        1,  // 2: Leather Vest -> Iron Plate
        13, // 3: Knight Plate -> Paladin Plate
        2,  // 4: Scout Helm -> Iron Helm
        14, // 5: Paladin Crown -> Paladin Crown
        3,  // 6: Swift Boots -> Iron Greaves
        9,  // 7: Wind Greaves -> Frost Greaves
        4,  // 8: Ruby Ring -> Silver Ring
        22, // 9: Phoenix Ring -> Phoenix Ring
        11, // 10: Guard Charm -> Frost Pendant
        17  // 11: Star Amulet -> Star Amulet
    };

    #region CONST
    private const float DEFAULT_MUSIC_VOLUME = 0.5f;
    private const float DEFAULT_SOUND_VOLUME = 0.5f;
    private const bool DEFAULT_VIBRATION = true;

    private const int DEFAULT_GOLD = 0;
    private const int DEFAULT_DIAMOND = 0;
    private const int DEFAULT_PLAYER_LEVEL = 1;
    private const int DEFAULT_EXP = 0;
    private const int DEFAULT_UNLOCKED_LEVEL = 1;
    #endregion

    #region PROPERTIES
    public float MusicVolume
    {
        get { return _musicVolume; }
        set { _musicVolume = value; }
    }

    public float SoundVolume
    {
        get { return _soundVolume; }
        set { _soundVolume = value; }
    }

    public bool Vibration
    {
        get { return _vibration; }
        set { _vibration = value; }
    }

    public int Gold { get => _gold; set => _gold = value; }
    public int Diamond { get => _diamond; set => _diamond = value; }
    public int PlayerLevel { get => _playerLevel; set => _playerLevel = value; }
    public int CurrentExp { get => _currentExp; set => _currentExp = value; }
    public int MaxUnlockedLevel { get => _maxUnlockedLevel; set => _maxUnlockedLevel = value; }
    public int BestEndlessRound { get => _bestEndlessRound; set => _bestEndlessRound = value; }
    public int DiamondChestPity { get => _diamondChestPity; set => _diamondChestPity = Mathf.Max(0, value); }
    public int SeenStoryFlags { get => _seenStoryFlags; set => _seenStoryFlags = value; }

    public int BagCount => _inventoryItems != null ? _inventoryItems.Count : 0;
    public int FreeBagSlots => Mathf.Max(0, MAX_BAG_CAPACITY - BagCount);
    public bool IsBagFull => FreeBagSlots <= 0;
    public IReadOnlyList<EquipmentInstance> InventoryItems
    {
        get
        {
            if (_inventoryItems == null) _inventoryItems = new List<EquipmentInstance>();
            return _inventoryItems;
        }
    }
    #endregion

    #region SAVE/LOAD

    private const eData SaveFileKey = eData.SecureGameData;

    public void Save()
    {
        var saveUtil = new SaveUtility<SecureGameData>();
        saveUtil.SaveData(SaveFileKey, this);
    }

    public void Load()
    {
        var saveUtil = new SaveUtility<SecureGameData>();
        SecureGameData loadedData = new SecureGameData();
        saveUtil.LoadData(SaveFileKey, ref loadedData);
        CopyFrom(loadedData);
    }

    private void CopyFrom(SecureGameData other)
    {
        if (other == null) return;

        this._musicVolume = other._musicVolume;
        this._soundVolume = other._soundVolume;
        this._vibration = other._vibration;

        this._gold = other._gold;
        this._diamond = other._diamond;
        this._playerLevel = other._playerLevel;
        this._currentExp = other._currentExp;
        this._maxUnlockedLevel = Mathf.Max(1, other._maxUnlockedLevel);

        if (other._levelStars != null)
        {
            this._levelStars = other._levelStars;
        }

        this._bestEndlessRound = Mathf.Max(0, other._bestEndlessRound);
        this._claimedRewardMask = other._claimedRewardMask;
        this._starterGearGranted = other._starterGearGranted;

        this._talentLevels = NormalizeIntArray(other._talentLevels, TALENT_COUNT, 0);
        this._ownedEquipmentLevels = NormalizeIntArray(other._ownedEquipmentLevels, 12, 0);
        this._equippedItemIds = NormalizeIntArray(other._equippedItemIds, EQUIPMENT_SLOT_COUNT, -1);

        this._inventoryItems = other._inventoryItems != null
            ? new List<EquipmentInstance>(other._inventoryItems)
            : new List<EquipmentInstance>();
        this._equippedInstanceUids = NormalizeIntArray(other._equippedInstanceUids, EQUIPMENT_SLOT_COUNT, -1);
        this._nextEquipmentUid = Mathf.Max(1, other._nextEquipmentUid);
        this._migratedToInstanceBag = other._migratedToInstanceBag;
        this._diamondChestPity = Mathf.Max(0, other._diamondChestPity);
        this._seenStoryFlags = other._seenStoryFlags;

        EnsureInstanceBagMigratedAndValid();
    }

    private static int[] NormalizeIntArray(int[] source, int targetLength, int defaultValue)
    {
        int[] result = new int[targetLength];
        for (int i = 0; i < targetLength; i++) result[i] = defaultValue;
        if (source != null)
        {
            int len = Mathf.Min(source.Length, targetLength);
            for (int i = 0; i < len; i++) result[i] = source[i];
        }
        return result;
    }

    public void EnsureInstanceBagMigratedAndValid()
    {
        if (_inventoryItems == null) _inventoryItems = new List<EquipmentInstance>();
        if (_equippedInstanceUids == null || _equippedInstanceUids.Length != EQUIPMENT_SLOT_COUNT)
        {
            _equippedInstanceUids = NormalizeIntArray(_equippedInstanceUids, EQUIPMENT_SLOT_COUNT, -1);
        }

        if (!_migratedToInstanceBag)
        {
            _migratedToInstanceBag = true;
            _inventoryItems.Clear();
            _nextEquipmentUid = 1;
            for (int s = 0; s < EQUIPMENT_SLOT_COUNT; s++) _equippedInstanceUids[s] = -1;

            // Chuyển đổi an toàn toàn bộ trang bị đã sở hữu từ bản save cũ sang từng ô rời
            Dictionary<int, int> oldIdToNewUid = new Dictionary<int, int>();
            if (_ownedEquipmentLevels != null)
            {
                for (int oldId = 0; oldId < _ownedEquipmentLevels.Length && oldId < LegacyToNewItemIdMap.Length; oldId++)
                {
                    int lv = _ownedEquipmentLevels[oldId];
                    if (lv <= 0 || _inventoryItems.Count >= MAX_BAG_CAPACITY) continue;

                    int mappedId = LegacyToNewItemIdMap[oldId];
                    int uid = _nextEquipmentUid++;
                    _inventoryItems.Add(new EquipmentInstance
                    {
                        uid = uid,
                        itemId = mappedId,
                        level = Mathf.Clamp(lv, 1, MetaProgressionSystem.MAX_EQUIPMENT_LEVEL)
                    });
                    oldIdToNewUid[oldId] = uid;
                }
            }

            if (_equippedItemIds != null)
            {
                for (int slot = 0; slot < EQUIPMENT_SLOT_COUNT && slot < _equippedItemIds.Length; slot++)
                {
                    int oldEquippedId = _equippedItemIds[slot];
                    if (oldEquippedId >= 0 && oldIdToNewUid.TryGetValue(oldEquippedId, out int migratedUid))
                    {
                        _equippedInstanceUids[slot] = migratedUid;
                    }
                }
            }
        }

        // Lọc các phần tử lỗi/hết hạn và đồng bộ _nextEquipmentUid
        int maxUidSeen = 0;
        for (int i = _inventoryItems.Count - 1; i >= 0; i--)
        {
            EquipmentInstance inst = _inventoryItems[i];
            if (inst.uid <= 0 || inst.itemId < 0 || inst.itemId >= EQUIPMENT_COUNT || inst.level <= 0)
            {
                _inventoryItems.RemoveAt(i);
                continue;
            }
            if (inst.uid > maxUidSeen) maxUidSeen = inst.uid;
        }
        if (_inventoryItems.Count > MAX_BAG_CAPACITY)
        {
            _inventoryItems.RemoveRange(MAX_BAG_CAPACITY, _inventoryItems.Count - MAX_BAG_CAPACITY);
        }
        if (_nextEquipmentUid <= maxUidSeen) _nextEquipmentUid = maxUidSeen + 1;

        // Xóa tham chiếu ô đang mặc nếu instance không còn tồn tại trong túi
        for (int slot = 0; slot < EQUIPMENT_SLOT_COUNT; slot++)
        {
            int uid = _equippedInstanceUids[slot];
            if (uid < 0) continue;
            if (!TryGetEquipmentInstance(uid, out EquipmentInstance inst) ||
                (int)MetaProgressionSystem.Equipments[inst.itemId].Slot != slot)
            {
                _equippedInstanceUids[slot] = -1;
            }
        }

        EnsureStarterGear();
    }

    private void EnsureStarterGear()
    {
        if (!_starterGearGranted)
        {
            _starterGearGranted = true;
            if (_inventoryItems.Count == 0)
            {
                int starterUid = AddEquipmentInstance(0, 1, saveAndNotify: false);
                if (starterUid > 0 && _equippedInstanceUids != null && _equippedInstanceUids.Length > 0 && _equippedInstanceUids[0] < 0)
                {
                    _equippedInstanceUids[0] = starterUid;
                }
            }
        }
    }

    public void ClearAllData()
    {
        SaveGameManager.DeleteSave(SaveFileKey);
        Reset();
    }

    private void Reset()
    {
        _musicVolume = DEFAULT_MUSIC_VOLUME;
        _soundVolume = DEFAULT_SOUND_VOLUME;
        _vibration = DEFAULT_VIBRATION;

        _gold = DEFAULT_GOLD;
        _diamond = DEFAULT_DIAMOND;
        _playerLevel = DEFAULT_PLAYER_LEVEL;
        _currentExp = DEFAULT_EXP;
        _maxUnlockedLevel = DEFAULT_UNLOCKED_LEVEL;
        _levelStars = new int[100];

        _bestEndlessRound = 0;
        _talentLevels = new int[TALENT_COUNT];
        _ownedEquipmentLevels = new int[12];
        _equippedItemIds = new int[EQUIPMENT_SLOT_COUNT] { -1, -1, -1, -1, -1, -1 };
        _claimedRewardMask = 0;
        _starterGearGranted = false;

        _inventoryItems = new List<EquipmentInstance>();
        _equippedInstanceUids = new int[EQUIPMENT_SLOT_COUNT] { -1, -1, -1, -1, -1, -1 };
        _nextEquipmentUid = 1;
        _migratedToInstanceBag = true;
        _diamondChestPity = 0;

        EnsureStarterGear();
    }

    #endregion

    #region LOGIC PROGRESSION

    public void AddResources(int addGold, int addDiamond, int addExp)
    {
        _gold = Mathf.Max(0, _gold + addGold);
        _diamond = Mathf.Max(0, _diamond + addDiamond);
        _currentExp = Mathf.Max(0, _currentExp + addExp);

        int maxExpForCurrentLevel = _playerLevel * 100;
        while (_currentExp >= maxExpForCurrentLevel)
        {
            _currentExp -= maxExpForCurrentLevel;
            _playerLevel++;
            maxExpForCurrentLevel = _playerLevel * 100;
        }

        ObserverManager<EventID>.PostEvent(EventID.OnResourcesChanged);
    }

    public bool TrySpendGold(int amount)
    {
        if (amount < 0 || _gold < amount) return false;
        _gold -= amount;
        Save();
        ObserverManager<EventID>.PostEvent(EventID.OnResourcesChanged);
        return true;
    }

    public bool TrySpendDiamond(int amount)
    {
        if (amount < 0 || _diamond < amount) return false;
        _diamond -= amount;
        Save();
        ObserverManager<EventID>.PostEvent(EventID.OnResourcesChanged);
        return true;
    }

    public void UpdateBestEndlessRound(int clearedRounds)
    {
        if (clearedRounds > _bestEndlessRound)
        {
            _bestEndlessRound = clearedRounds;
        }
    }

    public int GetTotalStars()
    {
        if (_levelStars == null) return 0;
        int total = 0;
        for (int i = 0; i < _levelStars.Length; i++) total += Mathf.Clamp(_levelStars[i], 0, 3);
        return total;
    }

    public int GetTalentLevel(int talentIndex)
    {
        if (_talentLevels == null) _talentLevels = new int[TALENT_COUNT];
        if (talentIndex < 0 || talentIndex >= _talentLevels.Length) return 0;
        return _talentLevels[talentIndex];
    }

    public void SetTalentLevel(int talentIndex, int level)
    {
        if (_talentLevels == null) _talentLevels = new int[TALENT_COUNT];
        if (talentIndex < 0 || talentIndex >= _talentLevels.Length) return;
        _talentLevels[talentIndex] = Mathf.Max(0, level);
        Save();
        ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
    }

    // ---- 24-Slot Instance Equipment Bag API (không cộng dồn bản sao) ----

    public bool TryGetEquipmentInstance(int uid, out EquipmentInstance instance)
    {
        if (_inventoryItems != null && uid > 0)
        {
            for (int i = 0; i < _inventoryItems.Count; i++)
            {
                if (_inventoryItems[i].uid == uid)
                {
                    instance = _inventoryItems[i];
                    return true;
                }
            }
        }
        instance = default;
        return false;
    }

    public int AddEquipmentInstance(int itemId, int level = 1, bool saveAndNotify = true)
    {
        if (_inventoryItems == null) _inventoryItems = new List<EquipmentInstance>();
        if (itemId < 0 || itemId >= EQUIPMENT_COUNT) return -1;
        if (_inventoryItems.Count >= MAX_BAG_CAPACITY) return -1;

        int uid = _nextEquipmentUid++;
        _inventoryItems.Add(new EquipmentInstance
        {
            uid = uid,
            itemId = itemId,
            level = Mathf.Clamp(level, 1, MetaProgressionSystem.MAX_EQUIPMENT_LEVEL)
        });

        if (saveAndNotify)
        {
            Save();
            ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
        }
        return uid;
    }

    public bool RemoveEquipmentInstance(int uid, bool saveAndNotify = true)
    {
        if (_inventoryItems == null || uid <= 0) return false;

        int foundIdx = -1;
        for (int i = 0; i < _inventoryItems.Count; i++)
        {
            if (_inventoryItems[i].uid == uid)
            {
                foundIdx = i;
                break;
            }
        }
        if (foundIdx < 0) return false;

        _inventoryItems.RemoveAt(foundIdx);

        if (_equippedInstanceUids != null)
        {
            for (int s = 0; s < _equippedInstanceUids.Length; s++)
            {
                if (_equippedInstanceUids[s] == uid)
                {
                    _equippedInstanceUids[s] = -1;
                }
            }
        }

        if (saveAndNotify)
        {
            Save();
            ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
        }
        return true;
    }

    public bool SetEquipmentInstanceLevel(int uid, int newLevel, bool saveAndNotify = true)
    {
        if (_inventoryItems == null || uid <= 0) return false;
        for (int i = 0; i < _inventoryItems.Count; i++)
        {
            if (_inventoryItems[i].uid == uid)
            {
                EquipmentInstance inst = _inventoryItems[i];
                inst.level = Mathf.Clamp(newLevel, 1, MetaProgressionSystem.MAX_EQUIPMENT_LEVEL);
                _inventoryItems[i] = inst;
                if (saveAndNotify)
                {
                    Save();
                    ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
                }
                return true;
            }
        }
        return false;
    }

    public int GetEquippedInstanceUid(int slotIndex)
    {
        if (_equippedInstanceUids == null) _equippedInstanceUids = NormalizeIntArray(null, EQUIPMENT_SLOT_COUNT, -1);
        if (slotIndex < 0 || slotIndex >= _equippedInstanceUids.Length) return -1;
        return _equippedInstanceUids[slotIndex];
    }

    public int GetEquippedItemId(int slotIndex)
    {
        int uid = GetEquippedInstanceUid(slotIndex);
        if (uid > 0 && TryGetEquipmentInstance(uid, out EquipmentInstance inst))
        {
            return inst.itemId;
        }
        return -1;
    }

    public bool IsInstanceEquipped(int uid)
    {
        if (uid <= 0 || _equippedInstanceUids == null) return false;
        for (int i = 0; i < _equippedInstanceUids.Length; i++)
        {
            if (_equippedInstanceUids[i] == uid) return true;
        }
        return false;
    }

    public void SetEquippedInstanceUid(int slotIndex, int uid, bool saveAndNotify = true)
    {
        if (_equippedInstanceUids == null) _equippedInstanceUids = NormalizeIntArray(null, EQUIPMENT_SLOT_COUNT, -1);
        if (slotIndex < 0 || slotIndex >= _equippedInstanceUids.Length) return;
        _equippedInstanceUids[slotIndex] = uid;
        if (saveAndNotify)
        {
            Save();
            ObserverManager<EventID>.PostEvent(EventID.OnMetaProgressionChanged);
        }
    }

    public int CountInstancesOfItem(int itemId, bool excludeEquipped = false)
    {
        if (_inventoryItems == null) return 0;
        int count = 0;
        for (int i = 0; i < _inventoryItems.Count; i++)
        {
            if (_inventoryItems[i].itemId != itemId) continue;
            if (excludeEquipped && IsInstanceEquipped(_inventoryItems[i].uid)) continue;
            count++;
        }
        return count;
    }

    public bool HasSeenStoryFlag(int bitIndex)
    {
        if (bitIndex < 0 || bitIndex >= 31) return false;
        return (_seenStoryFlags & (1 << bitIndex)) != 0;
    }

    public void MarkStoryFlagSeen(int bitIndex, bool save = true)
    {
        if (bitIndex < 0 || bitIndex >= 31) return;
        int next = _seenStoryFlags | (1 << bitIndex);
        if (next == _seenStoryFlags) return;
        _seenStoryFlags = next;
        if (save) Save();
    }

    public bool IsRewardClaimed(int milestoneIndex)
    {
        if (milestoneIndex < 0 || milestoneIndex >= 31) return false;
        return (_claimedRewardMask & (1 << milestoneIndex)) != 0;
    }

    public void MarkRewardClaimed(int milestoneIndex)
    {
        if (milestoneIndex < 0 || milestoneIndex >= 31) return;
        _claimedRewardMask |= (1 << milestoneIndex);
        Save();
        ObserverManager<EventID>.PostEvent(EventID.OnResourcesChanged);
    }

    public void UnlockNextLevel(int currentLevelId)
    {
        if (currentLevelId >= _maxUnlockedLevel)
        {
            _maxUnlockedLevel = currentLevelId + 1;
        }
    }

    public int GetMaxUnlockedChapter(int levelsPerChapter = 5, int totalChapters = 4)
    {
        int safePerChapter = Mathf.Max(1, levelsPerChapter);
        int chapter = ((Mathf.Max(1, _maxUnlockedLevel) - 1) / safePerChapter) + 1;
        return Mathf.Clamp(chapter, 1, Mathf.Max(1, totalChapters));
    }

    /// <summary>
    /// Lưu số sao cao nhất cho màn chơi (levelId là 1-based từ LevelConfig.LevelID).
    /// </summary>
    public void SaveLevelStar(int levelId, int starCount)
    {
        if (_levelStars == null)
            _levelStars = new int[100];

        int index = levelId - 1;
        if (index >= 0 && index < _levelStars.Length)
        {
            int clampedStars = Mathf.Clamp(starCount, 0, 3);
            if (clampedStars > _levelStars[index])
            {
                _levelStars[index] = clampedStars;
            }
        }
    }

    /// <summary>
    /// Lấy số sao đã đạt của màn chơi (levelIndex là 0-based từ LevelUI).
    /// </summary>
    public int GetLevelStar(int levelIndex)
    {
        if (_levelStars != null && levelIndex >= 0 && levelIndex < _levelStars.Length)
        {
            return _levelStars[levelIndex];
        }
        return 0;
    }

    #endregion
}
