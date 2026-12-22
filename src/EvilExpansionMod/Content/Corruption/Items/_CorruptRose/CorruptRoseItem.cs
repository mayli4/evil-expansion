using Daybreak.Common.Rendering;
using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Content.Crimson;
using EvilExpansionMod.Content.Misc.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Corruption;

[AutoloadEquip(EquipType.Face)]
public class CorruptRoseItem : ModItem {
    public override string Texture => Assets.Images.Corruption.Items.CorruptRose.CorruptRose_Item.KEY;

    public override void SetDefaults() {
        Item.width = 30;
        Item.height = 30;
        Item.accessory = true;
        Item.rare = ItemRarityID.LightRed;
        Item.value = Item.sellPrice(silver: 40);

        // Item.faceSlot is guaranteed to be assigned by the time SetDefaults runs
        ArmorIDs.Face.Sets.DrawInFaceFlowerLayer[Item.faceSlot] = true;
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

public class CorruptRoseDrawLayer : PlayerDrawLayer {
    public override bool IsHeadLayer => true;

    // Runs after all vanilla layers, so the faceFlower DrawData is guaranteed to be in DrawDataCache
    public override Position GetDefaultPosition() => PlayerDrawLayers.AfterLastVanillaLayer;

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) {
        if(drawInfo.drawPlayer.dead || drawInfo.shadow != 0f)
            return false;

        int corruptSlot = ModContent.GetInstance<CorruptRoseItem>().Item.faceSlot;
        int crimsonSlot = ModContent.GetInstance<CrimsonRoseItem>().Item.faceSlot;

        return drawInfo.drawPlayer.faceFlower == corruptSlot
            || drawInfo.drawPlayer.faceFlower == crimsonSlot;
    }

    protected override void Draw(ref PlayerDrawSet drawInfo) {
        Player drawPlayer = drawInfo.drawPlayer;
        int corruptSlot = ModContent.GetInstance<CorruptRoseItem>().Item.faceSlot;
        int crimsonSlot = ModContent.GetInstance<CrimsonRoseItem>().Item.faceSlot;

        bool isCorrupt = drawPlayer.faceFlower == corruptSlot;

        Texture2D targetTex = isCorrupt
            ? TextureAssets.AccFace[corruptSlot].Value
            : TextureAssets.AccFace[crimsonSlot].Value;

        float immuneAlphaMultiplier = (255f - drawPlayer.immuneAlpha) / 255f;

        for(int i = drawInfo.DrawDataCache.Count - 1; i >= 0; i--) {
            DrawData data = drawInfo.DrawDataCache[i];
            if(data.texture == targetTex) {
                // Make the base sprite itself fullbright:
                //data.color = Color.White * immuneAlphaMultiplier;
                //drawInfo.DrawDataCache[i] = data;

                // OR if you have a separate _Glow texture instead, comment out the two lines above and use:
                Texture2D glowTex = isCorrupt
                    ? Assets.Images.Corruption.Items.CorruptRose.CorruptRose_Item_Face_Glow.Asset.Value
                    : Assets.Images.Crimson.Items.CrimsonRose.CrimsonRose_Item_Face_Glow.Asset.Value;
                DrawData glowData = data with { texture = glowTex, color = Color.White * immuneAlphaMultiplier * (isCorrupt? 0.7f : 0.9f)};
                drawInfo.DrawDataCache.Insert(i + 1, glowData);
                return;
            }
        }
    }
}