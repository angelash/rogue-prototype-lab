# 013 套圈改造摊

**桥头套圈摊 0.7.0** 是一个 Windows 三维单摊。八只藤圈，六件各有价签的旧货，回款目标 105 元。指向奖品圈口，按住鼠标往下拉，松手抛圈。套中后把奖品拖进收购篮可兑现，留在摊布上则改成风扇或反弹板。每摊首次借风或反弹套中会返一圈。

下载并解压 [Windows x64 游戏包](Builds/RingToss-Riverside-0.7-Win64.zip)，运行其中的 `RingTossWorkshop.exe`。操作、源码构建、验证证据与包清单分别见以下入口。

- [操作说明、键盘映射与构建命令](game/RingTossWorkshop/README.md)
- [0.7 版本开发记录与交付证据](../../docs/development/proto-013/2026-11-21-riverside.md)
- [构建及包摘要](../../docs/development/proto-013/riverside-evidence/release.json)
- [项目开发要求、已完成范围与后续验收](DEVELOPMENT.md)
- [本版五件原创模型与 Blender 源文件](../../sources/art/proto-013-ring-toss/market-20261121/README.md)

## 设计与历史

用户指定基线为 Unity、本机编辑器、PC 单机和 Steam 目标，视角采用真实三维斜视，玩家从镜头前向地摊抛圈。本版保持两排三列、固定步投掷和独立回款账，新增实物直接操作、六种奖品外观和借力返圈。设计中的十二摊、其他圈与机关、跨摊保存和平台接入仍属后续阶段。

- [原始需求](../../docs/design/first-batch/proto-013-ring-toss/requirements.md) · [原始设计](../../docs/design/first-batch/proto-013-ring-toss/design.md) · [完整方案](../../docs/design/first-batch/proto-013-ring-toss/full-game/README.md)
- [三维场景方向](../../docs/development/proto-013/3d-scene-direction.md) · [2026-10-09 历史 P0](../../docs/development/proto-013/2026-10-09-p0.md)
- [Unity 技术方案](../../docs/design/first-batch/proto-013-ring-toss/full-game/08-unity-pc-technical-plan.md) · [资产制作](../../docs/design/first-batch/proto-013-ring-toss/full-game/09-art-and-asset-production.md) · [开发流程](../../docs/design/first-batch/proto-013-ring-toss/full-game/10-development-workflow-and-skills.md)
- [缺口与开发顺序](../../docs/design/first-batch/proto-013-ring-toss/full-game/12-development-readiness-and-gaps.md) · [内容验收](../../docs/design/first-batch/proto-013-ring-toss/full-game/13-content-authoring-and-validation.md)
- [首批项目](../../docs/design/first-batch/README.md) · [原始来源与筛选登记](../../sources/chatgpt/first-batch-selection.md)
