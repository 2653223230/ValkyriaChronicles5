namespace VC5PvE.DualTrack
{
    /// <summary>
    /// Single source of truth for all player-facing in-game text.
    /// Uses CJK-font-safe symbols and follows the game copy in Prototypes/VC5PvE/Docs/01~03.
    /// </summary>
    public static class DualTrackCopy
    {
        public static string StageTitle(int stage) =>
            stage == 1 ? "第 1 关 · 林间路口" : "第 2 关 · 乱石山谷";

        public static string StageSubtitle(DState s)
        {
            if (s == null) return "";
            if (s.Stage == 1)
            {
                if (s.Act == 1) return "纯战棋热身：移动并击败前哨斥候";
                if (s.Act == 2) return "以战养战教学：赚足能量夹击破盾击败重盾队长";
                return "自由练手时间：自由运用手牌与战技击败 2 名追兵";
            }
            return "击败北口重甲护卫与全部山谷敌军";
        }

        public static string RoleTitle(DRole role)
        {
            switch (role)
            {
                case DRole.Vanguard: return "先锋 · 前排盾卫";
                case DRole.Archer: return "射手 · 远程重狙";
                case DRole.Mage: return "术师 · 范围导引";
                case DRole.Scout: return "轻装斥候";
                case DRole.Patrol: return "盾牌巡兵";
                case DRole.Crossbow: return "帝国弩手";
                case DRole.HeavyGuard: return "重甲护卫";
                default: return "未知单位";
            }
        }

        public static string PartySubtitle(DUnit u)
        {
            if (u == null) return "";
            switch (u.Role)
            {
                case DRole.Vanguard: return "移3 · 重斩4伤 / 盾击推人";
                case DRole.Archer: return "移2 · 架狙5伤 / 速射3伤";
                case DRole.Mage: return "移2 · 星弹3伤 / 散射挂标";
                default: return "";
            }
        }

        public static string PartyStatusAndPassive(DUnit u, DState s)
        {
            if (u == null || s == null) return "";
            if (!u.Alive) return "已倒下";
            int maxMove = DualTrackRules.MoveRange(u);
            string moveDot = u.MoveRemaining > 0
                ? "<color=#238636>●</color>移" + u.MoveRemaining + "/" + maxMove
                : "<color=#8E8576>○</color>已移";
            string atkDot = u.AttackUsed
                ? "<color=#8E8576>○</color>已攻"
                : "<color=#C93B2B>●</color>可攻";
            string acts = moveDot + " " + atkDot;
            switch (u.Role)
            {
                case DRole.Vanguard:
                    return acts + " | 碰撞充能";
                case DRole.Archer:
                    return acts + " | 重狙充能";
                case DRole.Mage:
                    return acts + " | 群伤抽牌";
                default:
                    return acts;
            }
        }

        internal static string HeroAttackName(DRole role, DAttackMode mode)
        {
            bool basic = mode == DAttackMode.Basic;
            switch (role)
            {
                case DRole.Vanguard: return basic ? "重斩" : "破阵盾击";
                case DRole.Archer: return basic ? "速射" : "架狙重矢";
                case DRole.Mage: return basic ? "星弹" : "星火散射";
                default: return "";
            }
        }

        public static void HeroActionInfo(DRole role, DAttackMode mode, out string title, out string rangeTag, out string[] badges, out string note)
        {
            bool basic = mode == DAttackMode.Basic;
            title = (basic ? "普攻 · " : "战技 · ") + HeroAttackName(role, mode);
            switch (role)
            {
                case DRole.Vanguard:
                    rangeTag = "近身 1格";
                    badges = basic ? new[] { "4 伤害", "不推人" } : new[] { "2 伤害", "推开 1格", "+2 护盾" };
                    note = basic ? "稳砍高伤，不把敌人推出包围圈" : "撞墙/撞桶再 +2 伤，并全队 +1 能量";
                    return;
                case DRole.Archer:
                    rangeTag = basic ? "射程 3格" : "射程 4格";
                    badges = basic ? new[] { "3 伤害", "走步可用" } : new[] { "5 伤害", "站定专享" };
                    note = basic ? "移动走位后，依然能稳稳打出 3 伤" : "未移动时可用，超远重狙直接触发充能";
                    return;
                case DRole.Mage:
                    rangeTag = "射程 2格";
                    badges = basic ? new[] { "3 伤害", "引爆星痕" } : new[] { "十字 1伤", "群挂星痕" };
                    note = basic ? "单体点杀，可亲手轰爆目标头顶【星痕】" : "范围铺印记，打中 2 敌立刻抽 1 牌";
                    return;
                default:
                    title = "";
                    rangeTag = "";
                    badges = System.Array.Empty<string>();
                    note = "";
                    return;
            }
        }

        public static string HeroPassiveStrip(DUnit u, DState s, out string progressTag)
        {
            progressTag = "每次行动可触发";
            if (u == null || s == null) return "";
            switch (u.Role)
            {
                case DRole.Vanguard:
                    return "任意敌人撞墙或相撞 → 全队能量+1（不限先锋出手！）";
                case DRole.Archer:
                    return "射手单次伤害≥4或杀敌 → 全队能量+1";
                case DRole.Mage:
                    return "单次命中≥2敌，或任意星痕引爆 → 抽1张牌";
                default:
                    return "";
            }
        }

        public static void HeroDetailLines(DUnit u, DState s, out string moveLine, out string attackLine, out string passiveLine)
        {
            int range = DualTrackRules.MoveRange(u);
            moveLine = "● 免费移动：每轮可走 " + range + " 格" + (u.MoveUsed ? "（本轮已用）" : "（可用）");
            var mode = DualTrackRules.ResolveAttackMode(u, DAttackMode.Skill);
            HeroActionInfo(u.Role, mode, out string title, out string rangeTag, out string[] badges, out _);
            attackLine = "◆ " + title + " · " + rangeTag + " · " + string.Join(" · ", badges);
            passiveLine = HeroPassiveStrip(u, s, out string progressTag) + "（本轮 " + progressTag + "）";
        }

        public static void EnemyInspectBadges(DUnit e, out string[] badges, out string intentLine, out string tipLine)
        {
            if (e == null)
            {
                badges = System.Array.Empty<string>();
                intentLine = "";
                tipLine = "";
                return;
            }

            string moveTag = "移动 " + DualTrackRules.MoveRange(e) + "格";
            int damage = DualTrackRules.WeaponDamage(e);
            string attackTag = e.Role == DRole.Crossbow
                ? "射程 " + DualTrackRules.WeaponRange(e) + "格 · " + damage + "伤"
                : "近战 " + damage + "伤";
            badges = e.StarMark ? new[] { moveTag, attackTag, "★ 已挂星痕" } : new[] { moveTag, attackTag };
            switch (e.Role)
            {
                case DRole.Scout:
                    intentLine = "快速接近，威胁后排。";
                    tipLine = "用架狙或撞墙连招击破。";
                    return;
                case DRole.Patrol:
                    intentLine = "向队员推进，贴身攻击。";
                    tipLine = "先挂星痕，再用盾击撞墙或引爆木桶。";
                    return;
                case DRole.Crossbow:
                    intentLine = "在射程内优先射击，否则向目标靠近。";
                    tipLine = "用石柱挡住视线，或用架狙从远处击破。";
                    return;
                case DRole.HeavyGuard:
                    intentLine = "剩余 " + e.Shield + " 点护盾，接近后重击。";
                    tipLine = "让队员站在对侧，用十字夹击直接破盾。";
                    return;
                default:
                    intentLine = "";
                    tipLine = "";
                    return;
            }
        }

        public static string EnemyInspectCopy(DUnit e)
        {
            if (e == null) return "";
            EnemyInspectBadges(e, out string[] badges, out string intentLine, out string tipLine);
            string mark = e.StarMark ? "\n★ 星痕：下次受到非散射伤害时引爆，对十字范围敌人造成 2 伤。" : "";
            return "【" + (e.Name ?? RoleTitle(e.Role)) + "】" + string.Join(" · ", badges) + "\n" + intentLine + "\n" + tipLine + mark;
        }

        public static string PropName(DPropKind kind)
        {
            switch (kind)
            {
                case DPropKind.NaturalRock: return "天然巨石";
                case DPropKind.StonePillar: return "石柱";
                case DPropKind.ExplosiveBarrel: return "爆裂桶";
                case DPropKind.WindZone: return "弹射风场";
                default: return "地形物";
            }
        }

        public static string PropInspectCopy(DProp p)
        {
            if (p == null) return "";
            switch (p.Kind)
            {
                case DPropKind.NaturalRock:
                    return "【天然巨石】阻挡移动和远程射击。\n把敌人撞上去可额外造成 2 点碰撞伤害！";
                case DPropKind.StonePillar:
                    return "【石柱】（耐久 " + p.Hp + "/" + p.MaxHp + "）挡路且挡冷箭。\n敌人撞上来会额外掉 2 血！";
                case DPropKind.ExplosiveBarrel:
                    return "【爆裂桶】一打或一撞就炸！\n对十字周围所有目标造成 4 点爆炸伤害！";
                case DPropKind.WindZone:
                    return "【弹射风场】（剩 " + p.RemainingRounds + " 回合）\n踩上去或被推进来时，顺着箭头方向滑飞 2 格！";
                default:
                    return "";
            }
        }

        public static string CardName(DCard card)
        {
            switch (card)
            {
                case DCard.RaisePillar: return "升起石柱";
                case DCard.SwapPlaces: return "移形换影";
                case DCard.GravityPull: return "引力牵引";
                case DCard.Shockwave: return "冲击气浪";
                case DCard.TacticalEncore: return "战术再动";
                case DCard.FieldWit: return "战地急智";
                case DCard.CrossPincer: return "十字夹击";
                case DCard.DropBarrel: return "空投爆裂桶";
                case DCard.BoulderToss: return "搬山投掷";
                case DCard.WindPad: return "弹射风场";
                default: return card.ToString();
            }
        }

        public static string CardGestureTag(DCard card)
        {
            switch (card)
            {
                case DCard.RaisePillar:
                case DCard.DropBarrel: return "拖向空地";
                case DCard.SwapPlaces: return "互换友军";
                case DCard.GravityPull: return "拖向棋盘";
                case DCard.Shockwave: return "选敌推开";
                case DCard.TacticalEncore: return "拖给友军";
                case DCard.FieldWit: return "拖入战场";
                case DCard.CrossPincer: return "拖向敌人";
                case DCard.BoulderToss: return "搬石砸敌";
                case DCard.WindPad: return "铺设风向";
                default: return "";
            }
        }

        public static string CardBodyText(DCard card)
        {
            switch (card)
            {
                case DCard.RaisePillar: return "在空地造一座石柱，挡路且挡视线。";
                case DCard.SwapPlaces: return "两名队员互换位置，各得 2 护盾。";
                case DCard.GravityPull: return "把十字 2 格内敌人往中心拉 1 格！";
                case DCard.Shockwave: return "打一名敌人 1 伤，并推开 1 格。";
                case DCard.TacticalEncore: return "让已攻击过的队员，能再攻击一次！";
                case DCard.FieldWit: return "抽 2 弃 1；有过碰撞或星爆则 +1 能量。";
                case DCard.CrossPincer: return "2名打得到它的队友齐射！左右/前后夹住：破盾+3伤返1能量";
                case DCard.DropBarrel: return "空地投爆裂桶（炸十字 4 伤），抽 1 牌。";
                case DCard.BoulderToss: return "抓石头砸 3 格内敌人 4 伤，落地变石柱！";
                case DCard.WindPad: return "空地铺风场，踩上的单位顺风滑 2 格！";
                default: return "";
            }
        }

        public static void TutorialBeat(int step, out DRole speaker, out string tag, out string body, out bool isIntro)
        {
            switch (step)
            {
                case 1:
                    speaker = DRole.Vanguard; tag = "第1幕 · 认识战场"; body = "欢迎来到战场！拖空白可转视角，滚轮或双指可缩放。"; isIntro = true;
                    return;
                case 2:
                    speaker = DRole.Vanguard; tag = "第1幕 · 认识小队"; body = "左侧是3人小队。绿点代表还能走，红点代表还能打！"; isIntro = true;
                    return;
                case 3:
                    speaker = DRole.Vanguard; tag = "第1幕 · 移动与招式"; body = "左下看移动力和招牌攻击，普攻留到第2关再解锁！"; isIntro = true;
                    return;
                case 4:
                    speaker = DRole.Vanguard; tag = "第1幕 · 传统战棋走位"; body = "先试试传统战棋！点前方蓝格B4，让先锋贴近敌人。"; isIntro = false;
                    return;
                case 5:
                    speaker = DRole.Vanguard; tag = "第1幕 · 传统战棋攻击"; body = "很好！再点橙圈前哨兵，一记【破阵盾击】解决他！"; isIntro = false;
                    return;
                case 6:
                    speaker = DRole.Vanguard; tag = "第2幕 · 危机降临！"; body = "糟了！重盾队长套着8点护甲，光靠普通招打不动！"; isIntro = true;
                    return;
                case 7:
                    speaker = DRole.Mage; tag = "第2幕 · 卡牌救场！"; body = "别怕，我们还有【战术卡牌】！这张『十字夹击』能破盾！"; isIntro = true;
                    return;
                case 8:
                    speaker = DRole.Mage; tag = "第2幕 · 能量不够？"; body = "打牌要花【能量】——破盾要2费，现在只有1费，怎么赚？"; isIntro = true;
                    return;
                case 9:
                    speaker = DRole.Vanguard; tag = "第2幕 · 卡牌造墙"; body = "把怪撞墙就能【能量+1】！拖『升起石柱』到B2造墙！"; isIntro = false;
                    return;
                case 10:
                    speaker = DRole.Vanguard; tag = "第2幕 · 先锋走位"; body = "石柱造好了！点蓝格B4贴近斥候，准备把他撞上墙！"; isIntro = false;
                    return;
                case 11:
                    speaker = DRole.Vanguard; tag = "第2幕 · 撞墙回能！"; body = "点橙圈B3盾击！撞上石柱秒杀斥候，触发被动【能量+1】！"; isIntro = false;
                    return;
                case 12:
                    speaker = DRole.Vanguard; tag = "第2幕 · 剩余移动力卡位"; body = "能量到手！我还有2点移动力，点C3卡住队长左翼！"; isIntro = false;
                    return;
                case 13:
                    speaker = DRole.Mage; tag = "第2幕 · 术师双中抽牌"; body = "换我啦！用【星火散射】点D3同打2敌，挂星痕顺便抽牌！"; isIntro = false;
                    return;
                case 14:
                    speaker = DRole.Archer; tag = "第2幕 · 射手远狙回能"; body = "看我的！原地狙杀E3弩手——【能量+1】凑齐2费，连爆双星痕！"; isIntro = false;
                    return;
                case 15:
                    speaker = DRole.Archer; tag = "第2幕 · 先射后走踩金框"; body = "我还没迈步！点亮起的金框E3，和先锋左右夹住队长！"; isIntro = false;
                    return;
                case 16:
                    speaker = DRole.Vanguard; tag = "第2幕 · 破盾高潮！"; body = "2能量和左右包夹齐了！拖金框『十字夹击』砸队长，破盾秒杀！"; isIntro = false;
                    return;
                case 17:
                    speaker = DRole.Vanguard; tag = "教学复盘 · 小队状态栏"; body = "打得漂亮！左上小队栏随时看血量，绿点可走、红点可攻！"; isIntro = true;
                    return;
                case 18:
                    speaker = DRole.Mage; tag = "教学复盘 · 技能说明台"; body = "左下是技能说明台，看移动力和招式；第2关解锁普攻后点这里切招！"; isIntro = true;
                    return;
                case 19:
                    speaker = DRole.Archer; tag = "教学复盘 · 核心被动引擎！"; body = "最关键是最底下【核心被动】！碰撞不限谁推都能回能，善用被动抽牌超爽！"; isIntro = true;
                    return;
                default:
                    speaker = DRole.Vanguard;
                    tag = "";
                    body = "";
                    isIntro = false;
                    return;
            }
        }

        public static void TutorialCopy(int step, out string title, out string body)
        {
            TutorialBeat(step, out _, out title, out body, out _);
        }
    }
}
