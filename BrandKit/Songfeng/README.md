# 松风别苑 · 朱漆金边塔

[界面与图标审阅](../../ArtSource/UI/Songfeng/Review.html#icon) · [512 像素成品](../../Assets/Art/Logo/app_icon_512x512.png) · [旧图标存档](../Archive/BeforeSongfeng.zip)

![新图标](../../Assets/Art/Logo/app_icon_180x180.png)

塔身取自主菜单左侧的朱红金边塔。双管剪影、金色羽翼和深青塔基保留到小尺寸，背景用林木、蓝天与远山。桌面图标不含文字，三种语言共用。

## 源文件与导出

- [VermilionTower.png](VermilionTower.png) 是透明前景，[Garden.png](Garden.png) 是满版底图。Android 自适应图标分层输出，系统负责最终遮罩。
- [现用图标](../../Assets/Art/Logo/) 共 45 张，含 6 组自适应双层、26 张普通方形与 7 张 tvOS 横版。沿用原 PNG 路径、尺寸、GUID 和 58 个引用槽位。6 张 Android 自适应前景指定 RGBA32 无压缩导入，避免金边和透明轮廓在打包前出现压缩色块。其他图标沿用原导入设置。旧版蓝色科幻素材属于历史提案。
- 在工程根目录运行以下命令，将当前两层源图按槽位导出到空白位置。导出脚本会拒绝使用已存在的目录。先比较尺寸、透明区域和差异，再按同名 PNG 更新。不要覆盖 `.meta`。

```powershell
pwsh -File BrandKit/_tools/Export-SongfengIcons.ps1 -OutputDirectory Library/IconReviewNew
```

## 旧图标备份与恢复

[BeforeSongfeng.zip](../Archive/BeforeSongfeng.zip) 保留了旧版 45 张 PNG、对应的 45 份导入设置、目录的 `.meta`、原始槽位片段和 `SHA256.json`。压缩包 SHA-256 为 `9a329f80758a1072b2bd42a9e3cdba5584059447274418d39fb6901e708caf1c`。

如需回退，先备份当时的图标，将压缩包解到工程外的空目录。用清单核实文件后，只将其中的 `Assets/Art/Logo/app_icon_*.png` 复制回对应位置，再让 Unity 重新导入并构建。若槽位后来有变化，可对照压缩包内的 `ProjectSettings/IconMapping.txt` 逐项复核。该片段只记录图标映射，保留其他 Player Settings。
