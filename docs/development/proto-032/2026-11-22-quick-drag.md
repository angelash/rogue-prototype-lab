# 032 回转寿司工坊 · 快速拖动修正

2026-11-22 · Windows 键鼠 0.3.1。

快速搬动工具时，按下和抬起可能落在同一个渲染帧。本版使用有序的窗口鼠标事件定位起点和落点；即使两端之间没有移动事件，也可从 5 号工具直接拖到 1 号工位。桌外放手、失焦维持取消。

在 1280×720 的客户区，切分器下沿 (854, 340) 同时落在 5 号和前排空位 6 号的拾取盒内。现在两工位的盒子重叠时，以指针更接近的投影中心选工位。回归覆盖 5 / 6 号和 3 / 2 号两组前后排，并验证前景轨道仍可选盘。

[完整操作、设备方案和 0.3.0 验证记录](2026-11-21-direct-play.md)。

## Windows 验证

Unity 2022.3.62f3c1 的 EditMode 测试 33/33 通过。Windows x64 Mono 非开发包用 StrictMode 构建，0 错误、0 警告。压缩后逐项解包复核全部 131 个文件。

- [Windows 完整压缩包](../../../prototypes/proto-032-sushi-workshop/game/SushiWorkshop/Builds/SushiWorkshop-DirectPlay-0.3.1-Win64.zip)，解压后运行 `SushiWorkshop.exe`。
- [包内文件与工程源码摘要](evidence-direct-play-0.3.1/build-manifest.json) · [Unity 测试明细](evidence-direct-play-0.3.1/test-results.xml)。

Play Mode 启动正常游戏场景，将测试指针样本送入生产输入处理器。将 5 号工具按下事件和 1 号位抬起事件直接送入生产 GUI 分发器，中间不经过任何渲染帧或移动采样。工具正确搬入 1 号位，只扣一次搬位费。另有拖到桌外复位测试。

独立出包后另以后台 D3D11 启动并渲染 1600×900 的场景摄像机画面。[镜头图](evidence-direct-play-0.3.1/scene.png) · [启动记录](evidence-direct-play-0.3.1/offscreen-player.log.txt)。本项记录场景、控制器与规则贯通；手柄、触屏和扬声器听感仍待实测。

在正常 Windows 客户区，将鼠标从原先被空位误抢的刀具下沿 (854, 340) 快速拖至一号工位 (771, 386)。五号实际腾空，一号换为切分器，资金由 18 减到 16，传送带仍停在准备阶段。[窗口画面](evidence-direct-play-0.3.1/tool-drop.png) · [规则事件](evidence-direct-play-0.3.1/native-input.txt)
