using UnityEditor;
using UnityEngine;

/// <summary>
/// Cong cu Unity Editor ho tro xoa trang file save de test lai tu dau trong 1 click.
/// </summary>
public static class DevSaveResetTool
{
    [MenuItem("Tools/Hero Adventure/Reset Save Data (Fresh Run)")]
    public static void ResetSaveDataFromEditor()
    {
        if (Application.isPlaying && DataManager.Instance != null)
        {
            DataManager.Instance.ResetAllProgress(preserveAudioSettings: true);
            FirstBattleTutorialOverlay.HideImmediate();
            GameSceneManager.Instance?.ShowMainMenu();
            Debug.Log("[DevSaveResetTool] Da reset sach Save ngay trong Play Mode!");
            return;
        }

        SaveGameManager.DeleteAllSave();
        PlayerPrefs.DeleteKey("HeroAdventure_LastAnimatedChapter");
        PlayerPrefs.Save();
        Debug.Log($"[DevSaveResetTool] Da xoa toan bo file save (.dat) trong {Application.persistentDataPath}. Vao Play Mode se bat dau lai tu Lv.1 + Prologue + Tutorial Ai 1!");
    }
}
