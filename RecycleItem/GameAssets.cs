using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace RecycleItem;

/// <summary>Grindle's sprites and the stock hit effects, read from the player's own game files.</summary>
internal static class GameAssets
{
    // Grindle's shop scene depends on every bundle we need, so its dependency list gives their locations.
    const string SourceScene = "Scenes/Coral_42";

    // Dependencies first. Loaded through Addressables, not AssetBundle.LoadFromFile: a bundle opened twice would break the game's own load.
    // The "?" ones only bring the hit sound and vibration: the enemy works without them.
    static readonly string[] Bundles =
    {
        "_monoscripts.bundle", "shaders_assets_all.bundle", "materials_assets_shared.bundle", "audioobjects_assets_all.bundle",
        "?sfxstatic_assets_areabellshared.bundle", "?vibrationstatic_assets_vibrationdataasset.bundle", "?herocontrollerconfigs.bundle",
        "sfxdynamic_assets_shared.bundle", "globalpoolprefabs_assets_all.bundle",
        "thief_assets_all.bundle", "dataassets/profiles.bundle",
    };

    internal static tk2dSpriteAnimation Grindle { get; private set; }
    /// <summary>Recoloured copy of Grindle's atlas: the original stays untouched for Grindle himself.</summary>
    internal static Texture2D PilfererAtlas { get; private set; }
    internal static EnemyHitEffectsProfile HitProfile { get; private set; }
    internal static GameObject SlashImpact { get; private set; }

    /// <summary>shortcut: bundles are never released (about 15 MB); release them if the mod loads more.</summary>
    internal static IEnumerator Load()
    {
        if (Grindle) yield break;
        var scene = Addressables.ResourceLocators
            .Select(l => l.Locate(SourceScene, typeof(SceneInstance), out var found) ? found[0] : null)
            .FirstOrDefault(l => l != null);
        if (scene == null) { Plugin.Log.LogError($"{SourceScene} not found in the game catalog"); yield break; }

        foreach (string entry in Bundles)
        {
            string name = entry.TrimStart('?');
            bool optional = name != entry;
            var location = scene.Dependencies.FirstOrDefault(d =>
                d.InternalId.Replace('\\', '/').EndsWith(name, StringComparison.OrdinalIgnoreCase));
            if (location == null) {
                Plugin.Log.LogWarning($"Bundle {name} not found (game updated?)");
                if (optional) continue;
                yield break;
            }
            var op = Addressables.ResourceManager.ProvideResource<IAssetBundleResource>(location);
            yield return op;
            AssetBundle bundle = op.Result?.GetAssetBundle();
            if (!bundle) {
                Plugin.Log.LogWarning($"Bundle {name} failed to load: {op.OperationException}");
                if (optional) continue;
                yield break;
            }

            if (name.StartsWith("globalpool"))
                SlashImpact = bundle.LoadAsset<GameObject>("Assets/Prefabs/Enemies/Hit Effects/Slash Impact R.prefab");
            else if (name.StartsWith("dataassets"))
                HitProfile = bundle.LoadAsset<EnemyHitEffectsProfile>("Assets/Data Assets/Profiles/Hit Effects/Regular Hit Effect.asset");
            else if (name.StartsWith("thief"))
                Grindle = bundle.LoadAsset<GameObject>("Assets/Animations/Hornet NPCs/Thief Anim.prefab")?.GetComponent<tk2dSpriteAnimation>();
        }
        if (Grindle) PilfererAtlas = RecolorAtlas(Grindle.GetClipByName("Idle").frames[0].spriteCollection.textures[0]);
        Plugin.Log.LogInfo($"Assets loaded: Grindle={(bool)Grindle}, hit profile={(bool)HitProfile}, slash={(bool)SlashImpact}");
    }

    static Texture2D RecolorAtlas(Texture source)
    {
        // The game's texture is not readable by the CPU: go through the GPU.
        var temp = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var previous = RenderTexture.active;
        Graphics.Blit(source, temp);
        RenderTexture.active = temp;
        var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false) { filterMode = source.filterMode, wrapMode = source.wrapMode };
        copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(temp);

        var pixels = copy.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            var p = pixels[i];
            (p.r, p.g, p.b) = Recolor.Pixel(p.r, p.g, p.b);
            pixels[i] = p;
        }
        copy.SetPixels32(pixels);
        copy.Apply(false, true);
        return copy;
    }
}
