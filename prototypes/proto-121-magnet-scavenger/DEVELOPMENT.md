# 121 磁铁拾荒者：开发要求与规范

## 当前合同 · 夜班 1.1（2026-11-21）

鼠标直接操纵吊车、吸取磁线和链尾，卸货须将链尾送入随车料斗。跨列拖行预检整段路径，落点不可达时保留原位置、电量和保存记录。按功能保留工单、撤销、提示等管理入口。[输入与验收](../../docs/development/proto-121/2026-11-21-direct-input.md)。

用户授权挑选系列中的一项，从原案重新设计并制作到 Windows 可运行包。助手选定 121，按[新版设计复核](../../docs/design/first-batch/proto-121-magnet-scavenger/night-shift.md)实现固定横轨、随车回收、逐件卸尾与五张有限订单。Unity 2022.3.62f3c1，Windows x64 Mono，离线运行。原案、旧三维方案与历史证据分别保留。

- 正式规则由 [ShiftGame](game/MagnetScavenger/Assets/MagnetScavenger/Core/ShiftGame.cs) 持有，地图、顺序、限电、限载和目标步数见 [ShiftLevels](game/MagnetScavenger/Assets/MagnetScavenger/Core/ShiftLevels.cs)。每次合法横移、吸取或卸货花一电。拒绝操作保留原状态，撤销恢复原电量，最后一电交齐优先结算。
- 现场提供四种零件与单链；长杆上钩时展开两格，弯头改变出口，首件、墙、承重与碰撞均由预览和执行共用。解谜重点是先把货当工具、带件过梁与卸掉占道的长杆。成绩记录为各工单最少行动数。
- UI 使用顶视棋盘、链尾磁口、目标菱标、虚线、当前预吸结果、订单据及回收站横幅。键盘/鼠标均能游玩。工单簿可静音与退出。制作源为 [ShiftBoard](game/MagnetScavenger/Assets/MagnetScavenger/Presentation/ShiftBoard.cs) 和 [横幅归档](../../sources/art/proto-121-magnet-scavenger/night-shift-banner.md)。音效、音乐、中文字体和 OFL 延用同项目已登记资源。
- [ShiftProgress](game/MagnetScavenger/Assets/MagnetScavenger/Core/ShiftProgress.cs) 存每关动作串、最优通关动作串、当前单及静音设置。读档先校验再复演，保留有效备份。产品标识为 Magnet Scavenger Night Shift，路径为 persistentDataPath 下的 night-shift-v1。QA 使用独立练习档。关卡顺序、地图或规则有不兼容变更时须迁移或升级存档版本。
- 验收覆盖五单可解、去留反例、提示状态空间、存档回退、最终普通包和真实操作。正式执行结果、输出路径、音画与体验边界见[本轮交付记录](../../docs/development/proto-121/2026-11-21-night-shift.md)。真实新玩家评价和 Steam 发布另行验证。

## 历史合同 · v0.2（2026-10-10）

首次候选已实现，34/34 Unity测试通过，Windows包0错0警告与初态相机已核对；当时的验证与备份以[开发记录](../../docs/development/proto-121/2026-10-10-slice-01.md)为准。

## 1. 决策、依据与适用范围

- **用户明确决定**：整理首批和各项目规范，并后续授权其它项目逐个开发、逐项备份。本轮助手采用首次可玩纵切推进121，不把助手顺序、地图/参数或原“后续候选”标签改写为用户指定排期。
- **共同制作基线**：遵循[仓库共同标准](../../DEVELOPMENT_STANDARD.md)，本轮采用已核实Unity2022.3.62f3c1、Windows x64 Mono PC单机、Steam目标准备；没有因此取得本项目运行成绩。
- **本项目依据**：[需求v0.1](../../docs/design/first-batch/proto-121-magnet-scavenger/requirements.md)、[设计v0.1](../../docs/design/first-batch/proto-121-magnet-scavenger/design.md)。原案编号121；[熟悉与意外_120个游戏方案.xlsx](../../sources/chatgpt/熟悉与意外_120个游戏方案.xlsx)，版本1、2026-10-09T03:04:42.048337Z，`方案库!A32:Q32`，筛选理由见 [第一批汇总](../../docs/design/first-batch/README.md)。
- **实施建议与假设**：采用原创三维“夜班废料箱”桌景表现离散单链，四形状/固定接点、首件查询、回收区拆装和有限电量；原二维方案保留，不套用013投掷/经济/测试。详细[实施合同](../../docs/development/proto-121/implementation-plan.md)与[操作](../../docs/development/proto-121/input-and-ui.md)分别管理规则/输入，参数仍为助手初值。

## 2. 开工准备

1. 独立工程为[game/MagnetScavenger](game/MagnetScavenger/README.md)，核对ProjectVersion、包锁、Mono模块和脚本入口；协调者统一Unity验证，不并行跑Editor。
2. 唯一参数源[Rules.cs](game/MagnetScavenger/Assets/MagnetScavenger/Core/Rules.cs)v0.2.0/schema1：12×8、根(1,1)朝右、60电/承重6/射程4，五固定ID。Session负责事务/预览/状态与恢复，不在UI复制费用。
3. 同箱Parts需长杆+L形件，Heavy需长杆+重块，各1；基础售价短片3/长杆6/L形5/重块9，实际订单贡献加2，独立新局钱/货不跨局。具体占格/障碍/回收区读Rules。
4. 明确整体平移/旋转、首件裁决/超重/接入重叠、Pending去向和中段后段暂存；预览/执行共享查询。首批样件必须读清接点/末端/射线/负载，不先建通用拼装库。

## 3. 玩法与技术重点

- 最小范围是离散网格、四形状五ID、固定接点/朝向、首件吸附、两个同图独立订单和有限电量；不加磁场物理、刚体堆叠、树状电器、成长商店或复杂抓斗。
- 整条结构随根移动/旋转，构件朝向由接点锁定；末端决定下一吸取起点。占格、连接、射程与承重共同决定结果，不能把长度仅做数值加成。
- 从唯一末端查朝向上的首个可达铁件，障碍和首件阻断后方。首件超重时失败，不能跳到后件；同距按稳定编号裁决。
- 校验电量、首件、总重和接入占格后才转移物件。待处置不能继续吸，实际交付前不发钱/订单进度，待处置件不免费延伸。
- 五ID唯一属于箱内/Pending/有序链/Storage/已售；Pending跟随根平移旋转、计重占格，不延伸/续吸。回收区可卖Pending、链尾或暂存；中段须连后段拆出，再单件重装到尾。已售不再工具/交付；非法操作整笔拒绝。
- 成本只读Rules：移动1/转2/吸2/留1/售1/拆2/装1，选择/预览/取消/复盘无费；最后有效Sell先判订单，再判能量截止。合法补救是换落点/方向、基础出售、回收区拆短/重装，无免费充电或降目标。
- 独立黄金预期：Parts保留链9命令余48钱包15、空头12余45钱包15；Heavy32余21钱包22。动作见实施合同，已通过本项目真实生产命令Unity测试，不称平衡或最优已证。

## 4. 美术、音频与交付

完整链占格、固定接点、出口朝向、首件和阻断理由必须可读；同时显示总重/上限与电量，不把过重包装成概率。吸附动画从提交结果生成，不能让看见碰到就算抓到。

本轮原创C#程序低模：暖灰台/深蓝金属盒、奶油12×8格/黄回收区，入口黄环/出口蓝箭、链/Pending/首件/阻断用线型加文字。格距.66m，世界与Core.Cells/接点同锚点，模型Collider不决定规则；无Blender/FBX或生图已采用的虚称。来源已归档并核对源码与初态图哈希，镜头初态/动态/完整HUD分开目检。

[九运行资源登记](../../sources/art/proto-121-magnet-scavenger/runtime-resource-register.json)已存在：七本仓原创短音、121原创BGM候选、Noto CJK2.004及完整OFL；不是WoC媒体或付费语音。副本hash/解码/播放/耳机听感分别验，声音不发奖。

WASD/箭头移动，Q/E整体转，Space吸/K留/Enter售，1–5或点占格选ID，X拆后段确认/T装；F6/F9存读、R重试、H/Y复盘、Tab规则、M音乐、F5截图、Esc保存退出。全部实际键鼠/焦点/连按/确认取消尚待正常窗口QA，不承诺手柄/重映射完成。

## 5. 首次纵切与阶段顺序

顺序建议：两简单件的固定吸取/唯一归属 → 连接/末端与四形状 → 负载/电量 → 待处置/出售/拆装 → 一箱订单完整循环/复盘 → 正式样件与Windows真实操作 → 几何取舍成立后扩布局。

首次纵切执行 [MAG-A01–A05](../../docs/design/first-batch/proto-121-magnet-scavenger/requirements.md)。保留空头/长件同落点、前重后目标、出售移除、拆中段、电量不足及窄缝拆短序列；检查预览/执行一致、物件守恒和失败事务不改状态。

每合法新事务自动保存完整RoundSnapshot：根/朝向、链顺序/占格、全物件与归属、Pending/Storage/Sold、电量/钱/订单、命令ID/事件。新档先领域校验，恢复生产命令重放、有效备份回退和失败留窗；[四项实际快照故障测试源码](game/MagnetScavenger/Assets/MagnetScavenger/Tests/PersistenceTests.cs)已落盘，已随34/34 Unity测试通过，不承诺硬件断电或Cloud。

真实 Player 验证根/朝向选择、预览、吸取、处置、拆装、复盘与重试，记录版本、输入/事件和窗口画面。再用MAG-H01–H03观察预测下一吸、主动拆短及同物因订单改变用途；长结构恒优、超重只能碰运气或主要整理菜单时先修规则，不加形状掩盖问题。

## 6. 当前缺口与下一步

独立工程、Rules、Runtime、Editor入口、四项存储测试、原创场景和音频/字体登记已开始落盘，Core/场景已冻结，Prepare、34/34 Unity测试、Windows构建与Player初态相机通过；原生/动态/听感未验。此前桌面安全权限modal只阻依赖正常窗口阶段，本项按实际观察登记，共享方法/其它项目成绩不归入121。

接续为规则/守恒→几何/负载→Pending/拆装/两订单→保存故障→原创样件→真实Unity测试/普通Mono包→相机/资源→正常窗口与听感/玩家假设。独立报告已归档，单项提交推送后接续原生/动态与听感。几何读图、回收折返、首件补救、长链是否恒优、最低画幅/性能/设备及完整发行仍待验证；成长/随机箱/完整内容与Steam留后续。
