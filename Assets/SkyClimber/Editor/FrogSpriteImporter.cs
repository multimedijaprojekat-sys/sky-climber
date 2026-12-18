using System.IO;
using UnityEditor;
using UnityEngine;

namespace SkyClimber.EditorTools
{
    /// <summary>
    /// Automatski podešava uvoz pixel-art slika iz Resources foldera:
    /// sprajt, oštri pikseli (Point), bez kompresije, FullRect (potrebno za ponavljanje/Tiled).
    ///   FrogIdle, FrogJump - 24 px po jedinici, pivot dole u sredini (noge žabe)
    ///   FrogTongue         - 24 px po jedinici, pivot ispod žabe (žaba je u levom delu slike od 64 px);
    ///                        tongue_body / tongue_tip (delovi jezika): pivot levo u sredini
    ///   Dust               - 24 px po jedinici, pivot dole u sredini (prašina ispod nogu)
    ///   Background, Fly, FlyGold, Saw - 24 px po jedinici, pivot u centru
    ///   Walls              - 8 px po jedinici (stablo 12 px = širina zida 1.5), pivot u centru
    ///   Flags              - 16 px po jedinici, pivot na dnu štapa
    ///   Platforms          - 6 px po jedinici (uvećan pixel-art): traka u centru,
    ///                        žbunovi (bush_*) dole u sredini, lijane (vine_*) gore u sredini
    /// </summary>
    public class FrogSpriteImporter : AssetPostprocessor
    {
        public const int PixelsPerUnit = 24;
        public const int PlatformPixelsPerUnit = 6;

        public const int WallPixelsPerUnit = 8;   // stablo je 12 px široko = 1.5 jedinica (širina zida)
        public const int FlagPixelsPerUnit = 16;  // zastavica 28 px visoka = 1.75 jedinica

        // Povećati broj kada se pravila promene, da Unity ponovo uveze slike
        public override uint GetVersion() => 11;

        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            bool frog = p.Contains("/Resources/FrogIdle/") || p.Contains("/Resources/FrogJump/") || p.Contains("/Resources/Dust/");
            bool background = p.Contains("/Resources/Background/") || p.Contains("/Resources/Fly/") || p.Contains("/Resources/FlyGold/") || p.Contains("/Resources/Saw/");
            bool platforms = p.Contains("/Resources/Platforms/");
            bool walls = p.Contains("/Resources/Walls/");
            bool flags = p.Contains("/Resources/Flags/");
            bool tongue = p.Contains("/Resources/FrogTongue/");
            if (!tongue && !frog && !background && !platforms && !walls && !flags) return;

            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.wrapMode = TextureWrapMode.Clamp;

            var ts = new TextureImporterSettings();
            imp.ReadTextureSettings(ts);
            ts.spriteMeshType = SpriteMeshType.FullRect;

            SpriteAlignment align;
            if (tongue && Path.GetFileName(p).StartsWith("tongue_"))
            {
                // Delovi jezika: kod ih razvlači od usta ka muvi
                ts.spritePixelsPerUnit = PixelsPerUnit;
                ts.spriteAlignment = (int)SpriteAlignment.Custom;
                ts.spritePivot = new Vector2(0f, 0.5f);
                imp.SetTextureSettings(ts);
                return;
            }
            if (tongue)
            {
                // Slika je 64 px široka, a žaba je pomerena 9 px ulevo u odnosu na idle (32 px, sredina 16).
                // Pivot na x = 7 px drži žabu na istom mestu kao u ostalim animacijama.
                ts.spritePixelsPerUnit = PixelsPerUnit;
                ts.spriteAlignment = (int)SpriteAlignment.Custom;
                ts.spritePivot = new Vector2(7f / 64f, 0f);
                imp.SetTextureSettings(ts);
                return;
            }
            if (flags)
            {
                // Pivot na dnu štapa (štap je 2 px širok, uz levu ivicu slike od 24 px)
                ts.spritePixelsPerUnit = FlagPixelsPerUnit;
                ts.spriteAlignment = (int)SpriteAlignment.Custom;
                ts.spritePivot = new Vector2(1f / 24f, 0f);
                imp.SetTextureSettings(ts);
                return;
            }
            if (walls)
            {
                ts.spritePixelsPerUnit = WallPixelsPerUnit;
                align = SpriteAlignment.Center;
            }
            else if (platforms)
            {
                ts.spritePixelsPerUnit = PlatformPixelsPerUnit;
                string file = Path.GetFileName(p);
                align = file.StartsWith("bush_") ? SpriteAlignment.BottomCenter
                      : file.StartsWith("vine_") ? SpriteAlignment.TopCenter
                      : SpriteAlignment.Center;
            }
            else
            {
                ts.spritePixelsPerUnit = PixelsPerUnit;
                align = frog ? SpriteAlignment.BottomCenter : SpriteAlignment.Center;
            }
            ts.spriteAlignment = (int)align;
            imp.SetTextureSettings(ts);
        }
    }
}
