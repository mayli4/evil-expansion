using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Content.Projectiles;
using EvilExpansionMod.Content.Misc.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using EvilExpansionMod.Content.Crimson;

namespace EvilExpansionMod.Content.Corruption;
public class CorruptRosePlayer : ModPlayer {
    public bool hasCorruptRoseAccessory = false;
    private bool hadCursedInfernoLastTick = false;

    public override void ResetEffects() {
        // Reset accessory flag every tick so unequipping stops the effect
        hasCorruptRoseAccessory = false;
    }

    public override void PostUpdateEquips() {
        if(hasCorruptRoseAccessory) {
            bool hasCursedInfernoNow = Player.HasBuff(BuffID.CursedInferno) || Player.HasBuff(ModContent.BuffType<WeakCursedInferno>());

            // Player has the accessory, has debuff right now, and did not have it last tick
            if(hasCursedInfernoNow && !hadCursedInfernoLastTick) {
                OnInitialCursedInfernoInflicted();
            }

            hadCursedInfernoLastTick = hasCursedInfernoNow;

            int index = Player.FindBuffIndex(BuffID.CursedInferno);
            if(index != -1 && Player.buffTime[index] > 1) {
                Player.buffTime[index]--; // Make the debuff tick down twice as fast
                if(Player.buffTime[index] % 30 == 0) { // Emit petals every 30 ticks as debuff ticks down
                    Vector2 upwardVelocity = new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), Main.rand.NextFloat(-5f, -1f));
                    Projectile.NewProjectile(
                        Player.GetSource_FromThis(),
                        Player.Center,
                        upwardVelocity,
                        ModContent.ProjectileType<CorruptRosePetals>(),
                        18,
                        7f,
                        Main.myPlayer,
                        ai0: Main.rand.Next(0, 2 + 1),
                        ai1: 0,
                        ai2: Main.rand.NextFloat(0.5f, 1f)
                    );
                }
            }
            else {
                int index2 = Player.FindBuffIndex(ModContent.BuffType<WeakCursedInferno>());
                if(index2 != -1 && Player.buffTime[index2] > 1) {
                    Player.buffTime[index2]--; // Make the debuff tick down twice as fast
                    if(Player.buffTime[index2] % 30 == 0) { // Emit petals every 30 ticks as debuff ticks down
                        Vector2 upwardVelocity = new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), Main.rand.NextFloat(-5f, -1f));
                        Projectile.NewProjectile(
                            Player.GetSource_FromThis(),
                            Player.Center,
                            upwardVelocity,
                            ModContent.ProjectileType<CorruptRosePetals>(),
                            18,
                            7f,
                            Main.myPlayer,
                            ai0: Main.rand.Next(0, 2 + 1),
                            ai1: 0,
                            ai2: Main.rand.NextFloat(0.5f, 1f)
                        );
                    }
                }
            }
        }
    }

    private void OnInitialCursedInfernoInflicted() {
        Player.AddBuff(ModContent.BuffType<CorruptRoseBuff>(), 8 * 60);

        for(int i = 0; i < 15; i++) {
            Vector2 upwardVelocity = new Vector2(Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-5f, -1f));
            Projectile.NewProjectile(
                Player.GetSource_FromThis(),
                Player.Center,
                upwardVelocity,
                ModContent.ProjectileType<CorruptRosePetals>(),
                22,
                7f,
                Main.myPlayer,
                ai0: Main.rand.Next(0, 2 + 1),
                ai1: 0,
                ai2: Main.rand.NextFloat(0.5f, 1f)
            );
        }

        SoundEngine.PlaySound(SoundID.Item68 with { Volume = 0.35f }, Player.position);
        //SoundEngine.PlaySound(SoundID.DD2_BetsyFireballImpact with { Volume = 0.8f, PitchRange = (1.0f, 1.15f) }, Player.position);
        SoundEngine.PlaySound(SoundID.NPCDeath6 with { Volume = 0.13f, PitchRange = (-0.8f, -0.4f) }, Player.position);

        Projectile.NewProjectile(
            Player.GetSource_FromThis(),
            Player.Center - Vector2.unitYVector * 16f,
            Vector2.Zero,
            ModContent.ProjectileType<CorruptRoseExplosion>(),
            150,
            7f,
            Main.myPlayer,
            ai0: 1,
            ai1: 0,
            ai2: 1.35f
        );

        //ExplosionProjectile.New(
        //    Player.GetSource_FromThis(),
        //    Player.Center,
        //    100,
        //    Color.Yellow,
        //    Color.LightGoldenrodYellow,
        //    size: 300,
        //    timeLeft: 35,
        //    friendly: true,
        //    hostile: false
        //);
    }
    public override void TransformDrawData(ref PlayerDrawSet drawInfo) {
        //if(drawInfo.drawPlayer.dead || drawInfo.shadow != 0f)
        //    return;

        //int corruptSlot = ModContent.GetInstance<CorruptRoseItem>().Item.faceSlot;
        //int crimsonSlot = ModContent.GetInstance<CrimsonRoseItem>().Item.faceSlot;

        //if(drawInfo.drawPlayer.face != corruptSlot && drawInfo.drawPlayer.face != crimsonSlot)
        //    return;

        //Texture2D corruptTex = TextureAssets.AccFace[corruptSlot].Value;
        //Texture2D crimsonTex = TextureAssets.AccFace[crimsonSlot].Value;

        //float immuneAlphaMultiplier = (255f - drawInfo.drawPlayer.immuneAlpha) / 255f;

        //for(int i = drawInfo.DrawDataCache.Count - 1; i >= 0; i--) {
        //    DrawData data = drawInfo.DrawDataCache[i];
        //    if(data.texture == corruptTex || data.texture == crimsonTex) {
        //        data.color = Color.White * immuneAlphaMultiplier;
        //        drawInfo.DrawDataCache[i] = data;
        //        break;
        //    }
        //}
    }
}