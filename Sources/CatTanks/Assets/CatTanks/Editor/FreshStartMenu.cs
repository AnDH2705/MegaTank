using UnityEditor;

namespace CatTanks.Editor
{
    // Bật: mỗi lần bấm Play trong Editor, game bắt đầu bằng hồ sơ mới (chỉ số và mở khóa như người chơi mới).
    // Tắt: Play dùng tiếp hồ sơ đã lưu. Bản build không bị ảnh hưởng.
    static class FreshStartMenu
    {
        const string Path = "CatTanks/Chơi lại từ đầu mỗi lần Play";

        [MenuItem(Path)]
        static void Toggle() => EditorPrefs.SetBool(CatTanksGame.FreshStartPref, !EditorPrefs.GetBool(CatTanksGame.FreshStartPref, true));

        [MenuItem(Path, true)]
        static bool Validate()
        {
            Menu.SetChecked(Path, EditorPrefs.GetBool(CatTanksGame.FreshStartPref, true));
            return true;
        }

        // Bật: Play trong Editor không chạy hướng dẫn tân thủ (kể cả với hồ sơ mới). Mặc định tắt.
        const string SkipTutorialPath = "CatTanks/Bỏ qua hướng dẫn tân thủ khi Play";

        [MenuItem(SkipTutorialPath)]
        static void ToggleSkipTutorial() => EditorPrefs.SetBool(CatTanksGame.SkipTutorialPref, !EditorPrefs.GetBool(CatTanksGame.SkipTutorialPref, false));

        [MenuItem(SkipTutorialPath, true)]
        static bool ValidateSkipTutorial()
        {
            Menu.SetChecked(SkipTutorialPath, EditorPrefs.GetBool(CatTanksGame.SkipTutorialPref, false));
            return true;
        }
    }
}
