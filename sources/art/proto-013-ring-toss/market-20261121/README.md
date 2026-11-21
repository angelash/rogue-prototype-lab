# 桥头套圈摊 · 夜市旧货

2026-11-21 在本机 Blender 5.3.0 建模。四件奖品及收购篮均由本仓脚本从几何体、折面、车削轮廓与零件组合原创制作。未采用外部网格、贴图或商标。分件制作源为同名 `.blend`，静态网格合并导出为同名 `.fbx`。尺寸、三角面、材质名和三份文件的 SHA-256 见[资产清单](assets.json)。

初态前排从左至右为铁皮风车、招财猫、搪瓷壶，后排为双铃闹钟、老台扇、收音机。后两件沿用[首组制作源](../3d-p0/README.md)。风车的折纸叶片、猫抬起的前爪和铜钱、壶嘴与提梁、闹钟的双铃与表针在缩小时提供不同轮廓。开口收购篮放在摊布左侧，边缘的青漆、绑带和正面木牌标出松手交货的位置。[五件 FBX 回读渲染](market-props.png)

单位为米，Blender 正面朝 -Y、Z 朝上，FBX 指定 -Z 前向、Y 朝上。原点位于底面包围盒中心。每份导出由 Blender 回读，逐顶点计算的包围盒与制作源各端误差小于 1 毫米；每个导出只含一个合并网格。脚本逐个核对 Unity 运行副本和源 FBX 的 SHA-256。预览图使用回读网格渲染，已核对上述五件轮廓和正面颜色。实际游戏中的色调、占屏、箭头和可拾取区域须以本轮 Player 验收为准。

使用 [Blender 制作脚本](../../../../scripts/build-ring-market-props.py) 可重新生成源、FBX、资源副本与预览。单独制作预览可在命令末尾附加 `-- --sheet`。该脚本沿用本仓首组基础建模函数。

```powershell
& 'D:\SteamLibrary\steamapps\common\Blender\blender.exe' --background --factory-startup --python-exit-code 1 --python scripts/build-ring-market-props.py
```

[场景](../../../../prototypes/proto-013-ring-toss/game/RingTossWorkshop/Assets/RingToss/Presentation/StallSceneView.cs)以稳定物件 ID 绑定奖品外观。留场后，原位置变为可调角的台扇或弹板，弹面、风向、套取高度与接受圈使用 Core 的几何。拖动时展示独立的跟手模型，放手后由单摊事务改变归属。[摊位装饰](../../../../prototypes/proto-013-ring-toss/game/RingTossWorkshop/Assets/RingToss/Presentation/MarketDecor.cs)还包括原创织毯与石板纹理、流苏、绳界、柜台、棚架、风灯、备用藤圈与持圈手。
