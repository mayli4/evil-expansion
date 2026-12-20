using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Content.CameraModifiers;
using EvilExpansionMod.Content.Corruption.Items._PlanetoidSpawner;
using EvilExpansionMod.Content.Dusts;
using EvilExpansionMod.Content.Particles;
using EvilExpansionMod.Content.Projectiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using EvilExpansionMod.Content.Corruption;

namespace EvilExpansionMod.Content.Crimson;

internal sealed class CrimsonRosePetals : CorruptRosePetals {
    public override string Texture => Assets.Images.Crimson.Items.CrimsonRose.CrimsonRose_Petals.KEY;
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
        if(settlingTimer <= 6) {
            SoundEngine.PlaySound(SoundID.DD2_BetsyFireballImpact with { Volume = 0.2f, PitchRange = (1.0f, 1.15f) }, Projectile.Center);
            SoundEngine.PlaySound(SoundID.NPCDeath22 with { Volume = 0.15f, PitchRange = (0.9f, 1.1f) }, Projectile.Center);

            Projectile.NewProjectile(
                Projectile.GetSource_FromThis(),
                Projectile.Center,
                Vector2.Zero,
                ModContent.ProjectileType<CrimsonRoseExplosion>(),
                12,
                2f,
                Main.myPlayer,
                ai0: 1,
                ai1: 1,
                ai2: Main.rand.NextFloat(0.35f, 0.5f)
            );
        }
    }
    public override Color? GetAlpha(Color lightColor) {
        return Color.White * Projectile.Opacity;
    }
}
internal sealed class CrimsonRoseExplosion : CorruptRoseExplosion {
    public override string Texture => Assets.Images.Crimson.Items.CrimsonRose.CrimsonRose_Explosion.KEY;
    public override Color? GetAlpha(Color lightColor) {
        return Color.White * Projectile.Opacity;
    }
}