# VC5PvE 双轨战役

用 Unity Hub 添加本仓库根目录，选择 Unity 2021.3.33f1c1。打开 `Assets/VC5PvE/DualTrack/Scenes/DualTrack_Campaign.unity` 后按 Play，或使用菜单 `VC5PvE/Dual Track/Open Stage 1-2 Campaign`。默认 Build Settings 仍保留 Title 和 ForestRuins。

- 当前规则、卡牌与关卡见[现行设计文档](Docs/README.md)，试玩反馈与迭代计划见[开发看板](Docs/05_开发日志与实装维护记录.md)。
- 从原工作区继续开发前，阅读[反重力工程迁移交接](Docs/反重力工程迁移交接.md)。旧工程、提交、发布包哈希及恢复方法见[主线迁移与回滚记录](Docs/VC5PvE主线迁移与回滚记录.md)。

下面保留个人 AP 与早期共享 AP 原型的资料。

## 历史玩法与发布记录（旧路径按当时布局记载）

Unity 2021.3.33f1c1 / URP 12.1.13 / Windows x64、Android ARM64。工程位于 `Prototypes/VC5PvE`，拥有独立 Assets、Packages、ProjectSettings 和构建入口。

## 共享 AP 单关 · 晴岚炮台

2026-11-16：固定开局使用聚焦实操教学，按金框完成选人、短步、拖牌、战技、普攻与留牌；动作完成才推进。框选跟随实际对象，可确认退出后继续本局。2026-11-17 更新：教学末尾“开始自由战斗”恢复固定初始战局，并关闭教学；中途跳过仍保留当前局面。[实装截图与验证](https://github.com/2653223230/ValkyriaChronicles5/blob/2ed87875a692a21787b9a1ab689097c104f219e4/Docs/ArtReviews/2026-11-16-%E6%99%B4%E5%B2%9A%E8%81%9A%E7%84%A6%E6%95%99%E5%AD%A6/implemented/README.md)。

策划审核与修改使用两份总稿：[共享 AP 玩法规则与完整牌表](https://github.com/2653223230/ValkyriaChronicles5/blob/2ed87875a692a21787b9a1ab689097c104f219e4/Docs/%E5%85%B1%E4%BA%ABAP%E7%8E%A9%E6%B3%95%E8%A7%84%E5%88%99%E4%B8%8E%E5%AE%8C%E6%95%B4%E7%89%8C%E8%A1%A8.md) · [晴岚炮台关卡、交互与界面设计](https://github.com/2653223230/ValkyriaChronicles5/blob/2ed87875a692a21787b9a1ab689097c104f219e4/Docs/%E6%99%B4%E5%B2%9A%E7%82%AE%E5%8F%B0%E5%85%B3%E5%8D%A1%E3%80%81%E4%BA%A4%E4%BA%92%E4%B8%8E%E7%95%8C%E9%9D%A2%E8%AE%BE%E8%AE%A1.md)。

在 Unity 打开 `Assets/VC5PvE/SharedAP/Scenes/SharedAP_Qinglan.unity` 后按 Play，或选菜单 `VC5PvE > Shared AP > Open Qinglan (independent version)`。开发交接和历次验证见[实现记录](https://github.com/2653223230/ValkyriaChronicles5/blob/2ed87875a692a21787b9a1ab689097c104f219e4/Docs/VC5PvE_%E5%85%B1%E4%BA%ABAP%E6%99%B4%E5%B2%9A%E7%82%AE%E5%8F%B0_%E5%AE%9E%E7%8E%B0%E4%B8%8E%E5%AE%A1%E6%A0%B8%E8%AE%B0%E5%BD%95_20261029.md)。

以下“直接试玩”至后续历史记录介绍的是个人AP三关版本。
## 直接试玩

**v0.2.0 个人 AP 三关版已发布 Windows／Android 试玩包。** [下载发行版](https://github.com/2653223230/ValkyriaChronicles5/releases/tag/pve-v0.2.0-personal-ap-20261029)：Windows完整解压后运行exe；Android为7.0以上ARM64、调试签名APK，尚未真机验收。实际提交、校验值与构建过程见[发布记录](https://github.com/2653223230/ValkyriaChronicles5/blob/2ed87875a692a21787b9a1ab689097c104f219e4/Docs/Releases/VC5PvE_v0.2.0_%E4%B8%AA%E4%BA%BAAP%E4%B8%89%E5%85%B3%E7%89%88_20261029_%E5%8F%91%E5%B8%83%E8%AE%B0%E5%BD%95.md)。编辑器试玩：Unity Hub 添加本目录 `Prototypes/VC5PvE`，使用 Unity 2021.3.33f1c1。

- 从开始界面进入：打开 `Assets/VC5PvE/Scenes/Title.unity`，按 Play，再点“开始游戏”。
- 直接进首关：打开 `Assets/VC5PvE/Scenes/ForestRuins.unity`，按 Play，部署后点“开始战斗”。
- `Builds/Windows/森钟战术.exe` 是10月1日旧包，不包含本次美术与交互修改。

- 部署：拖动三名己方棋子至 B–D / 7–8 格交换位置，也可先点棋子再点格子，然后点“开始战斗”。
- 基础行动：点己方棋子，在棋子旁弹出的菜单中选择移动、普通攻击或急救，鼠标指向目标时查看范围和结果，点击合法目标立即执行。菜单显示费用、步数、伤害/射程与禁用原因；每次花费1 AP，战士/法使移动最多1格，辅助最多2格。空地、ESC、选卡或切阶段关闭菜单。
- 卡牌（10月22日已实现）：先点击棋子/左侧头像选行动者，可用牌上浮、不可用牌变暗并说明原因；点击牌后点击最终目标执行，也可把牌直接拖到最终目标松手执行。掩护须指向自身；突入先选落点再选邻敌；回收战术确认回收对象才付费。保持行动者、不自动切人，ESC/右键/无效拖放不消费。共享AP版的拖给执行者交互在独立场景中实现，详见顶部入口。
- AP显示：头顶、小队、行动菜单均用蓝菱形表示点数；菜单“剩余AP：”后显示当前点数，行动费用按菱形数量表示，预览待消耗点闪烁。卡面使用蓝菱形内费用数字。
- 换牌：每轮首次行动前点“换牌1次”，再点一张牌。保留手牌，每轮补至6张。
- 结束：点“结束回合”；所有存活棋子 AP 为0时也会自动交接。敌军行动期间锁定玩家操作。
- 胜败：击败全部计入胜利条件的敌军获胜（设施不计全灭）；己方全灭失败。前两关胜利进入营地，依次选择棋子成长、新卡、卡组整备，再进入下一关；第三关胜利结束整轮。可重新挑战或返回标题。

## 当前玩法

编辑器说明：Unity按Play从当前打开场景运行；打包则从Build Settings中第一项Title启动，因此打开ForestRuins后按Play跳过标题是正常行为。点任何按钮都不响应时先看顶部Pause是否亮起；暂停时按Ctrl+Shift+P解除。Game视图独占窗口时，将鼠标移入Game后按Shift+Space恢复面板。10月3日曾修复暂停/布局问题，10月23日曾确认Title正常；这些历史快照不代表新会话的当前编辑器状态。

本工程与旧版各有自己的Assets、Packages、ProjectSettings和发布配置，可以正常独立开发/打包。后续新玩法请打开本工程，构建也从本工程执行；旧项目素材必须显式迁入，改动不会自动同步旧版。二者仍保存在同一Git仓库中。

守铃者9HP/3AP，星纹师5HP/2AP，回响医者6HP/2AP，仍使用个人AP。初始牌组7种17张，其中9张中立牌；成长奖励另有接力打击、协防、回收战术。三关为林地入口、双阵遗迹、钟庭守卫，两次营地支持天赋、新卡、单张升级/删除。标题开始新局生成种子，重新挑战保留本轮种子；使用六张演示起手。没有基础蓄势、早期符印提案、RPG、网络、存档或跨局成长。

规则以仓库根目录新版规则文档及 `Docs/VC5_8x8_PvE首关棋子与卡牌设计_20260930.md` 为准；运行值集中在 `Assets/VC5PvE/Rules/RuleData.cs`。

## 打开源码与重建

1. Unity Hub 添加本目录，使用 Unity 2021.3.33f1c1 打开，等待导入。
2. 打开 `Assets/VC5PvE/Scenes/Title.unity` 后按 Play。
3. v0.2.0 发布直接使用现有 Title／ForestRuins 场景和 Unity MCP `manage_build`，参数见发布记录。旧菜单 `VC5PvE > Build Windows x64` 会重建场景并写回版本 0.1.0，不能用于复现本次发行包。

Builder 生成 Prefab、URP 材质和 Title/ForestRuins 两个场景；手工修改生成物时需同步 `Editor/PrototypeSceneBuilder.cs`。棋盘、HUD和动画在运行时创建。当前为Linear色彩空间、明亮森林远景、手绘植被/苔藓遗迹与实时3D棋盘；棋子复用旧工程v2/v3透明立绘。角色透明shader、Sprites/Default与URP/Unlit保留在Graphics Settings，Lit通过场景材质保留。

## 验证及范围

2026-10-29 发布前重新运行：EditMode38/38、PlayMode36/36通过，控制台错误0条。三关旧障碍残留修复已复验，1080p和1366×768画面曾于10月22日检查；历史视觉证据见 [选人后目标出牌实施计划](https://github.com/2653223230/ValkyriaChronicles5/blob/2ed87875a692a21787b9a1ab689097c104f219e4/Docs/Plans/2026-10-22-VC5PvE%E9%80%89%E4%BA%BA%E5%90%8E%E7%9B%AE%E6%A0%87%E5%87%BA%E7%89%8C.md)。双平台构建与实机验证状态以本次发布记录为准。下列较早测试记录不覆盖后来新增功能。

2026-10-02：编译和运行控制台0错误，PlayMode 6/6通过（新增基础菜单默认隐藏、选中显示、空地/选动作关闭、辅助急救、AP不足禁用）。实际鼠标悬停验证上浮40/缩放1.06；拖到己方执行者后复位，未确认时仍6牌/3AP；退出卡牌详情恢复敌方意图。1920×1080战场/悬停、1280×720辅助菜单均已实拍检查。记录见仓库 `Docs/ArtReviews/2026-10-02-HD2D/README.md`。未重新打包，最终美术观感和自然通关平衡仍由用户试玩验收。

2026-10-01：新工程 Unity EditMode 18/18、PlayMode 5/5 通过；流程包含标题、部署、预览取消、实际出牌、敌回合、自动交接、胜败重试、重开隔离与击退动画。正常数值下已验证鼓舞印记→下一轮引爆与守护护盾联动。

10月1日运行截图和旧构建记录见仓库 `Docs/ArtReviews/2026-10-01-PvE/Runtime/`。胜败测试使用明确缩减敌军/低血量 fixture，不代表自然通关；两条自然路线、随机牌序策略、平衡及普通用户试玩仍待验证。

## 素材

Kenney Nature Kit/Fantasy Town Kit/RPG Audio、Eldiran 32×32 RPG Character Sprites 使用 CC0；Noto Sans CJK SC 使用 SIL OFL 1.1。标题与地表纹理为本项目原创生成图。详见 `THIRD_PARTY_NOTICES.md`、资源目录的 `SOURCE.md` 与许可文件。

## 2026-10-03 操作引导更新
已实现卡牌点击/拖拽合法执行者双圈、后续合法目标高亮、留槽卡面＋指向箭头、头顶血条和放大 AP 蓝方块。取消/无效释放不消耗资源，拖牌期间不触发其他卡牌上浮。PlayMode 集成9/9通过，最终相关3/3通过，控制台0错误。此段为最初阶段记录，后续已通过审核并接入头像队伍栏，详见下节。详见仓库 Docs/Plans/2026-10-03-VC5PvE操作引导与队伍栏审核.md；当前Title场景，停止Play，未打包。


## 2026-10-03 审核落地与即时执行（历史交互）

已按批准的 Figma 方案接入头像、HP 条/数值、AP 蓝菱形和选中描边。世界头顶血条/AP 同步实际状态。卡牌、基础移动/攻击/急救均接入只读预览；目标确定后立即执行，取消不扣资源，不再使用确认按钮。第一阶段 PlayMode 15/15 通过；实际贯星术预览与松手结果均为敌 HP 6→2、法使 AP 2→1。第一阶段完成后才进入底座、障碍格及 AP 徽标视觉修改。

规则与验证记录：`Docs/Plans/2026-10-03-VC5PvE即时预览与松手出牌.md` 和 `Docs/Plans/2026-10-03-VC5PvE第二阶段视觉修整.md`（路径相对仓库根目录）。

第二阶段视觉已完成：浅色石质棋子底座、四格实体阻挡遗迹、卡牌左上蓝色菱形费用。规则/牌库/AP 数值不变。相关 PlayMode 5/5 通过（含拖牌中退出手牌的新回归），1920×1080实际画面及贯星术松手执行已复查。截图及验证范围见仓库 `Docs/ArtReviews/2026-10-03-DirectPlay/README.md`。本轮没有重新打包。

## 2026-10-03 AP/血条/文案后续修改

- 合法预览时只让执行者头顶将消耗的AP菱形淡入淡出，预览结果不再显示AP前后数字；取消立即恢复，不预扣资源。左侧队伍栏仍表示真实剩余AP。
- 所有敌我头顶及己方侧栏生命条按比例从绿经黄到红连续变化。
- 守铃者使用frontliner红衣立绘，遗迹咒射手使用原狙击手对应的旧版完整sniper立牌；生成器与Title/ForestRuins场景资源引用均已同步。
- 卡面和详情读取同一份游戏内描述，使用者改为角色姓名；队伍默认副标题见棋子表新增列。七张卡面文案已逐字核对。
- 第1–5项相关PlayMode6/6通过，实际1080p立绘/HP/闪烁状态已检查，详见仓库 Docs/ArtReviews/2026-10-03-AP-Cards/README.md。
- 第6项Figma已批准并接入Unity，2026-10-04完成运行核验：四张专属牌显示与队伍栏同源的角色头像，中立牌不显示；头像可正常作为拖牌起点，随卡面上浮/选中/淡出。相关拖牌测试在前一执行阶段2/2通过，本次实际预览和松手结算一致，控制台0错误。详情及截图见仓库 Docs/ArtReviews/2026-10-03-CardPortraits/README.md。入口Title，未打包。

### 2026-10-05 实现完成：执行者优先出牌

上述授权已实现。点牌上浮/整个人物合法执行者高亮；点棋子/头像提示当前合法可用牌；拖牌先指定执行者，再点击目标/落点结算，掩护为自身效果松手结算，突入先选敌人再选落点。AP菜单采用蓝菱形图形，与头顶和队伍栏一致。修复手牌重建时旧对象干扰新拖拽。

Unity PlayMode 27/27通过，前阶段规则18/18通过；1920×1080实际截图与贯星术松手不扣费、最终点击结算已核对。详见 Docs/ArtReviews/2026-10-04-ActorInteraction/README.md。入口Title，不打包；版本与回滚见 Docs/VC5PvE_版本与回滚记录.md。历史直接拖最终目标出牌/自动选职业的描述已由本轮覆盖。
