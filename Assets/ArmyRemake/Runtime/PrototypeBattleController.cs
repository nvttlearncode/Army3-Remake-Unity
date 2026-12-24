using System.Collections;
using ArmyRemake.Core;
using UnityEngine;

namespace ArmyRemake.Runtime
{
    public sealed class PrototypeBattleController : MonoBehaviour
    {
        private const float PlayerMinX = -9.6f;
        private const float PlayerMaxX = -1.2f;
        private const float BotX = 7.2f;
        private readonly TurnStateMachine _turns = new();
        private readonly System.Random _random = new(13082026);

        private GameFlowController _flow;
        private EquipmentCatalog _catalog;
        private PlayerProfile _profile;
        private WeaponDefinition _weapon;
        private PrototypeAvatarView _player;
        private PrototypeAvatarView _bot;
        private DestructibleTerrainView _terrain;
        private Transform _projectile;
        private ProjectileMotion _motion;
        private Float2 _wind;
        private int _playerHp = 1000;
        private int _botHp = 1000;
        private float _angle = 42f;
        private float _power = 0.55f;
        private bool _charging;
        private bool _chargeRising = true;
        private bool _dragAiming;
        private Vector2 _dragOrigin;
        private string _message = "Lượt của bạn";

        private GUIStyle _label;
        private GUIStyle _button;
        private bool _initialized;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
        }

        public void Initialize(GameFlowController flow, EquipmentCatalog catalog, PlayerProfile profile)
        {
            _flow = flow;
            _catalog = catalog;
            _profile = profile;
            EquipmentDefinition equippedWeapon = profile.EquippedItem(EquipmentSlot.Weapon, catalog);
            _weapon = equippedWeapon?.Weapon ?? WeaponDefinition.TrainingRifle();
            _playerHp = profile.TotalStats(catalog).Health;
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
            _terrain = DestructibleTerrainView.CreatePrototype(transform);

            _player = BuildAvatar("Player", GroundPoint(-7.2f), new Color(0.16f, 0.48f, 0.9f), new Color(0.08f, 0.18f, 0.35f), 1);
            _bot = BuildAvatar("TrainingBot", GroundPoint(BotX), new Color(0.38f, 0.52f, 0.2f), new Color(0.45f, 0.16f, 0.12f), -1);
            _player.SetAim(_angle, true);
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
            if (_turns.Phase != BattlePhase.PlayerAiming) return;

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

            Vector2 point = _projectile.position;
            Float2 segmentStart = _motion.PreviousPosition;
            Float2 segmentEnd = _motion.Position;
            bool hitPlayer = Collision2D.SegmentCircle(
                segmentStart,
                segmentEnd,
                ToCore(_player.transform.position + Vector3.up),
                0.72f,
                out Float2 playerHit,
                out float playerFraction);
            bool hitBot = Collision2D.SegmentCircle(
                segmentStart,
                segmentEnd,
                ToCore(_bot.transform.position + Vector3.up),
                0.72f,
                out Float2 botHit,
                out float botFraction);
            bool hitTerrain = _terrain.TryWorldSegmentHit(
                ToUnity(_motion.PreviousPosition),
                point,
                out Vector2 terrainHit);
            bool escaped = Mathf.Abs(point.x) > 13f || point.y > 9f || _motion.ElapsedSeconds > 8f;
            if (hitPlayer || hitBot || hitTerrain || escaped)
            {
                Vector2 impact = point;
                if (hitTerrain) impact = terrainHit;
                if (hitPlayer && (!hitBot || playerFraction <= botFraction)) impact = ToUnity(playerHit);
                if (hitBot && (!hitPlayer || botFraction < playerFraction)) impact = ToUnity(botHit);
                ResolveProjectile(impact, hitPlayer, hitBot);
            }
        }

        private void HandlePointerAim()
        {
            if (Input.GetMouseButtonDown(0) && !PointerOverBottomControls(Input.mousePosition))
            {
                _dragAiming = true;
                _dragOrigin = Input.mousePosition;
            }
            if (_dragAiming && Input.GetMouseButton(0))
            {
                Vector2 delta = (Vector2)Input.mousePosition - _dragOrigin;
                if (delta.sqrMagnitude > 36f)
                {
                    _angle = Mathf.Clamp(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, 8f, 82f);
                    _power = Mathf.Clamp01(delta.magnitude / Mathf.Max(180f, Screen.height * 0.35f));
                    _player.SetAim(_angle, true);
                }
            }
            if (_dragAiming && Input.GetMouseButtonUp(0))
            {
                _dragAiming = false;
                ReleaseShot();
            }
        }

        private bool PointerOverBottomControls(Vector2 screenPoint) => screenPoint.y < Screen.height * 0.2f;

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
            if (_power <= 0.12f) { _power = 0.12f; _chargeRising = true; }
        }

        private void ReleaseShot()
        {
            if (_turns.Phase != BattlePhase.PlayerAiming || _motion != null) return;
            _charging = false;
            _turns.PlayerFired();
            _player.Fire();
            SpawnProjectile(_player.MuzzleWorldPosition, _angle, _power, _wind);
            _message = "Đạn đang bay";
        }

        private void SpawnProjectile(Vector2 origin, float angle, float power, Float2 wind)
        {
            _motion = new ProjectileMotion(_weapon, ToCore(origin), angle, power, wind);
            _projectile = RuntimeShapes.Rectangle("Projectile", origin, new Vector2(0.22f, 0.22f), new Color(1f, 0.68f, 0.06f), 20).transform;
            _projectile.SetParent(transform, true);
        }

        private void ResolveProjectile(Vector2 impact, bool hitPlayer, bool hitBot)
        {
            bool playerWasShooter = _turns.Phase == BattlePhase.PlayerProjectile;
            StatBlock playerStats = _profile.TotalStats(_catalog);
            int playerDamage = DamageCalculator.Calculate(
                _weapon,
                Vector2.Distance(impact, _player.transform.position + Vector3.up),
                playerWasShooter ? playerStats.Attack : 100,
                playerStats.Defense,
                selfHit: playerWasShooter);
            int botDamage = DamageCalculator.Calculate(
                _weapon,
                Vector2.Distance(impact, _bot.transform.position + Vector3.up),
                playerWasShooter ? playerStats.Attack : 100,
                80,
                selfHit: !playerWasShooter);
            if (!hitPlayer && Vector2.Distance(impact, _player.transform.position + Vector3.up) >= _weapon.ExplosionRadius) playerDamage = 0;
            if (!hitBot && Vector2.Distance(impact, _bot.transform.position + Vector3.up) >= _weapon.ExplosionRadius) botDamage = 0;
            _playerHp = Mathf.Max(0, _playerHp - playerDamage);
            _botHp = Mathf.Max(0, _botHp - botDamage);
            if (impact.x is > -11f and < 11f && impact.y < 2f)
                _terrain.CarveWorldCircle(impact, _weapon.ExplosionRadius * _weapon.TerrainDamage);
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
                    _message = "Lượt của bạn";
                }
            }
            if (finished) _message = _botHp <= 0 ? "Chiến thắng!" : "Bạn đã bị hạ";
        }

        private IEnumerator SettleAvatar(PrototypeAvatarView avatar, bool isPlayer)
        {
            float targetY = _terrain.SurfaceWorldY(avatar.transform.position.x);
            if (targetY < -10f)
            {
                if (isPlayer) _playerHp = 0; else _botHp = 0;
                yield break;
            }

            while (avatar.transform.position.y > targetY + 0.03f)
            {
                Vector3 position = avatar.transform.position;
                position.y = Mathf.MoveTowards(position.y, targetY, Time.deltaTime * 5.5f);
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
            AimSolution solution = BotAimSolver.FindBest(
                _weapon,
                ToCore(_bot.MuzzleWorldPosition),
                ToCore(_player.transform.position + Vector3.up),
                _wind,
                facing: -1);
            float angle = solution.AngleDegrees + (float)(_random.NextDouble() * 2.5f - 1.25f);
            float power = Mathf.Clamp(solution.Power + (float)(_random.NextDouble() * 0.03f - 0.015f), 0.1f, 1f);
            _bot.SetAim(angle, true);
            _bot.Fire();
            SpawnProjectile(_bot.MuzzleWorldPosition, angle, power, _wind);
            _message = "Bot đã bắn";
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
            Vector3 position = _player.transform.position;
            position.x = Mathf.Clamp(position.x + amount, PlayerMinX, PlayerMaxX);
            position.y = _terrain.SurfaceWorldY(position.x);
            _player.transform.position = position;
            _player.SetMotion(true);
        }

        private void AdjustAngle(float amount)
        {
            _angle = Mathf.Clamp(_angle + amount, 8f, 82f);
            _player.SetAim(_angle, true);
        }

        private void OnGUI()
        {
            if (!_initialized) return;
            EnsureStyles();
            float scale = Mathf.Max(0.75f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            GUI.Box(new Rect(width * 0.5f - 155f, 10f, 310f, 86f), string.Empty);
            GUI.Label(new Rect(width * 0.5f - 145f, 16f, 290f, 28f), _message, _label);
            GUI.Label(new Rect(width * 0.5f - 145f, 44f, 290f, 24f), $"Gió: {_wind.X:+0.0;-0.0}   Góc: {_angle:0}°   Lực: {_power * 100f:0}%", _label);
            GUI.Label(new Rect(width * 0.5f - 145f, 66f, 290f, 22f), $"HP {_playerHp}        Vòng {_turns.Round}        Bot {_botHp}", _label);

            if (_turns.Phase == BattlePhase.Finished && GUI.Button(new Rect(width * 0.5f - 105f, 108f, 210f, 58f), "TRỞ VỀ SẢNH", _button))
            {
                _flow.ShowLobby();
                return;
            }

            float y = height - 84f;
            if (GUI.RepeatButton(new Rect(18f, y, 72f, 64f), "◀", _button)) MovePlayer(-Time.deltaTime * 3.2f);
            if (GUI.RepeatButton(new Rect(96f, y, 72f, 64f), "▶", _button)) MovePlayer(Time.deltaTime * 3.2f);
            if (GUI.RepeatButton(new Rect(width - 246f, y, 64f, 64f), "↗", _button)) AdjustAngle(Time.deltaTime * 40f);
            if (GUI.RepeatButton(new Rect(width - 176f, y, 64f, 64f), "↘", _button)) AdjustAngle(-Time.deltaTime * 40f);
            if (GUI.Button(new Rect(width - 104f, y - 8f, 86f, 76f), "BẮN", _button)) ReleaseShot();

            GUI.Box(new Rect(190f, height - 42f, width - 410f, 18f), string.Empty);
            GUI.Box(new Rect(194f, height - 38f, (width - 418f) * _power, 10f), string.Empty);
        }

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
            _button = new GUIStyle(GUI.skin.button)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        private static Float2 ToCore(Vector2 value) => new(value.x, value.y);
        private static Vector2 ToUnity(Float2 value) => new(value.X, value.Y);
        private Vector2 GroundPoint(float x) => new(x, _terrain.SurfaceWorldY(x));
    }
}
