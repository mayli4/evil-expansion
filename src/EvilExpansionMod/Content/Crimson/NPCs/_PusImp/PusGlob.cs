using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Content.Dusts;
using EvilExpansionMod.Content.Particles;
using EvilExpansionMod.Utilities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Crimson;

public sealed class PusGlob : ModProjectile {
    public override string Texture => Assets.Images.Crimson.NPCs.PusImp.PusGlob.KEY;

    private Vector2[] _trailPositions;
    private bool hasCollided = false;
    public ref float SpawnedByGrub => ref Projectile.ai[1];

    public override void SetDefaults() {
        Projectile.width = 12;
        Projectile.height = 12;
        Projectile.aiStyle = -1;
        Projectile.friendly = false;
        Projectile.hostile = true;
        Projectile.penetrate = 1;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = false;
        Projectile.timeLeft = 1180;
        Projectile.alpha = 0;
    }

    public override void OnSpawn(IEntitySource source) {
        Projectile.scale = Main.rand.NextFloat(1f, Projectile.ai[2]);
        Projectile.Resize((int)(Projectile.width * Projectile.scale), (int)(Projectile.height * Projectile.scale));

        Projectile.netUpdate = true;
    }

    public override void AI() {
        Lighting.AddLight(Projectile.Center, 0.3f, 0.3f, 0f);
        Projectile.velocity.Y += 0.3f;
        if(Projectile.velocity.Y > 0) {
            Projectile.velocity.Y *= 1.02f;
            Projectile.velocity.X *= 1.01f;
        }
        Projectile.velocity.X *= 0.99f;

        Projectile.rotation += Projectile.velocity.Length() * 0.05f * Projectile.direction;

        if(Projectile.timeLeft < 30) {
            Projectile.alpha = (int)MathHelper.Lerp(0, 255, (30f - Projectile.timeLeft) / 30f);
        }

        _trailPositions ??= [.. Enumerable.Repeat(Projectile.Center, Main.rand.Next(9, 13))];
        var i = _trailPositions.Length - 1;
        while(i > 0) {
            _trailPositions[i] = _trailPositions[i - 1];
            i -= 1;
        }
        _trailPositions[0] = Projectile.Center + Projectile.velocity;

        if(Projectile.lavaWet && Projectile.timeLeft > 4) {
            // Soo... timeleft = 0 leads to fizzle, higher values lead to splat (ref below)
            Projectile.timeLeft = 4;
        }
    }
    public override void OnKill(int timeLeft) {
        if(SpawnedByGrub == 1f) {
            NPC.NewNPC(
                Projectile.GetSource_FromThis(),
                (int)Projectile.Center.X + Main.rand.Next(-10, 10),
                (int)Projectile.Center.Y + Main.rand.Next(-10, 10),
                ModContent.NPCType<PusImpNPC>()
            );
            SoundEngine.PlaySound(SoundID.Item16 with { PitchRange = (-1.5f, -0.5f) }, Projectile.position);
        }
        if(Projectile.lavaWet) {
            
            SoundEngine.PlaySound(SoundID.LiquidsWaterLava with { PitchVariance = 0.5f }, Projectile.position);
            for(int i = 0; i < 4; i++) {
                var dustPos = Projectile.position + Main.rand.NextVector2Circular(10f, 60f) + new Vector2(0f, -5f);
                var dustVelocity = -Vector2.UnitY * Main.rand.NextFloat(30f, 600f)
                    + Projectile.position.DirectionTo(dustPos) * 5f;

                var dustColorStart = new Color(133, 122, 94);
                var dustColorFade = dustColorStart * 0.4f;

                var newDustData = new Smoke.Data()
                {
                    InitialLifetime = 40,
                    ElapsedFrames = 0,
                    InitialOpacity = 0.8f,
                    ColorStart = dustColorStart,
                    ColorFade = dustColorFade,
                    Spin = 0.03f,
                    InitialScale = Main.rand.NextFloat(0.3f, 1.0f)
                };

                var newDust = Dust.NewDustPerfect(
                    dustPos,
                    ModContent.DustType<Smoke>(),
                    dustVelocity,
                    0,
                    newColor: Color.White,
                    newDustData.InitialScale
                );

                newDust.customData = newDustData;
                int dustIndex = Dust.NewDust(
                    dustPos,
                    Projectile.width,
                    Projectile.height,
                    DustID.Smoke,
                    Main.rand.NextFloat(-3f, 3f),
                    Main.rand.NextFloat(-7f, 0f),
                    (int)Main.rand.NextFloat(0f, 100f),
                    default,
                    Main.rand.NextFloat(0.5f, 1.5f)
                );
            }
        }
        else {
            SoundEngine.PlaySound(SoundID.NPCHit18 with { Volume = 0.4f, Pitch = Main.rand.NextFloat(-0.8f, 0.1f) }, Projectile.position);
            for(int i = 0; i < 20; i++) {
                Dust dust = Dust.NewDustDirect(
                    Projectile.position + Vector2.UnitY * 8f,
                    Projectile.width,
                    Projectile.height,
                    DustID.PirateStaff,
                    0f,
                    0f,
                    Main.rand.Next(150, 200),
                    default,
                    Main.rand.NextFloat(0.5f, 2f)
                );
                dust.velocity *= Main.rand.NextFloat(0.5f, 2f);
                dust.noGravity = true;
            }
        }
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
        //SpawnPusCreep();
    }

    public override bool OnTileCollide(Vector2 oldVelocity) {
        if(!Projectile.lavaWet && Projectile.timeLeft < 4) {
            SoundEngine.PlaySound(SoundID.Item17, Projectile.position);
            SoundEngine.PlaySound(SoundID.Item151 with { Volume = 0.1f, Pitch = Main.rand.NextFloat(1f, 2f) }, Projectile.position);
            SpawnPusCreep();
        }
        //if(SpawnedByGrub == 1f) {
        //    NPC.NewNPC(
        //        Projectile.GetSource_FromThis(),
        //        (int)Projectile.Center.X + Main.rand.Next(-10, 10),
        //        (int)Projectile.Center.Y + Main.rand.Next(-10, 10),
        //        ModContent.NPCType<PusImpNPC>()
        //    );
        //    SoundEngine.PlaySound(SoundID.Item16, Projectile.position);
        //}

        if(!hasCollided) {
            hasCollided = true;
            Projectile.timeLeft = 5;
        }
        if (Projectile.timeLeft < 4) Projectile.velocity = Vector2.Zero;
        return false;
    }

    private void SpawnPusCreep() {
        Projectile.NewProjectile(
            Projectile.GetSource_FromThis(),
            Projectile.Bottom,
            Vector2.Zero,
            ModContent.ProjectileType<PusCreepProjectile>(),
            Projectile.damage / 2,
            0f,
            Main.myPlayer
        );
    }

    public override bool PreDraw(ref Color lightColor) {
        var trailEffect = Assets.Shaders.Pixel.CursedSpiritFire.Asset.Value;

        //var color = new Color(98, 90, 40).MultiplyRGB(lightColor);
        //var outlineColor = new Color(161, 131, 78).MultiplyRGB(lightColor);

        //var middleColor = Color.Lerp(color, Color.Black, 0.3f);

        var outlineColor = new Color(161, 131, 78).MultiplyRGB(lightColor);
        var middleColor = new Color(98, 90, 40).MultiplyRGB(lightColor);
        var color = Color.Lerp(middleColor, Color.Black, 0.2f);

        Color glowColor = Color.White * 0.3f;

        Graphics.BeginPixelated(Graphics.WorldTransformMatrix)
            .SetTexture(0, Assets.Images.Sample.Noise2.Asset.Value)
            .SetTexture(1, Assets.Images.Sample.Noise2.Asset.Value)
            .SetEffectParams(
                trailEffect,
                ("uTime", 0.0075f * Main.GameUpdateCount + Projectile.whoAmI * 34.432f),
                ("uStepY", 0.176f),
                ("uColor1", middleColor),
                ("uColor2", color),
                ("uStepColor", 0.07f),
                ("uScale", 0.5f))
            .DrawTrail(
                _trailPositions,
                10f * Projectile.scale,
                Color.White,
                trailEffect)
            .DrawTexture(new()
            {
                Texture = Assets.Images.Misc.Circle.Asset.Value,
                Position = Projectile.Center,
                Color = color,
                Origin = 16f * Vector2.One,
                Scale = Vector2.One * 0.185f * Projectile.scale,
            })
            .ApplyOutline(outlineColor)
            .End();

        return false;
    }
}

public sealed class PusCreepProjectile : ModProjectile, ITileMask {
    public override string Texture => Assets.Images.Crimson.NPCs.PusImp.PusGlob.KEY;

    private const int lifetime = 165;

    public float Scale => Utils.GetLerpValue(2f, 8f, Math.Abs(Projectile.ai[0]), true);

    public override void SetDefaults() {
        Projectile.width = 34;
        Projectile.height = 10;
        Projectile.penetrate = -1;
        Projectile.timeLeft = lifetime;
        Projectile.tileCollide = false;
        Projectile.hide = true;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.alpha = 255;
    }
    public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers) {
        // No KB?
        modifiers.Knockback *= 0.5f;
    }
    public override void AI() {
        Lighting.AddLight(Projectile.Center, 0.3f, 0.3f, 0f);

        if(Projectile.timeLeft > lifetime - 15) {
            float fadeInProgress = (lifetime - Projectile.timeLeft) / 15f;
            Projectile.alpha = (int)MathHelper.Lerp(255, 0, fadeInProgress);
        }
        else if(Projectile.timeLeft <= 90) {
            float fadeOutProgress = (90f - Projectile.timeLeft) / 90f;
            Projectile.alpha = (int)MathHelper.Lerp(0, 255, fadeOutProgress);
        }
        else {
            Projectile.alpha = 0;
        }

        if(Main.rand.NextBool(15)) {
            var particle = SmokeParticle.Pool.RequestParticle();

            Vector2 randomVelocity = new Vector2(
                Main.rand.NextFloat(-1.5f, 1.5f),
                Main.rand.NextFloat(-2f, -0.5f)
            );

            Color smokeColor = Color.Lerp(Color.White, Color.Black, Main.rand.NextFloat()) * 0.5f;
            float scale = Main.rand.NextFloat(0.2f, 1.0f);
            int lifetime = Main.rand.Next(20, 40);

            particle.Spawn(Projectile.position - Main.rand.NextVector2Circular(10, 0), randomVelocity, smokeColor, scale, lifetime);
        }
        if(Main.rand.NextBool(10)) {
            Dust dust = Dust.NewDustDirect(
                Projectile.position,
                Projectile.width,
                Projectile.height,
                DustID.Dirt,
                0f,
                -2f,
                Main.rand.Next(100, 200),
                default,
                Main.rand.NextFloat(0.5f, 1f)
            );
            dust.velocity *= Main.rand.NextFloat(0.2f, 0.8f);
        }
    }

    public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac) {
        fallThrough = false;

        return base.TileCollideStyle(ref width, ref height, ref fallThrough, ref hitboxCenterFrac);
    }

    public void DrawTileMask(SpriteBatch spriteBatch) {
        var tex = Assets.Images.Crimson.NPCs.PusImp.PusCreepSplat.Asset.Value;
        var color = Lighting.GetColor(Projectile.Center.ToTileCoordinates()) * ((255 - Projectile.alpha) / 255f);
        var scale = new Vector2(1f + Scale * 0.6f, 1f);

        var drawOffsetY = 0f;

        if(Projectile.timeLeft < 90 && Projectile.timeLeft > 30) {
            float extendProgress = Utils.GetLerpValue(90f, 30f, Projectile.timeLeft, true);
            float currentExtendAmount = extendProgress * 0.5f;
            scale.Y += currentExtendAmount;

            drawOffsetY = (tex.Height / 2f) * currentExtendAmount * scale.X;
        }

        var finalDrawOffset = new Vector2(0, 11 + drawOffsetY);

        spriteBatch.Draw(
            tex,
            Projectile.Center - Main.screenPosition + finalDrawOffset,
            null,
            color,
            Projectile.rotation,
            tex.Size() / 2f,
            scale,
            SpriteEffects.None,
            0f
        );
    }
}