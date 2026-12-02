using UnityEngine;

namespace CrimsonKagura
{
    public static class Palette
    {
        static Color Rgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public static readonly Color ShrineStone = Rgb(0x242232);
        public static readonly Color ToriiVermilion = Rgb(0xC8373B);
        public static readonly Color KosodeIvory = Rgb(0xF3ECE1);
        public static readonly Color SacredTimber = Rgb(0x5C4338);
        public static readonly Color MoonShadow = Rgb(0x16192B);
        public static readonly Color KaguraGold = Rgb(0xF4C34F);
        public static readonly Color SpiritCyan = Rgb(0x3DE0E6);
        public static readonly Color MiasmaViolet = Rgb(0x8A3DF0);
        public static readonly Color DangerCrimson = Rgb(0xFF2E4C);
        public static readonly Color Moonlight = Rgb(0xFFDAD2);
        public static readonly Color FestivalMoonlight = Rgb(0xD3D8FF);
        public static readonly Color FestivalMist = Rgb(0x484E79);
        public static readonly Color LanternFlame = Rgb(0xFFAB54);
        public static readonly Color MoonShaft = Rgb(0xB6C9FF);
        public static readonly Color Sky = Rgb(0x2B335A);
        public static readonly Color MountainMist = Rgb(0x79769C);
        public static readonly Color Equator = Rgb(0x1F2238);
        public static readonly Color Ground = Rgb(0x2A1C24);
    }
}
