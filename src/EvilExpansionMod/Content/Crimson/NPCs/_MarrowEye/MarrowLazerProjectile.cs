using Daybreak.Common.Rendering;
using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Content.Particles;
using EvilExpansionMod.Utilities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Utilities;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Crimson;

public class MarrowLazerProjectile : ModProjectile {
    public override string Texture => Assets.Images.Crimson.NPCs.MarrowEye.MarrowEyeNPC.KEY;
    static float DifficultyScaler => Main.expertMode ? (Main.masterMode ? 3f : 2f) : 1f;
    public static readonly int DisappearFrames = 30;

    //Color mainColor = new(18, 0, 27);
    //Color secondaryColor = new(26, 23, 145);
    //Color highlightColor = new(255, 10, 255);

    Color mainColor = new(27, 20, 48);
    Color secondaryColor = new(76, 32, 83);
    Color highlightColor = new(148, 52, 139);

    //Color mainColor = new(21, 8, 30);
    //Color secondaryColor = new(253, 60, 179);
    //Color highlightColor = new(255, 215, 240);

    int hitCd;

    float Scale {
        get {
            var scale = 0.025f;
            if(Projectile.timeLeft <= DisappearFrames * 2f) {
                scale += MathF.Sin(MathF.PI * Projectile.timeLeft / (DisappearFrames * 2f)) * 0.975f;
            }

            return scale;
        }
    }

    private SlotId loopSoundSlot = SlotId.Invalid;

    public static float LaserLoopVolume => 1f; // Ranges from 0 to 1
    public static float LaserCloseVolume => 1.0f;

    public static SoundStyle LaserLoopSound => new(Assets.Sounds.MarrowEye.MarrowEyeLoop.KEY)
    {
        IsLooped = true,
        Volume = LaserLoopVolume,
        PitchVariance = 0f,
    };

    public static SoundStyle LaserCloseSound => new(Assets.Sounds.MarrowEye.MarrowEyeClose.KEY)
    {
        Volume = LaserCloseVolume,
        PitchVariance = 0f,
    };

    public override void SetDefaults() {
        Projectile.width = 0;
        Projectile.height = 0;
        Projectile.aiStyle = -1;
        Projectile.friendly = false;
        Projectile.hostile = false;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = false;
        Projectile.timeLeft = DisappearFrames * 2 + 40;
    }

    public override bool ShouldUpdatePosition() => false;

    public override void AI() {
        var hitPoint = Projectile.position + Projectile.velocity * 8f;
        var lightColor = secondaryColor * 0.005f * Scale;

        if(Projectile.timeLeft == DisappearFrames) {
            SoundEngine.PlaySound(LaserCloseSound, Projectile.position);
        }

        if(Projectile.timeLeft < DisappearFrames * 2) {
            if(!SoundEngine.TryGetActiveSound(loopSoundSlot, out var activeSound)) {
                if(Projectile.timeLeft > DisappearFrames) {
                    loopSoundSlot = SoundEngine.PlaySound(LaserLoopSound, Projectile.position);
                }
            }
            else {
                activeSound.Position = Projectile.position;

                if(Projectile.timeLeft <= DisappearFrames) {
                    float fadeProgress = (float)Projectile.timeLeft / DisappearFrames;
                    activeSound.Volume = LaserLoopVolume * fadeProgress;
                }
                else {
                    activeSound.Volume = LaserLoopVolume;
                }
            }
        }

        //Main.NewText("Scale" + Scale, Microsoft.Xna.Framework.Color.White);
        //Main.NewText("Projectile.timeLeft" + Projectile.timeLeft, Microsoft.Xna.Framework.Color.White);
        Lighting.AddLight(Projectile.position, 4 * Scale, 0.5f * Scale, 4 * Scale);
        //Lighting.AddLight(hitPoint, 3 * Scale, 0 * Scale, 3 * Scale);
        //Lighting.AddLight(hitPoint, 15 * lightColor.R, lightColor.G, 15 * lightColor.B);

        for(var i = 0; i < 400; i++) {
            if(Collision.SolidCollision(hitPoint, 1, 1)) break;

            var foundPlayerCollision = false;
            foreach(var player in Main.ActivePlayers) {
                if(player.Hitbox.Contains((int)hitPoint.X, (int)hitPoint.Y)) {
                    if(Main.netMode != NetmodeID.MultiplayerClient && Projectile.timeLeft < DisappearFrames * 2 && hitCd <= 0) {
                        player.Hurt(new Player.HurtInfo
                        {
                            SoundDisabled = true,
                            DamageSource = PlayerDeathReason.ByProjectile(player.whoAmI, Projectile.whoAmI),
                            Damage = (int)(15 * DifficultyScaler),
                            HitDirection = MathF.Sign(player.Center.X - Projectile.position.X),
                        });
                        hitCd = 3;
                    }

                    foundPlayerCollision = true;
                    break;
                }
            }
            if(foundPlayerCollision) break;
            hitPoint += Projectile.velocity * 8f;
        }
        Lighting.AddLight(hitPoint, 3 * Scale, 0 * Scale, 3 * Scale);
        Projectile.scale = (hitPoint - Projectile.position).Length();

        if(Projectile.timeLeft < DisappearFrames * 2 && Main.rand.NextBool(5)) {
            var ember = GlowEmberParticle.NewParticle(
               hitPoint + Main.rand.NextVector2Unit() * 5f,
               Main.rand.NextVector2Unit() * Main.rand.NextFloat(4.2f, 7.5f),
               Main.rand.NextFloat(0.25f, 1.5f),
               secondaryColor,
               highlightColor);

            ember.Randomness *= 2f;
            ember.LossPerSecond *= 2f;
            ParticleEngine.PARTICLES.Add(ember);
        }

        var ember2 = GlowEmberParticle.NewParticle(
           Projectile.Center + Main.rand.NextVector2Unit() * 10f + Projectile.velocity * Projectile.scale * Main.rand.NextFloat(),
           Projectile.velocity * 5f,
           Main.rand.NextFloat(0.5f, 0.75f),
           highlightColor,
           highlightColor);

        ember2.Randomness *= 2f;
        ember2.LossPerSecond *= 2f;
        ember2.Gravity = Vector2.Zero;

        ParticleEngine.PARTICLES.Add(ember2);

        if(hitCd > 0) hitCd--;
    }

    public override void OnKill(int timeLeft) {
        if(SoundEngine.TryGetActiveSound(loopSoundSlot, out var activeSound)) {
            activeSound.Stop();
        }
    }

    public override bool PreDraw(ref Color lightColor) {
        var rotation = Projectile.velocity.ToRotation();

        var glowTexture = Assets.Images.Sample.Glow1.Asset.Value;
        var glowBallTexture = Assets.Images.Sample.GlowBall.Asset.Value;
        var starTexture = Assets.Images.Sample.Star1.Asset.Value;
        var starTexture2 = Assets.Images.Sample.Star3.Asset.Value;

        var texture0 = Assets.Images.Sample.Trail2.Asset.Value;
        var texture1 = Assets.Images.Sample.PortalNoise.Asset.Value;
        var effect = Assets.Shaders.Pixel.MarrowLaser.Asset.Value;
        var Eyeglow = Assets.Images.Crimson.NPCs.MarrowEye.MarrowEyeIrisGlow.Asset.Value;
        Graphics.BeginPixelated(Graphics.WorldTransformMatrix)
            .SetEffectParams(
                effect,
                ("uLength", Projectile.scale),
                ("uColor1", highlightColor),
                ("uColor2", secondaryColor),
                ("uColor3", mainColor),
                ("uTime", Main.GameUpdateCount * 0.05f),
                ("uStepThreshold", 0.09f + 0.05f * Scale),
                ("uStepColor1", 0.6f),
                ("uStepColor2", 0.03f),
                ("uPulseSpeed", 5f),
                ("uPulseFreq", 2.67f),
                ("uPulseSize", 0.08f))
            .SetSamplerState(0, SamplerState.LinearWrap)
            .SetTexture(1, texture1, SamplerState.LinearWrap)
            .SetBlendState(BlendState.AlphaBlend)



            .DrawTexture(new()
            {
                Texture = texture0,
                Position = Projectile.position,
                Color = Color.White * Scale,
                Rotation = rotation,
                Origin = new Vector2(0, texture0.Height / 2f),
                Scale = new Vector2(
                    Projectile.scale / texture0.Width,
                    Scale * 92f / texture0.Height),
                SpriteEffects = SpriteEffects.None,
                Effect = effect,
            })
                        .DrawTexture(new()
            {
                Texture = Eyeglow,
                Position = Projectile.Center ,
                Color = Color.White * Scale,
                Rotation = rotation,
                Origin = new Vector2(10, 8),
                Scale = new Vector2(
                    Scale / 1,
                    Scale / 1),
                SpriteEffects = SpriteEffects.None,
                Effect = null,
            })
            .ApplyOutline(new Color(236, 80, 218) * Scale)
            .ApplyOutline(new Color(255, 250, 250) * Scale * 0.9f)
            .ApplyOutline(new Color(236, 80, 218) * Scale * 0.4f)
            .ApplyBloom(0.05f)
            .End();

        Main.spriteBatch.End(out var ss);
        Main.spriteBatch.Begin(ss with { BlendState = BlendState.Additive });

        Main.spriteBatch.Draw(
            glowTexture,
            Projectile.position - Main.screenPosition,
            null,
            highlightColor * 0.6f,
            rotation,
            glowTexture.Size() / 2f,
            Scale * 0.1f + Main.rand.NextFloat() * 0.05f,
            SpriteEffects.None,
            0f
        );

        Main.spriteBatch.Draw(
            starTexture,
            Projectile.position - Main.screenPosition,
            null,
            highlightColor,
            0.32f + Main.rand.NextFloat() * 0.1f,
            starTexture.Size() / 2f,
            Scale * 0.2f + Main.rand.NextFloat() * 0.25f,
            SpriteEffects.None,
            0f
        );

        Main.spriteBatch.Draw(
            glowBallTexture,
            Projectile.position - Main.screenPosition,
            null,
            highlightColor * 0.25f,
            0.32f + Main.rand.NextFloat() * 0.1f,
            glowBallTexture.Size() / 2f,
            Scale * 0.3f + Main.rand.NextFloat() * 0.075f,
            SpriteEffects.None,
            0f
        );

        Main.spriteBatch.Draw(
            glowTexture,
            Projectile.position + Projectile.velocity * Projectile.scale / 2f - Main.screenPosition,
            null,
            highlightColor * 0.4f,
            rotation,
            glowTexture.Size() / 2f,
            new Vector2(0.6f + Projectile.scale / glowTexture.Width, Scale * 0.175f),
            SpriteEffects.None,
            0f
        );

        var endPosition = Projectile.position + Projectile.velocity * Projectile.scale;

        Main.spriteBatch.Draw(
            glowTexture,
            endPosition - Main.screenPosition,
            null,
            highlightColor * 0.6f,
            rotation,
            glowTexture.Size() / 2f,
            Scale * 0.2f + Main.rand.NextFloat() * 0.05f,
            SpriteEffects.None,
            0f
        );

        Main.spriteBatch.Draw(
            starTexture2,
            endPosition - Main.screenPosition,
            null,
            highlightColor,
            0.52f,
            starTexture.Size() / 2f,
            Scale * 0.1f + Main.rand.NextFloat() * 0.25f,
            SpriteEffects.None,
            0f
        );

        Main.spriteBatch.Draw(
            glowTexture,
            Projectile.position - Main.screenPosition,
            null,
            secondaryColor * (0.45f * Scale),
            0f,
            glowTexture.Size() / 2f,
            Scale * 1.4f, // Increase to 2.0f+ for an even wider, softer fade
            SpriteEffects.None,
            0f
        );

        Main.spriteBatch.EndBegin(ss);

        return false;
    }
}
