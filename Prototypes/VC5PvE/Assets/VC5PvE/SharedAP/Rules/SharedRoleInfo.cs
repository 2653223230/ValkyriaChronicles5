namespace VC5PvE.SharedAP
{
    /// <summary>Rule-derived display copy for comparing the three shared-AP roles.</summary>
    public static class SharedRoleInfo
    {
        public static string Weapon(SUnit unit)
        {
            if (unit == null) return "无执行者";

            var damage = SharedRules.WeaponDamage(unit);
            var range = SharedRules.WeaponRange(unit);
            if (unit.Role == SRole.Archer)
            {
                var brace = unit.Braced ? "；当前架弩：伤害 " + (damage + 2) + "，射程 " + range : "；架弩后伤害 +2、射程 +1，移动解除";
                return "武器伤害 " + damage + "；射程 " + range + "；单体" + brace;
            }
            if (unit.Role == SRole.Mage)
                return "武器伤害 " + damage + "；射程 " + range + "；主目标外，对相邻且可见的敌人各造成 1 点范围伤害";
            if (unit.Role == SRole.Cannon)
                return "炮击伤害 " + damage + "；攻击红框内单位";
            return "武器伤害 " + damage + "；射程 " + range + "；单体";
        }

        public static string Skill(SUnit unit)
        {
            if (unit == null) return "无执行者";
            switch (unit.Role)
            {
                case SRole.Vanguard: return "冲撞 · 1 AP：推相邻敌人 1 格（后一格须空；炮座不移动），自己护盾补至至少 2。推不开也得盾。";
                case SRole.Archer: return "架弩 · 1 AP：下一次攻击主目标 +2 伤害、射程 +1；移动解除。未使用时于下个己方回合结束时解除。";
                case SRole.Mage: return "星火爆裂 · 1 AP：选 2 格内可见的敌人或空地。本格与四邻可见敌人各受 2 点伤害，友军安全。至少命中一敌才能发动。";
                default: return "无角色战技";
            }
        }

        public static string TalentName(SRole role)
        {
            switch (role)
            {
                case SRole.Archer: return "接应";
                case SRole.Vanguard: return "开路";
                case SRole.Mage: return "余波";
                default: return "无本领";
            }
        }

        public static string TalentShort(SRole role)
        {
            switch (role)
            {
                case SRole.Archer: return "每轮首次攻击被队友打伤过的敌人，抽 1 张。";
                case SRole.Vanguard: return "每轮首次推走敌人，返还 1 AP。";
                case SRole.Mage: return "一击打伤至少两敌，抽 1 张。每轮限一次。";
                default: return "";
            }
        }

        public static string TalentDetails(SRole role)
        {
            switch (role)
            {
                case SRole.Archer: return "主目标须在本轮先被其他队员打掉生命。射手武器命中后抽 1 张，不要求击倒；可同时触发乘胜追击。";
                case SRole.Vanguard: return "冲撞实际改变敌人格位时触发；顶住不能推开的敌人只得盾，不触发也不占用本轮机会。";
                case SRole.Mage: return "武器溅射或战技均可触发。同一次行动须让至少两个不同敌人扣生命；只打盾不算。抽当前牌组下一张。";
                default: return "";
            }
        }

        static string AttackCopy(SUnit unit,int bonus)
        {
            int damage=SharedRules.WeaponDamage(unit)+(unit.Role==SRole.Archer&&unit.Braced?2:0)+bonus;
            string text="主目标 "+damage+" 伤害 · 射程 "+SharedRules.WeaponRange(unit);
            if(unit.Role==SRole.Mage)text+="\n相邻可见敌人各受 1 点范围伤害";
            else text+="\n单体攻击";
            if(unit.Role==SRole.Archer&&unit.Braced)text+="；消耗架弩";
            return text;
        }

        public static string CardEffect(SUnit unit, SCard card)
        {
            if (unit == null) return "无执行者";
            switch (card)
            {
                case SCard.Pursuit:
                    return AttackCopy(unit,0) + "\n击倒敌人返还 1 AP，一次攻击至多返还一次。";
                case SCard.Dash:
                    return unit.Role == SRole.Archer && unit.Braced ? "移动 1–3 格，解除架弩。" : "移动 1–3 格。";
                case SCard.Attack:
                    return AttackCopy(unit,0);
                case SCard.Heavy:
                    return AttackCopy(unit,2);
                case SCard.Move:
                    return unit.Role == SRole.Archer && unit.Braced
                        ? "移动 1–2 格；移动会解除架弩"
                        : "移动 1–2 格";
                case SCard.Charge:
                    var chargeActor = unit.Role == SRole.Archer && unit.Braced ? unit.Clone() : unit;
                    if (chargeActor != unit) chargeActor.Braced = false;
                    return "移动 1–2 格后攻击。\n" + AttackCopy(chargeActor,0) +
                           (unit.Role == SRole.Archer ? "；突击移动会解除架弩" : "");
                case SCard.Skill:
                    return Skill(unit);
                case SCard.Shield:
                    return "护盾补到 3，下轮开始失效；已有3盾不可用。无职业加成";
                case SCard.Heal:
                    return "接牌棋子恢复 3 点生命，不超过上限；无职业加成";
                default:
                    return "未知卡牌";
            }
        }
    }
}
