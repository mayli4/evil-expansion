using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Corruption;

public sealed class DevilOWarStingerProjectile : ModProjectile {
    public override string Texture => Assets.Images.Corruption.NPCs.DevilOWar.DevilOWarTentacle.KEY;

    public Player TargetPlayer => Main.player[(int)Projectile.ai[0]];
    public NPC ParentNPC => Main.npc[(int)Projectile.ai[1]];

    public bool AttachedToPlayer { get; private set; }
    public bool IsRetracting;

    private int _stingerDuration;
    private int _healthDrained;
    private int _healthDrainTimer;
    private int health_drain_interval = 30 / (int) (Main.expertMode ? (Main.masterMode ? 2.0f : 1.5f) : 1f);
    private const int health_drain_amount = 15;
    private const float health_return_percentage = 0.75f;

    public override void SetDefaults() {
        Projectile.width = 16;
        Projectile.height = 16;
        Projectile.aiStyle = -1;
        Projectile.friendly = false;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 60 * 60;
        Projectile.netImportant = true;
    }

    public override void AI() {
        if(!ParentNPC.active || ParentNPC.life <= 0 || ParentNPC.type != ModContent.NPCType<DevilOWarNPC>()) {
            Projectile.Kill();
            return;
        }

        if(!TargetPlayer.active || TargetPlayer.dead) {
            IsRetracting = true;
            AttachedToPlayer = false;
        }

        if(IsRetracting) {
            AttachedToPlayer = false;
            Vector2 directionToNPC = Projectile.DirectionTo(ParentNPC.Center);
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, directionToNPC * 20f, 0.1f);
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            if(Projectile.Distance(ParentNPC.Center) < 20f) {
                DespawnIntoDangling();
            }
            return;
        }

        if(!AttachedToPlayer) {
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, Projectile.DirectionTo(TargetPlayer.Center) * 25f, 0.1f);
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            if(Projectile.Hitbox.Intersects(TargetPlayer.Hitbox)) {
                AttachedToPlayer = true;
                Projectile.velocity = Vector2.Zero;
                _stingerDuration = 0;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Camera with { PitchRange = (0.5f, 1f), Volume = 0.8f }, Projectile.position);
            }
        }
        else {
            Projectile.Center = TargetPlayer.Center;
            Projectile.rotation = (ParentNPC.Center - Projectile.Center).ToRotation() + MathHelper.PiOver2;

            _stingerDuration++;

            TargetPlayer.AddBuff(BuffID.Slow, 60);
            if(Main.expertMode) {
                TargetPlayer.AddBuff(BuffID.Weak, 60);
                TargetPlayer.AddBuff(BuffID.Silenced, 60);
            }

            _healthDrainTimer++;
            if(_healthDrainTimer >= health_drain_interval) {
                int actualDrain = Math.Min(health_drain_amount, Math.Max(0, TargetPlayer.statLife - 1));
                if(actualDrain > 0) {
                    TargetPlayer.statLife -= actualDrain;
                    _healthDrained += actualDrain;

                    if(ParentNPC.ModNPC is DevilOWarNPC devilOWarNPC) {
                        devilOWarNPC.TotalLifeDrained += actualDrain;
                    }

                    CombatText.NewText(TargetPlayer.Hitbox, CombatText.DamagedFriendly, actualDrain, false, false);
                    _healthDrainTimer = 0;
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item3 with { PitchRange = (-0.2f, 0.2f), Volume = 0.8f }, Projectile.position);
                }
            }

            if(_stingerDuration >= DevilOWarNPC.STINGER_DURATION_MAX || ParentNPC.Center.Distance(TargetPlayer.Center) >= DevilOWarNPC.CHARGING_RADIUS + 16 * 5) {
                StartRetraction();
            }
        }
    }

    public void StartRetraction() {
        if(!IsRetracting) {
            IsRetracting = true;
            AttachedToPlayer = false;
        }
    }

    private void DespawnIntoDangling() {
        if(ParentNPC.active
            && ParentNPC.ModNPC is DevilOWarNPC devilOWarNPC) {
            if(devilOWarNPC.StingerProjectileId == Projectile.whoAmI) {
                devilOWarNPC.StingerProjectileId = -1;
            }
        }

        Projectile.Kill();
    }


    public override void OnKill(int timeLeft) {
        if(_healthDrained > 0 && TargetPlayer.active) {
            int healthToReturn = (int)(_healthDrained * health_return_percentage);
            if(healthToReturn > 0) {
                int newItemIndex = Item.NewItem(
                    Projectile.GetSource_OnHit(TargetPlayer),
                    ParentNPC.Center,
                    1,
                    1,
                    ModContent.ItemType<DevilOWarHeartPickup>()
                );

                if(newItemIndex != -1) {
                    Main.item[newItemIndex].damage = healthToReturn;
                }

                if(ParentNPC.active && ParentNPC.ModNPC is DevilOWarNPC npc) {
                    npc.TotalLifeDrained -= healthToReturn;
                    npc.TotalLifeDrained = Math.Max(0, npc.TotalLifeDrained);
                }
            }
        }

        if(ParentNPC.active
            && ParentNPC.ModNPC is DevilOWarNPC devilOWarNPC
            && devilOWarNPC.StingerProjectileId == Projectile.whoAmI) {
            devilOWarNPC.StingerProjectileId = -1;
        }
    }

    public override bool OnTileCollide(Vector2 oldVelocity) => false;

    public override bool ShouldUpdatePosition() => !AttachedToPlayer || IsRetracting;

    public override bool PreDraw(ref Color lightColor) => false;
}