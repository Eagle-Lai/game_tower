# 松风别苑 · 战斗单位精修

[实战与模型对照](Comparison.html) · [全部预览](../Gallery.html) · [Unity 测量](unity.tsv) · [拓扑检查](topology.json) · [验证摘要](checks.json)

三类塔分别采用朱漆瑞兽、火莲、冰莲造型。九个等级模型保留 Base 和 YawPivot。107 个敌人沿用原有分件动画，在共同造型参数上重做曲面、五官、毛色、背甲和饰件。原有 116 个 FBX 及对应 Prefab 的 GUID、资源包和分件名称保持一致。按新高度调整了九座塔和六个怪物的挂点。

战斗单位的 paint 顶点色 RGB 是带局部遮蔽的底色，A 用于区分哑光、漆面、金属和发亮部位。旧版无顶点色网格仍取色板。放置透明度、减速与受击由独立的材质属性控制。精修版使用原共享材质，每个部件一个材质槽。

## 复现和验证

在工程根目录用新的输出文件夹重新生成母版。脚本使用独立 Maya 2025 会话，遇到已有单件输出目录会停止。打开各件的 B3D_*.ma 查看顶点色，Geometry.ma 只包含着色前的几何。

```powershell
& 'C:/Program Files/Autodesk/Maya2025/bin/mayapy.exe' -B ArtSource/Battle3D/Refine/build.py Towers Temp/UnitReview
& 'C:/Program Files/Autodesk/Maya2025/bin/mayapy.exe' -B ArtSource/Battle3D/Refine/build.py Enemies Temp/UnitReview
python -B ArtSource/Battle3D/verify_art.py
python -B ArtSource/Battle3D/verify_topology.py
```

[Review.cs.txt](Review.cs.txt) 是 Unity MCP 预览脚本模板。将 SUBJECTS 换成逗号分隔的逻辑键，PHASE 换成输出文件名或 gallery。批量重拍前应给预览和测量文件设置新路径。图鉴左图 45°，右图 24°，单件使用 4 倍抗锯齿。实战截图为隔离回放原始画面。

第一关两次回放使用同一份 99 次操作，3 倍速各完成 25 波。[比较报告](../../../.battle3d-progress/refined-compare.json)记录 163,058 项对比，最大误差为 0。编辑器测试 91 项通过。宝箱和两款独眼怪在回放后进一步精修，四件均不在第一关，已重新导入、渲染并复测。其余关卡未逐关实战，密集队列仍可能遮挡。所有 116 个单位三角面合计从 84,846 增至 262,272，Unity 源 FBX 从 6,670,816 增至 14,123,024 字节。安装包增量和手机帧率没有实测。

## 来源核对

2026-12-14。复查原有 [资源调查](../Discovery.md)、本地网关 catalog、maya-geometry 和 Maya 2025 API 20250000 两个会话，只读查询 get_session_info。保留现有窗口。检索 [DCC-MCP marketplace](https://github.com/dcc-mcp/marketplace/blob/main/marketplace.json) 的 Maya、Quaternius 及 Kenney 供给，查询 DCC MCP marketplace maya stylized animal models quaternius animal pack 和 site:apps.autodesk.com maya 2025 stylized animal tower model FBX。没有找到可直接保留本项目 116 个单位逐件分组、动画枢轴和图鉴外观的资源或插件。外部包的单件授权、分发权和接口兼容性未确认，没有下载、安装或引入。沿用项目原创建模参数和本机已有 Maya 2025 原生 FBX 导出，限工程内使用。
