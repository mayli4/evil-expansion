using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Content.Crimson;
using EvilExpansionMod.Content.Misc.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Corruption;
public class CorruptRoseItem : ModItem {
    public override string Texture => Assets.Images.Corruption.Items.CorruptRose.CorruptRose_Item.KEY;
    public override void SetDefaults() {
        Item.width = 30;
        Item.height = 30;
        Item.accessory = true;
        Item.rare = ItemRarityID.LightRed;
        Item.value = Item.sellPrice(silver: 40);
    }
    public override void UpdateAccessory(Player player, bool hideVisual) {
        var modPlayer = player.GetModPlayer<CorruptRosePlayer>();
        modPlayer.hasCorruptRoseAccessory = true;
    }
    public override void AddRecipes() {
        CreateRecipe()
            .AddIngredient(ItemID.Fireblossom, 1)
            .AddIngredient(ItemID.Fertilizer, 1)
            .AddIngredient(ItemID.SoulofNight, 20)
            .AddIngredient<ImputedFlameItem>(5)
            .AddTile(TileID.Bottles)
            .Register();
    }
}