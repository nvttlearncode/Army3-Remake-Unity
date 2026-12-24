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

        public EquipmentCatalog Catalog { get; private set; }
        public PlayerProfile Profile { get; private set; }
        public GameScreen CurrentScreen { get; private set; }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Catalog = EquipmentCatalog.CreatePrototype();
            Profile = PlayerProfile.CreatePrototype(Catalog);
            ShowLobby();
        }

        public void ShowLobby()
        {
            ReplaceScreen("Lobby Screen");
            CurrentScreen = GameScreen.Lobby;
            var lobby = _activeScreen.AddComponent<LobbyController>();
            lobby.Initialize(this, Catalog, Profile);
        }

        public void StartTraining()
        {
            ReplaceScreen("Training Battle Screen");
            CurrentScreen = GameScreen.TrainingBattle;
            var battle = _activeScreen.AddComponent<PrototypeBattleController>();
            battle.Initialize(this, Catalog, Profile);
        }

        private void ReplaceScreen(string screenName)
        {
            if (_activeScreen != null) Destroy(_activeScreen);
            _activeScreen = new GameObject(screenName);
            _activeScreen.transform.SetParent(transform, false);
        }
    }
}
