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
                return s.Act == 1 ? "以战养战教学：赚足能量夹击破盾击败重盾队长" : "自由练手时间：自由运用手牌与战技击败 2 名追兵";
            return s.Stage2WaveSpawned ? "击败所有敌军（重甲援军已到场）" : "利用爆裂桶与连招清扫山谷敌军";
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
            string acts = (u.MoveRemaining > 0 ? "●移" + u.MoveRemaining + "/" + maxMove + " " : "○已移 ") +
                          (u.AttackUsed ? "○已攻" : "●可攻");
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
            progressTag = "每次行动";
            if (u == null || s == null) return "";
            switch (u.Role)
            {
                case DRole.Vanguard:
                    return "★ 充能：敌撞墙/相撞 → 能量 +1";
                case DRole.Archer:
                    return "★ 充能：单次>=4伤或杀敌 → 能量 +1";
                case DRole.Mage:
                    return "★ 抽牌：中>=2敌或爆星痕 → 抽 1 牌";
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

        public static void TutorialCopy(int step, out string title, out string body)
        {
            switch (step)
            {
                case 1:
                    title = "1/11 · 战场态势与双轨核心";
                    body = "前方重盾队长套着【护盾 8】蓝罩！底部是你的手牌与指挥能量槽：手里的【十字夹击】(2能量)能直接破盾，但现在只有 1 能量——靠你的三名棋子以战养战赚够能量！";
                    return;
                case 2:
                    title = "2/11 · 认识队伍与【先锋】特性";
                    body = "左上角是小队状态。点击【先锋】查看左下角行动面板：每回合免费移动和出手不花能量！（第 1 关普攻暂锁，先用招牌战技）先锋天赋：把敌人撞上障碍物，全队 +1 能量！";
                    return;
                case 3:
                    title = "3/11 · 卡牌帮战棋造条件！";
                    body = "左边斥候背后 B2 是空地没墙可撞？按住手牌【升起石柱】拖到 B2 松手造一面墙（花 1 能量，马上用先锋撞回来）！";
                    return;
                case 4:
                    title = "4/11 · 免费移动力池";
                    body = "选中队员时脚下亮起蓝格代表可免费走的范围。点击 B4 走 1 格靠近斥候（先锋共有 3 点移动力，没走完的步数打完人还能继续走！）。";
                    return;
                case 5:
                    title = "5/11 · 使出招牌战技：撞墙回能！";
                    body = "敌人脚下亮橙圈代表可直接免费攻击！点击 B3 斥候发动【破阵盾击】，把它撞死在刚造的石柱上，立刻触发先锋天赋 +1 能量回本！";
                    return;
                case 6:
                    title = "6/11 · 移动力分步走位卡夹击";
                    body = "看左下角，先锋打完人还剩 2/3 移动力！点击 C3 横走 2 格站到重盾队长正左边，提前卡好左翼夹击位！";
                    return;
                case 7:
                    title = "7/11 · 认识【术师】：群伤挂星痕与抽牌天赋";
                    body = "点击中路【术师】再点 D3 队长！她的【星火散射】十字群伤并挂爆炸印记【星痕】；只要一次打中 2 名敌人或引爆星痕，就立刻抽 1 张牌！";
                    return;
                case 8:
                    title = "8/11 · 认识【射手】：架狙重矢与回能天赋";
                    body = "点击右路【射手】！她没迈过步时默认激活 4 格 5 伤【架狙重矢】，单次 >=4 伤或杀敌就 +1 能量！原地一箭秒杀 E3 弩手凑齐 2 能量，还能引爆星痕再抽 1 牌！";
                    return;
                case 9:
                    title = "9/11 · 地面金框指路：先射后走凑夹击！";
                    body = "射手原地开枪还留着完整的 2/2 移动力！看刚腾空的队长正右侧 E3 亮起金色提示框——点 E3 走进去，与左侧先锋形成左右夹击！";
                    return;
                case 10:
                    title = "10/11 · 终极破盾爽杀！";
                    body = "手里的【十字夹击】已燃起金光！拖到重盾队长头上松手——直接破除全部蓝色护盾、全员齐射 +3 伤秒杀，还返还 1 能量！";
                    return;
                case 11:
                    title = "11/11 · 干得漂亮！自由练手时间";
                    body = "教学结束！路口赶来 2 名小追兵，全员行动已刷新。尽情用刚抽到的【移形换影】【冲击气浪】与石柱自由组合，清掉它们就能选新牌进第 2 关！";
                    return;
                default:
                    title = "";
                    body = "";
                    return;
            }
        }
    }
}
