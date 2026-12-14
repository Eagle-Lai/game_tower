# 松风别苑 · 方案 C

[同机位对照](Review.html) · [庭院全景](Garden-C.png) · [转角阵形](Corner-C.png) · [六件近景](Close-C.png) · [怪物侧面](Side-C.png)

在 Unity 编辑模式下选择 **Tools → 塔防 → 3D → 松风别苑 · 方案 C 对照**。窗口调用第一关地图和 BattleStage.DrawPreviewDeck，在临时场景中摆放单位。庭院全景、转角阵形均按塔 1 格基准、怪物 0.77 倍缩放，俯角 45°。六件近景与侧视放大怪物，补充足下接触影。样板仅在编辑器使用，正式战斗仍取现有模型。截图是静态布景，队列仅供比较外观。

| 样板 | 对应资源 | 三角面 | 部件 |
|---|---|---:|---:|
| 灰狼 | Enemy_Wolf | 3210 | 5 |
| 披甲野猪 | Enemy_Boar | 4012 | 5 |
| 铜甲机关虫 | Enemy_Scarab | 2298 | 4 |
| 朱漆机塔 | Tower_Normal1 | 3372 | 2 |
| 青瓦炉塔 | Tower_Power1 | 4226 | 2 |
| 玉衡塔 | Tower_Retard1 | 3144 | 2 |

## 制作

[建模脚本](study.py) 使用项目自有的 [Maya 导出流程](../Refine/build.py)、原有网格工具和分件命名，独立生成几何、顶点色、可编辑母版和二进制 FBX。没有引入外部模型。两个交互 Maya 窗口均未修改。[源件清单](Source/manifest.json) 记录脚本与各件导出清单的校验值。Source 下的 v002 是共用导出器的子目录，仅在本样板内使用。打开各件的 B3D_*.ma 查看上色母版。

在工程根目录执行以下命令，输出目录需为新路径。

```powershell
& 'C:/Program Files/Autodesk/Maya2025/bin/mayapy.exe' -B ArtSource/Battle3D/CourtyardStudy/study.py Temp/CourtyardStudyRebuild
```

[Unity 编辑器目录](../../../Assets/Editor/CourtyardStudy/) 包含独立 FBX、材质着色器和对照窗口。着色器根据顶点色、局部坐标与表面方向表现毛流、铜锈和石材纹理，当前面向外观评审。

## 2026-12-14 检查

- Maya 2025 母版重新打开，6 件通过网格拓扑、UV、颜色范围与面数检查。Unity 6 件 FBX 的 SHA-256 均与母版目录导出件相同。
- Unity 2022.3.62f2 实际调用窗口渲染逻辑，生成四个视角的八张图。前后预览场景计数相同，Main 未标脏。EditMode 91/91 通过，任务 4fd9d4c1-ae73-4836-938f-e8f0f65908e5。
- 本轮未批量替换 116 件战斗单位，未验证新模型的行走、受击、拥挤波次和真机性能。
