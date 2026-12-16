using UnityEngine;

namespace FTProject
{
    /// <summary>Shared sRGB swatches for the mesh baker, grade labels and upgrade effects.</summary>
    public readonly struct TowerGradePalette
    {
        public readonly Color Body, Lacquer, Inset, Metal, Trim, Jewel, Light, Text;

        TowerGradePalette(int body, int lacquer, int inset, int metal, int trim, int jewel, int light, int text)
        {
            Body = Rgb(body);
            Lacquer = Rgb(lacquer);
            Inset = Rgb(inset);
            Metal = Rgb(metal);
            Trim = Rgb(trim);
            Jewel = Rgb(jewel);
            Light = Rgb(light);
            Text = Rgb(text);
        }

        static Color Rgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        // Grade I keeps each family's native paint. Its UI uses the existing jade green.
        static readonly TowerGradePalette Jade = new TowerGradePalette(
            0x129783, 0x06515E, 0x10343C, 0xAF611F, 0xFFD36B, 0x64EFD4, 0xFFF4CC, 0x103B33);
        static readonly TowerGradePalette Amethyst = new TowerGradePalette(
            0x9543F5, 0x5722AA, 0x251444, 0x8086BF, 0xCFDEFF, 0xCD80FF, 0xF4DCFF, 0x64249D);
        static readonly TowerGradePalette Imperial = new TowerGradePalette(
            0xFFB521, 0xC72B16, 0x54101D, 0xB34A0C, 0xFFE27C, 0xFF5321, 0xFFF4BC, 0x922B09);

        public static TowerGradePalette For(int level) => level >= 3 ? Imperial : level == 2 ? Amethyst : Jade;
    }
}
