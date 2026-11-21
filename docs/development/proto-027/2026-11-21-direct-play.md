# 027 可在孵化盘上画出分身路线

2026-11-21 · Windows 键鼠交互 v0.3.0。

旧版鼠标只选切点和分身编号。断尾只能从面板或快捷键套用预设任务，路线和确认框遮挡棋盘。

点蛇头正交相邻的地格即可移动；鼠标遇到危险格先给出原因。到货物格点蛇头采货，到交货点点蛇头卸货，空地上点蛇头等待。按住可切的尾节，沿相邻格画巡线路线，松手后检查尾段损益。再点路线起点或回车才真正分离。Shift 拖画经过采货、交付点并回到起点的往返路线。右键点分身查看回收，再点分身确认；右键点地面模块尝试收入库存。

WASD / 方向键移动，空格等待，E 采、Enter 交。Z/X 选切点，C/V 预览预设任务，回车确认，Esc 取消。1/2 选分身，Q 预告回收，G/B 拾放库存模块。Tab 查看开局配置，H 复盘。

手柄和触摸的独立方案如下，当前实现与构建目标为 Windows 键鼠。手柄以方向键走一步，A 在蛇头所在格采货或交付；选中尾节后按住扳机，用方向键逐节布线，松手预览后 A 确认、B 取消。触摸点相邻格移动、点蛇头与所在格交互，按住尾节后连续拖过格心画路线，抬起后点切点确认，点空处取消。

暂停、规则、配置和退出继续使用菜单。本轮使用原有 Session 处理动作、成本和自动安全点；原存档格式与产品路径沿用。验收命令可传 `-directPractice`，将写入独立测试槽。

## Windows 验证

Unity 2022.3.62f3c1 的 EditMode 测试 34/34 通过。Windows x64 Mono 非开发包用 StrictMode 构建，0 错误、0 警告。压缩后逐项解包复核全部 131 个文件。

- [Windows 完整压缩包](../../../prototypes/proto-027-snake-hatchery/game/SnakeHatchery/Builds/SnakeHatchery-DirectPlay-0.3-Win64.zip)，解压后运行 `SnakeHatchery.exe`。
- [包内文件与工程源码摘要](evidence-direct-play/build-manifest.json) · [Unity 测试明细](evidence-direct-play/test-results.xml)。

Play Mode 启动正常游戏场景，将测试指针样本送入生产输入处理器。按住尾节划到邻格，失焦时撤回。重画松手后验证分身仍未生成，点旁格不会确认，点路线起点才生成带有两格路线的分身，并核对主蛇长度与行动成本。另测孵化盘接缝与盘外落点。

独立出包后另以后台 D3D11 启动并渲染 1600×900 的场景摄像机画面。[镜头图](evidence-direct-play/scene.png) · [启动记录](evidence-direct-play/offscreen-player.log.txt)。本项记录场景、控制器与规则贯通；OS 物理鼠标、手柄、触屏和扬声器听感需另验。
