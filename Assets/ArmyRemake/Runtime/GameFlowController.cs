using System;
using System.IO;
using ArmyRemake.Core;
using UnityEngine;

namespace ArmyRemake.Runtime
{
    public enum GameScreen
    {
        Lobby,
        TrainingBattle
    }

    public sealed class GameFlowController : MonoBehaviour
    {
        private GameObject _activeScreen;
        private SaveFile _saveFile;
        private bool _canSave = true;

        public EquipmentCatalog Catalog { get; private set; }
        public PlayerProfile Profile { get; private set; }
        public GameSettings Settings { get; private set; }
        /// <summary>Lý do chưa lưu được tiến trình, null khi mọi thứ đã lưu.</summary>
        public string SaveError { get; private set; }
        public GameScreen CurrentScreen { get; private set; }

        private void Awake()
        {
            Time.fixedDeltaTime = 1f / 60f;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Catalog = EquipmentCatalog.CreatePrototype();
            LoadProgress();
            Profile.Changed += SaveProgress;
            ApplySettings();
            ShowLobby();
        }

        public void ShowLobby()
        {
            ReplaceScreen("Lobby Screen");
            CurrentScreen = GameScreen.Lobby;
            var lobby = _activeScreen.AddComponent<LobbyController>();
            lobby.Initialize(this, Catalog, Profile, Settings);
        }

        public void StartTraining()
        {
            ReplaceScreen("Training Battle Screen");
            CurrentScreen = GameScreen.TrainingBattle;
            var battle = _activeScreen.AddComponent<PrototypeBattleController>();
            battle.Initialize(this, Catalog, Profile, Settings);
        }

        public bool CanRetrySave => _canSave;

        public void SaveSettings()
        {
            ApplySettings();
            SaveProgress();
        }

        private void ApplySettings()
        {
            Settings.Normalize();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Settings.TargetFrameRate;
        }

        private void LoadProgress()
        {
            _saveFile = new SaveFile(
                Path.Combine(Application.persistentDataPath, "save.json"),
                data => JsonUtility.ToJson(data, true),
                JsonUtility.FromJson<SaveData>);
            SaveData saved = null;
            try
            {
                saved = _saveFile.Read();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _canSave = false;
                SaveError = "Không đọc được file lưu. Tiến trình phiên này sẽ không được lưu.";
                Debug.LogWarning("Không đọc được save, tiến trình phiên này sẽ không được lưu: " + exception.Message);
            }
            Profile = saved == null ? PlayerProfile.CreatePrototype(Catalog) : PlayerProfile.FromSave(saved, Catalog);
            Settings = saved?.Settings ?? new GameSettings();
        }

        public void SaveProgress()
        {
            if (!_canSave) return;
            try
            {
                _saveFile.Write(Profile.ToSave(Settings));
                SaveError = null;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                SaveError = "Chưa lưu được tiến trình. Hãy kiểm tra dung lượng trống rồi thử lại.";
                Debug.LogWarning("Không ghi được save: " + exception.Message);
            }
        }

        private void ReplaceScreen(string screenName)
        {
            if (_activeScreen != null) Destroy(_activeScreen);
            _activeScreen = new GameObject(screenName);
            _activeScreen.transform.SetParent(transform, false);
        }
    }
}
