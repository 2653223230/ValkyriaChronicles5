using System;
using System.Collections.Generic;
using System.Linq;

namespace VC5PvE.DualTrack
{
    [Serializable]
    public struct DPos : IEquatable<DPos>
    {
        public int X;
        public int Y;
        public DPos(int x, int y) { X = x; Y = y; }
        public bool Equals(DPos o) => X == o.X && Y == o.Y;
        public override bool Equals(object o) => o is DPos p && Equals(p);
        public override int GetHashCode() => (X * 397) ^ Y;
        public static bool operator ==(DPos a, DPos b) => a.Equals(b);
        public static bool operator !=(DPos a, DPos b) => !a.Equals(b);
        public int Distance(DPos o) => Math.Abs(X - o.X) + Math.Abs(Y - o.Y);
        public DPos Offset(int dx, int dy) => new DPos(X + dx, Y + dy);
        public string Coord => ((char)('A' + X)).ToString() + (Y + 1);
        public override string ToString() => Coord;
    }

    public enum DRole { Vanguard, Archer, Mage, Scout, Patrol, Crossbow, HeavyGuard }
    public enum DPropKind { NaturalRock, StonePillar, ExplosiveBarrel, WindZone }
    public enum DCard
    {
        RaisePillar,    // C01 升起石柱
        SwapPlaces,     // C02 移形换影
        GravityPull,    // C03 引力牵引
        Shockwave,      // C04 冲击气浪
        TacticalEncore, // C05 战术再动
        FieldWit,       // C06 战地急智
        CrossPincer,    // C07 十字夹击
        DropBarrel,     // R01 空投爆裂桶
        BoulderToss,    // R02 搬山投掷
        WindPad         // R03 弹射风场
    }

    public enum DCardTargetMode
    {
        EmptyCell,        // 拖向空地松手即放 (升起石柱, 空投爆裂桶)
        AnyCell,          // 拖向棋盘任意格松手即放 (引力牵引)
        AllySingle,       // 拖给单名友军松手即放 (战术再动)
        AllySwapPair,     // 拖给友军A -> 点击友军B (移形换影)
        EnemySingle,      // 拖向敌人松手即放 (十字夹击)
        EnemyPushDir,     // 拖给敌人 -> 点击推开方向 (冲击气浪)
        ObstacleToEnemy,  // 拖给石头/石柱 -> 点击敌人 (搬山投掷)
        EmptyCellDir,     // 拖向空地 -> 点击风向 (弹射风场)
        InstantField      // 拖入战场即放 (战地急智)
    }

    public enum DPhase { Player, DiscardingForCard, Enemy, Won, Lost }
    public enum DActionKind { FreeMove, FreeAttack, PlayCard, ChooseDiscard }
    public enum DAttackMode { Skill, Basic }

    public enum DEventKind
    {
        Move,
        Attack,
        Displace,
        Collision,
        StarMarkApplied,
        StarExplosion,
        BarrelExplosion,
        PropSpawned,
        PropDestroyed,
        ShieldGain,
        EnergyGain,
        CardDrawn,
        WaveArrived
    }

    [Serializable]
    public sealed class DEvent
    {
        public DEventKind Kind;
        public string ActorId;
        public string TargetId;
        public DPos From;
        public DPos To;
        public int Amount;
        public string Label;
    }

    [Serializable]
    public sealed class DUnit
    {
        public string Id;
        public DRole Role;
        public string Name;
        public bool Player;
        public int Hp;
        public int MaxHp;
        public int Shield;
        public DPos Position;
        public int MoveRemaining;
        public bool MoveUsed;
        public bool AttackUsed;
        public bool StarMark;

        public bool Alive => Hp > 0;
        public bool CanMoveMore => Alive && MoveRemaining > 0;
        public bool IsSniping => Player && Role == DRole.Archer && !MoveUsed;
        public DUnit Clone() => (DUnit)MemberwiseClone();
    }

    [Serializable]
    public sealed class DProp
    {
        public string Id;
        public DPropKind Kind;
        public DPos Position;
        public int Hp;
        public int MaxHp;
        public int DirX;
        public int DirY;
        public int RemainingRounds;

        public bool BlocksMove => Kind == DPropKind.NaturalRock || Kind == DPropKind.StonePillar || Kind == DPropKind.ExplosiveBarrel;
        public bool BlocksSight => Kind == DPropKind.NaturalRock || Kind == DPropKind.StonePillar;
        public DProp Clone() => (DProp)MemberwiseClone();
    }

    [Serializable]
    public sealed class DCardInstance
    {
        public string Id;
        public DCard Kind;
        public DCardInstance Clone() => (DCardInstance)MemberwiseClone();
    }

    [Serializable]
    public sealed class DState
    {
        public const int BoardSize = 7;
        public const int MaxEnergy = 5;
        public const int HandCap = 6;

        public int Stage = 1;
        public int Act = 1;
        public int Round = 1;
        public int Energy = 1;
        public int Seed = 17;
        public int Revision;
        public DPhase Phase = DPhase.Player;
        public bool HandHidden;
        public int PendingCardDiscardCount;
        public bool Stage2WaveSpawned;
        public string OpeningRewardCardId;

        // Per-round passive & bonus trackers
        public bool FirstKillBonusUsed;
        public int VanguardPassiveCount;
        public int ArcherPassiveCount;
        public int MagePassiveCount;
        public bool HadCollisionOrStarburstThisRound;
        public int NextSpawnSeq = 1;

        public List<DUnit> Units = new List<DUnit>();
        public List<DProp> Props = new List<DProp>();
        public List<DCardInstance> Hand = new List<DCardInstance>();
        public List<DCardInstance> Deck = new List<DCardInstance>();
        public List<DCardInstance> Discard = new List<DCardInstance>();

        public DUnit FindUnit(string id) => string.IsNullOrEmpty(id) ? null : Units.FirstOrDefault(u => u.Id == id);
        public DUnit UnitAt(DPos p) => Units.FirstOrDefault(u => u.Alive && u.Position == p);
        public DProp BlockingPropAt(DPos p) => Props.FirstOrDefault(pr => pr.Hp > 0 && pr.BlocksMove && pr.Position == p);
        public DProp WindAt(DPos p) => Props.FirstOrDefault(pr => pr.Kind == DPropKind.WindZone && pr.RemainingRounds > 0 && pr.Position == p);
        public IEnumerable<DProp> PropsAt(DPos p) => Props.Where(pr => (pr.Kind == DPropKind.WindZone ? pr.RemainingRounds > 0 : pr.Hp > 0) && pr.Position == p);

        public DState Clone()
        {
            var c = (DState)MemberwiseClone();
            c.Units = Units.Select(u => u.Clone()).ToList();
            c.Props = Props.Select(p => p.Clone()).ToList();
            c.Hand = Hand.Select(h => h.Clone()).ToList();
            c.Deck = Deck.Select(d => d.Clone()).ToList();
            c.Discard = Discard.Select(d => d.Clone()).ToList();
            return c;
        }
    }

    public sealed class DAction
    {
        public DActionKind Kind;
        public DAttackMode AttackMode = DAttackMode.Skill;
        public string ActorId;
        public string CardId;
        public string TargetId;
        public DPos? TargetCell;
        public DPos? SecondaryCell;
    }

    public sealed class DEnemyStep
    {
        public string ActorId;
        public DState Before;
        public DState After;
        public List<DPos> MovePath = new List<DPos>();
        public string TargetId;
        public DPos? AttackCell;
        public List<DEvent> Events = new List<DEvent>();
        public string Summary;
    }

    public sealed class DPlan
    {
        public bool Valid;
        public string Reason;
        public string Summary;
        public int EnergySpent;
        public int EnergyGained;
        public int CardsDrawn;
        public bool FlankedBonus;
        public int ShieldBroken;
        public bool TriggeredAct2Transition;
        public bool TriggeredAct3Transition;
        public DState After;
        public List<DPos> Path = new List<DPos>();
        public List<DPos> AffectedCells = new List<DPos>();
        public List<DEvent> Events = new List<DEvent>();
        public List<DEnemyStep> EnemySteps = new List<DEnemyStep>();
    }
}
