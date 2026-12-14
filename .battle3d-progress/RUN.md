# 自由人塔防 · 俯视 3D 运行卡

[当前松风别苑界面、图鉴与图标](../ArtSource/UI/Songfeng/Review.html)　[重建与检查](../ArtSource/UI/Songfeng/README.md)

适用本工程 Unity 2022.3.62f2、Android 构建目标、Built-in。先确保脚本编译完成，保存自己的场景改动。**首次试玩建议使用下面的独立测试档。**

## 从 Boot 进入首关

1. 在编辑器停止播放后选择 **`Tools → 塔防 → 3D → Play Boot with isolated save`**。每次自动创建空白测试档，从 Boot 进入 Main。等待主菜单出现，选择开始游戏 → 第 1 关 → 查看战前简报 → 开始挑战。
2. 新档有 100 金、10 点生命。把普通塔拖到中央横路，观察金色改道箭头，松手建造。再在路旁建范围塔，余 24 金。减速塔需 30 金。点开始出怪，可以暂停、改倍速、点塔升级或出售。菜单确认退出后可再选关。
3. 战场采用正交相机，默认向下俯视 45°。在 Main 场景选中 Camera，在 Camera Controller 上调节“战场俯角 (°)”，范围为 35° 至 80°。运行时可以即时试角度。要保留改动，请在编辑模式调整并保存场景。原有平移和缩放仍可用，塔与敌人沿用 XY 逻辑。参见[松风别苑与关卡预览](../ArtSource/Battle3D/Garden/README.md)。
4. 停止 Play 退出测试，自动恢复原播放入口并清除本次隔离上下文。测试数据独立保留。若要正常使用当前玩家档，直接打开 `Assets/Scenes/Boot.unity` 点击 Play。

新存档在简体或繁体中文设备上跟随系统，其他设备默认为英文，已选语言优先。主菜单沿用工程原有功能，续玩经选关进入。可从 `Tools → 塔防 → 松风别苑 → 记录隔离启动画面` 启动，四个阶段的画面写入 `Library/SongfengBoot`。

## 隔离进度与切回原版

- 自动回放用 `Tools / 塔防 / 数值验证 / 运行隔离回放`。确认工作台选择正式 D04、L01，未选择草稿候选。工具临时从 Main 播放，存至 `Application.persistentDataPath/BalanceTests/<测试 ID>`。等待结束或选同菜单的“停止隔离回放”，回到编辑模式。检查 `SaveManager.IsTestStorage`，测试中应为 true，退出后为 false。不要删除或替换正式数据库。
- 若独立试玩菜单不可用，检查是否正在编译、构建、播放，场景是否有未保存改动，以及是否已有其他隔离测试。该入口会保留已有测试上下文。
- 回主菜单，在 Play 模式切换 `Tools / 塔防 / 3D / Next level in 3D`。取消勾选后再进入关卡走原 2D，勾选后再进恢复 3D。该选项只控制下一次进关，没有改存档格式、波次历史或配置。可在同一隔离档继续、重试本波与上一波。
- 开发播放器在进关时只读检查 `Application.persistentDataPath/battle-2d.flag`。在测试包目录放置这个空文件，完整退出关卡再进即走 2D。移走这个标记后再进恢复 3D。仅在非编辑器且 `Debug.isDebugBuild` 为真时生效，正式构建忽略。真机未测。

## 重跑首关对照

复制 [r3-matrix.json](r3-matrix.json) 到新文件，`output` 改为一个新的空目录，各 `operationsPath` 指向本工程 [L01-p31.json](L01-p31.json) 的绝对路径。确保编辑器空闲、场景已保存且无其他测试存档上下文。使用 Unity MCP 调用 `FTProject.EditorTools.BalancePlayModeVerifier.StartBatch(新请求文件的绝对路径)`。从输出目录的 `status.json` 查看进度，结束后检查 `unity-results.json`。这个请求跑六局，普通工作台回放不会自动使用这 99 步。

## 修改一件模型

按 [模型图鉴](../ArtSource/Battle3D/Gallery.html) 找到母版和导出记录。先读最新源文件、FBX、Prefab 及 .meta。在独立 Maya 会话另存新版本，保留根名、枢轴和部件层级，只选模型根导出 Y-up FBX，关闭动画烘焙、灯光及相机。沿用 Unity 原路径和 GUID。选中 FBX 运行 `Tools / 塔防 / 3D / Build selected FBX`，重读 Prefab 检查材质、方向、尺寸及挂点，并在使用关卡看动作与受击。详见[源件复验](../ArtSource/Battle3D/README.md)。

[画面对照](index.html)　[验收报告](REPORT.md)　[任务台账](tasks.md)
