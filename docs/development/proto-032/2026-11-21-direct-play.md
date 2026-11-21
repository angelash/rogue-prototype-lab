# 032 由厨房台面直接处理食材和工位

2026-11-21 · Windows 键鼠交互 v0.3.0。

旧版鼠标点工位只会改编号，搬站、投料、盘标记和洗盘还要折返左栏。

准备时按住内圈的加工工具，拖到目标工位或对应轨道槽再松手。工具随鼠标抬起，空槽接收，取消、落回源位、放到桌外都不扣资金。点左边的净盘投一份米料，点水槽或脏盘洗一盘。点外圈上的盘切换交付和保留，右键切换基础出售。

Enter 开轮或续轮，空格走一格，P 连续输送或暂停。1–6 选槽，U 拿起或放下，I 投料、C 洗盘、F 交付标记、B 基础出售。F1–F4 采购对应工具，Delete 转卖，退格弃单。Tab 可换订单，H 复盘，R 重开。

手柄和触摸的独立方案如下，当前实现与构建目标为 Windows 键鼠。手柄以左右肩键沿六个实体工位移动焦点，扳机握住或放下工具，右摇杆切到轨道盘，A 拿盘或处理当前厨具。触摸以长按抓工具、拖到台面槽、松手放置，单点净盘或水槽，长按餐盘切换基础出售标记。

暂停、规则、配置和退出继续使用菜单。本轮使用原有 Session 处理动作、成本和自动安全点；原存档格式与产品路径沿用。验收命令可传 `-directPractice`，将写入独立测试槽。

## Windows 验证

Unity 2022.3.62f3c1 的 EditMode 测试 31/31 通过。Windows x64 Mono 非开发包用 StrictMode 构建，0 错误、0 警告。压缩后逐项解包复核全部 131 个文件。

- [Windows 完整压缩包](../../../prototypes/proto-032-sushi-workshop/game/SushiWorkshop/Builds/SushiWorkshop-DirectPlay-0.3-Win64.zip)，解压后运行 `SushiWorkshop.exe`。
- [包内文件与工程源码摘要](evidence-direct-play/build-manifest.json) · [Unity 测试明细](evidence-direct-play/test-results.xml)。

Play Mode 启动正常游戏场景，将测试指针样本送入生产输入处理器。摄像机将 5 号工具和 1 号工位投影至屏幕。按下、拖到目标和桌外松手后，游戏恢复原模型，资金与布局保持原值。再次拖入 1 号位，验证工具搬迁和资金扣除。

独立出包后另以后台 D3D11 启动并渲染 1600×900 的场景摄像机画面。[镜头图](evidence-direct-play/scene.png) · [启动记录](evidence-direct-play/offscreen-player.log.txt)。本项记录场景、控制器与规则贯通；OS 物理鼠标、手柄、触屏和扬声器听感需另验。

另从正常 Windows 窗口以回车开轮，再用鼠标点场中的净盘堆，净盘由 6 减至 5，资金从 18 元扣至 15 元，一份米饭出现在传送带上。窗口使用独立练习档。[窗口操作记录](evidence-direct-play/native-input.txt)
