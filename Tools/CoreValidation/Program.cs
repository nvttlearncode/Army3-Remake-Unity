using System;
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

        Console.WriteLine("Army Reborn core validation: OK");
        Console.WriteLine($"Rifle range sample: {calm[^1]}");
        Console.WriteLine($"Direct/edge/self damage: {direct}/{edge}/{self}");
        Console.WriteLine($"Terrain cells removed: {removed}");
        Console.WriteLine($"Bot aim: {botAim.AngleDegrees:0}° / {botAim.Power:P0} / miss {botAim.MissDistance:0.00}");
        Console.WriteLine($"Equipment records/starter HP: {catalog.Items.Count}/{starterStats.Health}");
    }

    private static void Assert(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException("FAILED: " + name);
    }
}
