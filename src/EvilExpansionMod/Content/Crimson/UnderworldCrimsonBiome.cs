using EvilExpansionMod.Common.World;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Biomes;

[Autoload(false)] // TO BE MANUALLY ADDED TO LoadOrderForcer.cs!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
public sealed class UnderworldCrimsonBiome : ModBiome, IHasCustomLavaBiome {
    public override SceneEffectPriority Priority => SceneEffectPriority.Environment;
    public override float GetWeight(Player player) => 0.75f;

    public override string Name => "UnderworldCrimson";
    public override string BestiaryIcon => Assets.Images.Misc.UnderworldCrimsonIcon.KEY;
    public override string BackgroundPath => Assets.Images.Backgrounds.UnderworldCrimson.UnderworldCrimsonMapBG.KEY;
    public override string MapBackground => BackgroundPath;
    public override int Music => MusicID.UndergroundCrimson;
    public ModLavaStyle ModLavaStyle => ModContent.GetInstance<IchorLavaStyle>();

    public override bool IsBiomeActive(Player player) {
        var underworld = player.ZoneUnderworldHeight;
        return EvilTileCountSystem.InUnderworldCrimson && underworld;
    }
    public override void OnInBiome(Player player) {
        player.ZoneCrimson = true;
    }
}

public sealed class UnderglowCrimson : ModSystem {
    public override void ModifyLightingBrightness(ref float brightness) {
        Player player = Main.LocalPlayer;
        if(Main.LocalPlayer.InModBiome<UnderworldCrimsonBiome>()) {
            brightness -= 0.04f;
        }
    }
}



