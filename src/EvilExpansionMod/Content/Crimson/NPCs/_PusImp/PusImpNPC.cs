using EvilExpansionMod.Content.Biomes;
using EvilExpansionMod.Content.Tiles.Banners;
using EvilExpansionMod.Utilities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Runtime.CompilerServices;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Crimson;

public class PusImpNPC : ModNPC {
    public enum State {
        Idle,
        Spitting,
        Disintegrating,
        Reappearing
    }

    public State CurrentState => Unsafe.BitCast<float, State>(NPC.ai[0]);
    public ref float Timer => ref NPC.ai[1];

    void ChangeState(State state) {
        NPC.ai[0] = Unsafe.BitCast<State, float>(state);
        Timer = 0;
        NPC.netUpdate = true;
    }

    private const int spit_time = (int)(0.75 * 60);
    private const int spit_cooldown = 60 * 2;

    private const int melt_time = (int)(0.5 * 60);
    private const int unmelt_time = (int)(0.5 * 60);

    private const int teleport_range = 30 * 16 - 16;
    private const int teleport_cooldown = 60 * 4;

    private int attackCooldownTimer;
    private int teleportCooldownTimer;

    float difficultyScaler = Main.expertMode ? 0.5f : 1f; // Counteracting doubled proj. damage scaling on higher difficulties
    public override string Texture => Assets.Images.Crimson.NPCs.PusImp.PusImpNPC.KEY;

    public Player Target => Main.player[NPC.target];

    public override void SetStaticDefaults() {
        Main.npcFrameCount[Type] = 21;
    }

    public override void SetDefaults() {
        NPC.width = 24;
        NPC.height = 38;
        NPC.lifeMax = 122;
        NPC.defense = Main.expertMode ? 40 : 30;
        NPC.value = 250f;
        NPC.noTileCollide = false;
        NPC.aiStyle = -1;
        NPC.noGravity = false;
        NPC.knockBackResist = 0f;
        NPC.friendly = false;
        NPC.damage = 40;
        NPC.behindTiles = true;

        NPC.HitSound = SoundID.NPCHit13;
        NPC.DeathSound = SoundID.NPCDeath19;

        SpawnModBiomes = [ModContent.GetInstance<UnderworldCrimsonBiome>().Type];
        NPC.npcSlots = -1f;

        NPC.buffImmune[BuffID.Ichor] = true;
        NPC.buffImmune[BuffID.OnFire] = true;
        NPC.lavaImmune = true;

        Banner = NPC.type;
        BannerItem = ModContent.ItemType<PusImpBannerItem>();
    }

    public override float SpawnChance(NPCSpawnInfo spawnInfo) => spawnInfo.Player.InModBiome<UnderworldCrimsonBiome>() ? 0.2f : 0;

    public override void ModifyNPCLoot(NPCLoot npcLoot) {
        npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<PusClumpItem>(), 3, 1, 1));
    }
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
        bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
            new FlavorTextBestiaryInfoElement(Mods.EvilExpansionMod.Bestiary.PusImpNPCBestiary.KEY),
        });
    }
    public override bool PreAI() { // Making it float in liquids
        if(NPC.wet && NPC.velocity.Y > -1.5f) {
            NPC.velocity.Y -= 0.5f;
        }
        return true;
    }
    public override void HitEffect(NPC.HitInfo hit) {
        if (NPC.life <= 0) {
            for(int i = 0; i < 150; i++) {
                Dust dust = Dust.NewDustDirect(
                    NPC.Center,
                    NPC.width,
                    NPC.height,
                    DustID.Dirt,
                    0f,
                    0f,
                    Main.rand.Next(20, 200),
                    default,
                    Main.rand.NextFloat(0.5f, 2f)
                );
                dust.velocity *= Main.rand.NextFloat(0.5f, 3f);
                dust.noGravity = true;
            }
            for(int i = 0; i < 50; i++) {
                Dust dust2 = Dust.NewDustDirect(
                    NPC.Center,
                    NPC.width,
                    NPC.height,
                    DustID.Dirt,
                    0f,
                    0f,
                    Main.rand.Next(20, 200),
                    default,
                    Main.rand.NextFloat(0.5f, 1.2f)
                );
                dust2.velocity *= Main.rand.NextFloat(0.5f, 3f);
            }
        }

    }
    public override void AI() {
        Lighting.AddLight(NPC.Center, 0.2f, 0.2f, 0f);

        NPC.TargetClosest();
        if(Target.dead || !Target.active || Vector2.Distance(NPC.Center, Target.Center) > 1500f) {
            NPC.velocity.X = 0;
            ChangeState(State.Idle);
            return;
        }

        if(attackCooldownTimer > 0) attackCooldownTimer--;
        if(teleportCooldownTimer > 0) teleportCooldownTimer--;

        switch(CurrentState) {
            case State.Idle:
                Idle();
                break;
            case State.Spitting:
                Spitting();
                break;
            case State.Disintegrating:
                Melt();
                break;
            case State.Reappearing:
                Unmelt();
                break;
        }
    }

    private void Spitting() {
        Timer++;
        if(Timer == spit_time / 2) {
            var numberOfGlobs = Main.rand.Next(1, 4);
            var mouthPosition = NPC.Center + new Vector2(NPC.direction * 10, -5);

            for(int i = 0; i < numberOfGlobs; i++) {
                var vel = Helper.InitialVelocityRequiredToHitPosition(NPC.Center, Target.Center, 0.5f, 10f) * Main.rand.NextFloat(0.9f, 1.1f);
                vel = vel.RotatedBy(Main.rand.NextFloat(-MathHelper.Pi / 10, MathHelper.Pi / 10));

                Projectile.NewProjectile(
                    NPC.GetSource_FromAI(),
                    mouthPosition,
                    vel,
                    ModContent.ProjectileType<PusGlob>(),
                    (int)45 / 2,
                    3f,
                    Main.myPlayer,
                    ai2: Main.rand.NextFloat(0.5f, 1f)
                );

                for(var j = 0; j < 3; j++) {
                    Dust.NewDustPerfect(mouthPosition + Main.rand.NextVector2Unit() * 5f, DustID.IchorTorch, vel * Main.rand.NextFloat(0.01f, 0.5f), default, default, Main.rand.NextFloat(0.5f, 0.8f));
                }
            }
            SoundEngine.PlaySound(SoundID.NPCDeath13 with { Pitch = Main.rand.NextFloat(0.5f, 0.8f) }, NPC.Center);
        }

        if(Timer >= spit_time) {
            ChangeState(State.Idle);
        }
    }

    private void Idle() {
        Timer++;
        NPC.velocity.X = 0;

        NPC.TargetClosest(true);
        NPC.spriteDirection = NPC.direction;

        if(Main.rand.NextBool(5)) {
            Dust dust = Dust.NewDustDirect(
                NPC.Center,
                NPC.width,
                NPC.height,
                DustID.Dirt,
                0f,
                0f,
                Main.rand.Next(20, 200),
                default,
                Main.rand.NextFloat(0.5f, 2f)
            );
            dust.velocity *= Main.rand.NextFloat(0.5f, 3f);
            dust.noGravity = true;
        }

        if(Timer >= Main.rand.Next(120, 180) * difficultyScaler) { // Attacks and moves twice as fast on expert+
            var canAttack = attackCooldownTimer <= 0;
            var canTeleport = teleportCooldownTimer <= 0;
            var lineOfSight = Collision.CanHitLine(NPC.position, NPC.width, NPC.height, Target.position, Target.width, Target.height);

            // Telegraph / gulp
            if(attackCooldownTimer <= 60 && lineOfSight && Main.rand.NextBool(2)) {
                var mouthPosition = NPC.Center + new Vector2(NPC.direction * 10, -5);
                var vel = Helper.InitialVelocityRequiredToHitPosition(NPC.Center, Target.Center, 0.5f, 10f) * Main.rand.NextFloat(0.9f, 1.1f);
                vel = vel.RotatedBy(Main.rand.NextFloat(-MathHelper.Pi / 30, MathHelper.Pi / 30));
                for(var j = 0; j < 5; j++) {
                    Dust.NewDustPerfect(mouthPosition + Main.rand.NextVector2Unit() * 5f, DustID.Smoke, vel * Main.rand.NextFloat(0.1f, 0.5f), default, default, Main.rand.NextFloat(0.7f, 1f));
                }
                SoundEngine.PlaySound(SoundID.Item3 with { Pitch = Main.rand.NextFloat(-1f, -0.5f), Volume = Main.rand.NextFloat(0.4f, 0.6f) }, NPC.Center);

                if(canAttack && lineOfSight && Main.rand.NextBool(2)) {
                    ChangeState(State.Spitting);
                    attackCooldownTimer = spit_cooldown;
                }
            }
            else if(canTeleport) {
                ChangeState(State.Disintegrating);
                teleportCooldownTimer = teleport_cooldown;
            }
            else {
                Timer = 0;
            }
        }
    }

    private void Melt() {
        Timer++;
        NPC.velocity.X = 0;
        NPC.alpha = (int)MathHelper.Lerp(0, 255, Timer / melt_time);

        if(Timer >= melt_time) {
            Teleport();
            ChangeState(State.Reappearing);
        }
    }

    private void Unmelt() {
        Timer++;
        NPC.velocity.X = 0;
        NPC.alpha = (int)MathHelper.Lerp(255, 0, Timer / unmelt_time);

        if(Timer >= unmelt_time) {
            NPC.alpha = 0;
            ChangeState(State.Idle);
        }
    }

    private void Teleport() {
        int attempts = 0;
        var teleportPosition = NPC.Center;
        bool foundSpot = false;

        while(attempts < 50 && !foundSpot) {
            attempts++;
            int tileX = (int)((Target.Center.X + Main.rand.NextFloat(-teleport_range, teleport_range)) / 16f + 16f * Main.rand.Next(new int[] { -3, -2, 2, 3 }));
            int tileY = (int)(Target.Center.Y / 16f) - 10; // 10 tiles above player

            for(int i = 0; i < 30; i++) {
                int floorY = tileY + i;
                if(!WorldGen.InWorld(tileX, floorY, 20)) break;

                Tile floor = Main.tile[tileX, floorY];
                if(floor.HasUnactuatedTile && Main.tileSolid[floor.TileType]) {
                    Vector2 candidatePos = new Vector2(tileX * 16f + 8f - NPC.width / 2f, floorY * 16f - NPC.height);
                    bool hasSpace = !Collision.SolidCollision(candidatePos - new Vector2(0, 64), NPC.width, NPC.height + 64);
                    bool noLava = !Collision.WetCollision(candidatePos, NPC.width, NPC.height);

                    if(hasSpace && noLava) {
                        teleportPosition = candidatePos;
                        foundSpot = true;
                    }
                    break;
                }
            }
        }
        //while(attempts < 50 && !foundSpot) {
        //    attempts++;
        //    float teleportX = Target.Center.X + Main.rand.NextFloat(-teleport_range * 1, teleport_range * 1);
        //    float teleportY = Target.position.Y;

        //    var tileX = (int)(teleportX / 16f);
        //    var tileY = (int)(teleportY / 16f);

        //    for(int i = 0; i < 20; i++) {
        //        if(WorldGen.InWorld(tileX, tileY + i)
        //           && Main.tile[tileX, tileY + i].HasTile
        //           && Main.tileSolid[Main.tile[tileX, tileY + i].TileType]
        //           && Main.tile[tileX, tileY + i].LiquidAmount == 0) {
        //            teleportPosition = new Vector2(tileX * 16f + NPC.width / 2, (tileY + i) * 16f - NPC.height);

        //            foundSpot = true;
        //            break;
        //        }
        //    }
        //}

        if(foundSpot) {
            NPC.position = teleportPosition;
        }
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        var tex = Assets.Images.Crimson.NPCs.PusImp.PusImpNPC.Asset.Value;

        if(NPC.IsABestiaryIconDummy) {
            return true;
        }

        var flipped = NPC.direction != -1;
        var effects = flipped ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        Main.spriteBatch.Draw(
            tex,
            NPC.position + new Vector2(NPC.width / 2f, NPC.height) - screenPos,
            NPC.frame,
            drawColor,
            NPC.rotation,
            new(NPC.frame.Width / 2f, NPC.frame.Height - 5f),
            1.0f,
            effects,
            0f
        );

        return false;
    }

    public override void FindFrame(int frameHeight) {
        switch(CurrentState) {
            case State.Idle:
                NPC.frameCounter++;
                if(NPC.frameCounter >= 6) {
                    NPC.frameCounter = 0;
                    NPC.frame.Y += frameHeight;
                    if(NPC.frame.Y / frameHeight >= 4) {
                        NPC.frame.Y = 0 * frameHeight;
                    }
                }
                break;

            case State.Spitting:
                NPC.frame.Y = (4 + (int)(Timer / (spit_time / 4f))) * frameHeight;
                if(NPC.frame.Y / frameHeight > 8) {
                    NPC.frame.Y = 8 * frameHeight;
                }
                break;

            case State.Disintegrating:
                NPC.frame.Y = (9 + (int)(Timer / (melt_time / 6f))) * frameHeight;
                if(NPC.frame.Y / frameHeight > 14) {
                    NPC.frame.Y = 14 * frameHeight;
                }
                break;

            case State.Reappearing:
                NPC.frame.Y = (15 + (int)(Timer / (unmelt_time / 6f))) * frameHeight;
                if(NPC.frame.Y / frameHeight > 20) {
                    NPC.frame.Y = 20 * frameHeight;
                }
                break;
        }
    }
}