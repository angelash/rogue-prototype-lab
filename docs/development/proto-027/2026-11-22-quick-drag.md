# 027 贪吃蛇孵化场 · 快速拖动修正

2026-11-22 · Windows 键鼠 0.3.1。

旧版偶尔会将尾节上的按下误判成点击蛇头邻格，产生一次意外移动。现在使用每条窗口事件自带的位置，在界面缩放前换算到摄像机坐标；快速划到上格也会先显示路线预览，再点起点才生成分身。四向移动结果和左下操作说明均加上浅色衬底。

[完整操作、设备方案和 0.3.0 验证记录](2026-11-21-direct-play.md)。

## Windows 验证

Unity 2022.3.62f3c1 的 EditMode 测试 35/35 通过。Windows x64 Mono 非开发包用 StrictMode 构建，0 错误、0 警告。压缩后逐项解包复核全部 131 个文件。

- [Windows 完整压缩包](../../../prototypes/proto-027-snake-hatchery/game/SnakeHatchery/Builds/SnakeHatchery-DirectPlay-0.3.1-Win64.zip)，解压后运行 `SnakeHatchery.exe`。
- [包内文件与工程源码摘要](evidence-direct-play-0.3.1/build-manifest.json) · [Unity 测试明细](evidence-direct-play-0.3.1/test-results.xml)。

Play Mode 启动正常游戏场景，将测试指针样本送入生产输入处理器。尾节按下与相邻格抬起事件在同一帧送入正常 GUI 分发器，未插入移动事件。主蛇和行动均保持原值，松手显示分身预览，再点起点放出分身。另测失焦、孵化盘接缝与盘外落点。

独立出包后另以后台 D3D11 启动并渲染 1600×900 的场景摄像机画面。[镜头图](evidence-direct-play-0.3.1/scene.png) · [启动记录](evidence-direct-play-0.3.1/offscreen-player.log.txt)。本项记录场景、控制器与规则贯通；手柄、触屏和扬声器听感仍待实测。

正常 Windows 窗口从尾节快速上划一格，松手出现断尾预览，主蛇仍在原位。点击起点后主蛇从 3 节变为 2 节，生成 1 条分身，剩余行动 79。上方方向提示与左下操作说明已在浅色底上目检。[窗口规则事件](evidence-direct-play-0.3.1/native-input.txt)
