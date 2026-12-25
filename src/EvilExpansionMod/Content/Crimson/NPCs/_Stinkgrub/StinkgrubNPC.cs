using EvilExpansionMod.Content.Biomes;
using EvilExpansionMod.Content.Tiles.Banners;
using Microsoft.Xna.Framework;
using System;
using System.Runtime.CompilerServices;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Crimson;

public sealed class StinkgrubNPC : ModNPC {
    public enum State {
        Idle,
        Moving
    }

    public override string Texture => Assets.Images.Crimson.NPCs.Stinkgrub.StinkgrubNPC.KEY;

    public State CurrentState => Unsafe.BitCast<float, State>(NPC.ai[0]);

    void ChangeState(State state) {
        NPC.ai[0] = Unsafe.BitCast<State, float>(state);
        StateTimer = 0;
        NPC.netUpdate = true;
    }

    private ref float StateTimer => ref NPC.ai[1];
    private ref float GasTimer => ref NPC.ai[2];
    private ref float PusBottleNPCID => ref NPC.ai[3];
    private float _flySpawnTimer;

    public bool IsPusCarrier => PusBottleNPCID >= 0;

    private Player Target => Main.player[NPC.target];

    private int anim_speed = 6;
    private const int gas_interval = 60;

    public override void SetStaticDefaults() {
        var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers()
        {
            Position = new Vector2(30f, 0f),
            PortraitPositionXOverride = 0f,
            PortraitPositionYOverride = 0f
        };
        NPCID.Sets.NPCBestiaryDrawOffset.Add(NPC.type, drawModifier);
        Main.npcFrameCount[Type] = 12;
    }

    public override void SetDefaults() {
        NPC.width = 32;
        NPC.height = 20;
        NPC.lifeMax = 942;
        NPC.defense = 18;
        NPC.value = Item.buyPrice(silver: 10);
        NPC.noTileCollide = false;
        NPC.aiStyle = -1;
        NPC.noGravity = false;
        NPC.knockBackResist = 0.2f;
        NPC.friendly = false;
        NPC.damage = 44;

        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;

        SpawnModBiomes = [ModContent.GetInstance<UnderworldCrimsonBiome>().Type];

        NPC.buffImmune[BuffID.OnFire] = true;
        NPC.buffImmune[BuffID.Poisoned] = true;
        NPC.lavaImmune = true;

        Banner = NPC.type;
        BannerItem = ModContent.ItemType<StinkgrubBannerItem>();
    }

    public override float SpawnChance(NPCSpawnInfo spawnInfo) {
        if(!spawnInfo.Player.InModBiome<UnderworldCrimsonBiome>())
            return 0f;

        // Main.UnderworldLayer is the top boundary of the Underworld (~200 tiles from the bottom)
        // Main.maxTilesY - 40 is roughly where the bottom lava/ash floor sits
        //int minSpawnY = Main.UnderworldLayer + 45;
        //if(spawnInfo.SpawnTileY < minSpawnY)
        //    return 0f;

        // Lowered chance in ruined structures
        Tile spawnTile = Framing.GetTileSafely(spawnInfo.SpawnTileX, spawnInfo.SpawnTileY + 1);
        if(spawnTile.WallType == WallID.ObsidianBrickUnsafe || spawnTile.WallType == WallID.HellstoneBrickUnsafe)
            return 0f;
        return 0.25f;
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot) {
        npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<PusClumpItem>(), 1, 3, 6));
    }
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
        bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
            new FlavorTextBestiaryInfoElement(Mods.EvilExpansionMod.Bestiary.StinkgrubNPCBestiary.KEY),
        });
    }
    public override void OnSpawn(IEntitySource source) {
        if(Main.rand.NextBool(85, 100)) { // 85, 100
            int npcIndex = NPC.NewNPC(
                NPC.GetSource_FromThis(),
                (int)NPC.Center.X,
                (int)NPC.Center.Y - NPC.height / 2,
                ModContent.NPCType<PusBottleNPC>()
            );

            if(npcIndex != -1 && Main.npc[npcIndex].active) {
                PusBottleNPCID = Main.npc[npcIndex].whoAmI;

                Main.npc[npcIndex].ai[0] = NPC.whoAmI;
                Main.npc[npcIndex].netUpdate = true;
            }
            else {
                PusBottleNPCID = -1;
            }
        }
        else {
            PusBottleNPCID = -1;
        }
    }

    public override void AI() {
        NPC.TargetClosest();
        if(Target.dead || !Target.active) {
            NPC.velocity.Y += 0.1f;
            if(NPC.timeLeft > 10) NPC.timeLeft = 10;
            return;
        }

        if(IsPusCarrier) {
            NPC pusBottleNPC;
            if(PusBottleNPCID >= 0 && PusBottleNPCID < Main.maxNPCs) {
                pusBottleNPC = Main.npc[(int)PusBottleNPCID];
                if(!pusBottleNPC.active || pusBottleNPC.type != ModContent.NPCType<PusBottleNPC>() || (int)pusBottleNPC.ai[0] != NPC.whoAmI) {
                    PusBottleNPCID = -1;
                    NPC.netUpdate = true;
                }
            }
            else {
                PusBottleNPCID = -1;
            }
        }

        NPC.direction = (Target.Center.X < NPC.Center.X) ? -1 : 1;
        NPC.spriteDirection = NPC.direction;

        NPC.velocity.Y += 0.2f;
        if(NPC.velocity.Y > 10f) NPC.velocity.Y = 10f;

        if(CurrentState == State.Idle) {
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, 0f, 0.1f);
            if(NPC.collideY) NPC.velocity.Y = 0;

            StateTimer++;
            if(StateTimer >= Main.rand.Next(60, 120)) {
                ChangeState(State.Moving);
            }
        }
        else if(CurrentState == State.Moving) {
            float moveSpeed = (IsPusCarrier? 0.5f : 1.8f) * (Main.expertMode ? 1.2f : 1f);
            float acceleration = 0.05f;

            NPC.velocity.X = Math.Abs(NPC.Center.X - Target.Center.X) > NPC.width * 3
                ? MathHelper.Lerp(NPC.velocity.X, NPC.direction * moveSpeed, acceleration)
                : MathHelper.Lerp(NPC.velocity.X, NPC.direction * Main.rand.NextFloat(-0.5f, 0.5f), acceleration);

            Collision.StepUp(ref NPC.position, ref NPC.velocity, NPC.width, NPC.height, ref NPC.stepSpeed, ref NPC.gfxOffY);

            StateTimer++;
            if(MathF.Round(NPC.velocity.X) == 0 && Math.Abs(NPC.Center.X - Target.Center.X) < NPC.width * 3 ||
                StateTimer >= Main.rand.Next(60 * 3, 60 * 5) * (Main.expertMode ? 2f : 1f) * (!IsPusCarrier ? 2f : 1f))
            {
                ChangeState(State.Idle);
            }
        }

        if(NPC.wet && NPC.velocity.Y > -8f) { // Float in liquids. Floaty grub
            NPC.velocity.Y -= 0.8f;
        }

        GasTimer++;
        if(GasTimer >= gas_interval) {
            GasTimer = 0;
        }

        if(_flySpawnTimer <= 0) {
            _flySpawnTimer = Main.rand.Next(480, 620);

            var spawnPosition = NPC.Center - Vector2.UnitY.RotatedBy(Main.rand.NextFloatDirection() * 0.7f) * 56f;
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)spawnPosition.X, (int)spawnPosition.Y, ModContent.NPCType<StinkflyNPC>());
        }
        else {
            _flySpawnTimer--;
        }
    }

    public override void OnKill() {
        if(IsPusCarrier) {
            if(PusBottleNPCID >= 0 && PusBottleNPCID < Main.maxNPCs) {
                NPC pusBottleNPC = Main.npc[(int)PusBottleNPCID];
                if(pusBottleNPC.active && pusBottleNPC.type == ModContent.NPCType<PusBottleNPC>() && (int)pusBottleNPC.ai[0] == NPC.whoAmI) {
                    pusBottleNPC.ai[1] = 1;
                    pusBottleNPC.netUpdate = true;
                }
            }
        }
    }

    public override void HitEffect(NPC.HitInfo hit) {
        if(Main.netMode == NetmodeID.Server || NPC.life > 0) return;
        for(var i = 0; i < 3; i++) Gore.NewGoreDirect(
            NPC.GetSource_Death(),
            NPC.Center + Main.rand.NextVector2Unit() * 5f - Vector2.UnitY * 30f,
            Main.rand.NextVector2Unit(rotationRange: -MathF.PI) * 3f,
            Mod.Find<ModGore>($"StinkgrubGore{i}").Type
        );
    }

    public override void FindFrame(int frameHeight) {
        NPC.frameCounter++;
        if(IsPusCarrier) {
            if(CurrentState == State.Moving) {
                if(NPC.frameCounter < anim_speed) {
                    NPC.frame.Y = 0 * frameHeight;
                }
                else if(NPC.frameCounter < anim_speed * 2) {
                    NPC.frame.Y = 1 * frameHeight;
                }
                else if(NPC.frameCounter < anim_speed * 3) {
                    NPC.frame.Y = 2 * frameHeight;
                }
                else if(NPC.frameCounter < anim_speed * 4) {
                    NPC.frame.Y = 3 * frameHeight;
                }
                else if(NPC.frameCounter < anim_speed * 5) {
                    NPC.frame.Y = 4 * frameHeight;
                }
                else {
                    NPC.frameCounter = 0;
                }
            }
            else {
                NPC.frame.Y = 5 * frameHeight;
            }
        }
        else {
            anim_speed = 3;
            if(CurrentState == State.Moving) {
                if(NPC.frameCounter < anim_speed) {
                    NPC.frame.Y = 6 * frameHeight;
                }
                else if(NPC.frameCounter < anim_speed * 2) {
                    NPC.frame.Y = 7 * frameHeight;
                }
                else if(NPC.frameCounter < anim_speed * 3) {
                    NPC.frame.Y = 8 * frameHeight;
                }
                else if(NPC.frameCounter < anim_speed * 4) {
                    NPC.frame.Y = 9 * frameHeight;
                }
                else if(NPC.frameCounter < anim_speed * 5) {
                    NPC.frame.Y = 10 * frameHeight;
                }
                else {
                    NPC.frameCounter = 0;
                }
                int creepType = ModContent.ProjectileType<PusCreepProjectile>();
                if(!IsTouchingProjectile(creepType) && Main.netMode != NetmodeID.MultiplayerClient) {
                    Projectile.NewProjectile(
                        NPC.GetSource_FromThis(),
                        NPC.Bottom + NPC.direction * Vector2.unitXVector * 16f,
                        Vector2.Zero,
                        creepType,
                        33 / 2,
                        0f,
                        Main.myPlayer
                    );
                }
            }
            else {
                NPC.frame.Y = 10 * frameHeight;
            }
        }
    }

    private bool IsTouchingProjectile(int projectileType) {
        Rectangle npcBox = NPC.Hitbox;

        foreach(Projectile proj in Main.ActiveProjectiles) {
            if(proj.type == projectileType && npcBox.Intersects(proj.Hitbox)) {
                return true;
            }
        }
        return false;
    }
}
