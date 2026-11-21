# 桥头套圈摊 · Windows 操作与构建

013《套圈改造摊》0.7.0，Windows x64 单机。将 `RingToss-Riverside-0.7-Win64.zip` 解压到一个文件夹，双击里面的 `RingTossWorkshop.exe`。Player 默认开 1280×720 窗口，进入后摊位已经摆好。构建清单、测试和试玩记录见 [本版开发记录](../../../../docs/development/proto-013/2026-11-21-riverside.md)。

## 试投第一圈

1. 摊布上有六件奖品。将鼠标指向奖品上方的金色圈口，按住左键往下拉。绿色影圈会顺着出手方向移动，预告普通空场投掷在圈口高度的落点。
2. 等影圈移到奖品上再松手。拉得越远，出手越快。滚轮改变抛角；拉圈时按右键或 Esc 可取消。整摊八只圈，目标回款 105 元。
3. 套中后，抓住奖品，拖进左边写着“收购”的篮子，按价签兑现。轻点奖品，或拖起后放回原位，会把它改成风扇或反弹板。该摊首次用这些机关借力套中，返一只圈。
4. 将指针放在机关上，滚轮转向，右键开关。拖到空位可移动，拖到另一台机关可交换，拖到收购篮可拆卸回收半价。本摊有两次调整机会。要朝机关所在方向投圈，按住左 Shift 再拿圈。
5. 点收购篮或右上角“账本”可暂停、看手记、调速、回看前一投或请求结账。符合补救条件时可花 18 元买两圈。结算页可重新摆摊或退出。

键盘可独立投掷。按 **1–6** 朝某一槽瞄准，用方向键微调落点，按住空格蓄力，松开出手。**C** 兑现，**R** 改造。选定机关后 **T** 正向转一档、**Shift+T** 反向、**G** 开关、**X** 回收、**左 Shift+1–6** 移到另一槽。**V** 回看上一投，**B** 补圈，**Enter** 请求并确认结账，**Esc/P** 暂停或退出当前操作，**F1** 打开手记。

移动平台代码中，同一指按住往下拉，在抬指前横滑每达屏宽的 6% 调整 5° 抛角，范围 20°–75°。第二指或系统取消会撤销当前动作。点中奖品可改造，拖入篮子可兑现。轻点机关向前转一档，反弹板转到末档后回到起点；原地按住至少 0.55 秒再抬指可切换开关，拖放可移位或回收。移动端尚未出包或在设备实测。手柄目前为设备方案。此次交付和验证针对 Windows 键鼠。[本次设备记录](../../../../docs/development/proto-013/2026-11-21-riverside.md)

## 从源码运行

使用已核实的 Unity **2022.3.62f3c1**，本机编辑器为 `D:\Program files\2022.3.62f3c1\Editor\Unity.exe`。在仓库根目录分别运行所需模式。每次执行会在 `.local/unity/` 下写入独立日志。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\run-unity-prototype.ps1 -Mode Prepare
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\run-unity-prototype.ps1 -Mode Test
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\run-unity-prototype.ps1 -Mode Build
```

- **Prepare** 设置产品版本、工程入口场景 `Assets/RingToss/Scenes/Bootstrap.unity`、可调整尺寸的窗口及 Windows Mono 后端。也可在指定编辑器中打开工程，执行 `Ring Toss > Prepare Prototype` 后打开 Bootstrap 并进入 Play。
- **Test** 以 EditMode 运行规则测试，验证退出码、测试总数和 `tests.xml` 结果。
- **Build** 在启用图形的 batchmode 下制作非开发构建。产物位于工程的 `Builds/Riverside-0.7-Win64/`，入口为 `RingTossWorkshop.exe`，同目录有 `build-summary.json`。

Windows 包内 **F5** 保存当前画面到 `Application.persistentDataPath/Screenshots/`。启动时可用 `-ringEvidence <绝对目录>` 指定截图目标。诊断参数 `-ringCaptureOnce` 仅渲染场景相机到 PNG 后退出，画面不含 IMGUI；正常操作、窗口截图和声音需要分别验证。

## 工程与素材

纯 C# `Core/Flight3D` 按 1/120 秒固定步计算飞行、圈口、机关和接触事件。Application 持有本摊圈数、账目与奖品状态。鼠标拖动、影圈、模型和回放只呈现或提交这些规则允许的操作。[三维规则](Assets/RingToss/Core/README-3D.md) · [单摊事务](Assets/RingToss/Application/README.md)

风车、猫、壶、闹钟和收购篮为本版原创 Blender 模型，台扇与收音机沿用早期原创源文件。七个原创短音和 Noto 中文字体随包。工程仍以桥头单摊为范围，完整十二摊、跨摊存档及 Steam 接入归后续阶段。[新模型、预览及哈希](../../../../sources/art/proto-013-ring-toss/market-20261121/README.md) · [旧模型](../../../../sources/art/proto-013-ring-toss/3d-p0/README.md) · [音频来源](../../../../sources/references/woc-audio-reuse-register.md) · [字体许可](Assets/StreamingAssets/ThirdPartyNotices/)

2026-10-09 P0 的三项参数滑条、侧栏处分和开发构建已归档。[历史开发记录及旧构建清单](../../../../docs/development/proto-013/2026-10-09-p0.md)
