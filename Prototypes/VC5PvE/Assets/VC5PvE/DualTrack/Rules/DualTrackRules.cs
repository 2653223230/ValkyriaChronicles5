using System;
using System.Collections.Generic;
using System.Linq;

namespace VC5PvE.DualTrack
{
    public static class DualTrackRules
    {
        public static int CardCost(DCard card)
        {
            switch (card)
            {
                case DCard.SwapPlaces:
                case DCard.FieldWit:
                    return 0;
                case DCard.CrossPincer:
                    return 2;
                default:
                    return 1;
            }
        }

        public static DCardTargetMode TargetMode(DCard card)
        {
            switch (card)
            {
                case DCard.RaisePillar:
                case DCard.DropBarrel:
                    return DCardTargetMode.EmptyCell;
                case DCard.GravityPull:
                    return DCardTargetMode.AnyCell;
                case DCard.TacticalEncore:
                    return DCardTargetMode.AllySingle;
                case DCard.SwapPlaces:
                    return DCardTargetMode.AllySwapPair;
                case DCard.CrossPincer:
                    return DCardTargetMode.EnemySingle;
                case DCard.Shockwave:
                    return DCardTargetMode.EnemyPushDir;
                case DCard.BoulderToss:
                    return DCardTargetMode.ObstacleToEnemy;
                case DCard.WindPad:
                    return DCardTargetMode.EmptyCellDir;
                case DCard.FieldWit:
                    return DCardTargetMode.InstantField;
                default:
                    return DCardTargetMode.InstantField;
            }
        }

        public static bool Inside(DPos p) => p.X >= 0 && p.X < DState.BoardSize && p.Y >= 0 && p.Y < DState.BoardSize;

        public static bool IsBlockedForMove(DState s, DPos p) =>
            !Inside(p) || s.UnitAt(p) != null || s.BlockingPropAt(p) != null;

        public static bool IsEmptyForSpawn(DState s, DPos p) =>
            Inside(p) && s.UnitAt(p) == null && s.BlockingPropAt(p) == null;

        public static IEnumerable<DPos> Neighbors(DPos p)
        {
            yield return new DPos(p.X, p.Y - 1);
            yield return new DPos(p.X - 1, p.Y);
            yield return new DPos(p.X + 1, p.Y);
            yield return new DPos(p.X, p.Y + 1);
        }

        public static bool IsBasicAttackUnlocked(DState s) => s == null || s.Stage >= 2;

        public static bool CanUseAttackMode(DUnit u, DAttackMode mode, DState s = null)
        {
            if (u == null || !u.Player || !u.Alive) return false;
            if (mode == DAttackMode.Skill && u.Role == DRole.Archer && u.MoveUsed) return false;
            if (mode == DAttackMode.Basic && s != null && !IsBasicAttackUnlocked(s))
                return u.Role == DRole.Archer && u.MoveUsed;
            return true;
        }

        public static DAttackMode ResolveAttackMode(DUnit u, DAttackMode requested, DState s = null) =>
            CanUseAttackMode(u, requested, s) ? requested : (CanUseAttackMode(u, DAttackMode.Skill, s) ? DAttackMode.Skill : DAttackMode.Basic);

        public static int WeaponRange(DUnit u, DAttackMode mode = DAttackMode.Skill)
        {
            if (u == null) return 1;
            switch (u.Role)
            {
                case DRole.Archer: return mode == DAttackMode.Skill && !u.MoveUsed ? 4 : 3;
                case DRole.Mage: return 2;
                case DRole.Crossbow: return 3;
                default: return 1;
            }
        }

        public static int WeaponDamage(DUnit u) => WeaponDamage(u, ResolveAttackMode(u, DAttackMode.Skill));

        static int WeaponDamage(DUnit u, DAttackMode mode)
        {
            if (u == null) return 1;
            switch (u.Role)
            {
                case DRole.Vanguard: return mode == DAttackMode.Basic ? 4 : 2;
                case DRole.Archer: return mode == DAttackMode.Skill ? 5 : 3;
                case DRole.Mage: return mode == DAttackMode.Basic ? 3 : 1;
                case DRole.Scout:
                case DRole.Crossbow:
                case DRole.Patrol:
                    return 3;
                case DRole.HeavyGuard: return 4;
                default: return 2;
            }
        }

        public static int MoveRange(DUnit u)
        {
            if (u == null) return 0;
            if (u.Player) return u.Role == DRole.Vanguard ? 3 : 2;
            switch (u.Role)
            {
                case DRole.Scout: return 3;
                case DRole.Patrol:
                case DRole.HeavyGuard: return 2;
                default: return 1;
            }
        }

        public static bool HasSight(DState s, DPos a, DPos b)
        {
            if (!Inside(a) || !Inside(b)) return false;
            foreach (var prop in s.Props)
            {
                if (prop.Hp <= 0 || !prop.BlocksSight) continue;
                var wall = prop.Position;
                if (wall == a || wall == b) continue;
                const double e = 1e-8;
                double lo = 0, hi = 1;
                if (Clip(a.X + .5, b.X - a.X, wall.X + e, wall.X + 1 - e, ref lo, ref hi) &&
                    Clip(a.Y + .5, b.Y - a.Y, wall.Y + e, wall.Y + 1 - e, ref lo, ref hi) &&
                    hi - lo > e)
                    return false;
            }
            return true;
        }

        static bool Clip(double start, double delta, double min, double max, ref double lo, ref double hi)
        {
            if (Math.Abs(delta) < 1e-12) return start > min && start < max;
            double a = (min - start) / delta, b = (max - start) / delta;
            if (a > b) { double t = a; a = b; b = t; }
            lo = Math.Max(lo, a);
            hi = Math.Min(hi, b);
            return hi > lo;
        }

        public static Dictionary<DPos, List<DPos>> ReachablePaths(DState s, DUnit unit, int maxSteps)
        {
            var paths = new Dictionary<DPos, List<DPos>>();
            if (s == null || unit == null || !unit.Alive || maxSteps <= 0) return paths;
            paths[unit.Position] = new List<DPos> { unit.Position };
            var q = new Queue<DPos>();
            q.Enqueue(unit.Position);
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                if (paths[cur].Count - 1 >= maxSteps) continue;
                foreach (var n in Neighbors(cur))
                {
                    if (paths.ContainsKey(n) || IsBlockedForMove(s, n)) continue;
                    var nextPath = new List<DPos>(paths[cur]) { n };
                    paths[n] = nextPath;
                    // Stepping onto a WindZone immediately slides on arrival, so path stops there.
                    if (s.WindAt(n) == null)
                        q.Enqueue(n);
                }
            }
            paths.Remove(unit.Position);
            return paths;
        }

        public static DPlan Plan(DState before, DAction action) => ExecuteInternal(before, action);

        public static DPlan Apply(DState state, DAction action)
        {
            var plan = ExecuteInternal(state, action);
            if (plan.Valid) CopyState(state, plan.After);
            return plan;
        }

        static void CopyState(DState dst, DState src)
        {
            dst.Stage = src.Stage;
            dst.Act = src.Act;
            dst.Round = src.Round;
            dst.Energy = src.Energy;
            dst.Seed = src.Seed;
            dst.Revision = src.Revision;
            dst.Phase = src.Phase;
            dst.HandHidden = src.HandHidden;
            dst.PendingCardDiscardCount = src.PendingCardDiscardCount;
            dst.Stage2WaveSpawned = src.Stage2WaveSpawned;
            dst.OpeningRewardCardId = src.OpeningRewardCardId;
            dst.FirstKillBonusUsed = src.FirstKillBonusUsed;
            dst.VanguardPassiveCount = src.VanguardPassiveCount;
            dst.ArcherPassiveCount = src.ArcherPassiveCount;
            dst.MagePassiveCount = src.MagePassiveCount;
            dst.HadCollisionOrStarburstThisRound = src.HadCollisionOrStarburstThisRound;
            dst.NextSpawnSeq = src.NextSpawnSeq;
            dst.Units = src.Units;
            dst.Props = src.Props;
            dst.Hand = src.Hand;
            dst.Deck = src.Deck;
            dst.Discard = src.Discard;
        }

        static DPlan Invalid(DPlan p, string reason) { p.Valid = false; p.Reason = reason; return p; }

        static DPlan ExecuteInternal(DState before, DAction a)
        {
            var plan = new DPlan();
            if (before == null || a == null) return Invalid(plan, "无效指令");
            var s = before.Clone();
            plan.After = s;

            if (a.Kind == DActionKind.ChooseDiscard)
            {
                if (s.Phase != DPhase.DiscardingForCard || s.PendingCardDiscardCount <= 0)
                    return Invalid(plan, "当前无需弃牌");
                var discardCard = s.Hand.FirstOrDefault(c => c.Id == a.CardId);
                if (discardCard == null) return Invalid(plan, "请选择手牌中的一张牌弃置");
                s.Hand.Remove(discardCard);
                s.Discard.Add(discardCard);
                s.PendingCardDiscardCount--;
                if (s.PendingCardDiscardCount <= 0) s.Phase = DPhase.Player;
                s.Revision++;
                plan.Valid = true;
                plan.Summary = "战地急智：弃置「" + DualTrackCopy.CardName(discardCard.Kind) + "」";
                CheckVictoryOrTransition(s, plan);
                return plan;
            }

            if (s.Phase != DPhase.Player) return Invalid(plan, "当前不是我方自由行动阶段");

            int energyBefore = s.Energy;
            int cardsDrawnCounter = 0;
            var ctx = new EvalContext(s, plan, () => cardsDrawnCounter++);

            if (a.Kind == DActionKind.FreeMove)
            {
                var actor = s.FindUnit(a.ActorId);
                if (actor == null || !actor.Alive || !actor.Player) return Invalid(plan, "请选择存活的我方队员");
                if (actor.MoveRemaining <= 0) return Invalid(plan, actor.Name + "本回合移动力已用完");
                if (!a.TargetCell.HasValue) return Invalid(plan, "请选择移动落点");
                int moveRange = actor.MoveRemaining;
                var paths = ReachablePaths(s, actor, moveRange);
                if (!paths.TryGetValue(a.TargetCell.Value, out var movePath))
                    return Invalid(plan, "请选择 " + moveRange + " 格内可到达的空地");

                var from = actor.Position;
                int steps = Math.Max(1, movePath.Count - 1);
                actor.Position = a.TargetCell.Value;
                actor.MoveRemaining = Math.Max(0, actor.MoveRemaining - steps);
                actor.MoveUsed = true;
                plan.Path.AddRange(movePath);
                plan.Events.Add(new DEvent { Kind = DEventKind.Move, ActorId = actor.Id, From = from, To = actor.Position, Label = actor.Name + " 移动" });
                TriggerWindIfPresent(ctx, actor);
                plan.Summary = actor.Name + " 移动至 " + actor.Position.Coord + "（剩 " + actor.MoveRemaining + " 移动力）";
            }
            else if (a.Kind == DActionKind.FreeAttack)
            {
                string error = ExecuteFreeAttack(ctx, a);
                if (error != null) return Invalid(plan, error);
            }
            else if (a.Kind == DActionKind.PlayCard)
            {
                if (s.HandHidden) return Invalid(plan, "战术卡匣尚未解锁");
                var card = s.Hand.FirstOrDefault(c => c.Id == a.CardId);
                if (card == null) return Invalid(plan, "该卡牌不在手牌中");
                int cost = CardCost(card.Kind);
                if (s.Energy < cost) return Invalid(plan, "指挥能量不足（需要 " + cost + " 能量）");

                if (!ExecuteCardEffect(ctx, card, a, out string err))
                    return Invalid(plan, err);

                s.Energy = Math.Max(0, s.Energy - cost + ctx.RefundEnergy);
                if (s.Energy > DState.MaxEnergy) s.Energy = DState.MaxEnergy;
                plan.EnergySpent = cost;
                s.Hand.Remove(card);
                s.Discard.Add(card);
                FlushPendingReactions(ctx);
            }
            else return Invalid(plan, "未知操作");

            s.Revision++;
            plan.Valid = true;
            plan.EnergyGained = Math.Max(0, ctx.TotalEnergyGenerated);
            plan.CardsDrawn = cardsDrawnCounter;
            CheckVictoryOrTransition(s, plan);
            return plan;
        }

        static string ExecuteFreeAttack(EvalContext ctx, DAction action)
        {
            var s = ctx.State;
            var plan = ctx.Plan;
            var actor = s.FindUnit(action.ActorId);
            if (actor == null || !actor.Alive || !actor.Player) return "请选择存活的我方队员";
            if (actor.AttackUsed) return actor.Name + "本回合免费攻击已用完";

            var mode = action.AttackMode;
            if (!CanUseAttackMode(actor, mode, s))
                return mode == DAttackMode.Basic ? "第 1 关暂未解锁【直击普攻】，请先使用招牌战技" : "本回合已移动，无法使用架狙重矢";
            if (actor.Role == DRole.Mage && mode == DAttackMode.Skill)
                return ExecuteStarfire(ctx, actor, action);

            DUnit target = !string.IsNullOrEmpty(action.TargetId) ? s.FindUnit(action.TargetId)
                : (action.TargetCell.HasValue ? s.UnitAt(action.TargetCell.Value) : null);
            DProp barrel = target == null && action.TargetCell.HasValue ? s.BlockingPropAt(action.TargetCell.Value) : null;
            if (barrel?.Kind != DPropKind.ExplosiveBarrel) barrel = null;

            if (target == null && barrel == null) return "请选择攻击范围内的敌人或爆裂桶";
            if (target != null && (target.Player || !target.Alive)) return "只能攻击敌方目标";

            DPos aimPos = target != null ? target.Position : barrel.Position;
            if (actor.Position.Distance(aimPos) > WeaponRange(actor, mode) || !HasSight(s, actor.Position, aimPos))
                return "目标不在射程内或被石障遮挡";

            int damage = WeaponDamage(actor, mode);
            bool shieldBash = actor.Role == DRole.Vanguard && mode == DAttackMode.Skill;
            string attackName = DualTrackCopy.HeroAttackName(actor.Role, mode);
            actor.AttackUsed = true;
            plan.AffectedCells.Add(aimPos);
            plan.Events.Add(new DEvent
            {
                Kind = DEventKind.Attack,
                ActorId = actor.Id,
                TargetId = target?.Id,
                From = actor.Position,
                To = aimPos,
                Amount = damage,
                Label = attackName
            });

            if (barrel != null)
            {
                if (shieldBash) GainShield(ctx, actor, 2);
                DetonateBarrel(ctx, barrel);
                plan.Summary = actor.Name + " 引爆了爆裂桶！";
            }
            else
            {
                bool deferStarMark = shieldBash && target.StarMark;
                DealUnitDamage(ctx, target, damage, detonateStarMark: !shieldBash, sourceActorId: actor.Id);

                if (shieldBash)
                {
                    GainShield(ctx, actor, 2);
                    // Resolve the push and any collision before bursting this mark once.
                    target.StarMark = false;
                    if (target.Alive)
                    {
                        int dx = Math.Sign(aimPos.X - actor.Position.X);
                        int dy = Math.Sign(aimPos.Y - actor.Position.Y);
                        ForceSlide(ctx, target, dx, dy, 1);
                    }
                    if (deferStarMark)
                        QueueStarExplosion(ctx, target.Position, target.Alive ? target : null);
                }

                if (actor.Role == DRole.Archer && (damage >= 4 || !target.Alive))
                    TriggerArcherEnergyPassive(ctx);

                plan.Summary = actor.Name + " · " + attackName;
            }

            FlushPendingReactions(ctx);
            return null;
        }

        static string ExecuteStarfire(EvalContext ctx, DUnit actor, DAction action)
        {
            var s = ctx.State;
            var plan = ctx.Plan;
            DPos? aim = action.TargetCell ?? s.FindUnit(action.TargetId)?.Position;
            if (!aim.HasValue) return "请选择射程 2 内的目标格";

            DPos center = aim.Value;
            if (actor.Position.Distance(center) > WeaponRange(actor) || !HasSight(s, actor.Position, center))
                return "目标超出射程 2 或被石障遮挡";
            var blocking = s.BlockingPropAt(center);
            if (blocking != null && blocking.Kind != DPropKind.ExplosiveBarrel)
                return "不能以石头或石柱为中心";

            var splashCells = new List<DPos> { center };
            splashCells.AddRange(Neighbors(center).Where(Inside));
            var hitEnemies = splashCells.Select(s.UnitAt).Where(u => u != null && !u.Player).ToList();
            var hitBarrels = splashCells.Select(s.BlockingPropAt).Where(pr => pr?.Kind == DPropKind.ExplosiveBarrel).ToList();
            if (hitEnemies.Count == 0 && hitBarrels.Count == 0)
                return "星火散射至少需命中 1 名敌人或爆裂桶";

            actor.AttackUsed = true;
            plan.AffectedCells.AddRange(splashCells);
            string attackName = DualTrackCopy.HeroAttackName(actor.Role, DAttackMode.Skill);
            int damage = WeaponDamage(actor, DAttackMode.Skill);
            plan.Events.Add(new DEvent { Kind = DEventKind.Attack, ActorId = actor.Id, From = actor.Position, To = center, Amount = damage, Label = attackName });

            foreach (var enemy in hitEnemies)
            {
                DealUnitDamage(ctx, enemy, damage, detonateStarMark: false, sourceActorId: actor.Id);
                if (enemy.Alive && !enemy.StarMark)
                {
                    enemy.StarMark = true;
                    plan.Events.Add(new DEvent { Kind = DEventKind.StarMarkApplied, TargetId = enemy.Id, To = enemy.Position, Label = "★ 星痕" });
                }
            }
            foreach (var barrel in hitBarrels)
                DetonateBarrel(ctx, barrel);

            if (hitEnemies.Count >= 2)
                TriggerMageDrawPassive(ctx, "命中" + hitEnemies.Count + "敌");
            FlushPendingReactions(ctx);
            plan.Summary = actor.Name + " · " + attackName + "（命中 " + hitEnemies.Count + " 名敌人）";
            return null;
        }

        static bool ExecuteCardEffect(EvalContext ctx, DCardInstance card, DAction a, out string error)
        {
            var s = ctx.State;
            var plan = ctx.Plan;
            error = null;

            switch (card.Kind)
            {
                case DCard.RaisePillar:
                {
                    if (!a.TargetCell.HasValue || !IsEmptyForSpawn(s, a.TargetCell.Value))
                    { error = "请将【升起石柱】拖到空地上"; return false; }
                    var cell = a.TargetCell.Value;
                    s.Props.RemoveAll(pr => pr.Kind == DPropKind.WindZone && pr.Position == cell);
                    SpawnProp(ctx, DPropKind.StonePillar, cell, 4);
                    plan.AffectedCells.Add(cell);
                    plan.Summary = "升起石柱 → " + cell.Coord;
                    return true;
                }
                case DCard.DropBarrel:
                {
                    if (!a.TargetCell.HasValue || !IsEmptyForSpawn(s, a.TargetCell.Value))
                    { error = "请将【空投爆裂桶】拖到空地上"; return false; }
                    var cell = a.TargetCell.Value;
                    SpawnProp(ctx, DPropKind.ExplosiveBarrel, cell, 1);
                    DrawCards(ctx, 1);
                    plan.AffectedCells.Add(cell);
                    plan.Summary = "空投爆裂桶 → " + cell.Coord + "（抽 1 张牌）";
                    return true;
                }
                case DCard.SwapPlaces:
                {
                    var u1 = s.FindUnit(a.ActorId);
                    var u2 = !string.IsNullOrEmpty(a.TargetId) ? s.FindUnit(a.TargetId) : (a.TargetCell.HasValue ? s.UnitAt(a.TargetCell.Value) : null);
                    if (u1 == null || u2 == null || !u1.Player || !u2.Player || !u1.Alive || !u2.Alive || u1.Id == u2.Id)
                    { error = "请选择两名不同的我方队员互换位置"; return false; }
                    var p1 = u1.Position;
                    var p2 = u2.Position;
                    u1.Position = p2;
                    u2.Position = p1;
                    plan.AffectedCells.Add(p1);
                    plan.AffectedCells.Add(p2);
                    plan.Events.Add(new DEvent { Kind = DEventKind.Move, ActorId = u1.Id, From = p1, To = p2, Label = "换位" });
                    plan.Events.Add(new DEvent { Kind = DEventKind.Move, ActorId = u2.Id, From = p2, To = p1, Label = "换位" });
                    GainShield(ctx, u1, 2);
                    GainShield(ctx, u2, 2);
                    TriggerWindIfPresent(ctx, u1);
                    TriggerWindIfPresent(ctx, u2);
                    plan.Summary = "移形换影：" + u1.Name + " 与 " + u2.Name + "（各得 2 盾）";
                    return true;
                }
                case DCard.GravityPull:
                {
                    if (!a.TargetCell.HasValue || !Inside(a.TargetCell.Value))
                    { error = "请选择棋盘上的引力中心格"; return false; }
                    var center = a.TargetCell.Value;
                    var dirs = new[] { new DPos(0, -1), new DPos(0, 1), new DPos(-1, 0), new DPos(1, 0) };
                    var affectedAny = false;
                    plan.AffectedCells.Add(center);
                    foreach (var d in dirs)
                    {
                        for (int dist = 1; dist <= 2; dist++)
                        {
                            var check = center.Offset(d.X * dist, d.Y * dist);
                            if (!Inside(check)) continue;
                            plan.AffectedCells.Add(check);
                            var enemy = s.UnitAt(check);
                            if (enemy != null && !enemy.Player)
                            {
                                affectedAny = true;
                                ForceSlide(ctx, enemy, -d.X, -d.Y, 1);
                            }
                        }
                    }
                    if (!affectedAny) { error = "十字 2 格内没有可拉扯的敌人"; return false; }
                    plan.Summary = "引力牵引 → 中心 " + center.Coord;
                    return true;
                }
                case DCard.Shockwave:
                {
                    var enemy = !string.IsNullOrEmpty(a.TargetId) ? s.FindUnit(a.TargetId) : null;
                    if (enemy == null || enemy.Player || !enemy.Alive)
                    { error = "请先选择一名敌军"; return false; }
                    if (!a.SecondaryCell.HasValue || enemy.Position.Distance(a.SecondaryCell.Value) != 1)
                    { error = "请选择敌人相邻四格之一作为推开方向"; return false; }
                    int dx = a.SecondaryCell.Value.X - enemy.Position.X;
                    int dy = a.SecondaryCell.Value.Y - enemy.Position.Y;
                    plan.AffectedCells.Add(enemy.Position);
                    plan.AffectedCells.Add(a.SecondaryCell.Value);
                    DealUnitDamage(ctx, enemy, 1, detonateStarMark: true, sourceActorId: null);
                    if (enemy.Alive)
                        ForceSlide(ctx, enemy, dx, dy, 1);
                    plan.Summary = "冲击气浪 → 推击 " + enemy.Name;
                    return true;
                }
                case DCard.TacticalEncore:
                {
                    var ally = !string.IsNullOrEmpty(a.TargetId) ? s.FindUnit(a.TargetId)
                        : (!string.IsNullOrEmpty(a.ActorId) ? s.FindUnit(a.ActorId)
                        : (a.TargetCell.HasValue ? s.UnitAt(a.TargetCell.Value) : null));
                    if (ally == null || !ally.Player || !ally.Alive)
                    { error = "请拖给一名存活的我方队员"; return false; }
                    if (!ally.AttackUsed)
                    { error = ally.Name + "本回合还未攻击过，无需重置"; return false; }
                    ally.AttackUsed = false;
                    plan.AffectedCells.Add(ally.Position);
                    plan.Summary = "战术再动：" + ally.Name + " 可再次发动攻击！";
                    return true;
                }
                case DCard.FieldWit:
                {
                    bool bonus = s.HadCollisionOrStarburstThisRound;
                    DrawCards(ctx, 2);
                    if (bonus) GainEnergy(ctx, 1, "急智回能");
                    if (s.Hand.Count(c => c.Id != card.Id) > 0)
                    {
                        s.Phase = DPhase.DiscardingForCard;
                        s.PendingCardDiscardCount = 1;
                    }
                    plan.Summary = "战地急智：抽 2 张牌" + (bonus ? " 并 +1 能量" : "") + "，请点选 1 张手牌弃置";
                    return true;
                }
                case DCard.CrossPincer:
                {
                    var enemy = !string.IsNullOrEmpty(a.TargetId) ? s.FindUnit(a.TargetId)
                        : (a.TargetCell.HasValue ? s.UnitAt(a.TargetCell.Value) : null);
                    if (enemy == null || enemy.Player || !enemy.Alive)
                    { error = "请拖向一名敌人"; return false; }

                    var attackers = s.Units.Where(u => u.Player && u.Alive &&
                        u.Position.Distance(enemy.Position) <= WeaponRange(u) &&
                        HasSight(s, u.Position, enemy.Position)).ToList();
                    if (attackers.Count < 2)
                    { error = "需要至少 2 名队员射程覆盖该敌人才能发动十字夹击"; return false; }

                    bool flanked = IsOppositeFlank(attackers, enemy.Position);
                    plan.FlankedBonus = flanked;
                    plan.AffectedCells.Add(enemy.Position);

                    if (flanked)
                    {
                        plan.ShieldBroken = enemy.Shield;
                        enemy.Shield = 0;
                        ctx.RefundEnergy += 1;
                    }
                    foreach (var ally in attackers)
                    {
                        if (!enemy.Alive) break;
                        int dmg = WeaponDamage(ally);
                        plan.Events.Add(new DEvent { Kind = DEventKind.Attack, ActorId = ally.Id, TargetId = enemy.Id, From = ally.Position, To = enemy.Position, Amount = dmg, Label = ally.Name + "合击" });
                        DealUnitDamage(ctx, enemy, dmg, detonateStarMark: true, sourceActorId: ally.Id);
                    }
                    if (flanked && enemy.Alive)
                        DealUnitDamage(ctx, enemy, 3, detonateStarMark: true, sourceActorId: attackers[0].Id);
                    else if (flanked && !enemy.Alive)
                        plan.Events.Add(new DEvent { Kind = DEventKind.EnergyGain, To = enemy.Position, Amount = 1, Label = "夹击破盾 返还 1 能量" });

                    if (flanked) ctx.TotalEnergyGenerated += 1;
                    plan.Summary = "十字夹击！" + (flanked ? "（两边夹击：破盾 +3 伤，返还 1 能量！）" : "（双人围攻）");
                    return true;
                }
                case DCard.BoulderToss:
                {
                    if (!a.TargetCell.HasValue) { error = "请先选择一块石头或石柱"; return false; }
                    var rock = s.BlockingPropAt(a.TargetCell.Value);
                    if (rock == null || (rock.Kind != DPropKind.NaturalRock && rock.Kind != DPropKind.StonePillar))
                    { error = "只能抓起天然巨石或石柱"; return false; }
                    var enemy = !string.IsNullOrEmpty(a.TargetId) ? s.FindUnit(a.TargetId)
                        : (a.SecondaryCell.HasValue ? s.UnitAt(a.SecondaryCell.Value) : null);
                    if (enemy == null || enemy.Player || !enemy.Alive)
                    { error = "请选择 3 格内要砸向的敌人"; return false; }
                    if (rock.Position.Distance(enemy.Position) > 3)
                    { error = "目标敌人超出投掷距离（最多 3 格）"; return false; }

                    DPos rockOrigin = rock.Position;
                    DPos enemyPos = enemy.Position;
                    s.Props.Remove(rock);
                    plan.Events.Add(new DEvent { Kind = DEventKind.PropDestroyed, From = rockOrigin, To = enemyPos, Label = "抓起巨石" });
                    plan.AffectedCells.Add(rockOrigin);
                    plan.AffectedCells.Add(enemyPos);

                    DealUnitDamage(ctx, enemy, 4, detonateStarMark: true, sourceActorId: null);

                    int dx = enemyPos.X - rockOrigin.X;
                    int dy = enemyPos.Y - rockOrigin.Y;
                    DPos behind = Math.Abs(dx) >= Math.Abs(dy)
                        ? enemyPos.Offset(Math.Sign(dx), 0)
                        : enemyPos.Offset(0, Math.Sign(dy));
                    DPos? pillarCell = ResolveBoulderLandingCell(s, enemyPos, behind);
                    if (pillarCell.HasValue)
                    {
                        SpawnProp(ctx, DPropKind.StonePillar, pillarCell.Value, 4);
                        plan.AffectedCells.Add(pillarCell.Value);
                    }
                    plan.Summary = "搬山投掷：巨石重砸 " + enemy.Name + "（4伤）并落下石柱！";
                    return true;
                }
                case DCard.WindPad:
                {
                    if (!a.TargetCell.HasValue || !IsEmptyForSpawn(s, a.TargetCell.Value))
                    { error = "请先选择空地铺设风场"; return false; }
                    var cell = a.TargetCell.Value;
                    if (!a.SecondaryCell.HasValue || cell.Distance(a.SecondaryCell.Value) != 1)
                    { error = "请选择相邻格指定吹风方向"; return false; }
                    int dx = a.SecondaryCell.Value.X - cell.X;
                    int dy = a.SecondaryCell.Value.Y - cell.Y;
                    s.Props.RemoveAll(pr => pr.Kind == DPropKind.WindZone && pr.Position == cell);
                    var wind = new DProp
                    {
                        Id = "wind-" + (s.NextSpawnSeq++),
                        Kind = DPropKind.WindZone,
                        Position = cell,
                        Hp = 1,
                        MaxHp = 1,
                        DirX = dx,
                        DirY = dy,
                        RemainingRounds = 2
                    };
                    s.Props.Add(wind);
                    plan.AffectedCells.Add(cell);
                    plan.Events.Add(new DEvent { Kind = DEventKind.PropSpawned, From = cell, To = a.SecondaryCell.Value, Label = "弹射风场" });
                    plan.Summary = "铺设弹射风场 → " + cell.Coord;
                    return true;
                }
                default:
                    error = "未实现的卡牌";
                    return false;
            }
        }

        static DPos? ResolveBoulderLandingCell(DState s, DPos enemyPos, DPos preferredBehind)
        {
            if (IsEmptyForSpawn(s, preferredBehind)) return preferredBehind;
            foreach (var n in Neighbors(enemyPos))
            {
                if (n != preferredBehind && IsEmptyForSpawn(s, n)) return n;
            }
            if (IsEmptyForSpawn(s, enemyPos)) return enemyPos;
            for (int r = 2; r <= 3; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Abs(dx) + Math.Abs(dy) != r) continue;
                        var c = enemyPos.Offset(dx, dy);
                        if (IsEmptyForSpawn(s, c)) return c;
                    }
                }
            }
            return null;
        }

        public static List<DPos> CrossPincerFlankHintCells(DState s, DUnit enemy)
        {
            var hints = new List<DPos>();
            if (s == null || enemy == null || !enemy.Alive || enemy.Player) return hints;

            var allies = s.Units.Where(u => u.Player && u.Alive).ToList();
            if (allies.Count < 2) return hints;

            var currentAttackers = allies.Where(u =>
                u.Position.Distance(enemy.Position) <= WeaponRange(u) &&
                HasSight(s, u.Position, enemy.Position)).ToList();
            if (currentAttackers.Count >= 2 && IsOppositeFlank(currentAttackers, enemy.Position))
                return hints;

            var reachableNow = new HashSet<DPos>();
            var fallbackCells = new HashSet<DPos>();

            foreach (var mover in allies)
            {
                var others = allies.Where(a => a.Id != mover.Id &&
                    a.Position.Distance(enemy.Position) <= WeaponRange(a) &&
                    HasSight(s, a.Position, enemy.Position)).ToList();
                if (others.Count == 0) continue;

                var paths = mover.MoveRemaining > 0 ? ReachablePaths(s, mover, mover.MoveRemaining) : null;
                int rangeIfMoved = mover.Role == DRole.Archer ? 3 : WeaponRange(mover);

                for (int y = 0; y < DState.BoardSize; y++)
                {
                    for (int x = 0; x < DState.BoardSize; x++)
                    {
                        var c = new DPos(x, y);
                        if (!IsEmptyForSpawn(s, c)) continue;
                        if (c.Distance(enemy.Position) > rangeIfMoved || !HasSight(s, c, enemy.Position)) continue;

                        bool flanks = false;
                        foreach (var other in others)
                        {
                            var tempMover = mover.Clone();
                            tempMover.Position = c;
                            if (IsOppositeFlank(new List<DUnit> { other, tempMover }, enemy.Position))
                            {
                                flanks = true;
                                break;
                            }
                        }
                        if (!flanks) continue;

                        if (paths != null && paths.ContainsKey(c))
                            reachableNow.Add(c);
                        else if (c.Distance(enemy.Position) <= 2)
                            fallbackCells.Add(c);
                    }
                }
            }

            hints.AddRange(reachableNow.Count > 0 ? reachableNow : fallbackCells);
            return hints;
        }

        static bool IsOppositeFlank(List<DUnit> attackers, DPos target)
        {
            for (int i = 0; i < attackers.Count; i++)
            {
                for (int j = i + 1; j < attackers.Count; j++)
                {
                    int dx1 = attackers[i].Position.X - target.X, dy1 = attackers[i].Position.Y - target.Y;
                    int dx2 = attackers[j].Position.X - target.X, dy2 = attackers[j].Position.Y - target.Y;
                    // Opposite sides along X or opposite sides along Y
                    if ((dx1 * dx2 < 0 && dy1 == 0 && dy2 == 0) || (dy1 * dy2 < 0 && dx1 == 0 && dx2 == 0) ||
                        (dx1 * dx2 < 0 && Math.Abs(dy1) <= 1 && Math.Abs(dy2) <= 1) && (dy1 * dy2 <= 0))
                        return true;
                }
            }
            return false;
        }

        sealed class EvalContext
        {
            public readonly DState State;
            public readonly DPlan Plan;
            public readonly Action OnCardDrawn;
            public readonly Queue<(DPos Pos, DUnit Primary)> PendingStarExplosions = new Queue<(DPos, DUnit)>();
            public readonly Queue<DProp> PendingBarrels = new Queue<DProp>();
            public readonly HashSet<string> ExplodedBarrelIds = new HashSet<string>();
            public int TotalEnergyGenerated;
            public int RefundEnergy;
            public bool VanguardPassiveTriggeredThisAction;
            public bool ArcherPassiveTriggeredThisAction;
            public bool MagePassiveTriggeredThisAction;

            public EvalContext(DState s, DPlan p, Action onDraw)
            {
                State = s;
                Plan = p;
                OnCardDrawn = onDraw;
            }
        }

        static void SpawnProp(EvalContext ctx, DPropKind kind, DPos pos, int hp)
        {
            var prop = new DProp
            {
                Id = kind.ToString().ToLowerInvariant() + "-" + (ctx.State.NextSpawnSeq++),
                Kind = kind,
                Position = pos,
                Hp = hp,
                MaxHp = hp
            };
            ctx.State.Props.Add(prop);
            ctx.Plan.Events.Add(new DEvent { Kind = DEventKind.PropSpawned, TargetId = prop.Id, To = pos, Amount = hp, Label = DualTrackCopy.PropName(kind) });
        }

        static void GainShield(EvalContext ctx, DUnit u, int amount)
        {
            if (u == null || !u.Alive || amount <= 0) return;
            u.Shield += amount;
            ctx.Plan.Events.Add(new DEvent { Kind = DEventKind.ShieldGain, TargetId = u.Id, To = u.Position, Amount = amount, Label = "护盾+" + amount });
        }

        static void GainEnergy(EvalContext ctx, int amount, string reason)
        {
            if (amount <= 0) return;
            int before = ctx.State.Energy;
            ctx.State.Energy = Math.Min(DState.MaxEnergy, ctx.State.Energy + amount);
            int actual = Math.Max(0, ctx.State.Energy - before);
            ctx.TotalEnergyGenerated += amount;
            ctx.Plan.Events.Add(new DEvent { Kind = DEventKind.EnergyGain, Amount = amount, Label = reason + " 能量 +" + amount });
            _ = actual;
        }

        static void DrawCards(EvalContext ctx, int count)
        {
            var s = ctx.State;
            for (int i = 0; i < count; i++)
            {
                if (s.Hand.Count >= 7) break;
                if (s.Deck.Count == 0 && s.Discard.Count > 0)
                {
                    s.Deck.AddRange(s.Discard);
                    s.Discard.Clear();
                    Shuffle(s.Deck, unchecked(s.Seed + s.Round * 7919 + s.Revision * 131));
                }
                if (s.Deck.Count == 0) break;
                var drawn = s.Deck[0];
                s.Deck.RemoveAt(0);
                s.Hand.Add(drawn);
                ctx.OnCardDrawn?.Invoke();
                ctx.Plan.Events.Add(new DEvent { Kind = DEventKind.CardDrawn, TargetId = drawn.Id, Amount = 1, Label = "抽牌「" + DualTrackCopy.CardName(drawn.Kind) + "」" });
            }
        }

        static void TriggerVanguardCollisionPassive(EvalContext ctx)
        {
            var s = ctx.State;
            var vanguard = s.Units.FirstOrDefault(u => u.Player && u.Alive && u.Role == DRole.Vanguard);
            if (vanguard == null || ctx.VanguardPassiveTriggeredThisAction) return;
            ctx.VanguardPassiveTriggeredThisAction = true;
            s.VanguardPassiveCount++;
            GainEnergy(ctx, 1, "先锋【势不可挡】");
        }

        static void TriggerArcherEnergyPassive(EvalContext ctx)
        {
            var s = ctx.State;
            var archer = s.Units.FirstOrDefault(u => u.Player && u.Alive && u.Role == DRole.Archer);
            if (archer == null || ctx.ArcherPassiveTriggeredThisAction) return;
            ctx.ArcherPassiveTriggeredThisAction = true;
            s.ArcherPassiveCount++;
            GainEnergy(ctx, 1, "射手【致命追猎】");
        }

        static void TriggerMageDrawPassive(EvalContext ctx, string why)
        {
            var s = ctx.State;
            var mage = s.Units.FirstOrDefault(u => u.Player && u.Alive && u.Role == DRole.Mage);
            if (mage == null || ctx.MagePassiveTriggeredThisAction || s.HandHidden) return;
            ctx.MagePassiveTriggeredThisAction = true;
            s.MagePassiveCount++;
            DrawCards(ctx, 1);
            _ = why;
        }

        static void DealUnitDamage(EvalContext ctx, DUnit target, int amount, bool detonateStarMark, string sourceActorId)
        {
            if (target == null || !target.Alive || amount <= 0) return;
            bool wasAlive = target.Alive;
            bool hadStar = target.StarMark;
            DPos pos = target.Position;

            int absorbed = Math.Min(target.Shield, amount);
            target.Shield -= absorbed;
            int hpLoss = amount - absorbed;
            target.Hp = Math.Max(0, target.Hp - hpLoss);

            if (detonateStarMark && hadStar && (hpLoss > 0 || absorbed > 0))
            {
                target.StarMark = false;
                QueueStarExplosion(ctx, pos, target.Alive ? target : null);
            }
            _ = wasAlive;
            _ = sourceActorId;
        }

        static void QueueStarExplosion(EvalContext ctx, DPos center, DUnit centerUnitIfAlive)
        {
            ctx.State.HadCollisionOrStarburstThisRound = true;
            ctx.PendingStarExplosions.Enqueue((center, centerUnitIfAlive));
        }

        static void DetonateBarrel(EvalContext ctx, DProp barrel)
        {
            if (barrel == null || barrel.Hp <= 0 || ctx.ExplodedBarrelIds.Contains(barrel.Id)) return;
            barrel.Hp = 0;
            ctx.ExplodedBarrelIds.Add(barrel.Id);
            ctx.PendingBarrels.Enqueue(barrel);
        }

        static void FlushPendingReactions(EvalContext ctx)
        {
            int guard = 0;
            while ((ctx.PendingStarExplosions.Count > 0 || ctx.PendingBarrels.Count > 0) && guard++ < 32)
            {
                while (ctx.PendingStarExplosions.Count > 0)
                {
                    var (center, primary) = ctx.PendingStarExplosions.Dequeue();
                    ctx.Plan.Events.Add(new DEvent { Kind = DEventKind.StarExplosion, To = center, Amount = 2, Label = "★ 星爆 -2" });
                    ctx.Plan.AffectedCells.Add(center);
                    TriggerMageDrawPassive(ctx, "星痕引爆");

                    if (primary != null && primary.Alive && !primary.Player)
                        DealUnitDamage(ctx, primary, 2, detonateStarMark: true, sourceActorId: null);

                    foreach (var n in Neighbors(center))
                    {
                        if (!Inside(n)) continue;
                        ctx.Plan.AffectedCells.Add(n);
                        var u = ctx.State.UnitAt(n);
                        if (u != null && !u.Player)
                            DealUnitDamage(ctx, u, 2, detonateStarMark: true, sourceActorId: null);
                        var pr = ctx.State.BlockingPropAt(n);
                        if (pr != null && pr.Kind == DPropKind.ExplosiveBarrel)
                            DetonateBarrel(ctx, pr);
                    }
                }

                while (ctx.PendingBarrels.Count > 0)
                {
                    var barrel = ctx.PendingBarrels.Dequeue();
                    DPos center = barrel.Position;
                    const int damage = 4;
                    ctx.State.Props.Remove(barrel);
                    ctx.Plan.Events.Add(new DEvent { Kind = DEventKind.BarrelExplosion, TargetId = barrel.Id, To = center, Amount = damage, Label = "爆裂 -" + damage });
                    ctx.Plan.AffectedCells.Add(center);

                    foreach (var n in Neighbors(center))
                    {
                        if (!Inside(n)) continue;
                        ctx.Plan.AffectedCells.Add(n);
                        var u = ctx.State.UnitAt(n);
                        if (u != null)
                            DealUnitDamage(ctx, u, damage, detonateStarMark: true, sourceActorId: null);
                        var pr = ctx.State.BlockingPropAt(n);
                        if (pr != null && pr.Kind == DPropKind.ExplosiveBarrel)
                            DetonateBarrel(ctx, pr);
                        else if (pr != null && pr.Kind == DPropKind.StonePillar)
                        {
                            pr.Hp = Math.Max(0, pr.Hp - 2);
                            if (pr.Hp <= 0) ctx.State.Props.Remove(pr);
                        }
                    }
                }
            }
        }

        static void ForceSlide(EvalContext ctx, DUnit unit, int dx, int dy, int steps, int windDepth = 0)
        {
            if (unit == null || !unit.Alive || (dx == 0 && dy == 0) || steps <= 0) return;
            var s = ctx.State;
            for (int step = 0; step < steps && unit.Alive; step++)
            {
                DPos from = unit.Position;
                DPos next = from.Offset(dx, dy);

                if (!Inside(next))
                {
                    ResolveCollisionOnSingle(ctx, unit, from, next);
                    break;
                }

                var otherUnit = s.UnitAt(next);
                if (otherUnit != null)
                {
                    ctx.State.HadCollisionOrStarburstThisRound = true;
                    ctx.Plan.AffectedCells.Add(next);
                    ctx.Plan.Events.Add(new DEvent { Kind = DEventKind.Collision, ActorId = unit.Id, TargetId = otherUnit.Id, From = from, To = next, Amount = 2, Label = "相撞 -2" });
                    if (!unit.Player || !otherUnit.Player) TriggerVanguardCollisionPassive(ctx);
                    DealUnitDamage(ctx, unit, 2, detonateStarMark: true, sourceActorId: null);
                    DealUnitDamage(ctx, otherUnit, 2, detonateStarMark: true, sourceActorId: null);
                    break;
                }

                var blocker = s.BlockingPropAt(next);
                if (blocker != null)
                {
                    ResolveCollisionWithProp(ctx, unit, from, blocker);
                    break;
                }

                unit.Position = next;
                ctx.Plan.Events.Add(new DEvent { Kind = DEventKind.Displace, ActorId = unit.Id, From = from, To = next, Label = "位移" });

                var wind = s.WindAt(next);
                if (wind != null && windDepth < 3)
                {
                    ForceSlide(ctx, unit, wind.DirX, wind.DirY, 2, windDepth + 1);
                    break;
                }
            }
        }

        static void TriggerWindIfPresent(EvalContext ctx, DUnit unit)
        {
            if (unit == null || !unit.Alive) return;
            var wind = ctx.State.WindAt(unit.Position);
            if (wind != null)
                ForceSlide(ctx, unit, wind.DirX, wind.DirY, 2, 1);
        }

        static void ResolveCollisionOnSingle(EvalContext ctx, DUnit unit, DPos from, DPos impactCell)
        {
            ctx.State.HadCollisionOrStarburstThisRound = true;
            ctx.Plan.Events.Add(new DEvent { Kind = DEventKind.Collision, ActorId = unit.Id, From = from, To = impactCell, Amount = 2, Label = "撞击边界 -2" });
            if (!unit.Player) TriggerVanguardCollisionPassive(ctx);
            DealUnitDamage(ctx, unit, 2, detonateStarMark: true, sourceActorId: null);
        }

        static void ResolveCollisionWithProp(EvalContext ctx, DUnit unit, DPos from, DProp prop)
        {
            ctx.State.HadCollisionOrStarburstThisRound = true;
            ctx.Plan.AffectedCells.Add(prop.Position);
            ctx.Plan.Events.Add(new DEvent { Kind = DEventKind.Collision, ActorId = unit.Id, TargetId = prop.Id, From = from, To = prop.Position, Amount = 2, Label = "碰撞 -2" });
            if (!unit.Player) TriggerVanguardCollisionPassive(ctx);
            DealUnitDamage(ctx, unit, 2, detonateStarMark: true, sourceActorId: null);

            if (prop.Kind == DPropKind.ExplosiveBarrel)
            {
                DetonateBarrel(ctx, prop);
            }
            else if (prop.Kind == DPropKind.StonePillar)
            {
                prop.Hp = Math.Max(0, prop.Hp - 2);
                if (prop.Hp <= 0)
                {
                    ctx.State.Props.Remove(prop);
                    ctx.Plan.Events.Add(new DEvent { Kind = DEventKind.PropDestroyed, TargetId = prop.Id, To = prop.Position, Label = "石柱崩碎" });
                }
            }
        }

        static void CheckStage2Wave(DState s, DPlan plan, int playerRound)
        {
            if (s.Stage == 2 && !s.Stage2WaveSpawned &&
                (playerRound >= 2 || s.Units.Count(u => !u.Player && u.Alive) <= 2))
                DualTrackCampaign.SpawnStage2Reinforcements(s, plan);
        }

        static void CheckVictoryOrTransition(DState s, DPlan plan)
        {
            if (s.Phase == DPhase.DiscardingForCard) return;

            bool anyAlly = s.Units.Any(u => u.Player && u.Alive);
            if (!anyAlly)
            {
                s.Phase = DPhase.Lost;
                return;
            }

            CheckStage2Wave(s, plan, s.Round);
            bool anyEnemy = s.Units.Any(u => !u.Player && u.Alive);
            if (!anyEnemy)
            {
                if (s.Stage == 1 && s.Act == 1)
                {
                    DualTrackCampaign.AdvanceStage1ToAct2(s, plan);
                    return;
                }
                s.Phase = DPhase.Won;
            }
        }

        public static DPlan EnemyPreview(DState current)
        {
            var sim = current.Clone();
            sim.PendingCardDiscardCount = 0;
            sim.Phase = DPhase.Enemy;
            var plan = new DPlan { Valid = true, After = sim };
            SimulateEnemyTurn(sim, plan, startNextRound: false);
            return plan;
        }

        public static DPlan EndTurn(DState before, IEnumerable<string> optionalDiscardIds = null)
        {
            var plan = new DPlan();
            if (before == null) return Invalid(plan, "战局为空");
            if (before.Phase != DPhase.Player) return Invalid(plan, "请先完成当前手牌结算");

            var s = before.Clone();
            var discards = (optionalDiscardIds ?? Enumerable.Empty<string>()).Distinct().ToList();
            foreach (var id in discards)
            {
                var card = s.Hand.FirstOrDefault(c => c.Id == id);
                if (card != null)
                {
                    s.Hand.Remove(card);
                    s.Discard.Add(card);
                }
            }
            if (!s.HandHidden && s.Hand.Count > DState.HandCap)
                return Invalid(plan, "手牌超出 6 张上限，请先勾选弃至最多 6 张");

            s.Phase = DPhase.Enemy;
            plan.After = s;
            SimulateEnemyTurn(s, plan, startNextRound: true);
            s.Revision++;
            plan.Valid = true;
            return plan;
        }

        static void SimulateEnemyTurn(DState s, DPlan plan, bool startNextRound)
        {
            var enemies = s.Units.Where(u => !u.Player && u.Alive).Select(u => u.Id).ToList();
            foreach (var id in enemies)
            {
                var enemy = s.FindUnit(id);
                if (enemy == null || !enemy.Alive) continue;
                if (!s.Units.Any(u => u.Player && u.Alive)) break;

                var stepBefore = s.Clone();
                var step = new DEnemyStep { ActorId = enemy.Id, Before = stepBefore };
                var ctx = new EvalContext(s, plan, null);

                int range = WeaponRange(enemy);
                int move = MoveRange(enemy);

                // Attack immediately if already in range & sight; otherwise step closer first.
                DUnit target = BestPlayerTarget(s, enemy.Position, range);
                if (target == null && move > 0)
                {
                    var reachable = ReachablePaths(s, enemy, move);
                    DPos bestPos = enemy.Position;
                    List<DPos> bestPath = null;
                    int bestScore = int.MaxValue;

                    foreach (var kv in reachable)
                    {
                        var candidateTarget = BestPlayerTarget(s, kv.Key, range);
                        int minDist = s.Units.Where(u => u.Player && u.Alive).Min(u => kv.Key.Distance(u.Position));
                        int score = (candidateTarget != null ? 0 : 100) + minDist * 5 + kv.Value.Count;
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestPos = kv.Key;
                            bestPath = kv.Value;
                        }
                    }

                    // If completely walled off by a StonePillar adjacent to enemy, smash the pillar!
                    if (bestPath == null)
                    {
                        var adjPillar = Neighbors(enemy.Position).Select(s.BlockingPropAt)
                            .FirstOrDefault(pr => pr != null && pr.Kind == DPropKind.StonePillar);
                        if (adjPillar != null)
                        {
                            adjPillar.Hp = Math.Max(0, adjPillar.Hp - WeaponDamage(enemy));
                            step.AttackCell = adjPillar.Position;
                            if (adjPillar.Hp <= 0) s.Props.Remove(adjPillar);
                            step.After = s.Clone();
                            step.Summary = enemy.Name + " 猛击石柱";
                            plan.EnemySteps.Add(step);
                            continue;
                        }
                    }
                    else if (bestPos != enemy.Position)
                    {
                        enemy.Position = bestPos;
                        step.MovePath.AddRange(bestPath);
                        TriggerWindIfPresent(ctx, enemy);
                        FlushPendingReactions(ctx);
                    }
                }

                if (enemy.Alive)
                {
                    target = BestPlayerTarget(s, enemy.Position, range);
                    if (target != null)
                    {
                        int dmg = WeaponDamage(enemy);
                        DealUnitDamage(ctx, target, dmg, detonateStarMark: false, sourceActorId: enemy.Id);
                        step.TargetId = target.Id;
                        step.AttackCell = target.Position;
                        step.Summary = enemy.Name + " 攻击 " + target.Name + "（-" + dmg + "）";
                    }
                    else
                    {
                        step.Summary = enemy.Name + " 逼近至 " + enemy.Position.Coord;
                    }
                }
                else
                {
                    step.Summary = enemy.Name + " 被机关击倒！";
                }

                FlushPendingReactions(ctx);
                step.After = s.Clone();
                plan.EnemySteps.Add(step);

                if (!s.Units.Any(u => u.Player && u.Alive))
                {
                    s.Phase = DPhase.Lost;
                    return;
                }
            }

            if (!startNextRound) return;

            CheckStage2Wave(s, plan, s.Round + 1);

            if (!s.Units.Any(u => !u.Player && u.Alive))
            {
                if (s.Stage == 1 && s.Act == 1)
                    DualTrackCampaign.AdvanceStage1ToAct2(s, plan);
                else
                {
                    s.Phase = DPhase.Won;
                    return;
                }
            }

            // Begin next Player Round
            s.Round++;
            s.Phase = DPhase.Player;
            s.Energy = Math.Min(DState.MaxEnergy, s.Energy + 1);
            s.FirstKillBonusUsed = false;
            s.VanguardPassiveCount = 0;
            s.ArcherPassiveCount = 0;
            s.MagePassiveCount = 0;
            s.HadCollisionOrStarburstThisRound = false;

            foreach (var pr in s.Props.Where(p => p.Kind == DPropKind.WindZone).ToList())
            {
                pr.RemainingRounds--;
                if (pr.RemainingRounds <= 0) s.Props.Remove(pr);
            }

            foreach (var ally in s.Units.Where(u => u.Player && u.Alive))
            {
                ally.MoveRemaining = MoveRange(ally);
                ally.MoveUsed = false;
                ally.AttackUsed = false;
                ally.Shield = 0;
            }

            if (!s.HandHidden)
            {
                var drawCtx = new EvalContext(s, plan, null);
                int canDraw = Math.Max(0, DState.HandCap - s.Hand.Count);
                DrawCards(drawCtx, Math.Min(2, canDraw));
            }
        }

        static DUnit BestPlayerTarget(DState s, DPos from, int range)
        {
            return s.Units
                .Where(u => u.Player && u.Alive && from.Distance(u.Position) <= range && HasSight(s, from, u.Position))
                .OrderBy(u => u.Hp + u.Shield)
                .ThenBy(u => from.Distance(u.Position))
                .FirstOrDefault();
        }

        public static void Shuffle<T>(List<T> list, int seed)
        {
            var rng = new Random(seed);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
