using UnityEngine;

public class GameModeManager : Singleton<GameModeManager>
{
    [Header("Current Mode")]
    [SerializeField] private GameModeType currentMode = GameModeType.Level;
    public GameModeType CurrentMode => currentMode;

    [Header("Level Progress")]
    [SerializeField] private ChapterConfigSO currentChapterConfig;
    public ChapterConfigSO CurrentChapterConfig => currentChapterConfig;

    [SerializeField] private LevelConfig currentLevelConfig;
    public LevelConfig CurrentLevelConfig => currentLevelConfig;

    public void SetGameMode(GameModeType mode)
    {
        currentMode = mode;
    }

    public void SetChapterConfig(ChapterConfigSO chapter)
    {
        currentChapterConfig = chapter;
    }

    public void SetLevelConfig(LevelConfig config)
    {
        currentLevelConfig = config;
    }
}
