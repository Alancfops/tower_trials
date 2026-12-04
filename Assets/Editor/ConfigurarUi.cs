using UnityEditor;
using UnityEngine;

/// <summary>Importa as imagens de Assets/Resources/UI como sprites de interface (pixel art nítido).</summary>
public class ConfigurarUi : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/UI/")) return;
        var imp = (TextureImporter)assetImporter;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;

        bool retrato = assetPath.EndsWith("Retrato.png");
        imp.filterMode = retrato ? FilterMode.Bilinear : FilterMode.Point;
        // pixel art: 1 texel = 4 px na tela de referência (1080p)
        imp.spritePixelsPerUnit = retrato ? 100 : 25;
        imp.spriteBorder = assetPath.EndsWith("MolduraBarra.png") ? new Vector4(16, 0, 16, 0) : Vector4.zero;
    }
}
