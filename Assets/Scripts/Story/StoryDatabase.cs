using System;
using UnityEngine;

public enum StoryEventId
{
    Prologue = 0,
    BossChapter1 = 1,
    BossChapter2 = 2,
    BossChapter3 = 3,
    BossChapter4 = 4,
    Epilogue = 5
}

public enum StorySpeakerSide
{
    Center = 0,
    LeftHero = 1,
    RightEnemy = 2
}

public struct StoryLine
{
    public string Speaker;
    public StorySpeakerSide Side;
    public Color NameColor;
    public string PortraitResourceSO;
    public string BackdropResourcePath;
    public string Text;
}

public struct StorySequenceData
{
    public StoryEventId Id;
    public int SeenFlagBit;
    public int UnlockRequiredMaxLevel;
    public bool IsChronicleCard;
    public bool ShowJourneyStatsOnEnd;
    public string Title;
    public string ArchiveSubtitle;
    public Color AccentColor;
    public StoryLine[] Lines;
}

/// <summary>
/// Kho kich ban cot truyen cho 4 Chuong cua Hero's Adventure (Prologue, thoai 4 Boss L05/L10/L15/L20, Epilogue Ai 20).
/// Toan bo noi dung su dung ky tu ASCII chuan de hien thi sac net 100% tren font pixel m5x7 SDF.
/// </summary>
public static class StoryDatabase
{
    private const string HeroSO = "SO/CharacterInfo/Player1";
    private const string Boss1SO = "SO/CharacterInfo/Golem";
    private const string Boss2SO = "SO/CharacterInfo/DesertBoss";
    private const string Boss3SO = "SO/CharacterInfo/CrimsonDragonBoss";
    private const string Boss4SO = "SO/CharacterInfo/DemonKingBoss";

    private static readonly Color ColorNarrator = new Color(0.56f, 0.86f, 1.00f, 1f);
    private static readonly Color ColorHero = new Color(0.99f, 0.84f, 0.38f, 1f);
    private static readonly Color ColorBoss1 = new Color(0.76f, 0.84f, 0.64f, 1f);
    private static readonly Color ColorBoss2 = new Color(0.76f, 0.56f, 1.00f, 1f);
    private static readonly Color ColorBoss3 = new Color(1.00f, 0.46f, 0.24f, 1f);
    private static readonly Color ColorBoss4 = new Color(0.38f, 0.90f, 1.00f, 1f);

    public static readonly StorySequenceData[] AllSequences = new StorySequenceData[]
    {
        new StorySequenceData
        {
            Id = StoryEventId.Prologue,
            SeenFlagBit = SecureGameData.STORY_FLAG_PROLOGUE,
            UnlockRequiredMaxLevel = 1,
            IsChronicleCard = true,
            ShowJourneyStatsOnEnd = false,
            Title = "THE KING'S DECREE",
            ArchiveSubtitle = "Prologue - Call to Arms",
            AccentColor = ColorHero,
            Lines = new StoryLine[]
            {
                new StoryLine
                {
                    Speaker = "ROYAL CHRONICLE",
                    Side = StorySpeakerSide.Center,
                    NameColor = ColorNarrator,
                    BackdropResourcePath = "BattleBGs/BattleBG_Ch4_Citadel",
                    Text = "After a century of silence, the Demon King has awakened inside the Dark Citadel. Three warlords now seal every road across the realm."
                },
                new StoryLine
                {
                    Speaker = "ROYAL CHRONICLE",
                    Side = StorySpeakerSide.Center,
                    NameColor = ColorNarrator,
                    BackdropResourcePath = "BattleBGs/BattleBG_Ch1_Forest",
                    Text = "The King's decree echoes through the kingdom: whoever shatters the Frontier Siege, crosses the Desert and Volcano, and slays the Demon King shall save the realm."
                },
                new StoryLine
                {
                    Speaker = "VANGUARD KNIGHT",
                    Side = StorySpeakerSide.LeftHero,
                    NameColor = ColorHero,
                    PortraitResourceSO = HeroSO,
                    BackdropResourcePath = "BattleBGs/BattleBG_Ch1_Forest",
                    Text = "My blade and the ancient rune board are ready. Match the runes, forge stronger steel, and march straight to the Dark Citadel!"
                }
            }
        },

        new StorySequenceData
        {
            Id = StoryEventId.BossChapter1,
            SeenFlagBit = SecureGameData.STORY_FLAG_BOSS_L05,
            UnlockRequiredMaxLevel = 5,
            IsChronicleCard = false,
            ShowJourneyStatsOnEnd = false,
            Title = "CHAPTER 1 BOSS",
            ArchiveSubtitle = "Stage 5 - Ancient Golem",
            AccentColor = ColorBoss1,
            Lines = new StoryLine[]
            {
                new StoryLine
                {
                    Speaker = "ANCIENT GOLEM",
                    Side = StorySpeakerSide.RightEnemy,
                    NameColor = ColorBoss1,
                    PortraitResourceSO = Boss1SO,
                    Text = "NO MORTAL PASSES THE FRONTIER GATE. MY BOULDER SMASH WILL CRUSH YOUR RUNES INTO DUST!"
                },
                new StoryLine
                {
                    Speaker = "VANGUARD KNIGHT",
                    Side = StorySpeakerSide.LeftHero,
                    NameColor = ColorHero,
                    PortraitResourceSO = HeroSO,
                    Text = "Tough stone hide... I will keep my Shield up and unleash Mana Skills to crack it open!"
                }
            }
        },

        new StorySequenceData
        {
            Id = StoryEventId.BossChapter2,
            SeenFlagBit = SecureGameData.STORY_FLAG_BOSS_L10,
            UnlockRequiredMaxLevel = 10,
            IsChronicleCard = false,
            ShowJourneyStatsOnEnd = false,
            Title = "CHAPTER 2 BOSS",
            ArchiveSubtitle = "Stage 10 - Desert Overlord",
            AccentColor = ColorBoss2,
            Lines = new StoryLine[]
            {
                new StoryLine
                {
                    Speaker = "DESERT OVERLORD",
                    Side = StorySpeakerSide.RightEnemy,
                    NameColor = ColorBoss2,
                    PortraitResourceSO = Boss2SO,
                    Text = "The sands obey my reaper's curse. Let us see how you fight when your precious runes are chained in darkness!"
                },
                new StoryLine
                {
                    Speaker = "VANGUARD KNIGHT",
                    Side = StorySpeakerSide.LeftHero,
                    NameColor = ColorHero,
                    PortraitResourceSO = HeroSO,
                    Text = "Curse Locks! Matching gems right next to the chains will shatter his seal. Time to break the desert storm!"
                }
            }
        },

        new StorySequenceData
        {
            Id = StoryEventId.BossChapter3,
            SeenFlagBit = SecureGameData.STORY_FLAG_BOSS_L15,
            UnlockRequiredMaxLevel = 15,
            IsChronicleCard = false,
            ShowJourneyStatsOnEnd = false,
            Title = "CHAPTER 3 BOSS",
            ArchiveSubtitle = "Stage 15 - Crimson Dragon",
            AccentColor = ColorBoss3,
            Lines = new StoryLine[]
            {
                new StoryLine
                {
                    Speaker = "CRIMSON DRAGON",
                    Side = StorySpeakerSide.RightEnemy,
                    NameColor = ColorBoss3,
                    PortraitResourceSO = Boss3SO,
                    Text = "A tiny knight dares climb my caldera? My Inferno Cross will ignite your board and burn you to ash!"
                },
                new StoryLine
                {
                    Speaker = "VANGUARD KNIGHT",
                    Side = StorySpeakerSide.LeftHero,
                    NameColor = ColorHero,
                    PortraitResourceSO = HeroSO,
                    Text = "If I clear those Burning Gems before their timer hits zero, I can defuse the blast and strike back!"
                }
            }
        },

        new StorySequenceData
        {
            Id = StoryEventId.BossChapter4,
            SeenFlagBit = SecureGameData.STORY_FLAG_BOSS_L20,
            UnlockRequiredMaxLevel = 20,
            IsChronicleCard = false,
            ShowJourneyStatsOnEnd = false,
            Title = "FINAL BOSS",
            ArchiveSubtitle = "Stage 20 - Demon King",
            AccentColor = ColorBoss4,
            Lines = new StoryLine[]
            {
                new StoryLine
                {
                    Speaker = "DEMON KING",
                    Side = StorySpeakerSide.RightEnemy,
                    NameColor = ColorBoss4,
                    PortraitResourceSO = Boss4SO,
                    Text = "So the King's little champion reached my throne. Every corrupted rune on your board feeds my Soul Dominion."
                },
                new StoryLine
                {
                    Speaker = "VANGUARD KNIGHT",
                    Side = StorySpeakerSide.LeftHero,
                    NameColor = ColorHero,
                    PortraitResourceSO = HeroSO,
                    Text = "Then I will purify your cursed runes, drain your barrier, and end your reign right here!"
                },
                new StoryLine
                {
                    Speaker = "DEMON KING",
                    Side = StorySpeakerSide.RightEnemy,
                    NameColor = ColorBoss4,
                    PortraitResourceSO = Boss4SO,
                    Text = "Bold words. Witness the true wrath of the Dark Citadel!"
                }
            }
        },

        new StorySequenceData
        {
            Id = StoryEventId.Epilogue,
            SeenFlagBit = SecureGameData.STORY_FLAG_EPILOGUE,
            UnlockRequiredMaxLevel = 21,
            IsChronicleCard = true,
            ShowJourneyStatsOnEnd = true,
            Title = "DAWN OVER THE REALM",
            ArchiveSubtitle = "Epilogue - Campaign Cleared",
            AccentColor = ColorHero,
            Lines = new StoryLine[]
            {
                new StoryLine
                {
                    Speaker = "ROYAL CHRONICLE",
                    Side = StorySpeakerSide.Center,
                    NameColor = ColorNarrator,
                    BackdropResourcePath = "BattleBGs/BattleBG_Ch4_Citadel",
                    Text = "With a final blinding strike, the Demon King's dark crown shatters. The cursed sky over the Dark Citadel breaks open to golden sunlight."
                },
                new StoryLine
                {
                    Speaker = "VANGUARD KNIGHT",
                    Side = StorySpeakerSide.LeftHero,
                    NameColor = ColorHero,
                    PortraitResourceSO = HeroSO,
                    BackdropResourcePath = "BattleBGs/BattleBG_Ch1_Forest",
                    Text = "From the Frontier Forest to the Citadel throne... the realm is free at last. Every battle forged us into legends."
                },
                new StoryLine
                {
                    Speaker = "ROYAL CHRONICLE",
                    Side = StorySpeakerSide.Center,
                    NameColor = ColorHero,
                    BackdropResourcePath = "BattleBGs/BattleBG_Ch1_Forest",
                    Text = "Bells ring across all four lands in honor of the Hero of the Realm. Yet deeper trials still await in Endless Mode for those who seek perfection!"
                }
            }
        }
    };

    public static bool TryGetSequence(StoryEventId id, out StorySequenceData data)
    {
        for (int i = 0; i < AllSequences.Length; i++)
        {
            if (AllSequences[i].Id == id)
            {
                data = AllSequences[i];
                return true;
            }
        }
        data = default;
        return false;
    }

    public static bool TryGetBossEventForLevel(int levelId, out StoryEventId eventId)
    {
        switch (levelId)
        {
            case 5:  eventId = StoryEventId.BossChapter1; return true;
            case 10: eventId = StoryEventId.BossChapter2; return true;
            case 15: eventId = StoryEventId.BossChapter3; return true;
            case 20: eventId = StoryEventId.BossChapter4; return true;
            default: eventId = StoryEventId.Prologue; return false;
        }
    }

    public static bool IsUnlockedForReplay(StorySequenceData seq, SecureGameData data)
    {
        if (data == null) return seq.Id == StoryEventId.Prologue;
        if (seq.Id == StoryEventId.Prologue) return true;
        if (data.HasSeenStoryFlag(seq.SeenFlagBit)) return true;
        return data.MaxUnlockedLevel >= seq.UnlockRequiredMaxLevel;
    }

    public static Sprite LoadPortraitSprite(string soResourcePath)
    {
        if (string.IsNullOrEmpty(soResourcePath)) return null;
        CharacterInfoSO so = Resources.Load<CharacterInfoSO>(soResourcePath);
        if (so == null) return null;
        return so.portraitSprite != null ? so.portraitSprite : so.defaultCharacterSprite;
    }

    public static Sprite LoadBackdropSprite(string resourcePath)
    {
        if (string.IsNullOrEmpty(resourcePath)) return null;
        Sprite sp = Resources.Load<Sprite>(resourcePath);
        if (sp != null) return sp;
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null) return null;
        tex.filterMode = FilterMode.Point;
        return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
    }
}
