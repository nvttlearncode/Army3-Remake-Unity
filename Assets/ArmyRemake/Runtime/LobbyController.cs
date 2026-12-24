using System.Collections.Generic;
using ArmyRemake.Core;
using UnityEngine;

namespace ArmyRemake.Runtime
{
    public enum LobbyPanel
    {
        None,
        MainMenu,
        NpcMenu,
        Shop,
        Inventory,
        Profile,
        Potential,
        Missions,
        Battle,
        Upgrade,
        GemFusion,
        Settings
    }

    public sealed class LobbyController : MonoBehaviour
    {
        private const float RoadY = -2.55f;
        private const float MinX = -17.5f;
        private const float MaxX = 17.5f;

        private readonly List<LobbyNpcView> _npcs = new();
        private GameFlowController _flow;
        private EquipmentCatalog _catalog;
        private PlayerProfile _profile;
        private GameSettings _settings;
        private Camera _camera;
        private PrototypeAvatarView _player;
        private LobbyPanel _panel;
        private LobbyNpcView _activeNpc;
        private EquipmentSlot _shopSlot = EquipmentSlot.Head;
        private EquipmentDefinition _selectedItem;
        private string _notice = "Đi dọc con đường và gặp bốn sĩ quan trong sảnh.";
        private GUIStyle _label;
        private GUIStyle _title;
        private GUIStyle _button;
        private GUIStyle _smallButton;
        private bool _initialized;
        private bool _transitioning;

        public void Initialize(GameFlowController flow, EquipmentCatalog catalog, PlayerProfile profile, GameSettings settings)
        {
            _settings = settings;
            _flow = flow;
            _catalog = catalog;
            _profile = profile;
            BuildLobby();
            _initialized = true;
        }

        private void BuildLobby()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                _camera = cameraObject.AddComponent<Camera>();
            }
            _camera.orthographic = true;
            _camera.orthographicSize = 6.75f;
            _camera.backgroundColor = new Color(0.40f, 0.75f, 0.82f);
            _camera.transform.position = new Vector3(0f, 0f, -10f);

            RuntimeShapes.Rectangle("SkylineBack", new Vector2(0f, -0.2f), new Vector2(42f, 2.0f), new Color(0.27f, 0.54f, 0.58f), -20, transform);
            RuntimeShapes.Rectangle("FarRoad", new Vector2(0f, -4.55f), new Vector2(42f, 4.0f), new Color(0.18f, 0.22f, 0.25f), -12, transform);
            RuntimeShapes.Rectangle("Sidewalk", new Vector2(0f, -2.95f), new Vector2(42f, 0.75f), new Color(0.70f, 0.59f, 0.36f), -9, transform);
            RuntimeShapes.Rectangle("RoadEdge", new Vector2(0f, -3.40f), new Vector2(42f, 0.18f), new Color(0.96f, 0.77f, 0.22f), -8, transform);
            for (int x = -18; x <= 18; x += 3)
                RuntimeShapes.Rectangle("RoadMark", new Vector2(x, -4.7f), new Vector2(1.35f, 0.12f), new Color(0.94f, 0.91f, 0.74f), -7, transform);
            for (int x = -16; x <= 16; x += 8) BuildLamp(x);

            _player = BuildPlayer(new Vector2(0f, RoadY));
            AddNpc(LobbyNpcRole.Quartermaster, "Quân nhu", -12f, new Color(0.15f, 0.36f, 0.52f), new Color(0.05f, 0.12f, 0.21f));
            AddNpc(LobbyNpcRole.Intelligence, "Tình báo", -4f, new Color(0.22f, 0.40f, 0.25f), new Color(0.13f, 0.20f, 0.12f));
            AddNpc(LobbyNpcRole.Captain, "Đội trưởng", 5f, new Color(0.35f, 0.39f, 0.22f), new Color(0.30f, 0.17f, 0.08f));
            AddNpc(LobbyNpcRole.Adjutant, "Đại úy", 13f, new Color(0.25f, 0.31f, 0.20f), new Color(0.44f, 0.08f, 0.10f));
        }

        private PrototypeAvatarView BuildPlayer(Vector2 position)
        {
            var root = new GameObject("LobbyPlayer");
            root.transform.SetParent(transform, false);
            root.transform.position = position;
            var view = root.AddComponent<PrototypeAvatarView>();
            view.Build(new Color(0.17f, 0.49f, 0.86f), new Color(0.08f, 0.16f, 0.31f), 1);
            view.SetAim(4f, false);
            return view;
        }

        private void AddNpc(LobbyNpcRole role, string displayName, float x, Color uniform, Color accent)
        {
            var root = new GameObject(displayName);
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(x, RoadY, 0f);
            var npc = root.AddComponent<LobbyNpcView>();
            npc.Build(role, displayName, uniform, accent);
            _npcs.Add(npc);
        }

        private void BuildLamp(float x)
        {
            RuntimeShapes.Rectangle("LampPost", new Vector2(x, -0.85f), new Vector2(0.12f, 3.5f), new Color(0.14f, 0.18f, 0.20f), -4, transform);
            RuntimeShapes.Rectangle("Lamp", new Vector2(x, 0.8f), new Vector2(0.72f, 0.35f), new Color(1f, 0.75f, 0.22f), -3, transform);
        }

        private void Update()
        {
            if (!_initialized || _transitioning || _panel != LobbyPanel.None) return;
            float direction = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) direction -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) direction += 1f;
            MovePlayer(direction * Time.deltaTime * 4.2f);
            if (Input.GetKeyDown(KeyCode.E)) InteractNearest();
            FollowPlayer();
        }

        private void MovePlayer(float amount)
        {
            if (Mathf.Approximately(amount, 0f)) { _player.SetMotion(false); return; }
            Vector3 position = _player.transform.position;
            position.x = Mathf.Clamp(position.x + amount, MinX, MaxX);
            position.y = RoadY;
            _player.transform.position = position;
            _player.SetFacing(amount > 0f ? 1 : -1);
            _player.SetMotion(true);
        }

        private void FollowPlayer()
        {
            Vector3 cameraPosition = _camera.transform.position;
            float target = Mathf.Clamp(_player.transform.position.x, -7.4f, 7.4f);
            cameraPosition.x = Mathf.Lerp(cameraPosition.x, target, Time.deltaTime * 4.5f);
            cameraPosition.y = 0f;
            cameraPosition.z = -10f;
            _camera.transform.position = cameraPosition;
        }

        private LobbyNpcView NearestNpc(float maximumDistance = 2.2f)
        {
            LobbyNpcView nearest = null;
            float best = maximumDistance;
            foreach (LobbyNpcView npc in _npcs)
            {
                float distance = Mathf.Abs(npc.transform.position.x - _player.transform.position.x);
                if (distance >= best) continue;
                best = distance;
                nearest = npc;
            }
            return nearest;
        }

        private void InteractNearest()
        {
            LobbyNpcView npc = NearestNpc();
            if (npc == null) { _notice = "Hãy đến gần một NPC để trò chuyện."; return; }
            OpenNpc(npc);
        }

        private void OpenNpc(LobbyNpcView npc)
        {
            _activeNpc = npc;
            _panel = LobbyPanel.NpcMenu;
            _selectedItem = null;
            _notice = Greeting(npc.Role);
        }

        private void OnGUI()
        {
            if (!_initialized || _transitioning) return;
            EnsureStyles();
            float scale = Mathf.Max(0.75f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            DrawTopBar(width);
            DrawSaveError(width);
            if (_panel == LobbyPanel.None)
            {
                DrawWorldNpcButtons(scale, height);
                DrawLobbyControls(width, height);
            }
            else
            {
                DrawPanel(width, height);
            }
        }

        private void DrawTopBar(float width)
        {
            GUI.Box(new Rect(0f, 0f, width, 54f), string.Empty);
            GUI.Label(new Rect(18f, 8f, 240f, 36f), $"Lv {_profile.Level}  {_profile.Name}", _label);
            GUI.Label(new Rect(width * 0.5f - 190f, 8f, 380f, 36f), $"Xu {_profile.Gold:N0}       Ngọc {_profile.Gems:N0}", _label);
            if (GUI.Button(new Rect(width - 74f, 7f, 58f, 40f), "☰", _button)) _panel = LobbyPanel.MainMenu;
        }

        private void DrawSaveError(float width)
        {
            if (_flow.SaveError == null) return;
            GUI.Box(new Rect(width * 0.5f - 400f, 56f, 800f, 44f), string.Empty);
            GUI.Label(new Rect(width * 0.5f - 390f, 60f, _flow.CanRetrySave ? 650f : 780f, 36f), _flow.SaveError, _label);
            if (_flow.CanRetrySave && GUI.Button(new Rect(width * 0.5f + 270f, 60f, 120f, 36f), "LƯU LẠI", _smallButton)) _flow.SaveProgress();
        }

        private void DrawWorldNpcButtons(float scale, float height)
        {
            foreach (LobbyNpcView npc in _npcs)
            {
                Vector3 screen = _camera.WorldToScreenPoint(npc.transform.position + new Vector3(0f, 2.6f, 0f));
                float x = screen.x / scale - 70f;
                float y = height - screen.y / scale - 20f;
                if (GUI.Button(new Rect(x, y, 140f, 38f), npc.DisplayName, _smallButton)) OpenNpc(npc);
            }
        }

        private void DrawLobbyControls(float width, float height)
        {
            LobbyNpcView near = NearestNpc();
            GUI.Box(new Rect(width * 0.5f - 250f, height - 73f, 500f, 52f), _notice);
            if (GUI.RepeatButton(new Rect(18f, height - 88f, 76f, 70f), "◀", _button)) MovePlayer(-Time.deltaTime * 4.6f);
            if (GUI.RepeatButton(new Rect(101f, height - 88f, 76f, 70f), "▶", _button)) MovePlayer(Time.deltaTime * 4.6f);
            string label = near == null ? "GẶP" : near.DisplayName;
            if (GUI.Button(new Rect(width - 168f, height - 88f, 150f, 70f), label, _button)) InteractNearest();
        }

        private void DrawPanel(float width, float height)
        {
            float panelWidth = Mathf.Min(1040f, width - 36f);
            float x = (width - panelWidth) * 0.5f;
            GUI.Box(new Rect(x, 68f, panelWidth, height - 88f), string.Empty);
            if (GUI.Button(new Rect(x + 12f, 80f, 74f, 42f), "←", _button)) Back();

            switch (_panel)
            {
                case LobbyPanel.MainMenu: DrawMainMenu(x, panelWidth, height); break;
                case LobbyPanel.NpcMenu: DrawNpcMenu(x, panelWidth); break;
                case LobbyPanel.Shop: DrawShop(x, panelWidth, height); break;
                case LobbyPanel.Inventory: DrawInventory(x, panelWidth, height); break;
                case LobbyPanel.Profile: DrawProfile(x, panelWidth); break;
                case LobbyPanel.Potential: DrawPotential(x, panelWidth); break;
                case LobbyPanel.Missions: DrawMissions(x, panelWidth); break;
                case LobbyPanel.Battle: DrawBattleMenu(x, panelWidth); break;
                case LobbyPanel.Upgrade: DrawUpgrade(x, panelWidth, height); break;
                case LobbyPanel.GemFusion: DrawGemFusion(x, panelWidth); break;
                case LobbyPanel.Settings: DrawSettings(x, panelWidth); break;
            }
            GUI.Label(new Rect(x + 95f, height - 68f, panelWidth - 120f, 34f), _notice, _label);
        }

        private void DrawMainMenu(float x, float width, float height)
        {
            GUI.Label(new Rect(x + 110f, 82f, width - 220f, 42f), "MENU SẢNH", _title);
            string[] labels = { "Bắt đầu", "Cửa hàng", "Thông tin", "Chức năng", "Tài khoản", "Cài đặt" };
            float rowHeight = Mathf.Min(68f, (height - 220f) / labels.Length);
            for (int i = 0; i < labels.Length; i++)
            {
                if (!GUI.Button(new Rect(x + width * 0.5f - 180f, 145f + i * rowHeight, 360f, rowHeight * 0.8f), labels[i], _button)) continue;
                switch (i)
                {
                    case 0: OpenRole(LobbyNpcRole.Captain); break;
                    case 1: OpenRole(LobbyNpcRole.Quartermaster); break;
                    case 2: _panel = LobbyPanel.Profile; break;
                    case 3: OpenRole(LobbyNpcRole.Adjutant); break;
                    case 4: _panel = LobbyPanel.Profile; break;
                    case 5: _panel = LobbyPanel.Settings; break;
                }
            }
        }

        private void DrawNpcMenu(float x, float width)
        {
            GUI.Label(new Rect(x + 110f, 82f, width - 220f, 42f), _activeNpc?.DisplayName ?? "NPC", _title);
            string[] options = OptionsFor(_activeNpc.Role);
            for (int i = 0; i < options.Length; i++)
            {
                if (GUI.Button(new Rect(x + width * 0.5f - 210f, 150f + i * 72f, 420f, 58f), options[i], _button))
                    ActivateNpcOption(_activeNpc.Role, i);
            }
        }

        private void DrawShop(float x, float width, float height)
        {
            GUI.Label(new Rect(x + 100f, 80f, width - 200f, 40f), "CỬA HÀNG QUÂN NHU", _title);
            EquipmentSlot[] slots = { EquipmentSlot.Head, EquipmentSlot.Body, EquipmentSlot.Legs, EquipmentSlot.Backpack, EquipmentSlot.Hair, EquipmentSlot.Weapon, EquipmentSlot.Support };
            for (int i = 0; i < slots.Length; i++)
                if (GUI.Button(new Rect(x + 18f + i * 122f, 128f, 112f, 42f), SlotName(slots[i]), _smallButton)) { _shopSlot = slots[i]; _selectedItem = null; }
            List<EquipmentDefinition> items = _catalog.FindBySlot(_shopSlot);
            for (int i = 0; i < items.Count && i < 7; i++)
            {
                EquipmentDefinition item = items[i];
                string owned = _profile.Owns(item.Id) ? "  [Đã có]" : string.Empty;
                if (GUI.Button(new Rect(x + 22f, 185f + i * 54f, width * 0.55f, 46f), $"{item.DisplayName}   {item.Price:N0} xu{owned}", _smallButton)) _selectedItem = item;
            }
            DrawItemDetail(x + width * 0.59f, 185f, width * 0.37f, _selectedItem);
            if (_selectedItem != null && GUI.Button(new Rect(x + width * 0.64f, height - 132f, width * 0.27f, 50f), _profile.Owns(_selectedItem.Id) ? "TRANG BỊ" : "MUA", _button))
            {
                if (_profile.Owns(_selectedItem.Id)) _profile.TryEquip(_selectedItem, out _notice);
                else _profile.TryBuy(_selectedItem, out _notice);
            }
        }

        private void DrawInventory(float x, float width, float height)
        {
            GUI.Label(new Rect(x + 100f, 80f, width - 200f, 40f), "HÀNH TRANG", _title);
            int row = 0;
            foreach (KeyValuePair<string, int> owned in _profile.Inventory)
            {
                EquipmentDefinition item = _catalog.Find(owned.Key);
                if (item == null || row >= 8) continue;
                bool equipped = _profile.EquippedItem(item.Slot, _catalog)?.Id == item.Id;
                if (GUI.Button(new Rect(x + 24f, 142f + row * 50f, width * 0.55f, 43f), $"{item.DisplayName} x{owned.Value}{(equipped ? "  [Đang mang]" : "")}", _smallButton)) _selectedItem = item;
                row++;
            }
            DrawItemDetail(x + width * 0.61f, 142f, width * 0.34f, _selectedItem);
            if (_selectedItem != null && GUI.Button(new Rect(x + width * 0.66f, height - 132f, width * 0.24f, 50f), "TRANG BỊ", _button))
                _profile.TryEquip(_selectedItem, out _notice);
        }

        private void DrawProfile(float x, float width)
        {
            StatBlock stats = _profile.TotalStats(_catalog);
            GUI.Label(new Rect(x + 100f, 80f, width - 200f, 40f), "THÔNG TIN CÁ NHÂN", _title);
            GUI.Box(new Rect(x + 42f, 145f, width * 0.43f, 340f), string.Empty);
            GUI.Label(new Rect(x + 70f, 165f, width * 0.37f, 285f),
                $"Tên: {_profile.Name}\nCấp: {_profile.Level}\nKinh nghiệm: {_profile.Experience}\n\nHP: {stats.Health}\nTấn công: {stats.Attack}\nPhòng thủ: {stats.Defense}\nMay mắn: {stats.Luck}\nĐiểm tiềm năng: {_profile.PotentialPoints}", _label);
            GUI.Box(new Rect(x + width * 0.53f, 145f, width * 0.42f, 340f), string.Empty);
            float y = 160f;
            foreach (EquipmentSlot slot in new[] { EquipmentSlot.Head, EquipmentSlot.Body, EquipmentSlot.Legs, EquipmentSlot.Backpack, EquipmentSlot.Weapon, EquipmentSlot.Support })
            {
                EquipmentDefinition item = _profile.EquippedItem(slot, _catalog);
                GUI.Label(new Rect(x + width * 0.56f, y, width * 0.36f, 38f), $"{SlotName(slot)}: {item?.DisplayName ?? "Trống"}", _label);
                y += 45f;
            }
        }

        private void DrawPotential(float x, float width)
        {
            StatBlock stats = _profile.TotalStats(_catalog);
            GUI.Label(new Rect(x + 100f, 80f, width - 200f, 40f), $"TIỀM NĂNG — còn {_profile.PotentialPoints} điểm", _title);
            string[] ids = { "health", "attack", "defense", "luck" };
            string[] labels = { $"HP {stats.Health}  (+20)", $"Tấn công {stats.Attack}  (+2)", $"Phòng thủ {stats.Defense}  (+2)", $"May mắn {stats.Luck}  (+2)" };
            for (int i = 0; i < ids.Length; i++)
                if (GUI.Button(new Rect(x + width * 0.5f - 210f, 160f + i * 75f, 420f, 58f), labels[i], _button)) _profile.SpendPotential(ids[i], out _notice);
        }

        private void DrawMissions(float x, float width)
        {
            GUI.Label(new Rect(x + 100f, 80f, width - 200f, 40f), "NHIỆM VỤ", _title);
            GUI.Label(new Rect(x + 90f, 155f, width - 180f, 230f),
                "• Hoàn thành một trận luyện tập.\n• Mua một món tại Quân nhu.\n• Nâng một trang bị lên +1.\n\nTiến trình nhiệm vụ và phần thưởng chưa mở.", _label);
        }

        private void DrawBattleMenu(float x, float width)
        {
            GUI.Label(new Rect(x + 100f, 80f, width - 200f, 40f), "ĐỘI TRƯỞNG", _title);
            if (GUI.Button(new Rect(x + width * 0.5f - 220f, 160f, 440f, 64f), "LUYỆN TẬP", _button)) StartTraining();
            if (GUI.Button(new Rect(x + width * 0.5f - 220f, 242f, 440f, 64f), "CHIẾN ĐẤU — chưa mở", _button)) _notice = "Chế độ nhiều bot sẽ được mở sau vertical slice luyện tập.";
            if (GUI.Button(new Rect(x + width * 0.5f - 220f, 324f, 440f, 64f), "HƯỚNG DẪN", _button)) _notice = "A/D di chuyển, W/S chỉnh góc, giữ/thả Space để bắn, 1/2/3 đổi súng.";
        }

        private void DrawUpgrade(float x, float width, float height)
        {
            GUI.Label(new Rect(x + 100f, 80f, width - 200f, 40f), "NÂNG CẤP TRANG BỊ", _title);
            int row = 0;
            foreach (KeyValuePair<EquipmentSlot, string> pair in _profile.Equipped)
            {
                EquipmentDefinition item = _catalog.Find(pair.Value);
                if (item == null || row >= 7) continue;
                if (GUI.Button(new Rect(x + 25f, 145f + row * 52f, width * 0.57f, 45f), $"{item.DisplayName}   +{_profile.UpgradeLevel(item.Id)}", _smallButton)) _selectedItem = item;
                row++;
            }
            DrawItemDetail(x + width * 0.63f, 145f, width * 0.32f, _selectedItem);
            if (_selectedItem != null && GUI.Button(new Rect(x + width * 0.67f, height - 132f, width * 0.24f, 50f), "NÂNG CẤP", _button))
                _profile.TryUpgrade(_selectedItem, out _notice);
        }

        private void DrawGemFusion(float x, float width)
        {
            GUI.Label(new Rect(x + 100f, 80f, width - 200f, 40f), "GHÉP NGỌC", _title);
            GUI.Box(new Rect(x + width * 0.5f - 250f, 155f, 500f, 220f), string.Empty);
            GUI.Label(new Rect(x + width * 0.5f - 220f, 175f, 440f, 115f),
                $"Mảnh ngọc: {_profile.GemFragments}\nNgọc hiện tại: cấp {_profile.FusedGemLevel}\nMay mắn cộng thêm: {_profile.FusedGemLevel * 3}", _label);
            if (GUI.Button(new Rect(x + width * 0.5f - 150f, 305f, 300f, 54f), "GHÉP NGỌC", _button)) _profile.TryFuseGem(out _notice);
        }

        private void DrawSettings(float x, float width)
        {
            GUI.Label(new Rect(x + 100f, 80f, width - 200f, 40f), "CÀI ĐẶT", _title);
            float left = x + width * 0.5f - 220f;
            if (GUI.Button(new Rect(left, 160f, 440f, 64f), $"Tốc độ khung hình: {_settings.TargetFrameRate}", _button))
            {
                _settings.TargetFrameRate = _settings.TargetFrameRate == 60 ? 30 : 60;
                _flow.SaveSettings();
            }
            GUI.Label(new Rect(left + 90f, 242f, 260f, 64f), $"Độ nhạy kéo bắn: {_settings.DragSensitivity * 100f:0}%", _label);
            if (GUI.Button(new Rect(left, 242f, 80f, 64f), "−", _button)) ChangeSensitivity(-0.25f);
            if (GUI.Button(new Rect(left + 360f, 242f, 80f, 64f), "+", _button)) ChangeSensitivity(0.25f);
        }

        private void ChangeSensitivity(float amount)
        {
            _settings.DragSensitivity += amount;
            _flow.SaveSettings();
        }

        private void DrawItemDetail(float x, float y, float width, EquipmentDefinition item)
        {
            GUI.Box(new Rect(x, y, width, 285f), string.Empty);
            if (item == null)
            {
                GUI.Label(new Rect(x + 12f, y + 20f, width - 24f, 42f), "Chọn một vật phẩm", _label);
                return;
            }
            StatBlock stats = item.Stats;
            GUI.Label(new Rect(x + 15f, y + 14f, width - 30f, 250f),
                $"{item.DisplayName}  +{_profile.UpgradeLevel(item.Id)}\nCấp yêu cầu: {item.RequiredLevel}\nBộ: {item.SetId}\n\nHP +{stats.Health}\nTấn công +{stats.Attack}\nPhòng thủ +{stats.Defense}\nMay mắn +{stats.Luck}\n\n{item.Description}", _label);
        }

        private void OpenRole(LobbyNpcRole role)
        {
            foreach (LobbyNpcView npc in _npcs)
                if (npc.Role == role) { OpenNpc(npc); return; }
        }

        private void ActivateNpcOption(LobbyNpcRole role, int option)
        {
            _selectedItem = null;
            switch (role)
            {
                case LobbyNpcRole.Quartermaster:
                    _shopSlot = option switch { 0 => EquipmentSlot.Head, 1 => EquipmentSlot.Weapon, 2 => EquipmentSlot.Support, _ => EquipmentSlot.Hair };
                    _panel = LobbyPanel.Shop;
                    break;
                case LobbyNpcRole.Intelligence:
                    _panel = option switch { 0 => LobbyPanel.Profile, 1 => LobbyPanel.Potential, _ => LobbyPanel.Missions };
                    break;
                case LobbyNpcRole.Captain:
                    _panel = LobbyPanel.Battle;
                    if (option == 1) StartTraining();
                    else if (option == 2) _notice = "A/D di chuyển, W/S chỉnh góc, giữ/thả Space để bắn, 1/2/3 đổi súng.";
                    break;
                case LobbyNpcRole.Adjutant:
                    _panel = option switch { 0 => LobbyPanel.Inventory, 1 => LobbyPanel.Inventory, 2 => LobbyPanel.Upgrade, _ => LobbyPanel.GemFusion };
                    break;
            }
        }

        private void StartTraining()
        {
            _transitioning = true;
            _flow.StartTraining();
        }

        private void Back()
        {
            if (_panel == LobbyPanel.Settings) _panel = LobbyPanel.MainMenu;
            else if (_panel is LobbyPanel.Shop or LobbyPanel.Inventory or LobbyPanel.Profile or LobbyPanel.Potential or LobbyPanel.Missions or LobbyPanel.Battle or LobbyPanel.Upgrade or LobbyPanel.GemFusion)
                _panel = _activeNpc == null ? LobbyPanel.MainMenu : LobbyPanel.NpcMenu;
            else _panel = LobbyPanel.None;
        }

        private void EnsureStyles()
        {
            if (_label != null) return;
            _label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            _title = new GUIStyle(_label) { fontSize = 24 };
            _button = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fontSize = 19, fontStyle = FontStyle.Bold };
            _smallButton = new GUIStyle(_button) { fontSize = 15 };
        }

        private static string[] OptionsFor(LobbyNpcRole role) => role switch
        {
            LobbyNpcRole.Quartermaster => new[] { "Quân trang", "Vũ khí", "Vật phẩm", "Tóc" },
            LobbyNpcRole.Intelligence => new[] { "Thông tin", "Tiềm năng", "Nhiệm vụ" },
            LobbyNpcRole.Captain => new[] { "Chiến đấu", "Luyện tập", "Hướng dẫn" },
            _ => new[] { "Hành trang", "Trang bị", "Nâng cấp", "Ghép ngọc" }
        };

        private static string Greeting(LobbyNpcRole role) => role switch
        {
            LobbyNpcRole.Quartermaster => "Quân nhu: Đồng chí cần trang bị gì?",
            LobbyNpcRole.Intelligence => "Tình báo: Tôi có thông tin và nhiệm vụ cho bạn.",
            LobbyNpcRole.Captain => "Đội trưởng: Hãy chuẩn bị bước vào chiến đấu.",
            _ => "Đại úy: Tôi quản lý hành trang và nâng cấp."
        };

        private static string SlotName(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Head => "Nón",
            EquipmentSlot.Body => "Áo",
            EquipmentSlot.Legs => "Quần",
            EquipmentSlot.Backpack => "Ba lô",
            EquipmentSlot.Hair => "Tóc",
            EquipmentSlot.Weapon => "Vũ khí",
            _ => "Vật phẩm"
        };
    }
}
