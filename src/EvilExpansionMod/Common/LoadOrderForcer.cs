using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using EvilExpansionMod.Common.World;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

using EvilExpansionMod.Content.Biomes;
using EvilExpansionMod.Content.Corruption;
using EvilExpansionMod.Content.Crimson;

namespace EvilExpansionMod.Common;

public class LoadOrderForcer : ModSystem {
    public override void Load() {
        Mod.AddContent(new UnderworldCorruptionBiome());
        Mod.AddContent(new UnderworldCrimsonBiome());
    }
}
