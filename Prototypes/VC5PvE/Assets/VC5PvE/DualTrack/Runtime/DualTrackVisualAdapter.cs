using System.Collections.Generic;
using System.Linq;

namespace VC5PvE.DualTrack
{
    public static class DualTrackVisualAdapter
    {
        public static BattleState ToBattleState(DState state)
        {
            if (state == null) return null;
            var visual = new BattleState
            {
                Width = DState.BoardSize,
                Height = DState.BoardSize,
                Round = state.Round,
                Revision = state.Revision,
                RandomSeed = state.Seed,
                Phase = ToBattlePhase(state.Phase),
                LevelIndex = state.Stage,
                BossTelegraph = null
            };

            foreach (var u in state.Units)
            {
                if (u == null) continue;
                visual.Units.Add(new UnitState
                {
                    Id = u.Id,
                    Role = ToVisualRole(u.Role),
                    Team = u.Player ? Team.Player : Team.Enemy,
                    Position = new GridPos(u.Position.X, u.Position.Y),
                    Hp = u.Hp,
                    MaxHp = u.MaxHp,
                    Ap = 0,
                    MaxAp = 0,
                    Attack = DualTrackRules.WeaponDamage(u),
                    AttackRange = DualTrackRules.WeaponRange(u),
                    MoveSteps = DualTrackRules.MoveRange(u),
                    AttackUsed = u.AttackUsed,
                    Shield = u.Shield,
                    MarkExpiresRound = u.StarMark ? 99 : 0,
                    IsFacility = false,
                    Talents = new List<TalentKind>()
                });
            }
            // Note: Obstacles are intentionally rendered by DualTrackPropView so rocks/pillars/barrels
            // can spawn, take damage, explode, and be hurled dynamically mid-battle!
            return visual;
        }

        public static EnemyTurnPlan ToIntentPlan(DState state)
        {
            var intent = new EnemyTurnPlan();
            if (state == null || (state.Phase != DPhase.Player && state.Phase != DPhase.DiscardingForCard))
                return intent;

            var preview = DualTrackRules.EnemyPreview(state);
            foreach (var step in preview.EnemySteps)
            {
                var actorBefore = step.Before?.FindUnit(step.ActorId);
                var actorAfter = step.After?.FindUnit(step.ActorId);
                if (actorBefore == null) continue;

                var path = new List<GridPos>();
                foreach (var p in step.MovePath)
                {
                    if (p != actorBefore.Position)
                        path.Add(new GridPos(p.X, p.Y));
                }

                GridPos? dest = actorAfter != null && actorAfter.Position != actorBefore.Position
                    ? new GridPos(actorAfter.Position.X, actorAfter.Position.Y)
                    : (GridPos?)null;

                intent.Actions.Add(new ActionPlan
                {
                    IsValid = true,
                    Summary = step.Summary,
                    Path = path,
                    Request = new ActionRequest
                    {
                        Kind = !string.IsNullOrEmpty(step.TargetId) ? ActionKind.Attack : ActionKind.Move,
                        ActorId = step.ActorId,
                        TargetId = step.TargetId,
                        Destination = dest
                    }
                });
            }
            return intent;
        }

        public static UnitRole ToVisualRole(DRole role)
        {
            switch (role)
            {
                case DRole.Vanguard: return UnitRole.Warrior;
                case DRole.Archer: return UnitRole.Support;
                case DRole.Mage: return UnitRole.Mage;
                case DRole.Crossbow: return UnitRole.Shooter;
                case DRole.HeavyGuard: return UnitRole.Boss;
                default: return UnitRole.Guard;
            }
        }

        static BattlePhase ToBattlePhase(DPhase phase)
        {
            switch (phase)
            {
                case DPhase.Enemy: return BattlePhase.Enemy;
                case DPhase.Won: return BattlePhase.Victory;
                case DPhase.Lost: return BattlePhase.Defeat;
                default: return BattlePhase.Player;
            }
        }
    }
}
