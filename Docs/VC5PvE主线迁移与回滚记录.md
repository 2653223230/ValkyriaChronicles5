# VC5PvE 主线迁移与回滚记录

**2026-12-10 · 本地及 GitHub main 均已切换并验证。** 日常开发路径为 `E:\unity\git_newest\ValkyriaChronicles5`，旧双工程现场保存在同级的 `ValkyriaChronicles5-before-VC5PvE-20261209`，移动硬盘备份为 `G:\1209vc5备份\ValkyriaChronicles5`。四个原包只在本机和移动硬盘保留。

## 目标和恢复点

沿用现有仓库与提交历史。最终布局中，本地 `E:\unity\git_newest\ValkyriaChronicles5` 和 GitHub `main` 的根目录直接包含当前 VC5PvE 的 Assets、Packages、ProjectSettings、Docs、Tools。主场景在新旧 Unity 工程内均为 `Assets/VC5PvE/DualTrack/Scenes/DualTrack_Campaign.unity`。第一轮整体迁移，保留个人 AP、SharedAP、DualTrack、共享资源、测试和 .meta。

| 迁移前的恢复对象 | 已核实的位置 | 能恢复的内容 |
|---|---|---|
| 旧 main | 归档标签 `archive/legacy-main-20261209` 固定于 `fca1c7b93723f52a77ccbaec07901eb13aa82476` | 原 main 已提交的工程树 |
| 双轨开发分支 | 本地和 GitHub 均为 `955442c419edf4215bcda726ecea61acbbc4087a`，本地标签 `dualtrack-offline-v1.0` 指向该提交 | 试玩版已提交的双工程树 |
| 据点反攻分支 | 本地 `codex/depot-defense-20261201`，`f21e4e5`，有 2 个当前 HEAD 未包含的提交 | 该分支已推送到 GitHub 同名分支 |
| 当前磁盘工作 | 同级留存的旧工作目录及移动硬盘副本 | 含未提交代码、美术、资料与构建包。已核对 4,895 个工作文件和四个发布包 |

重要开发提交依次为 `54c03bc`（共享战役表现底座）、`00dc57d`（双轨前两关及教学）、`394d01b`（3AI 试玩里程碑）、`955442c`（线下试玩版）。冻结源码提交为 `2ed87875a692a21787b9a1ab689097c104f219e4`，工程树为 `6d57cbb829909c9892a3e86e4e61043257fa47f2`。

## 操作流水

| 日期 / 步骤 | 执行者及操作 | 结果 |
|---|---|---|
| 12-09 / 01 | 用户报告已将整个仓库复制到移动硬盘。Codex 发出停写、备份路径、发布包范围三个确认项 | 停写与资料交接见第 06 步 |
| 12-09 / 02 | Codex 读取本地 branch、worktree、tag、HEAD、remote、工作区及暂存区状态，向 GitHub 只读查询两个分支头 | 仅一个已登记工作树；旧 main 到当前 HEAD 为 0/14 个独有提交。新建本日志之前，607 个已跟踪文件修改、1 个删除、247 个未跟踪，暂存区无改动。原有删除为 `.codex/rules/default.rules` |
| 12-09 / 03 | 检查子工程和发布目录、项目 Unity 版本、场景路径、测试程序集、磁盘可用空间。计算下列四个本地包的 SHA-256 | Unity 2021.3.33f1c1；E 盘约 53 GiB、D 盘约 119 GiB 可用。已发现未跟踪发布脚本、图标及配套 .meta。保留本地 MCP 包更新与项目设置属于清点范围 |
| 12-09 / 04 | 只读查验移动硬盘 12 月 9 日候选副本中的 .git、旧 Assets、子工程 Packages、ProjectSettings、Docs 及当前场景 | 路径均存在；副本 HEAD 指向双轨开发分支。四个包、战役场景及其 .meta、发布脚本、图标共 8 项与工作目录的 SHA-256 一致。完整文件树和远端附件仍待核对 |
| 12-09 / 05 | Codex 新建本日志，在 05 开发日志顶部看板增加迁移入口并保留原试玩备注；从本表读回四个文件名与哈希，重新计算并核对看板链接、Git 状态和看板 diff | 4/4 哈希一致、链接存在、看板 diff 空白检查通过。该步只写入两份 Markdown。 |
| 12-09 / 06 | 用户确认反重力与子代理停写、Unity 已关闭，指定 G 盘副本和四个长期保留的包 | 交接 Android 设置、发布配置、图标、MCP 更新和竞品资料。 |
| 12-09 / 07 | 在同级目录 `E:\unity\git_newest\VC5PvE-migration-20261209` 建立独立克隆；将本地来源命名为 frozen-source，单独设置 GitHub origin | 源仓及硬盘备份均为浅克隆，并有一个本地 stash。新克隆仅在本次拉取中直连 GitHub（原 7890 代理拒绝连接），已补全远端历史并验证 shallow=false，远端 main 仍为 fca1c7b。未修改代理配置。 |
| 12-09 / 08 | 核实 GitHub Release 列表、旧版和双轨标签；按用户追加要求建立[反重力工程迁移交接](反重力工程迁移交接.md) | 远端存在构建标签，但当前仅其他两个历史试玩版有 Release。本次四个目标包仍需归档。交接文档列出旧新路径、既有改动及启用条件。 |
| 12-09 / 09 | 检查四个包的条目和内部路径，提前告知原包公开后的路径可见风险 | 用户决定“暂留硬盘和本地，只迁移源码，发布包先不公开”。四个包以本机和移动硬盘为恢复来源。两个 APK 为 Android Debug 签名，归档时保持原件。此决定取代先前对 GitHub Release 上传及下载校验的计划。 |
| 12-09 / 10 | 在独立克隆保全本地 stash 与两条开发分支，组装双工程公开源码快照。核查 304 个新增/修改文件；一处凭据模式命中经比对为上游公开注释，整个文件 blob 与 v10.3.0 上游一致 | 归档提交 2ed8787，305 个路径有实质差异（含 1 项原先的删除）。原 stash be45b76 保存在本地。排除聊天、飞书原始导出、竞品笔记、临时测试场景、exe、缓存和四个包。原目录及移动硬盘仍保留这些内容。 |
| 12-09 / 11 | 冻结后的原仓与硬盘副本逐路径、大小和 Git 引用核查；校验硬盘 Git 对象。子代理额度到限后由主代理完成工作文件 SHA-256 对比 | 移动硬盘 git fsck 通过，两个暂存区的 4,650 项一致。4,895 个现存已跟踪及普通未跟踪文件共 955,674,094 字节，逐一哈希无差异（单列本轮三份文档）。硬盘的迁移前 05 与 HEAD 文本一致。忽略的缓存按路径/大小清点，不主张全盘逐字节相同。Codex 临时 refs/对象和索引原始字节有差异，业务分支、标签及 stash 一致。 |
| 12-09 / 12 | 原子推送两个源码标签和据点分支并回读；另从 GitHub 做独立稀疏恢复演练，检出两个工程的代表文件 | 旧 main 标签 [archive/legacy-main-20261209](https://github.com/2653223230/ValkyriaChronicles5/tree/archive/legacy-main-20261209) 指向 fca1c7b，双工程 [archive/pre-vc5pve-root-20261209](https://github.com/2653223230/ValkyriaChronicles5/tree/archive/pre-vc5pve-root-20261209) 指向 2ed8787，codex/depot-defense-20261201 指向 f21e4e5。回读的整树 SHA 与冻结树相同。此步未更新远端 main。 |
| 12-09 / 13 | 在独立分支将冻结版 Prototypes/VC5PvE 的 Git 子树直接作为根树，在空工作目录检出；启动指定版本 Unity 首次导入及 EditMode 验收 | `9ccd40472372fa2f82061007e05413553fe9a4d2`，树 `c2e94584fc9033e832baabf4b7077e587e0ee991` 与冻结版 VC5PvE 子树完全相同，共 1,449 个入库文件。Unity 结果待回读。 |
| 12-09 / 14 | 完成 README、看板、AGENTS、.gitignore、.gitattributes 及旧规则检查脚本的路径适配，在第三方声明中补全内嵌 MCP 10.3.0 的上游 MIT 许可 | 旧 README 的外层文档链接固定到冻结提交。新版保留全部玩法和构建场景设置。将 Builds、Downloads、.cache、.work、个人参考文档、Obsidian 与本机工具复制到新目录，仅本地保留。原 Unity 布局及六个未跟踪测试场景与 .meta 也已保全。 |
| 12-09 / 15 | 冷导入独立工程。逐一还原本地源码原始换行，再检查 Assets、Packages、ProjectSettings 下 1,426 个入库文件的原始字节。Unity 分别运行双轨 EditMode 和 PlayMode 程序集 | 1,426 个文件逐字节相同；EditMode 26/26、PlayMode 5/5。测试 XML 保存在本机 `.git/migration-validation/`。 |
| 12-09 / 16 | 启动本地 10.3.0 MCP，核对工程绝对路径，以交互编辑器加载实际 DualTrack_Campaign 并进入 Play。查看标题截图，触发“跳过教学 · 直接开打”，检查第一关并走拖牌回调 | 标题进入第 1 关；场上 7 个单位，5 张卡图均可加载；“立柱”落在合法格后手牌 2→1。复核 Game 视图与控制台，错误 0 条。截图为本地 title.png、stage1.png。该检查通过按钮及拖牌回调完成。嵌入的 MCP 启动日志报告自动刷新 3 项客户端配置。退出 Play 后用 Windows 正常关闭本次编辑器，并结束本次 MCP 服务。 |
| 12-10 / 17 | 续接额度中断处，重新回读远端引用、索引、测试 XML、两份备份和游戏文件。修正 AGENTS.md 末尾空行并提交 | `4508fff09eecc04f85949f0795439683b4861f8c` 包含十个文档和工具适配文件。 |
| 12-10 / 18 | 再次比对 E/G 工作文件与四包。补全候选副本的 stash 列表和原本地分支 | 4,895 个现存工作文件及四包哈希匹配。“数值修改和机制设计”本地保留 427f634，远端已多一笔提交。 |
| 12-10 / 19 | 整目录改名遭 Windows 拒绝。逐项移动隐藏 .git 时报错；事后检查发现其内容已转入留存目录，原目录外壳仍在。停止移动并完整复制回原 .git | 2,104 个元数据文件逐一 SHA-256 相同，原仓 git fsck --full 通过，HEAD 955442c 与 stash be45b76 可读。游戏文件在该次失败尝试中未移动。 |
| 12-10 / 20 | 在原 .git 中通过本地 fetch 准备提交、标签并补全历史。保留 .git 及空 .agents、.codex 的目录本体。对其余顶层条目使用同盘原子改名、逐步记账，用 Git 更新本地 main、HEAD 及索引 | 60 项移动完成。原路径为 main、4508fff，留存目录为旧双工程、955442c。原路径下的 1,426 个游戏文件与旧子工程逐字节相同，所有包仍为本地资产。 |
| 12-10 / 21 | 在最终路径启动 Unity 2021.3.33f1c1 与 MCP 10.3.0，回读 projectRoot、活动场景和 Play 状态；触发标题中的“跳过教学 · 直接开打” | 根目录为 E:/unity/git_newest/ValkyriaChronicles5。实际战役进入第 1 关、棋盘可用、7 个单位、2 张手牌、5 张卡图全部可加载，控制台读取错误 0 条。退出 Play 后保持在双轨场景的编辑模式。 |
| 12-10 / 22 | 推送前确认远端旧 main 为 fca1c7b，再用普通快进将 main 更新到 [4508fff](https://github.com/2653223230/ValkyriaChronicles5/commit/4508fff09eecc04f85949f0795439683b4861f8c)，从 GitHub 回读 main 和两个归档标签 | 本地与远端的迁移提交一致；无强推，未上传四个游戏包。最后的收尾文档提交由标签 `vc5pve-root-20261210` 标识。 |
| 12-10 / 23 | 自动审批额度再次中断在 Windows 用户写权限核查之前。恢复后复核本地与 GitHub SHA，以读写句柄分别打开 README、交接文档和双轨控制器，未写入文件 | 普通 Windows 用户三项均成功。本聊天受限沙箱的相同检查受限，写入文档通过正常审批。未改系统或目录 ACL。反重力客户端由用户重新打开。 |
| 12-10 / 24 | 同步其余远端引用，保留原本地开发分支、stash 及受保护的原工作目录。核对临时克隆全部引用对象和验证证据在正式目录可读后，只清理本次临时克隆（839,638,242 字节）。归档两份移动流水 | 本机成功移动的 60 项记录在 `.git/migration-validation/VC5PvE-cutover-atomic-20261210.jsonl`，首次尝试记录在同目录。测试 XML、截图和最终编辑器日志均留存。 |
| 12-10 / 25 | 将本日志、反重力交接及 05 看板的收尾记录作为单独文档提交，与标签 `vc5pve-root-20261210` 一并推送 | 取交付时的确切 SHA 可执行 `git rev-parse 'vc5pve-root-20261210^{commit}'`。未来 main 正常向前开发，固定标签继续指向交付状态。 |

## 可回滚的发布包

以下路径相对迁移前仓库根目录。在保留的原目录或移动硬盘打开对应包，按 SHA-256 核对。四包均已核对本地与硬盘内容相同。GitHub 不上传这四包。

| 本地包 | SHA-256 |
|---|---|
| `Builds/Direct/VC5_Demo_v3.1_美术优化_20260927_Windows_x64.zip` | `DEAB51311DEB8CB963ADE641C038F8973AC6BDC32A7C36FA6E7AE1EF718618C9` |
| `Builds/Direct/Android/VC5_Demo_v3.1_美术优化_20260927_Android.apk` | `9C52F5D611DB8CD49368422CEF7F2BB5AECF901A49A6205C878B53D8E15A9D09` |
| `Prototypes/VC5PvE/Builds/DualTrack-v1.0/ValkyriaChronicles5-DualTrack-v1.0-Windows-x64.zip` | `D56EBC06F334E96E0820D19E7BD2B96B8252C825E4E36EA2593002D5164E73F0` |
| `Prototypes/VC5PvE/Builds/DualTrack-v1.0/Android/ValkyriaChronicles5-v1.0-Android-arm64.apk` | `28E628EB9D11F44D265023C7253849ABB27AB383BC223872DB83A72063EE0120` |

## 怎样回滚

**继续旧版开发**：保存新版工作并关闭 Unity。在 Hub 添加 `E:\unity\git_newest\ValkyriaChronicles5-before-VC5PvE-20261209\Prototypes\VC5PvE` 可打开最后的双轨工作现场。要打开旧外层 Unity 游戏，则添加其父目录 `ValkyriaChronicles5-before-VC5PvE-20261209`。这两条恢复路径都可保持日常工作区及 GitHub main 原样。重连 MCP 后核对 projectRoot。

**从 GitHub 恢复源码**：在有可用空间的父目录中任选以下一条命令，检出到新的空目录。第一条恢复最后的双工程源码，第二条恢复原 main。未公开的资料、本地布局和发行包按需从留存目录或 G 盘取回。

```powershell
git clone --branch archive/pre-vc5pve-root-20261209 https://github.com/2653223230/ValkyriaChronicles5 VC5-dual-layout-restore
git clone --branch archive/legacy-main-20261209 https://github.com/2653223230/ValkyriaChronicles5 VC5-legacy-main-restore
```

**恢复 GitHub main**：先保全迁移后新增的工作。在独立干净克隆中从最新 origin/main 新建恢复分支，选取上述归档标签之一，将恢复分支的文件树恢复到该标签。比较 `git write-tree` 与 `git rev-parse '标签名^{tree}'`，两棵树一致后做普通恢复提交，审查并合入 main。保留迁移以来的提交历史。合入恢复版本会改变后续文件内容，先逐项确认。

**恢复原绝对路径**：先退出占用目录的 Unity、IDE、MCP、终端和聊天，保全新版完整目录及未提交工作。再从父目录将旧双工程留存目录改回原名。如遇 Windows 占用，直接使用留存目录即可继续开发；核实每一项实际位置后再处理，避免覆盖或清理任何一份工作。

**恢复旧包**：在留存目录或 G 盘按上表取同名文件，用 `Get-FileHash -Algorithm SHA256 -LiteralPath <文件路径>` 核对 SHA-256。Windows ZIP 解压到独立目录；Android 旧版本覆盖安装前先保全设备上的应用数据。
