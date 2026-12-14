using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FTProject.EditorTools
{
    /// <summary>Import the original transparent sheets. Rectangles use source pixels from the top left.</summary>
    internal static class SongfengArt
    {
        public const string Directory = "Assets/_UIAssets/UI/Songfeng/";
        static readonly Dictionary<string,Sprite> Cache = new Dictionary<string,Sprite>();
        static readonly string[] Badges = {
            "star","coin","heart","lock", "close","gear","quit","play",
            "pause","retry","back","menuIcon", "previous","next","upgrade","music"
        };
        static readonly string[] Emblems = {
            "combat","wave","time","escape", "enemy","tower","speed","armor",
            "speaker","melody","bell","mute", "start","hold","check","down"
        };

        static SpriteMetaData Slice(string name,int x,int y,int width,int height,int hBorder = 0,int vBorder = 0) =>
            new SpriteMetaData {
                name = name, rect = new Rect(x,1254-y-height,width,height),
                alignment = (int)SpriteAlignment.Center, pivot = new Vector2(.5f,.5f),
                border = new Vector4(hBorder,vBorder,hBorder,vBorder)
            };

        static SpriteMetaData[] Grid(string[] keys)
        {
            return keys.Select((key,i) => Slice(key, 1 + i%4*313, 1 + i/4*313,313,313)).ToArray();
        }

        public static void Import()
        {
            Cache.Clear();
            foreach (var name in new[]{"menu","splash","loading","guide","courtyard","defeat","wordmark"})
                Configure(name);
            Configure("panel", border: new Vector4(338,317,338,317));
            Configure("controls", new[]{
                Slice("roof",94,12,1066,386),
                Slice("red",140,455,974,226,179),
                Slice("jade",140,721,974,226,179),
                Slice("cream",140,981,974,226,179)
            });
            Configure("badges",Grid(Badges));
            Configure("emblems",Grid(Emblems));
            Configure("frames",new[]{
                Slice("tile",78,68,484,468,159,153), Slice("selected",687,68,485,468,159,153),
                Slice("garden",25,605,573,575), Slice("plinth",622,841,614,218)
            });
            Configure("treasures",new[]{
                Slice("banner",4,12,1244,405),
                Slice("flowers",6,422,1198,377),
                Slice("coins",61,815,326,247), Slice("arrow",494,810,304,231),
                Slice("knob",933,811,236,235,105), Slice("meter",22,1084,1210,145,98)
            });
        }

        static void Configure(string name,SpriteMetaData[] sheet = null,Vector4 border = default)
        {
            string path = Directory + name + ".png";
            if (!File.Exists(path)) throw new FileNotFoundException(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new InvalidDataException("Refresh before importing " + path);
            int size = name == "courtyard" || name == "defeat" ? 1024 : 2048;
            var mode = sheet == null ? SpriteImportMode.Single : SpriteImportMode.Multiple;
            var android = importer.GetPlatformTextureSettings("Android");
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
#pragma warning disable 0618
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == mode &&
                importer.maxTextureSize == size && !importer.mipmapEnabled && importer.alphaIsTransparency &&
                settings.spriteMeshType == SpriteMeshType.FullRect && importer.spriteBorder == border &&
                android.overridden && android.format == TextureImporterFormat.ETC2_RGBA8 &&
                (sheet == null || importer.spritesheet.SequenceEqual(sheet))) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = mode;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.maxTextureSize = size;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            if (sheet != null)
            {
                importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                if (w != h) throw new InvalidDataException("Expected a square atlas for " + path);
                if (w != 1254)
                    for (int i=0;i<sheet.Length;++i)
                    {
                        float scale = w/1254f;
                        Rect source = sheet[i].rect;
                        sheet[i].rect = new Rect(Mathf.Round(source.x*scale),Mathf.Round(source.y*scale),
                            Mathf.Floor(source.width*scale),Mathf.Floor(source.height*scale));
                        sheet[i].border *= scale;
                    }
                importer.spritesheet = sheet;
            }
            else importer.spriteBorder = border;
#pragma warning restore 0618
            android.name = "Android";
            android.maxTextureSize = size;
            android.overridden = true;
            android.format = TextureImporterFormat.ETC2_RGBA8;
            android.compressionQuality = 80;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
        }

        public static Sprite Get(string key)
        {
            if (Cache.Count == 0)
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[]{Directory.TrimEnd('/')}))
                    foreach(var sprite in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<Sprite>())
                        Cache.Add(sprite.name,sprite);
            if (Cache.TryGetValue(key,out var result) && result) return result;
            throw new InvalidDataException("Missing Songfeng sprite " + key + ". Import the art sheets first.");
        }
    }
}
