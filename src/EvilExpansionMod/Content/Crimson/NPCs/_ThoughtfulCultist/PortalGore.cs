using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Utilities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Crimson;

public class PortalGore : ModProjectile {
    public override string Texture => Assets.Images.Crimson.NPCs.ThoughtfulCultist.PortalGore1.KEY;

    public override void SetDefaults() {
        Projectile.width = 45;
        Projectile.height = 140;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 200;

        Projectile.aiStyle = -1;
    }

    public override void OnSpawn(IEntitySource source) {
        Projectile.ai[0] = Main.rand.Next(1, 10);
        Projectile.netUpdate = true;

        var (width, height) = (int)Projectile.ai[0] switch
        {
            1 => (18, 18),
            2 => (22, 22),
            3 => (30, 30),
            4 => (40, 40),
            5 => (20, 20),
            6 => (20, 20),
            7 => (10, 10),
            8 => (40, 40),
            _ => (40, 40),
        };
        Projectile.Resize(width, height);
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
        target.AddBuff(BuffID.Ichor, 60 * 10);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) {
        target.AddBuff(BuffID.Ichor, 60 * 10);
    }
    public override void AI() {
        Projectile.velocity.Y += 0.2f;
        Projectile.rotation += MathF.Sign(Projectile.velocity.X) * 0.1f;

        if(Main.rand.NextBool(5)) {
            Dust dust = Dust.NewDustPerfect(
                 Main.rand.NextVector2FromRectangle(Projectile.Hitbox),
                 DustID.Ichor,
                 Projectile.velocity + Main.rand.NextVector2Circular(1f, 1f) * Main.rand.NextFloat(0.5f, 3f),
                 Main.rand.Next(20, 200),
                 default,
                 Main.rand.NextFloat(0.5f, 2f)
            );
            dust.noGravity = true;
        }
        if(Main.rand.NextBool(5)) {
            Dust dust = Dust.NewDustPerfect(
                 Main.rand.NextVector2FromRectangle(Projectile.Hitbox),
                 DustID.Torch,
                 Projectile.velocity + Main.rand.NextVector2Circular(1f, 1f) * Main.rand.NextFloat(0.5f, 3f),
                 Main.rand.Next(20, 200),
                 default,
                 Main.rand.NextFloat(0.5f, 1f)
            );
            dust.noGravity = true;
        }
    }
    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
        overPlayers.Add(index);
    }

    public override bool PreDraw(ref Color lightColor) {
        var texture = ModContent.Request<Texture2D>(
            $"{nameof(EvilExpansionMod)}/Assets/Images/Crimson/NPCs/ThoughtfulCultist/PortalGore{(int)Projectile.ai[0]}",
            AssetRequestMode.ImmediateLoad
        ).Value;

        var outlineColor = Color.Red.MultiplyRGB(lightColor);
        Graphics.Begin()
            .DrawTexture(new()
            {
                Texture = texture,
                Position = Projectile.Center - Main.screenPosition,
                Color = lightColor,
                Rotation = Projectile.rotation,
                Origin = texture.Size() / 2f,
            })
            .ApplyOutline(outlineColor * 0.9f)
            .ApplyOutline(outlineColor * 0.6f)
            .End();

        return false;
    }
}