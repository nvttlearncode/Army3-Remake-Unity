using System;

namespace ArmyRemake.Core
{
    public enum BattlePhase
    {
        PlayerAiming,
        PlayerProjectile,
        BotThinking,
        BotProjectile,
        Finished
    }

    public sealed class TurnStateMachine
    {
        public BattlePhase Phase { get; private set; } = BattlePhase.PlayerAiming;
        public int Round { get; private set; } = 1;

        public void PlayerFired()
        {
            Require(BattlePhase.PlayerAiming);
            Phase = BattlePhase.PlayerProjectile;
        }

        public void PlayerProjectileResolved(bool battleFinished)
        {
            Require(BattlePhase.PlayerProjectile);
            Phase = battleFinished ? BattlePhase.Finished : BattlePhase.BotThinking;
        }

        public void BotFired()
        {
            Require(BattlePhase.BotThinking);
            Phase = BattlePhase.BotProjectile;
        }

        public void BotProjectileResolved(bool battleFinished)
        {
            Require(BattlePhase.BotProjectile);
            if (battleFinished)
            {
                Phase = BattlePhase.Finished;
                return;
            }
            Round++;
            Phase = BattlePhase.PlayerAiming;
        }

        public void Reset()
        {
            Round = 1;
            Phase = BattlePhase.PlayerAiming;
        }

        private void Require(BattlePhase expected)
        {
            if (Phase != expected)
                throw new InvalidOperationException($"Expected phase {expected}, actual phase {Phase}.");
        }
    }
}

