# 051 可在污砖上按住刷洗或吸料

2026-11-21 · Windows 键鼠交互 v0.3.0。

旧版点击污物只会选格，还要将鼠标移到侧栏选择吸取或擦洗。

指针指向污物即可看到名称、余量和刷头覆盖。按住左键在身边的碎屑上吸料、在水渍或顽渍上擦洗，松开便停；每次清洁仍走独立有成本的规则事务。按住移动到另一块相邻污砖可继续清洁。右键喷剂。点相邻净地砖走一步，Shift 点相邻污砖也可走上去；回到左前补给点点脚下出售桶里的材料。

WASD 走动，方向键选格；空格吸、F 擦、G 喷剂。1/2 换刷头，T 开关滤芯，V 制剂。在补给点 E 出售、X/Z 丢对应材料、Q 补耐久。Tab 换布局或桶容量，H 看记录。

手柄和触摸的独立方案如下，当前实现与构建目标为 Windows 键鼠。手柄用左摇杆单格行走，右摇杆瞄准身旁砖块，右扳机按住清洁、左扳机喷剂，靠近补给柜时以 A 出售。触摸点相邻砖移动，按住污物刷洗并滑动换砖，喷剂采用单独工具位后点污物；手指离开房间或系统中断时结束笔画。

暂停、规则、配置和退出继续使用菜单。本轮使用原有 Session 处理动作、成本和自动安全点；原存档格式与产品路径沿用。验收命令可传 `-directPractice`，将写入独立测试槽。

## Windows 验证

Unity 2022.3.62f3c1 的 EditMode 测试 30/30 通过。Windows x64 Mono 非开发包用 StrictMode 构建，0 错误、0 警告。压缩后逐项解包复核全部 131 个文件。

- [Windows 完整压缩包](../../../prototypes/proto-051-recycling-cleaners/game/RecyclingCleaners/Builds/RecyclingCleaners-DirectPlay-0.3-Win64.zip)，解压后运行 `RecyclingCleaners.exe`。
- [包内文件与工程源码摘要](evidence-direct-play/build-manifest.json) · [Unity 测试明细](evidence-direct-play/test-results.xml)。

Play Mode 启动正常游戏场景，将测试指针样本送入生产输入处理器。屏幕指针取开局相邻碎屑格。失焦时按下不耗行动，在该砖按下后污物减少、普通料入桶并消耗行动，松手停止持续清洁。另测相邻地砖接缝与房间外落点。

独立出包后另以后台 D3D11 启动并渲染 1600×900 的场景摄像机画面。[镜头图](evidence-direct-play/scene.png) · [启动记录](evidence-direct-play/offscreen-player.log.txt)。本项记录场景、控制器与规则贯通；OS 物理鼠标、手柄、触屏和扬声器听感需另验。
