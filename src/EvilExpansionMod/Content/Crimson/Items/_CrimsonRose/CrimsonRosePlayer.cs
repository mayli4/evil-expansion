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

namespace EvilExpansionMod.Content.Crimson;
public class CrimsonRosePlayer : ModPlayer {
    public bool hasCrimsonRoseAccessory = false;
    private bool hadIchorLastTick = false;

    public override void ResetEffects() {
        // Reset accessory flag every tick so unequipping stops the effect
        hasCrimsonRoseAccessory = false;
    }

    public override void PostUpdateEquips() {
        if(hasCrimsonRoseAccessory) {
            bool hasIchorNow = Player.HasBuff(BuffID.Ichor);

            // Player has the accessory, has debuff right now, and did not have it last tick
            if(hasIchorNow && !hadIchorLastTick) {
                IchorInflicted(15);
            }

            hadIchorLastTick = hasIchorNow;

            int index = Player.FindBuffIndex(BuffID.Ichor);
            if(index != -1 && Player.buffTime[index] > 1) {
                Player.buffTime[index]--; // Make the debuff tick down twice as fast
                if(Player.buffTime[index] % 180 == 0) { // Emit petals every 120 ticks as debuff ticks down
                    Vector2 upwardVelocity = new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), Main.rand.NextFloat(-5f, -1f));
                    Projectile.NewProjectile(
                        Player.GetSource_FromThis(),
                        Player.Center,
                        upwardVelocity,
                        ModContent.ProjectileType<CrimsonRosePetals>(),
                        20,
                        7f,
                        Main.myPlayer,
                        ai0: Main.rand.Next(0, 2 + 1),
                        ai1: 1,
                        ai2: Main.rand.NextFloat(0.5f, 1f)
                    );
                }
            }
        }
    }

    public override void OnHurt(Player.HurtInfo info) {
        if(hasCrimsonRoseAccessory && Player.HasBuff(BuffID.Ichor)) {
            IchorInflicted(5);
        }
    }
    private void IchorInflicted(int intensity) {
        for(int i = 0; i < intensity; i++) {
            Vector2 upwardVelocity = new Vector2(Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-5f, -1f));
            Projectile.NewProjectile(
                Player.GetSource_FromThis(),
                Player.Center,
                upwardVelocity,
                ModContent.ProjectileType<CrimsonRosePetals>(),
                25,
                7f,
                Main.myPlayer,
                ai0: Main.rand.Next(0, 2 + 1),
                ai1: 1,
                ai2: Main.rand.NextFloat(0.5f, 1f)
            );
        }

        SoundEngine.PlaySound(SoundID.Item68 with { Volume = 0.35f }, Player.position);
        SoundEngine.PlaySound(SoundID.NPCDeath22 with { Volume = 0.8f, PitchRange = (0.9f, 1.1f) }, Player.position);

        Projectile.NewProjectile(
            Player.GetSource_FromThis(),
            Player.Center,
            Vector2.Zero,
            ModContent.ProjectileType<CrimsonRoseExplosion>(),
            150,
            7f,
            Main.myPlayer,
            ai0: 1,
            ai1: 1,
            ai2: Main.rand.NextFloat(1f, 1f)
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
}