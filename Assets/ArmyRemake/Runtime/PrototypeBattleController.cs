using System.Collections;
using ArmyRemake.Core;
using UnityEngine;

namespace ArmyRemake.Runtime
{
    public sealed class PrototypeBattleController : MonoBehaviour
    {
        private const float EnergyPerTurn = 4f;
        private const float FallSpeed = 5.5f;
        private const int BotMaxHp = 1000;
        private const int BotAttack = 100;
        private const int BotDefense = 80;
        private static readonly Color PanelColor = new(0.06f, 0.12f, 0.17f, 0.86f);
        private static readonly Color AccentColor = new(1f, 0.76f, 0.22f);
        private static readonly Color HealthColor = new(0.32f, 0.82f, 0.4f);
        private static readonly Color EnemyColor = new(0.93f, 0.33f, 0.28f);
        private static readonly Color EnergyColor = new(0.3f, 0.7f, 1f);
        private readonly MovementEnergy _energy = new(EnergyPerTurn);
        private readonly WeaponDefinition[] _weapons = WeaponDefinition.TrainingSet();
        private readonly TurnStateMachine _turns = new();
        private readonly System.Random _random = new(13082026);

        private GameFlowController _flow;
        private EquipmentCatalog _catalog;
        private PlayerProfile _profile;
        private GameSettings _settings;
        private WeaponDefinition _weapon;
        private WeaponDefinition _shotWeapon;
        private PrototypeAvatarView _player;
        private PrototypeAvatarView _bot;
        private DestructibleTerrainView _terrain;
        private Transform _projectile;
        private ProjectileMotion _motion;
        private Float2 _wind;
        private int _flightSteps;
        private int _playerMaxHp;
        private int _playerHp;
        private int _botHp = BotMaxHp;
        private float _angle = 42f;
        private float _power = 0.55f;
        private bool _charging;
        private bool _chargeRising = true;
        private bool _dragAiming;
        private bool _dragMoved;
        private Vector2 _dragOrigin;
        private string _message = "Lượt của bạn";

        private GUIStyle _label;
        private GUIStyle _caption;
        private GUIStyle _button;
        private bool _initialized;

        public void Initialize(GameFlowController flow, EquipmentCatalog catalog, PlayerProfile profile, GameSettings settings)
        {
            _settings = settings;
            _flow = flow;
            _catalog = catalog;
            _profile = profile;
            EquipmentDefinition equippedWeapon = profile.EquippedItem(EquipmentSlot.Weapon, catalog);
            WeaponFamily family = equippedWeapon?.Weapon?.Family ?? WeaponFamily.Rifle;
            _weapon = System.Array.Find(_weapons, weapon => weapon.Family == family);
            _playerMaxHp = profile.TotalStats(catalog).Health;
            _playerHp = _playerMaxHp;
            BuildWorld();
            RollWind();
            _initialized = true;
        }

        private void BuildWorld()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
            }
            camera.orthographic = true;
            camera.orthographicSize = 6.75f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.backgroundColor = new Color(0.42f, 0.78f, 0.88f);

            RuntimeShapes.Rectangle("DistantCity", new Vector2(0f, -0.9f), new Vector2(24f, 1.2f), new Color(0.25f, 0.52f, 0.58f), -20, transform);
            _terrain = DestructibleTerrainView.Create(MapDefinition.TrainingYard(), transform);
            MapDefinition map = _terrain.Map.Definition;

            _player = BuildAvatar("Player", GroundPoint(map.PlayerSpawnX), new Color(0.16f, 0.48f, 0.9f), new Color(0.08f, 0.18f, 0.35f), 1);
            _bot = BuildAvatar("TrainingBot", GroundPoint(map.BotSpawnX), new Color(0.38f, 0.52f, 0.2f), new Color(0.45f, 0.16f, 0.12f), -1);
            RefreshAim();
            _bot.SetAim(145f, false);
        }

        private PrototypeAvatarView BuildAvatar(
            string name,
            Vector2 position,
            Color uniform,
            Color accent,
            int facing)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.position = position;
            var view = root.AddComponent<PrototypeAvatarView>();
            view.Build(uniform, accent, facing);
            return view;
        }

        private void Update()
        {
            if (!_initialized) return;
            if (_turns.Phase != BattlePhase.PlayerAiming)
            {
                _player.SetMotion(false);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectWeapon(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectWeapon(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SelectWeapon(2);

            float movement = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) movement -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) movement += 1f;
            MovePlayer(movement * Time.deltaTime * 3f);

            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) AdjustAngle(Time.deltaTime * 42f);
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) AdjustAngle(-Time.deltaTime * 42f);

            if (Input.GetKeyDown(KeyCode.Space)) BeginCharge();
            if (Input.GetKeyUp(KeyCode.Space)) ReleaseShot();
            UpdateCharge();
            HandlePointerAim();
        }

        private void FixedUpdate()
        {
            if (!_initialized) return;
            if (_motion == null || _projectile == null) return;
            _motion.Step(Time.fixedDeltaTime);
            _projectile.position = ToUnity(_motion.Position);
            _projectile.localRotation = Quaternion.Euler(0f, 0f, ShotEffects.Degrees(_motion));
            ShotEffects.Trail(_shotWeapon.Family, _motion, _flightSteps++, transform);

            ShotImpact impact = ShotSimulator.Detect(_motion, _terrain.Map, ToCore(_player.BodyCenter), ToCore(_bot.BodyCenter));
            if (impact.Kind != ImpactKind.None) ResolveProjectile(impact);
        }

        private void HandlePointerAim()
        {
            if (Input.GetMouseButtonDown(0) && !PointerOverBottomControls(Input.mousePosition))
            {
                _dragAiming = true;
                _dragOrigin = Input.mousePosition;
                _dragMoved = false;
            }
            if (_dragAiming && Input.GetMouseButton(0))
            {
                Vector2 delta = (Vector2)Input.mousePosition - _dragOrigin;
                if (delta.sqrMagnitude > 36f)
                {
                    _player.SetFacing(delta.x < 0f ? -1 : 1);
                    _angle = Mathf.Clamp(Mathf.Atan2(delta.y, Mathf.Abs(delta.x)) * Mathf.Rad2Deg, AimLimits.MinAngle, AimLimits.MaxAngle);
                    _power = Mathf.Clamp(delta.magnitude * _settings.DragSensitivity / Mathf.Max(180f, Screen.height * 0.35f), AimLimits.MinPower, 1f);
                    _dragMoved = true;
                    RefreshAim();
                }
            }
            if (_dragAiming && Input.GetMouseButtonUp(0))
            {
                _dragAiming = false;
                if (_dragMoved) ReleaseShot();
            }
        }

        private bool PointerOverBottomControls(Vector2 screenPoint) => screenPoint.y < Screen.height * 0.24f;

        private void BeginCharge()
        {
            if (_turns.Phase != BattlePhase.PlayerAiming) return;
            _charging = true;
            _chargeRising = true;
        }

        private void UpdateCharge()
        {
            if (!_charging) return;
            float direction = _chargeRising ? 1f : -1f;
            _power += direction * Time.deltaTime * 0.72f;
            if (_power >= 1f) { _power = 1f; _chargeRising = false; }
            if (_power <= AimLimits.MinPower) { _power = AimLimits.MinPower; _chargeRising = true; }
        }

        private void ReleaseShot()
        {
            if (_turns.Phase != BattlePhase.PlayerAiming || _motion != null) return;
            _charging = false;
            _turns.PlayerFired();
            _player.Fire();
            _dragAiming = false;
            SpawnProjectile(_weapon, _player.MuzzleAt(PlayerWorldAngle), PlayerWorldAngle, _power);
            _message = "Đạn đang bay";
        }

        private void SpawnProjectile(WeaponDefinition weapon, Vector2 origin, float angle, float power)
        {
            _shotWeapon = weapon;
            _flightSteps = 0;
            _motion = new ProjectileMotion(weapon, ToCore(origin), angle, power, _wind);
            _projectile = ShotEffects.CreateProjectile(weapon.Family, origin, transform);
        }

        private void ResolveProjectile(ShotImpact impact)
        {
            bool playerWasShooter = _turns.Phase == BattlePhase.PlayerProjectile;
            if (impact.Kind != ImpactKind.Escaped)
            {
                StatBlock playerStats = _profile.TotalStats(_catalog);
                int attack = playerWasShooter ? playerStats.Attack : BotAttack;
                int playerDamage = DamageCalculator.Calculate(
                    _shotWeapon, Float2.Distance(impact.Point, ToCore(_player.BodyCenter)), attack, playerStats.Defense, selfHit: playerWasShooter);
                int botDamage = DamageCalculator.Calculate(
                    _shotWeapon, Float2.Distance(impact.Point, ToCore(_bot.BodyCenter)), attack, BotDefense, selfHit: !playerWasShooter);
                _playerHp = Mathf.Max(0, _playerHp - playerDamage);
                _botHp = Mathf.Max(0, _botHp - botDamage);
                _terrain.Carve(impact.Point, _shotWeapon.ExplosionRadius * _shotWeapon.TerrainDamage);
                ShotEffects.Explode(_shotWeapon, ToUnity(impact.Point), transform);
            }
            Destroy(_projectile.gameObject);
            _projectile = null;
            _motion = null;
            StartCoroutine(AfterImpact(playerWasShooter));
        }

        private IEnumerator AfterImpact(bool playerWasShooter)
        {
            yield return SettleAvatar(_player, isPlayer: true);
            yield return SettleAvatar(_bot, isPlayer: false);
            bool finished = _playerHp <= 0 || _botHp <= 0;
            if (playerWasShooter)
            {
                _turns.PlayerProjectileResolved(finished);
                if (!finished)
                {
                    _message = "Bình nhì máy đang ngắm";
                    yield return new WaitForSeconds(0.75f);
                    FireBot();
                }
            }
            else
            {
                _turns.BotProjectileResolved(finished);
                if (!finished)
                {
                    RollWind();
                    _energy.Refill();
                    _message = "Lượt của bạn";
                }
            }
            if (finished) _message = _botHp <= 0 ? "Chiến thắng!" : "Bạn đã bị hạ";
        }

        private IEnumerator SettleAvatar(PrototypeAvatarView avatar, bool isPlayer)
        {
            float targetY = SurfaceUnder(avatar);
            if (targetY <= BattleMap.NoGround)
            {
                if (isPlayer) _playerHp = 0; else _botHp = 0;
                yield break;
            }

            while (avatar.transform.position.y > targetY + 0.03f)
            {
                Vector3 position = avatar.transform.position;
                position.y = Mathf.MoveTowards(position.y, targetY, Time.deltaTime * FallSpeed);
                avatar.transform.position = position;
                yield return null;
            }
            Vector3 landed = avatar.transform.position;
            landed.y = targetY;
            avatar.transform.position = landed;
        }

        private void FireBot()
        {
            if (_turns.Phase != BattlePhase.BotThinking) return;
            _turns.BotFired();
            _bot.SetFacing(_player.transform.position.x < _bot.transform.position.x ? -1 : 1);
            int index = BotAimSolver.ChooseWeapon(
                _weapons,
                _turns.Round - 1,
                angle => ToCore(_bot.MuzzleAt(angle)),
                ToCore(_player.BodyCenter),
                _wind,
                _bot.Facing,
                Time.fixedDeltaTime,
                _terrain.Map,
                out AimSolution solution);
            float shotAngle = solution.AngleDegrees + (float)(_random.NextDouble() * 2.5f - 1.25f);
            float power = Mathf.Clamp(solution.Power + (float)(_random.NextDouble() * 0.03f - 0.015f), AimLimits.MinPower, 1f);
            _bot.SetAim(shotAngle, true);
            _bot.Fire();
            SpawnProjectile(_weapons[index], _bot.MuzzleAt(shotAngle), shotAngle, power);
            _message = "Bot bắn " + _weapons[index].DisplayName;
        }

        private void RollWind()
        {
            _wind = new Float2(
                ((float)_random.NextDouble() * 2f - 1f) * 1.5f,
                ((float)_random.NextDouble() * 2f - 1f) * 0.25f);
        }

        private void MovePlayer(float amount)
        {
            if (Mathf.Approximately(amount, 0f)) { _player.SetMotion(false); return; }
            if (_turns.Phase != BattlePhase.PlayerAiming || _charging) return;
            Vector3 before = _player.transform.position;
            Float2 after = _terrain.Map.Walk(ToCore(before), amount, _energy);
            _player.transform.position = ToUnity(after);
            _player.SetFacing(amount > 0f ? 1 : -1);
            _player.SetMotion(!Mathf.Approximately(before.x, after.X));
            RefreshAim();
        }

        private void AdjustAngle(float amount)
        {
            if (_turns.Phase != BattlePhase.PlayerAiming) return;
            _angle = Mathf.Clamp(_angle + amount, AimLimits.MinAngle, AimLimits.MaxAngle);
            RefreshAim();
        }

        private float PlayerWorldAngle => _player.Facing > 0 ? _angle : 180f - _angle;

        private void RefreshAim() => _player.SetAim(PlayerWorldAngle, true);

        private void SelectWeapon(int index)
        {
            if (_turns.Phase != BattlePhase.PlayerAiming || _charging) return;
            _weapon = _weapons[index];
            _message = "Đã chọn " + _weapon.DisplayName;
        }

        private void OnGUI()
        {
            if (!_initialized) return;
            EnsureStyles();
            float scale = Mathf.Max(0.75f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            DrawFighter(new Rect(14f, 10f, 270f, 58f), _profile.Name, _playerHp, _playerMaxHp, HealthColor);
            DrawFighter(new Rect(width - 284f, 10f, 270f, 58f), "Bình nhì máy", _botHp, BotMaxHp, EnemyColor);
            Fill(new Rect(width * 0.5f - 190f, 10f, 380f, 58f), PanelColor);
            GUI.Label(new Rect(width * 0.5f - 185f, 12f, 370f, 28f), $"Vòng {_turns.Round} · {_message}", _label);
            GUI.Label(new Rect(width * 0.5f - 185f, 39f, 370f, 26f), $"Gió {WindText()}    Góc {_angle:0}°    Lực {_power * 100f:0}%", _label);

            if (_turns.Phase == BattlePhase.Finished && GUI.Button(new Rect(width * 0.5f - 105f, 108f, 210f, 58f), "TRỞ VỀ SẢNH", _button))
            {
                _flow.ShowLobby();
                return;
            }

            Fill(new Rect(0f, height - 160f, width, 160f), PanelColor);
            for (int i = 0; i < _weapons.Length; i++)
            {
                var slot = new Rect(width * 0.5f - 285f + i * 192f, height - 152f, 186f, 48f);
                if (_weapons[i] == _weapon) Fill(new Rect(width * 0.5f - 288f + i * 192f, height - 155f, 192f, 54f), AccentColor);
                if (GUI.Button(slot, $"{i + 1}. {FamilyName(_weapons[i].Family)}", _button)) SelectWeapon(i);
            }

            float y = height - 84f;
            if (GUI.RepeatButton(new Rect(18f, y, 72f, 64f), "◀", _button)) MovePlayer(-Time.deltaTime * 3.2f);
            if (GUI.RepeatButton(new Rect(96f, y, 72f, 64f), "▶", _button)) MovePlayer(Time.deltaTime * 3.2f);
            if (GUI.RepeatButton(new Rect(width - 246f, y, 64f, 64f), "↗", _button)) AdjustAngle(Time.deltaTime * 40f);
            if (GUI.RepeatButton(new Rect(width - 176f, y, 64f, 64f), "↘", _button)) AdjustAngle(-Time.deltaTime * 40f);
            if (GUI.Button(new Rect(width - 104f, y - 8f, 86f, 76f), "BẮN", _button)) ReleaseShot();

            float barWidth = width - 540f;
            DrawBar(new Rect(270f, height - 88f, barWidth, 24f), "Lực", _power, AccentColor);
            DrawBar(new Rect(270f, height - 48f, barWidth, 24f), "Năng lượng", _energy.Remaining / _energy.Max, EnergyColor);
        }

        private void DrawFighter(Rect panel, string name, int hp, int maxHp, Color color)
        {
            Fill(panel, PanelColor);
            GUI.Label(new Rect(panel.x + 8f, panel.y + 2f, panel.width - 16f, 26f), $"{name}   {hp}/{maxHp}", _label);
            Meter(new Rect(panel.x + 10f, panel.y + 34f, panel.width - 20f, 14f), hp / (float)maxHp, color);
        }

        private void DrawBar(Rect rect, string caption, float ratio, Color color)
        {
            GUI.Label(new Rect(rect.x - 96f, rect.y - 2f, 92f, rect.height + 4f), caption, _caption);
            Meter(rect, ratio, color);
        }

        private static void Meter(Rect rect, float ratio, Color color)
        {
            Fill(rect, new Color(0f, 0f, 0f, 0.55f));
            Fill(new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * Mathf.Clamp01(ratio), rect.height - 4f), color);
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private string WindText() => Mathf.Abs(_wind.X) < 0.05f ? "lặng" : $"{(_wind.X > 0f ? "→" : "←")} {Mathf.Abs(_wind.X):0.0}";

        private static string FamilyName(WeaponFamily family) => family switch
        {
            WeaponFamily.AntiTank => "AT",
            WeaponFamily.Laser => "Laser",
            _ => "Súng trường"
        };

        private void EnsureStyles()
        {
            if (_label != null) return;
            _label = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            _caption = new GUIStyle(_label) { fontSize = 14 };
            _button = new GUIStyle(GUI.skin.button)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        private static Float2 ToCore(Vector2 value) => new(value.x, value.y);
        private static Vector2 ToUnity(Float2 value) => new(value.X, value.Y);
        private Vector2 GroundPoint(float x) => new(x, _terrain.Map.SurfaceY(x));
        private float SurfaceUnder(PrototypeAvatarView avatar) =>
            _terrain.Map.SurfaceY(avatar.transform.position.x, avatar.transform.position.y + 0.1f);
    }
}
