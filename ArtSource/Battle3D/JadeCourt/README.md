# 松风别苑 · 防御塔与百兽 v003

[松风别苑 UI 与桌面图标](../../UI/Songfeng/Review.html) · [九塔、近景与实战对照](Review.html) · [完整图鉴](../Gallery.html) · [Unity 测量](unity.tsv) · [网格审查](topology.json)

沿用方案 C 的庭院、自然兽、披甲兽与机关兽方向。朱雀、丹炉、玉衡是这次的美术主题名，游戏继续使用原有塔名和数值。用朱漆、青瓦、鎏金边和青玉呼应地图门楼与檐角，三条升级线分别靠展开的羽翼、炉火与重檐、增加的星环来识别。不同敌种按身体结构建模，同族变体共享基础网格设计，并按设定改变毛色、体形或装饰。战场采用原有的分件动画，四足和甲虫类减小摆腿幅度。毛色、材质和局部遮蔽保存在 Maya 的 paint 顶点色中。

## 制作和复查

- 在工程根目录用 Maya 2025 的 mayapy 执行 `mayapy -B ArtSource/Battle3D/JadeCourt/build_units.py Towers <新输出目录> check` 做几何预检。去掉 check 导出。Enemies 同理。每个组需要空的输出位置，脚本只在独立 maya.standalone 会话工作。依赖同级 CourtyardStudy、Refine 和 mesh_library.py。母版、几何、FBX 及记录位于各模型的 v003 目录。
- [资源索引](../AssetIndex.csv) 记录运行时 FBX 和 Prefab 路径。替换 FBX 时保留 .meta。SyncPivots.cs.txt 为 Unity 编辑器求值脚本，先核对预制体中的每个网格，再逐件同步源模型局部变换和挂点。默认只检查。修改前核对最新文件并备份，确需写入才设置 writeChanges。BattleModelBuilder 的单件重建也使用相同挂点参数。
- Review.cs.txt 的 PHASE 填 gallery，SUBJECTS 填上一版 unity.tsv 中按行去掉 B3D_ 前缀的逗号分隔键。输出前需选用新的版本目录以免覆盖预览。RenderIcons.cs.txt 记录早期建造栏图标导出方法。
- 现在用 `Tools → 塔防 → 3D → 同步图鉴与建造图标` 从最新 Prefab 渲染 107 张怪物头像、9 张分级塔像、3 张建塔轮盘图和 3 张 96 × 96 建造栏图。接着执行 `Tools → 塔防 → 松风别苑 → 同步全部界面`。升级、出售和图鉴使用对应塔型与等级的图像，怪物图鉴与战前简报按资源名共用头像。
- 在工程根目录运行 `python -B ArtSource/Battle3D/verify_art.py` 和 `python -B ArtSource/Battle3D/verify_topology.py`。118 件资产共 555 个网格部件，含校准块和普通地块。九座塔的三角面总数从 26,778 增至 37,356，107 个敌人从 235,494 增至 246,168。单件最高为三级范围塔的 6,900 面。这些是全库统计，实际每帧开销随布阵和同屏数量变化。
- 庭院对照图为编辑器预览场景。Wave 系列来自第一关的 Unity Play Mode。第 23 波的密集队列中可见相邻敌人互相遮挡，飞行单位经过时会盖住部分塔顶。未更改寻路、出生间距或射程。设备性能仍需实测。界面和资源包以[本轮同步记录](../../UI/Songfeng/README.md)为准。

[模型阶段回放与测试结果](checks.json) · Unity EditMode 91/91 · L01 3D / 2D ×3 · 25 waves · 99 operations · 163,058 checks · max error 0.
