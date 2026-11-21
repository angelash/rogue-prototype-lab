# 013 套圈改造摊：开发要求与落地状态

现行合同为 0.7，更新于 2026-11-21。桥头单摊的 Windows x64 版本已接入场景直接操作、新模型、借力返圈和账本。下载包的文件摘要、Windows 启动与操作验证按实际记录分别登记。[0.7 开发记录](../../docs/development/proto-013/2026-11-21-riverside.md) · [操作与源码构建](game/RingTossWorkshop/README.md)

系列通用开发、质量、来源与备份要求遵守 [仓库开发规范](../../DEVELOPMENT_STANDARD.md)。2026-10-09 的 0.6 P0 留有独立规则测试、旧开发包及相机图。[历史开发记录](../../docs/development/proto-013/2026-10-09-p0.md)

## 用户决定与实施建议

- **用户已决定**：使用本机现有 Unity，制作 PC 单机游戏，目标 Steam；主体是真实三维场景与斜视镜头，玩家在镜头前向前抛圈，呈现地摊套圈的空间感。后续程序、关卡、剧情、资产、测试修复、构建和发行材料由助手处理。
- **本机已核实并已用于构建**：Unity `2022.3.62f3c1`，revision `1623fc0bbb97`；编辑器为 `D:\Program files\2022.3.62f3c1\Editor\Unity.exe`，已有 Windows x64 Mono 模块。当前工程在 [game/RingTossWorkshop](game/RingTossWorkshop/README.md)，不自行升级引擎或假定 IL2CPP 工具链可用。
- 用户本轮要求针对设备采用自然交互，重新审视建模与玩法。当前 Windows 版采用指向、下拉蓄力、松手抛圈、抓取奖品、拖至篮子收购或放回原位改造，并提供键盘等价路径。移动端和手柄的实机验收需分别取证。
- 助手选定固定后上方透视镜头、地面两排三列、近处持圈手、暖灯棚与布摊。透视相机按窗口宽高比取景，奖品位置、圈口和机关几何取自三维规则。
- **历史保留**：[原需求](../../docs/design/first-batch/proto-013-ring-toss/requirements.md) 与 [原设计](../../docs/design/first-batch/proto-013-ring-toss/design.md) v0.1 保留原案及来源。旧二维占位、单排 XY 几何与固定正交 2.5D 建议已被用户的新方向替换；旧二维回归结果继续保留，不能代替三维验收。

## 产品合同与权威入口

- 完整游戏范围、剧情与界面在 [full-game 入口](../../docs/design/first-batch/proto-013-ring-toss/full-game/README.md)；玩法和阶段权限读 [02](../../docs/design/first-batch/proto-013-ring-toss/full-game/02-gameplay-systems.md)，十二摊固定候选与解锁替换读 [03](../../docs/design/first-batch/proto-013-ring-toss/full-game/03-content-and-levels.md)。完整方案仍含建议和未验证假设，P0 不等于十二摊成品。
- 经济、价格、来源资格与标量参数唯一入口是 [04 数值经济 v0.2](../../docs/design/first-batch/proto-013-ring-toss/full-game/04-economy-and-balance.md)。当前三维方向是 [场景合同 v0.6](../../docs/development/proto-013/3d-scene-direction.md)，三维几何和输入参数是 [Core 三维说明／Rules3D 0.6.0](game/RingTossWorkshop/Assets/RingToss/Core/README-3D.md)。04 的旧二维几何只作历史；不在界面、模型或本归档另维护碰撞和经济参数。
- 正式投掷必须稳定可复现。当前权威为纯 C# `Flight3D`，固定步 `1/120s`；左右角、仰角和速度分别量化。无隐藏命中概率、吸附或临投随机变化；奖品接受圆盘、侧柱、机关作用区与表现共用三维锚点。Unity 网格、Collider、动画和相机不得发奖或替换规则碰撞。
- 一摊固定六槽；命中后兑现或留场互斥。`wallet` 和 `stageReceipts` 分账，旧钱与旧物卖出不自动抵达本摊目标。0.7 进入场景时自动开摊，冻结目标与奖品布置。开摊后保留两次合法调整，成功的调整动作按规则计入预算。末圈先处理中奖与处分，再提供合法拆卸/补救窗口，最后结算。回放独立使用发射前快照，不改变正式圈、账、耐久或奖励；重复命令不重复消费事件。
- 跨摊与完整版接入时，沿 03/04 的固定候选、未解锁确定替换、0–2 件预装覆盖及获取价快照规则。按实际剩余新奖品生成并冻结目标，禁止卖空或重复处分刷收据。对应有限解锁/预装覆盖、黄金输入和内容准入严格采用 [13 内容验证合同 v0.6](../../docs/design/first-batch/proto-013-ring-toss/full-game/13-content-authoring-and-validation.md)，不能用六槽样本冒充全部可达。
- 保存、事务恢复与局外奖励资格按 [06 v0.3](../../docs/design/first-batch/proto-013-ring-toss/full-game/06-technical-save-and-accessibility.md)；Steam 接口与整体检查点按 [11](../../docs/design/first-batch/proto-013-ring-toss/full-game/11-steam-release-plan.md)。本地离线流程先完成，平台回调不拥有经济状态，不用 Cloud 字段合并代替完整有效存档恢复。

## 工程与资产要求

- 分层沿 [08 Unity 技术方案](../../docs/design/first-batch/proto-013-ring-toss/full-game/08-unity-pc-technical-plan.md)：Core 提供规则与有序事件，Application 持有正式单摊状态，Presentation 读取并提交命令。二维/三维共用一个经济层；UI、音效与回放不能再建账目或重复派奖。操作、运行入口和实际接口见工程 README 与 [Application 范围](game/RingTossWorkshop/Assets/RingToss/Application/README.md)。
- 实际 [manifest](game/RingTossWorkshop/Packages/manifest.json) 与 [包锁](game/RingTossWorkshop/Packages/packages-lock.json) 使用 Test Framework `1.1.33` 及 audio/imageconversion/imgui/jsonserialize/screencapture/physics 内置模块。当前为 Built-in 表现、Legacy Input、IMGUI 与中文字体；08 的 Input System、URP、TMP 是未来候选，尚未导入或验收，不当作现有依赖。
- 制作按 [09 资产规格](../../docs/design/first-batch/proto-013-ring-toss/full-game/09-art-and-asset-production.md)、[Unity 技能](../../.agents/skills/unity-pc-prototype/SKILL.md) 与 [资产技能](../../.agents/skills/ring-toss-asset-pipeline/SKILL.md)。保留 Blender 源、FBX、预览、稳定资产 ID、哈希与 `.meta`；校准米制单位、Y-up 导入、底心枢轴和真实功能面。远排不因透视缩小暗中放大接受区，棚/手/前排道具不得遮关键路径。
- 当前 P0 模型、短音和字体实际在 `Assets/RingToss/Resources/Models|Audio|Fonts/`；完整资产分类目录仍是 08/09 的实施计划，迁移时同步引用与来源，不把规划目录写成现状。占位资源可服务原型；一章纵切需代表最终品质的样件，发行内容不得带缺失必需资源、未清理许可或冒充成品的占位。
- 本机 Blender、Python 与音视频编码链已有准备探针和首组生产证据，能力范围见 [准备审计](../../sources/references/development-capability-audit-2026-10-09.md)。ImageGen 可用于后续二维内容；付费生图、image-to-3D、语音服务和平台权限仍逐项核实，不假定已具备。
- `highschool`、`world-of-claudecraft`、`live-avatar` 保持只读，版本与筛选理由见 [参考登记](../../sources/references/local-project-reference-register.md)。只借鉴适用方法；媒体逐项审许可。WoC 本轮十四项音频未取得独立商业转用依据，未复制；live-avatar 是 TTS 方法参考，未提供可归属的 BGM/音效，不搬入其服务或凭据。

## 当前已落实的范围

- 桥头摊有六件可区分的旧货。用指针或键盘选定投掷方向，以拉距或按住空格的时间控制力度；滚轮调仰角。影圈显示同一出手参数下无机关轨迹通过接受高度时的位置。风扇、反弹板继续由固定步规则处理。首个实际借力的正式命中返一只圈，回放不返圈。
- 开局八圈、目标回款 105 元、两次调整。指向机关可转向、开关，拖动可移动、交换或按半价回收。奖品拖进收购篮兑现或放回原位改造；余圈、钱包与本摊回款分别显示，收摊前可按条件补圈。
- 真实三维布摊、木柜、灯笼、街面、藤圈与近处手部围绕投掷布置。六件奖品为铁皮风车、招财猫、搪瓷壶、双铃闹钟、老台扇、收音机。新制四件奖品和收购篮有 Blender 源、FBX、重导入尺寸核对、预览图和 SHA256。沿用早期原创台扇、收音机及电子短音。[本版原创模型](../../sources/art/proto-013-ring-toss/market-20261121/README.md) · [早期模型](../../sources/art/proto-013-ring-toss/3d-p0/README.md) · [音频来源](../../sources/references/woc-audio-reuse-register.md) · [随包字体许可](game/RingTossWorkshop/Assets/StreamingAssets/ThirdPartyNotices/)
- Unity EditMode 为 56/56 通过。测试、Windows x64 Mono 非开发包的清单、截图及正常环境操作验收分开登记。工程的默认窗口为 1280×720。[本版测试报告](../../docs/development/proto-013/riverside-evidence/editmode.xml) · [Windows 构建清单](../../docs/development/proto-013/riverside-evidence/release.json) · [实测记录与条件](../../docs/development/proto-013/2026-11-21-riverside.md)

## 后续验收与发行范围

1. 代表设备的原生手柄与触屏输入、实际听感、跨比例布局和完整离线流程应分别保留设备、版本和结果，按 [本次实测记录](../../docs/development/proto-013/2026-11-21-riverside.md) 的未验清单接续。
2. **建立保存与一章纵切**：实现 06 的整体检查点、幂等提交、备份恢复与错误 UI；故障注入涵盖写入/校验/提交和进程中断，不损坏真实存档或唯一有效备份。再连首章四摊、跨摊携带、准备商店/修理、笔记解锁入口与冻结快照、完整章节文字和代表资产；交付按 13 关联的内容摘要、普通圈可达证据及纵切实际开放组合覆盖，并离线从新局走到章结算/失败恢复。
3. **补齐完整游戏与发行候选**：其余四机关、两特殊圈、十二摊标准/有限变体、练习/挑战、完整剧情/图鉴、正式资产、BGM/环境/混音、设置/重映射/手柄、保存迁移、低配性能与打包检查目前未实现或未验收。按 13 完成全部合法解锁/预装边界与内容 lint，按 11 完成真实 Windows 离线全局流程和商店材料。Steam SDK、AppID、客户端/Cloud/成就及商店提交没有接入或发布；实际身份、签署、付款和平台权限按真实外部条件记录，功能只有实测后才对外承诺。

投掷学习成本、兑现/留场取舍、两次调整的充分性、局长与音乐耐听性继续是体验假设。代码、账目核算、构建或一次画面检查只能提供各自范围的证据；需记录实际试玩观察后再修订权威版本。
