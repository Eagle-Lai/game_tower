using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace FTProject.EditorTools
{
    public static class TacticalForgeAssets
    {
        public static void CreateFont()
        {
            const string folder=TacticalForgePrefabBuilder.Art+"/Fonts";
            AssetDatabase.Refresh();
            var source=AssetDatabase.LoadAssetAtPath<Font>(folder+"/NotoSansCJKsc-Regular.otf");
            if(source==null)throw new FileNotFoundException("Licensed Noto source font is missing.");
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(folder+"/TacticalSans.asset");
            if(font==null)
            {
                font=TMP_FontAsset.CreateFontAsset(source,48,6,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
                font.name="TacticalSans";AssetDatabase.CreateAsset(font,folder+"/TacticalSans.asset");
                foreach(var atlas in font.atlasTextures){atlas.name="TacticalSans Atlas";AssetDatabase.AddObjectToAsset(atlas,font);}
                font.material.name="TacticalSans Material";AssetDatabase.AddObjectToAsset(font.material,font);
                // Warm only shipping localized characters. Further glyphs use the licensed dynamic source.
                string json=File.ReadAllText("Assets/ConfigJson/tblocalization.json");
                var rows=SimpleJSON.JSONNode.Parse(json);var chars=new HashSet<char>();
                foreach(SimpleJSON.JSONNode row in rows.Children)foreach(string language in new[]{"en","zhHans","zhHant"})foreach(char c in (string)row[language])chars.Add(c);
                foreach(char c in "0123456789★☆✓○−→/ .:%+-")chars.Add(c);
                string missing;font.TryAddCharacters(new string(chars.ToArray()),out missing);
                if(!string.IsNullOrEmpty(missing))Debug.LogWarning("[TacticalForge] Font missing characters: "+missing);
                EditorUtility.SetDirty(font);
            }
            var settings=AssetDatabase.LoadAssetAtPath<LocalizationSettings>("Assets/Localization/LocalizationSettings.asset");
            foreach(Language language in new[]{Language.English,Language.ChineseSimplified,Language.ChineseTraditional})
            {
                var entry=settings.fonts.Find(x=>x.language==language);
                if(entry==null)settings.fonts.Add(new LanguageFontEntry{language=language,font=font});else entry.font=font;
            }
            EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
        }

        public static void CreatePortraits() => BattlePortraitBaker.Sync();
    }
}
