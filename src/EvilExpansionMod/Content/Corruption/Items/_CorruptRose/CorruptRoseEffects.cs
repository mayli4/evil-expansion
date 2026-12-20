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

namespace EvilExpansionMod.Content.Corruption;

public class CorruptRosePetals : ModProjectile {
    public override string Texture => Assets.Images.Corruption.Items.CorruptRose.CorruptRose_Petals.KEY;
    private int readingFrameOffset = 0;
    private int MaxTimeLeft = 30;
    public int settlingTimer = 0;
    private readonly HashSet<int> _hitNPCs = [];

    private int dustType = DustID.CursedTorch;
    private Color primaryColor = Color.YellowGreen;
    private Color secondaryColor = Color.Green;

    float maxDetectRadius = 16 * 30f;
    float projSpeed = 16f;
    public override void SetDefaults() {
        Projectile.width = Projectile.height = 18; // Unsure if this is 18 or 20.
        Projectile.alpha = 0;
        Projectile.DamageType = DamageClass.Default;
        Projectile.knockBack = 0f;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 600;
        Projectile.penetrate = 8;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 18;

        Projectile.friendly = true;

        Projectile.aiStyle = -1;
        Main.projFrames[Projectile.type] = 15;
    }
    public override void OnSpawn(IEntitySource source) {
        readingFrameOffset = 5 * (int)Projectile.ai[0]; // 0 = top, 1 = middle, 2 = bottom

        if (Projectile.ai[1] == 1) {
            dustType = DustID.Torch;
            primaryColor = Color.Orange;
            secondaryColor = Color.Red;
            float maxDetectRadius = 16 * 2.5f;
            float projSpeed = 16f;
            Projectile.penetrate = 6;
        }

        MaxTimeLeft = Main.rand.Next(60 * 4, 60 * 10);
        Projectile.timeLeft = MaxTimeLeft;

        Projectile.scale = Projectile.ai[2];

        if(Projectile.ai[0] == 2 && Projectile.ai[2] <= 0.9f) { // I don't want to shrink the small variant, that would be stupid
            Projectile.scale = 0.9f;
        }
    }
    public override bool OnTileCollide(Vector2 oldVelocity) {
        float slowFactor = 0.15f;

        if(Projectile.velocity.X != oldVelocity.X) {
            Projectile.velocity.X = -oldVelocity.X * slowFactor;
        }

        if(Projectile.velocity.Y != oldVelocity.Y) {
            Projectile.velocity.Y = oldVelocity.Y * slowFactor;
        }
        if(Math.Abs(Projectile.velocity.X) < slowFactor || Math.Abs(Projectile.velocity.X) < slowFactor) {
            settlingTimer++;
            Projectile.velocity *= 0f;
        }
        Projectile.velocity *= 0.8f;

        if(settlingTimer >= 15 && settlingTimer <= 30) {
            Projectile.velocity.Y = 0.2f;
        }
        //Main.NewText("settlingTimer" + settlingTimer, Microsoft.Xna.Framework.Color.White);
        return false;
    }
    private int swayTimer;
    public override void AI() {
        AnimateProjectile();
        Lighting.AddLight(Projectile.Center, 0.1f, 0.05f, 0.0f);
        //Main.NewText("Projectile.Opacity" + Projectile.Opacity, Microsoft.Xna.Framework.Color.White);
        //Main.NewText("Projectile.Center" + Projectile.Center, Microsoft.Xna.Framework.Color.White);

        if(settlingTimer >= 60 * 3 && Projectile.timeLeft > 60) {
            Projectile.timeLeft = 60;
        }

        if(Projectile.timeLeft <= 60f) {
            Projectile.Opacity = MathHelper.Lerp(1, 0, (60f - Projectile.timeLeft) / 60f); // Timeleft = 60, Opacity = 1, Timeleft = 0, Opacity = 0,
        }
        else if(Projectile.alpha > 0) {
            Projectile.alpha -= 5;
            Projectile.velocity.X += Main.rand.NextFloat(-0.1f, 0.1f);
        }

        if(Projectile.velocity.Y < 2.5f && settlingTimer <= 0) {
            Projectile.velocity.Y += 0.05f;
        }

        swayTimer++;
        Vector2 perpendicular = Projectile.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
        float sway = MathF.Sin(swayTimer * 0.08f) * 0.08f;
        Projectile.velocity += perpendicular * sway;
        Projectile.velocity.X += Main.windSpeedCurrent * 0.07f;
        
        if(settlingTimer >= 20) {
            Projectile.rotation = MathHelper.Lerp(Projectile.rotation, MathHelper.ToRadians(135), 0.8f);
        }
        else if(Projectile.velocity.Y < 0) {
            Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver4;
        }
        else {
            Projectile.rotation += (Projectile.velocity.ToRotation() - MathHelper.PiOver4) * 0.1f;
        }

        if(MaxTimeLeft - Projectile.timeLeft > 60f * 1 && settlingTimer <= 6) { // Projectile has existed for a bit
            NPC targetNPC = FindClosestNPC(maxDetectRadius);
            if(targetNPC != null) {
                Vector2 toTarget = targetNPC.Center - Projectile.Center;
                if(toTarget != Vector2.Zero) {
                    toTarget.Normalize();
                }
                Vector2 desiredVelocity = toTarget * projSpeed;
                float turnSpeed = 0.015f;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, desiredVelocity, turnSpeed); // Swerve to hit target
                //Projectile.velocity = (Projectile.velocity * Main.rand.NextFloat(15.5f, 15.7f) + desiredVelocity) / 16f; // Swerve to hit target
            }
        }

        if(Main.rand.NextBool(10) && settlingTimer <= 0) {
            DustAndParticles();
        }
    }
    private void DustAndParticles() {
        Dust.NewDust(
                Projectile.position,
                Projectile.width,
                Projectile.height,
                dustType,
                newColor: Main.rand.NextFromList(primaryColor, secondaryColor) * Projectile.Opacity,
                Scale: Main.rand.NextFloat(0.2f, 0.7f)
            );

        var dir = Projectile.velocity != Vector2.Zero
            ? -Vector2.Normalize(Projectile.velocity)
            : -Vector2.UnitY;

        float coneAngle = Main.rand.NextFloat(-0.3f, 0.3f);
        float backwardSpeed = Main.rand.NextFloat(0.5f, 2f);

        var spawnPosition = Projectile.Center - (Projectile.velocity * 0.5f) + Main.rand.NextVector2Circular(4f, 4f);

        var flame = DustFlameParticle.RequestNew(
            spawnPosition,
            dir.RotatedBy(coneAngle) * backwardSpeed,
            primaryColor * Projectile.Opacity,
            secondaryColor * Projectile.Opacity,
            Main.rand.NextFloat(0.1f, 0.5f),
            Main.rand.Next(18, 28)
        );

        flame.LossPerFrame = 0.06f;
        flame.Swirly = true;
        flame.ApplyLighting = true;

        ParticleEngine.PARTICLES.Add(flame);
    }
    private NPC FindClosestNPC(float maxDetectDistance) {
        NPC closestNPC = null;
        float sqrMaxDetectDistance = maxDetectDistance * maxDetectDistance;

        // Whip prio
        if(Projectile.OwnerMinionAttackTargetNPC != null) {
            NPC markedNPC = Projectile.OwnerMinionAttackTargetNPC;
            if(markedNPC.CanBeChasedBy() && !_hitNPCs.Contains(markedNPC.whoAmI)) {
                float sqrDist = Vector2.DistanceSquared(markedNPC.Center, Projectile.Center);
                if(sqrDist < sqrMaxDetectDistance) {
                    return markedNPC;
                }
            }
        }
        // Closest non-pierced enemy
        for(int k = 0; k < Main.maxNPCs; k++) {
            NPC target = Main.npc[k];
            if(target.CanBeChasedBy() && !_hitNPCs.Contains(target.whoAmI)) {
                float sqrDistanceToTarget = Vector2.DistanceSquared(target.Center, Projectile.Center);
                if(sqrDistanceToTarget < sqrMaxDetectDistance) {
                    sqrMaxDetectDistance = sqrDistanceToTarget;
                    closestNPC = target;
                }
            }
        }
        // If all enemies hit, circle back
        if(closestNPC == null && _hitNPCs.Count > 0 && swayTimer % (60 * 5) == 0) {
            _hitNPCs.Clear();
        }
        return closestNPC;
    }
    private const int FrameCount = 5;
    private void AnimateProjectile() {
        int frameDuration = 3 - (int)(Projectile.velocity.ToRotation() - MathHelper.PiOver4);
        if(settlingTimer <= 6) {
            Projectile.frameCounter++;
            if(Projectile.frameCounter >= frameDuration) {
                Projectile.frame++;
                Projectile.frameCounter = 0;
                if(Projectile.frame >= FrameCount + readingFrameOffset) {
                    Projectile.frame = readingFrameOffset; // Reset animation
                }
            }
        }
    }
    public override void PostDraw(Color lightColor) {

        float shineeFade = Math.Min((float)(Projectile.timeLeft) / MaxTimeLeft, 1);
        float shineFade = MathF.Pow(shineeFade, 10f);
        Color shineColor = primaryColor;
        //Main.NewText("Projectile.timeLeft" + Projectile.timeLeft, Microsoft.Xna.Framework.Color.White);
        //Main.NewText("shineFade" + shineFade, Microsoft.Xna.Framework.Color.White);

        if(shineFade > 0) { // Spawn shine
            Texture2D texture = TextureAssets.Extra[ExtrasID.ThePerfectGlow].Value;
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, shineColor with { A = 0 } * shineFade, 0, texture.Size() / 2, 0.65f - shineFade, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, Color.White with { A = 0 } * shineFade * 0.5f, 0, texture.Size() / 2, 0.5f - shineFade, SpriteEffects.None, 0);

            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, shineColor with { A = 0 } * shineFade, MathHelper.PiOver2, texture.Size() / 2, 0.25f - shineFade, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, Color.White with { A = 0 } * shineFade * 0.5f, MathHelper.PiOver2, texture.Size() / 2, 0.3f - shineFade, SpriteEffects.None, 0);
        }
    }
}
public class CorruptRoseExplosion : ModProjectile {
    public override string Texture => Assets.Images.Corruption.Items.CorruptRose.CorruptRose_Explosion.KEY;
    private int dustType1 = DustID.CursedTorch;
    private int dustType2 = DustID.Corruption;
    public override void SetDefaults() {
        Projectile.width = 52;
        Projectile.height = 52;
        Projectile.DamageType = DamageClass.Default;
        Projectile.knockBack = 0f;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 30;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        CooldownSlot = 0;

        Projectile.aiStyle = -1;
        Main.projFrames[Projectile.type] = 5;
    }
    public override void OnSpawn(IEntitySource source) {
        if(Projectile.ai[0] == 1) {
            Projectile.friendly = true;
        }
        else {
            Projectile.friendly = false;
        }
        if(Projectile.ai[1] == 1) {
            dustType1 = DustID.Torch;
            dustType2 = DustID.Blood;
}

        Projectile.scale = Projectile.ai[2];
    }
    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
        overPlayers.Add(index);
    }
    public override void AI() {
        // Visuals: Create dust explosion effects here
        for(int i = 0; i < 6; i++) {
            Vector2 direction = Main.rand.NextVector2CircularEdge(1f, 1f) * Projectile.ai[2];
            float speed = Main.rand.NextFloat(2f, 8f) * Projectile.ai[2];
            Dust dust = Dust.NewDustPerfect(
                Projectile.Center + direction * 12f,
                dustType1,
                direction * speed,
                default,
                default,
                Main.rand.NextFloat(0.8f, 2f) * Projectile.ai[2]
            );
            dust.noGravity = true;
            Vector2 direction2 = Main.rand.NextVector2CircularEdge(1f, 1f) * Projectile.ai[2];
            float speed2 = Main.rand.NextFloat(2f, 12f) * Projectile.ai[2];
            Dust dust2 = Dust.NewDustPerfect(
                Projectile.Center + direction * 12f,
                dustType2,
                direction * speed,
                default,
                default,
                Main.rand.NextFloat(0.8f, 1.5f) * Projectile.ai[2]
            );
            dust2.noGravity = true;
        }
        Lighting.AddLight(Projectile.Center, 0.1f, 0.1f, 0.0f);
        AnimateProjectile();
    }
    private const int FrameCount = 7;
    private void AnimateProjectile() {
        int frameDuration = 2;
        Projectile.frameCounter++;
        if(Projectile.frameCounter >= frameDuration) {
            Projectile.frame++;
            Projectile.frameCounter = 0;
            if(Projectile.frame >= FrameCount) {
                Projectile.active = false;
            }
        }
    }
}

public class CorruptRoseBuff : ModBuff {
    public override string Texture => Assets.Images.Corruption.Items.CorruptRose.CorruptRose_Buff.KEY;

    public override void SetStaticDefaults() {
        Main.debuff[Type] = false;
        Main.pvpBuff[Type] = true;
        Main.buffNoSave[Type] = true; //THE MOST IMPORTANT PROPERTY for this debuff
        Main.buffNoTimeDisplay[Type] = false;
    }
    public override void Update(Terraria.Player player, ref int buffIndex) {
        player.moveSpeed += 1f;

        if(Main.rand.NextBool(3)) {
            int dust = Dust.NewDust(player.position, player.width, player.height, DustID.CursedTorch, 0f, 0f, 100, new Color(200, 200, 0), 1.2f);
            Main.dust[dust].noGravity = true;
            Main.dust[dust].velocity *= 0.2f;
        }
    }
}