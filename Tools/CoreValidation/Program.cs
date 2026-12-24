using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using ArmyRemake.Core;

internal static class Program
{
    private static void Main()
    {
        WeaponDefinition rifle = WeaponDefinition.TrainingRifle();
        WeaponDefinition laser = WeaponDefinition.Laser();

        var calm = ProjectileSimulator.Trace(rifle, new Float2(0f, 0f), 45f, 0.8f, new Float2(0f, 0f), 2f);
        var windy = ProjectileSimulator.Trace(rifle, new Float2(0f, 0f), 45f, 0.8f, new Float2(1.2f, 0f), 2f);
        Assert(calm.Count == windy.Count, "trajectory sample count");
        Assert(windy[^1].X > calm[^1].X, "wind changes ordinary projectile trajectory");

        var laserCalm = ProjectileSimulator.Trace(laser, new Float2(0f, 0f), 30f, 0.8f, new Float2(0f, 0f), 1f);
        var laserWindy = ProjectileSimulator.Trace(laser, new Float2(0f, 0f), 30f, 0.8f, new Float2(5f, -5f), 1f);
        Assert(Float2.Distance(laserCalm[^1], laserWindy[^1]) < 0.0001f, "laser ignores wind");

        int direct = DamageCalculator.Calculate(rifle, 0f, 100, 100);
        int edge = DamageCalculator.Calculate(rifle, rifle.ExplosionRadius * 0.8f, 100, 100);
        int miss = DamageCalculator.Calculate(rifle, rifle.ExplosionRadius, 100, 100);
        int self = DamageCalculator.Calculate(rifle, 0f, 100, 100, selfHit: true);
        Assert(direct > edge && edge > 0 && miss == 0, "radial damage falloff");
        Assert(self < direct && self > 0, "self damage is enabled and reduced");

        var terrain = new TerrainMask(160, 90);
        terrain.FillRectangle(0, 0, 160, 28);
        terrain.FillRectangle(70, 28, 24, 18);
        Assert(terrain.FindSurfaceY(20) == 28, "flat terrain surface");
        Assert(terrain.FindSurfaceY(80) == 46, "bunker surface");
        Assert(terrain.TrySegmentHit(new Float2(80f, 70f), new Float2(80f, 20f), out Float2 terrainHit), "projectile segment hits terrain");
        Assert(terrainHit.Y <= 46.5f, "terrain hit point is on bunker");
        int removed = terrain.CarveCircle(80f, 44f, 8f);
        Assert(removed > 0 && terrain.FindSurfaceY(80) < 46, "explosion carves destructible terrain");

        Assert(
            Collision2D.SegmentCircle(
                new Float2(0f, 0f),
                new Float2(20f, 0f),
                new Float2(10f, 0.5f),
                1f,
                out Float2 bodyHit,
                out float bodyFraction),
            "fast projectile segment hits character");
        Assert(bodyFraction is > 0f and < 1f && bodyHit.X is > 9f and < 11f, "character hit lies on segment");

        AimSolution botAim = BotAimSolver.FindBest(
            rifle,
            new Float2(8f, 0f),
            new Float2(-7f, 0f),
            new Float2(0.4f, 0f),
            facing: -1);
        Assert(botAim.AngleDegrees is > 90f and < 180f, "bot aims toward player");
        Assert(botAim.MissDistance < 0.75f, "bot trajectory solver reaches target");

        var turns = new TurnStateMachine();
        turns.PlayerFired();
        turns.PlayerProjectileResolved(battleFinished: false);
        turns.BotFired();
        turns.BotProjectileResolved(battleFinished: false);
        Assert(turns.Phase == BattlePhase.PlayerAiming && turns.Round == 2, "turn hand-off");

        EquipmentCatalog catalog = EquipmentCatalog.CreatePrototype();
        Assert(catalog.Items.Count == 27, "prototype equipment catalog contains all planned slots");
        Assert(catalog.FindBySlot(EquipmentSlot.Body).Count == 5, "uniform bodies are separate catalog records");
        PlayerProfile profile = PlayerProfile.CreatePrototype(catalog);
        StatBlock starterStats = profile.TotalStats(catalog);
        Assert(profile.Owns("body_swat") && starterStats.Health > profile.BaseStats.Health, "starter equipment contributes stats");
        EquipmentDefinition sasBody = catalog.Find("body_sas");
        Assert(!profile.TryBuy(sasBody, out _), "required level prevents early purchase");
        EquipmentDefinition scoutHair = catalog.Find("hair_scout");
        int goldBefore = profile.Gold;
        Assert(profile.TryBuy(scoutHair, out _), "buy equipment");
        Assert(profile.Gold == goldBefore - scoutHair.Price, "purchase spends correct currency");
        Assert(profile.TryEquip(scoutHair, out _), "equip owned item");
        Assert(profile.EquippedItem(EquipmentSlot.Hair, catalog).Id == "hair_scout", "equipped slot points to selected unique item");
        Assert(profile.SpendPotential("attack", out _) && profile.BaseStats.Attack == 102, "potential point increases selected stat");
        StatBlock beforeUpgrade = profile.TotalStats(catalog);
        Assert(profile.TryUpgrade(scoutHair, out _) && profile.UpgradeLevel(scoutHair.Id) == 1, "upgrade owned equipment");
        Assert(profile.TotalStats(catalog).Luck > beforeUpgrade.Luck, "upgrade increases equipment contribution");
        Assert(profile.TryFuseGem(out _) && profile.FusedGemLevel == 1, "fuse gem progression");

        ValidateWeapons();
        ValidateMovement();
        ValidateBotAroundObstacles();
        ValidateFullBattles();
        ValidateSave(catalog, profile);

        Console.WriteLine("Army Reborn core validation: OK");
        Console.WriteLine($"Rifle range sample: {calm[^1]}");
        Console.WriteLine($"Direct/edge/self damage: {direct}/{edge}/{self}");
        Console.WriteLine($"Terrain cells removed: {removed}");
        Console.WriteLine($"Bot aim: {botAim.AngleDegrees:0}° / {botAim.Power:P0} / miss {botAim.MissDistance:0.00}");
        Console.WriteLine($"Equipment records/starter HP: {catalog.Items.Count}/{starterStats.Health}");
    }

    private static readonly Float2 Calm = new(0f, 0f);

    private static void ValidateWeapons()
    {
        WeaponDefinition[] weapons = WeaponDefinition.TrainingSet();
        Assert(weapons.Length == 3, "training offers three weapons");
        var families = new HashSet<WeaponFamily>();
        foreach (WeaponDefinition weapon in weapons)
        {
            weapon.Validate();
            families.Add(weapon.Family);
        }
        Assert(families.Count == 3, "each weapon belongs to its own family");

        float Drop(WeaponDefinition weapon)
        {
            var path = ProjectileSimulator.Trace(weapon, Calm, 0f, 1f, Calm, 0.5f);
            return -path[^1].Y;
        }
        Assert(Drop(weapons[1]) > Drop(weapons[0]) && Drop(weapons[0]) > Drop(weapons[2]) * 10f, "AT falls fastest, laser flies almost straight");
        float Crater(WeaponDefinition weapon) => weapon.ExplosionRadius * weapon.TerrainDamage;
        Assert(Crater(weapons[1]) > Crater(weapons[0]) && Crater(weapons[0]) > Crater(weapons[2]), "AT digs the largest crater");
    }

    private static void ValidateMovement()
    {
        var map = new BattleMap(MapDefinition.TrainingYard());
        var energy = new MovementEnergy(4f);
        float spawnX = map.Definition.PlayerSpawnX;
        var spawn = new Float2(spawnX, map.SurfaceY(spawnX));

        Float2 moved = spawn;
        for (int i = 0; i < 600; i++) moved = map.Walk(moved, 0.05f, energy);
        Assert(MathF.Abs(moved.X - spawn.X - 4f) < 0.01f && energy.Remaining < 0.001f, "walking stops when energy runs out");
        Assert(moved.Y > spawn.Y + 0.4f, "walking climbs low steps");
        Assert(map.Walk(moved, -1f, energy).X == moved.X, "no energy means no movement");
        energy.Refill();
        Assert(energy.Remaining == energy.Max, "energy refills for a new turn");

        var plenty = new MovementEnergy(100f);
        Float2 atBunker = map.Walk(spawn, 50f, plenty);
        Assert(atBunker.X < 0f && plenty.Remaining > 80f, "bunker wall blocks walking and costs nothing");
        Float2 atRidge = map.Walk(spawn, -50f, plenty);
        Assert(atRidge.X > -9.2f && atRidge.X < -8.5f, "left ridge blocks walking");

        map.CarveCircle(new Float2(-4f, -5f), 2.2f);
        map.CarveCircle(new Float2(-4f, -3.5f), 1.5f);
        Assert(map.SurfaceY(-4f) == BattleMap.NoGround, "carving through the island leaves a pit");
        Float2 atPit = map.Walk(spawn, 4f, new MovementEnergy(100f));
        Assert(map.SurfaceY(atPit.X, atPit.Y + 0.1f) > BattleMap.NoGround, "walking never steps into a pit");

        var beam = new BattleMap(MapDefinition.TrainingYard());
        float under = beam.SurfaceY(0f, 0f), above = beam.SurfaceY(0f);
        Assert(above > under + 2f, "ground under the beam is distinct from the beam top");

        MapDefinition flat = MapDefinition.TrainingYard();
        flat.Blocks = new[] { new TerrainBlock(0, 0, flat.Width, 38) };
        foreach (WeaponDefinition weapon in WeaponDefinition.TrainingSet())
        for (int offset = 0; offset < 20; offset++)
        {
            var cratered = new BattleMap(flat);
            float x = offset * 0.01f;
            cratered.CarveCircle(new Float2(x, cratered.SurfaceY(x)), weapon.ExplosionRadius * weapon.TerrainDamage);
            Float2 escaped = cratered.Walk(new Float2(x, cratered.SurfaceY(x)), 3.5f, new MovementEnergy(4f));
            Assert(escaped.X > x + 3.4f, weapon.Id + ": player can climb out of its crater on flat ground");
        }
    }

    private static void ValidateBotAroundObstacles()
    {
        var map = new BattleMap(MapDefinition.TrainingYard());
        Float2 bot = Body(map, map.Definition.BotSpawnX);
        foreach (WeaponDefinition weapon in new[] { WeaponDefinition.TrainingRifle(), WeaponDefinition.AntiTank() })
        for (float x = -8.4f; x <= -1.6f; x += 0.85f)
        for (float wind = -1.5f; wind <= 1.5f; wind += 1.5f)
        {
            Float2 player = Body(map, x);
            var breeze = new Float2(wind, 0f);
            AimSolution aim = BotAimSolver.FindBest(weapon, angle => Muzzle(bot, -1, angle), player, breeze, -1, Step, map);
            ShotImpact impact = Fly(weapon, Muzzle(bot, -1, aim.AngleDegrees), aim, breeze, map, player, bot);
            Assert(Float2.Distance(impact.Point, player) < weapon.ExplosionRadius, $"{weapon.Id} reaches player at {x:0.00} in wind {wind:0.0}");
        }

        int chosen = BotAimSolver.ChooseWeapon(
            WeaponDefinition.TrainingSet(), 2, angle => Muzzle(bot, -1, angle), Body(map, map.Definition.PlayerSpawnX), Calm, -1, Step, map, out _);
        Assert(chosen != 2, "bot drops the laser while the bunker blocks it");
    }

    private static void ValidateFullBattles()
    {
        for (int seed = 0; seed < 12; seed++)
        {
            var random = new Random(seed);
            var map = new BattleMap(MapDefinition.TrainingYard());
            WeaponDefinition[] weapons = WeaponDefinition.TrainingSet();
            var turns = new TurnStateMachine();
            float[] xs = { map.Definition.PlayerSpawnX, map.Definition.BotSpawnX };
            Float2[] bodies = { Body(map, xs[0]), Body(map, xs[1]) };
            int[] hp = { 1000, 1000 };
            while (turns.Phase != BattlePhase.Finished)
            {
                Assert(turns.Round <= 60, $"battle {seed} finishes");
                bool playerTurn = turns.Phase == BattlePhase.PlayerAiming;
                int shooter = playerTurn ? 0 : 1, target = 1 - shooter, facing = playerTurn ? 1 : -1;
                var wind = new Float2((float)random.NextDouble() * 3f - 1.5f, 0f);
                int index = BotAimSolver.ChooseWeapon(
                    weapons, turns.Round - 1, angle => Muzzle(bodies[shooter], facing, angle), bodies[target], wind, facing, Step, map, out AimSolution aim);
                if (playerTurn) turns.PlayerFired(); else turns.BotFired();
                aim = new AimSolution(aim.AngleDegrees + (float)random.NextDouble() * 2.5f - 1.25f, aim.Power, aim.MissDistance);
                ShotImpact impact = Fly(weapons[index], Muzzle(bodies[shooter], facing, aim.AngleDegrees), aim, wind, map, bodies[0], bodies[1]);
                if (impact.Kind != ImpactKind.Escaped)
                {
                    for (int i = 0; i < 2; i++)
                        hp[i] -= DamageCalculator.Calculate(weapons[index], Float2.Distance(impact.Point, bodies[i]), 100, 80, i == shooter);
                    map.CarveCircle(impact.Point, weapons[index].ExplosionRadius * weapons[index].TerrainDamage);
                }
                for (int i = 0; i < 2; i++)
                {
                    float ground = map.SurfaceY(xs[i], bodies[i].Y - 0.9f);
                    if (ground <= BattleMap.NoGround) hp[i] = 0;
                    else bodies[i] = new Float2(xs[i], ground + 1f);
                }
                bool finished = hp[0] <= 0 || hp[1] <= 0;
                if (playerTurn) turns.PlayerProjectileResolved(finished); else turns.BotProjectileResolved(finished);
            }
        }
    }

    private static void ValidateSave(EquipmentCatalog catalog, PlayerProfile profile)
    {
        var json = new JsonSerializerOptions { IncludeFields = true };
        string directory = Path.Combine(Path.GetTempPath(), "army-save-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(directory, "save.json");
        try
        {
            var file = new SaveFile(path, data => JsonSerializer.Serialize(data, json), text => JsonSerializer.Deserialize<SaveData>(text, json));
            Assert(file.Read() == null, "missing save starts a new game");

            file.Write(profile.ToSave(new GameSettings { TargetFrameRate = 30, DragSensitivity = 1.5f }));
            SaveData loaded = file.Read();
            PlayerProfile restored = PlayerProfile.FromSave(loaded, catalog);
            Assert(JsonSerializer.Serialize(restored.ToSave(loaded.Settings), json) == File.ReadAllText(path), "save round trip keeps every field");
            Assert(restored.TotalStats(catalog).Equals(profile.TotalStats(catalog)), "restored profile has the same stats");
            Assert(loaded.Settings.TargetFrameRate == 30 && loaded.Settings.DragSensitivity == 1.5f, "settings survive");

            int saves = 0;
            restored.Changed += () => saves++;
            restored.SpendPotential("luck", out _);
            restored.SpendPotential("unknown", out _);
            Assert(saves == 1, "only successful changes request a save");

            file.Write(restored.ToSave(loaded.Settings));
            File.WriteAllText(path, "{ broken");
            SaveData recovered = file.Read();
            Assert(recovered != null && recovered.PotentialPoints == profile.PotentialPoints, "broken save falls back to the previous one");
            Assert(File.ReadAllText(file.RejectedPath) == "{ broken", "broken save is kept for inspection");

            SaveData edited = profile.ToSave(new GameSettings());
            edited.Gold = -5;
            edited.Items.Add(new SavedItem { Id = "removed_item", Count = 1 });
            edited.Equipped.Add("removed_item");
            PlayerProfile safe = PlayerProfile.FromSave(edited, catalog);
            Assert(safe.Gold == 0 && !safe.Owns("removed_item"), "invalid save values are dropped");
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    private const float Step = 1f / 60f;

    private static Float2 Body(BattleMap map, float x) => new(x, map.SurfaceY(x) + 1f);

    private static Float2 Muzzle(Float2 body, int facing, float worldDegrees)
    {
        float radians = worldDegrees * MathF.PI / 180f;
        return new Float2(body.X + 0.2f * facing + 1.25f * MathF.Cos(radians), body.Y + 1.25f * MathF.Sin(radians));
    }

    private static ShotImpact Fly(WeaponDefinition weapon, Float2 origin, AimSolution aim, Float2 wind, BattleMap map, Float2 player, Float2 bot)
    {
        var motion = new ProjectileMotion(weapon, origin, aim.AngleDegrees, aim.Power, wind);
        while (true)
        {
            motion.Step(Step);
            ShotImpact impact = ShotSimulator.Detect(motion, map, player, bot);
            if (impact.Kind != ImpactKind.None) return impact;
        }
    }

    private static void Assert(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException("FAILED: " + name);
    }
}
