using System.Collections.Generic;
using System.IO;
using System.Linq;
using FTProject.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject.Tests
{
    public sealed class SongfengPresentationTests
    {
        [TestCase(SystemLanguage.ChineseSimplified, Language.ChineseSimplified)]
        [TestCase(SystemLanguage.Chinese, Language.ChineseSimplified)]
        [TestCase(SystemLanguage.ChineseTraditional, Language.ChineseTraditional)]
        [TestCase(SystemLanguage.English, Language.English)]
        [TestCase(SystemLanguage.Japanese, Language.English)]
        [TestCase(SystemLanguage.Unknown, Language.English)]
        public void BootAndMainAgreeOnFirstLaunch(SystemLanguage system, Language expected)
        {
            var config = AssetDatabase.LoadAssetAtPath<LocalizationSettings>("Assets/Localization/LocalizationSettings.asset");
            Assert.AreEqual(expected, LanguageUtil.FirstLaunch(system));
            Assert.AreEqual(expected, LanguageUtil.FirstLaunch(system, config.defaultLanguage));
            Assert.Contains(expected, config.supportedLanguages);
        }

        [TestCase("HotUpdateView")]
        [TestCase("LoadingView")]
        public void LoadingFillTracksBothEnds(string view)
        {
            var root = PrefabUtility.LoadPrefabContents(SongfengSkin.PathOf(view));
            try
            {
                var bar = (RectTransform)root.transform.Find("Panel/ProgressBar");
                var fill = (RectTransform)bar.Find("Fill");
                Assert.AreEqual(0,fill.pivot.x);
                Assert.AreEqual(0,fill.anchorMin.x);
                foreach (float t in new[]{-1f,0f,.01f,.4f,.8f,1f,2f})
                {
                    HotUpdateView.SetFillWidth(fill,t);
                    Assert.AreEqual((bar.rect.width-36)*Mathf.Clamp01(t),fill.rect.width,.01f);
                    Assert.AreEqual(18,fill.anchoredPosition.x);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [TestCase(720, 540)]
        [TestCase(960, 540)]
        [TestCase(1200, 540)]
        public void IllustratedBackgroundCoversScreenWithoutStretch(int w, int h)
        {
            var screen = new Rect(-w / 2f, -h / 2f, w, h);
            var artwork = CanvasArtwork.Cover(screen, new Vector2(1920, 1080), CanvasArtwork.LoadingAnchor);
            Assert.LessOrEqual(artwork.xMin, screen.xMin + .01f);
            Assert.LessOrEqual(artwork.yMin, screen.yMin + .01f);
            Assert.GreaterOrEqual(artwork.xMax, screen.xMax - .01f);
            Assert.GreaterOrEqual(artwork.yMax, screen.yMax - .01f);
            Assert.AreEqual(16f / 9f, artwork.width / artwork.height, .001f);
        }

        static GameObject Page(string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(SongfengSkin.PathOf(name));
            Assert.IsNotNull(asset, name);
            return asset;
        }

#if USE_YOOASSET
        [Test]
        public void PlatformIconsStayOutOfGameplayBundlesExceptForRegisteredLogo()
        {
            var rule = new FTCollectRuntimeArt();
            bool Kept(string path) => rule.IsCollectAsset(new YooAsset.Editor.AssetFilterRuleData(
                path, "Assets/Art", "Art", ""));
            foreach (var entry in ResTable.All)
                Assert.IsTrue(Kept(entry.Value.EditorPath), entry.Key);
            var logo = ResTable.Get("UI_AppLogo").EditorPath;
            Assert.IsTrue(Kept(logo));
            foreach (var file in Directory.GetFiles("Assets/Art/Logo", "app_icon_*.png"))
                Assert.AreEqual(file.Replace('\\', '/') == logo, Kept(file), file);
            Assert.IsFalse(Kept("Assets/_UIAssets/UI/TacticalForge/Backgrounds/keyart.png"));
            Assert.IsTrue(Kept("Assets/_UIAssets/UI/Songfeng/menu.png"));
        }

        [Test]
        public void BundleKeepsExactlyTheConfiguredCodexPortraits()
        {
            var rule = new FTCollectRuntimeArt();
            const string path = "Assets/_UIAssets/UI/TacticalForge/Portraits";
            var collected = Directory.GetFiles(path, "Enemy_*.png").Where(file =>
                rule.IsCollectAsset(new YooAsset.Editor.AssetFilterRuleData(file, "Assets/_UIAssets", "Art", "")));
            CollectionAssert.AreEquivalent(BattlePortraitBaker.Enemies(), collected.Select(Path.GetFileNameWithoutExtension));
        }
#endif

        [Test]
        public void AdaptiveForegroundsAvoidBlockCompressionBeforePackaging()
        {
            var icons = Directory.GetFiles("Assets/Art/Logo", "app_icon_adaptive_fg_*.png");
            Assert.AreEqual(6, icons.Length);
            foreach (string file in icons)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
                var android = importer.GetPlatformTextureSettings("Android");
                Assert.IsTrue(android.overridden, file);
                Assert.AreEqual(TextureImporterFormat.RGBA32, android.format, file);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, android.textureCompression, file);
            }
        }

        [Test]
        public void BootHasNoRuntimeDependencyAndBothLoadersUseTheSamePainting()
        {
            BootReleaseBuilder.ValidateShell();
            var painting = ResTable.Get("UI_SongfengLoading").EditorPath;
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>(painting));
            foreach (string view in new[] { "HotUpdateView", "LoadingView" })
            {
                var image = Page(view).transform.Find("Bg").GetComponent<Image>();
                Assert.AreEqual(painting, AssetDatabase.GetAssetPath(image.sprite), view);
            }
            Assert.IsFalse(Page("HotUpdateView").transform.Find("Panel/FailPlate").gameObject.activeSelf);
        }

        [Test]
        public void GameplayAndMenuPagesUseTheSameLayout()
        {
            foreach (string name in new[] { "SplashView", "LoadingView", "MainMenuView", "SelectView",
                "LevelDetailView", "GameIntroView", "TowerCodexView", "MonsterCodexView", "HudView",
                "TowerInfoView", "SellConfirmView", "ConfirmView", "PauseView", "SettingView", "LevelClearView" })
            {
                var page = Page(name);
                Assert.IsTrue(page.GetComponent<TacticalForgeLayout>().UseSongfeng, name);
                Assert.IsFalse(page.GetComponentsInChildren<Transform>(true).Any(t =>
                    GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) != 0), name);
            }
            var menu = Page("MainMenuView").transform;
            Assert.IsNull(menu.Find("Panel/ContinueBtn"));
            Assert.IsNull(menu.Find("MenuShade"));
            Assert.IsNotNull(menu.Find("Panel/CodexBtn"));
            Assert.IsNotNull(menu.Find("Panel/MonsterCodexBtn"));
            Assert.AreEqual(6, SelectView.PageSize);
        }

        [TestCase("TowerCodexItem")]
        [TestCase("TowerInfoView")]
        [TestCase("SellConfirmView")]
        public void EachUpgradeUsesItsOwnTowerPortrait(string name)
        {
            var value = new SerializedObject(Page(name).GetComponent(name)).FindProperty("portraits");
            int slots = TowerPresentation.KindCount * TowerPresentation.GradeCount;
            Assert.AreEqual(slots, value.arraySize);
            var portraits = Enumerable.Range(0, slots)
                .Select(i => (Sprite)value.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
            Assert.AreEqual(slots, portraits.Distinct().Count());
            for (int grade = 1; grade <= TowerPresentation.GradeCount; ++grade)
            for (int kind = 1; kind <= TowerPresentation.KindCount; ++kind)
            {
                var image = TowerPresentation.Portrait(portraits, kind, grade);
                Assert.IsNotNull(image);
                Assert.AreEqual(BattlePortraitBaker.PortraitPath(kind, grade), AssetDatabase.GetAssetPath(image));
            }
            Assert.IsNull(TowerPresentation.Portrait(portraits, 0, 2));
            Assert.IsNull(TowerPresentation.Portrait(portraits, 2, TowerPresentation.GradeCount + 1));
        }

        [TestCase("MonsterCodexView", "portraits")]
        [TestCase("LevelDetailView", "enemyPortraits")]
        public void AllConfiguredEnemiesHaveMatchingArt(string view, string field)
        {
            var list = new SerializedObject(Page(view).GetComponent(view)).FindProperty(field);
            var expected = new HashSet<string>(BattlePortraitBaker.Enemies());
            Assert.AreEqual(expected.Count, list.arraySize);
            for (int i = 0; i < list.arraySize; i++)
            {
                var row = list.GetArrayElementAtIndex(i);
                string key = row.FindPropertyRelative("resource").stringValue;
                Assert.IsTrue(expected.Remove(key), "Duplicate or unknown resource " + key);
                var sprite = (Sprite)row.FindPropertyRelative("sprite").objectReferenceValue;
                Assert.IsNotNull(sprite, key);
                Assert.AreEqual(key, sprite.name);
            }
            Assert.IsEmpty(expected);
        }

        [Test]
        public void TowerWheelAndBuildBarMatchEachKind()
        {
            var hud = Page("HudView").transform;
            for (int i = 1; i <= TowerPresentation.KindCount; ++i)
            {
                string kind = TowerCodexItem.IconSuffix(i);
                var bar = hud.Find("Btn_Tower_" + kind + "/Image").GetComponent<Image>();
                var wheel = hud.Find("TowerBuildMenu/BuildBtn_" + kind + "/Icon").GetComponent<Image>();
                Assert.AreEqual(ResTable.Get("UI_TowerIcon_" + kind).EditorPath, AssetDatabase.GetAssetPath(bar.sprite));
                Assert.AreEqual(BattlePortraitBaker.BuildPath(i), AssetDatabase.GetAssetPath(wheel.sprite));
            }
            Assert.AreEqual("Normal", TowerPresentation.BuildLabel("Normal Tower"));
            Assert.AreEqual("减速塔", TowerPresentation.BuildLabel("减速塔"));
        }

        [TestCase(true, 0, true)]
        [TestCase(false, 0, false)]
        [TestCase(true, 5, false)]
        public void OnlySavedStarImprovementsShowTheNewBest(bool saved, int previous, bool changed)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                var page = (GameObject)PrefabUtility.InstantiatePrefab(Page("LevelClearView"), scene);
                page.GetComponent<LevelClearView>().Render(new LevelClearInfo
                {
                    victory = true, levelId = 1, stars = 5, previousBest = previous,
                    progressSaved = saved, savePending = !saved, newRecord = previous < 5
                }, key => key);
                var best = page.transform.Find("Panel/StarDetail").GetComponent<TMPro.TMP_Text>().text;
                Assert.AreEqual(changed, best.Contains("→"), best);
                Assert.AreEqual(!saved, page.transform.Find("Panel/RetryBtn/Label")
                    .GetComponent<TMPro.TMP_Text>().text == "Retry Save");
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase("en", 720, 540, "synthetic-build")]
        [TestCase("zh-Hans", 960, 540, "synthetic-action")]
        [TestCase("zh-Hant", 1200, 540, "synthetic-more")]
        [TestCase("en", 960, 540, "formal-paused")]
        public void HudGlyphsFit(string language, int width, int height, string state)
        {
            string file = TacticalForgePreview.Capture("HudView", width, height, language,
                state, "Library/SongfengTests");
            var bounds = SimpleJSON.JSONNode.Parse(File.ReadAllText(file + ".json"));
            Assert.Greater(bounds["visibleTextCount"].AsInt, 8);
            foreach (string key in new[] { "glyphsOutsideTextRect", "truncatedText", "glyphsOutsideBacking", "backingsAboveText" })
                Assert.AreEqual(0, bounds[key].Count, key + ": " + bounds[key]);
        }
    }
}
