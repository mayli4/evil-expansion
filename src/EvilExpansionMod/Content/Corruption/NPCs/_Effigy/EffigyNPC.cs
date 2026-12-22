using Daybreak.Common.Mathematics;
using Daybreak.Common.Rendering;
using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Content.Particles;
using EvilExpansionMod.Content.Tiles.Banners;
using EvilExpansionMod.Core;
using EvilExpansionMod.Utilities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Corruption;

public sealed class EffigyNPC : ModNPC {
    public override string Texture => Assets.Images.Corruption.NPCs.Effigy.EffigyNPC.KEY;

    private bool dead;
    private int deadTimer;
    private int animCounter;
    private byte spawnedSprits;
    private int spawnTimer;
    private bool lookLeft;
    static float DifficultyScaler => Main.expertMode ? (Main.masterMode ? 2f : 1.5f) : 1f;

    public const int DEATH_TIME = 5 * 60;

    private Color glowColor = new Color(230, 254, 6);
    
    private Vector2 squashStretch = Vector2.One;

    public override void SetStaticDefaults() {
        var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers()
        {
            Position = new Vector2(5f, 130f),
            PortraitPositionXOverride = 0f,
            PortraitPositionYOverride = 90f
        };
        NPCID.Sets.NPCBestiaryDrawOffset.Add(NPC.type, drawModifier);
        Main.npcFrameCount[Type] = 23;
        base.SetStaticDefaults();
        NPCID.Sets.NeedsExpertScaling[Type] = true;
    }
 
    public override void SetDefaults() {
        NPC.width = 80;
        NPC.height = 140;

        NPC.lifeMax = 1180;
        NPC.value = 250f;
        NPC.noTileCollide = false;
        NPC.aiStyle = -1;
        NPC.noGravity = false;
        NPC.knockBackResist = 0f;
        NPC.damage = 0;
        NPC.friendly = false;
        NPC.behindTiles = true;

        NPC.HitSound = Assets.Sounds.EffigyHit.Asset with {
            PitchVariance = 0.4f,
            Pitch = -0.3f,
            Volume = 0.8f
        };

        SpawnModBiomes = [ModContent.GetInstance<UnderworldCorruptionBiome>().Type];
        NPC.npcSlots = 3f;

        NPC.buffImmune[BuffID.CursedInferno] = true;
        NPC.buffImmune[BuffID.OnFire] = true;
        NPC.lavaImmune = true;

        Banner = NPC.type;
        BannerItem = ModContent.ItemType<EffigyBannerItem>();
    }

    public override void DrawBehind(int index) {
        Main.instance.DrawCacheNPCsMoonMoon.Add(index);
    }

    public override float SpawnChance(NPCSpawnInfo spawnInfo) {
        if(!spawnInfo.Player.InModBiome<UnderworldCorruptionBiome>())
            return 0f;

        // Main.UnderworldLayer is the top boundary of the Underworld (~200 tiles from the bottom)
        // Main.maxTilesY - 40 is roughly where the bottom lava/ash floor sits
        int minSpawnY = Main.UnderworldLayer + 45;
        if(spawnInfo.SpawnTileY < minSpawnY)
            return 0f;

        // Ensure there is open headroom above the spawn spot so the player can engage it
        // "y" is the number of tiles above the spawn spot
        for(int y = 1; y <= 10; y++) {
            Tile aboveTile = Framing.GetTileSafely(spawnInfo.SpawnTileX, spawnInfo.SpawnTileY - y);
            if(aboveTile.HasUnactuatedTile && Main.tileSolid[aboveTile.TileType]) {
                return 0f;
            }
        }

        //// Lowered chance in ruined structures
        //Tile spawnTile = Framing.GetTileSafely(spawnInfo.SpawnTileX, spawnInfo.SpawnTileY + 1);
        //if(spawnTile.WallType == WallID.ObsidianBrickUnsafe || spawnTile.WallType == WallID.HellstoneBrickUnsafe)
        //    return 0.01f;
        return 0.15f;
    }

    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
        bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
            new FlavorTextBestiaryInfoElement(Mods.EvilExpansionMod.Bestiary.EffigyNPCBestiary.KEY),
        });
    }
    //public override void ModifyNPCLoot(NPCLoot npcLoot) {
    //    npcLoot.Add(ItemDropRule.Common(itemId: 68, 3));
    //    npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ImputedFlameItem>(), 1, 2, 5));
    //}
    // YOU CANNOT KILL IT SO A LOOT TABLE IS POINTLESS. THIS ALSO MEANS THAT THE BANNER IS UNOBTAINABLE
    public override void Load() {
        for(int j = 1; j <= 5; j++)
            GoreLoader.AddGoreFromTexture<SimpleModGore>(Mod, "EvilExpansionMod/Assets/Images/Gores/EffigyGore" + j);
    }
    Player Target => Main.player[NPC.target];
    public override void OnSpawn(IEntitySource source) {
        NPC.TargetClosest(true);
        SpriteEffects effects;
        if(NPC.position.X > Target.position.X) {
            lookLeft = true;
        }
        else lookLeft = false;
    }
    public override void AI() {
        squashStretch = Vector2.Lerp(squashStretch, Vector2.One, 0.1f);

        NPC.TargetClosest(true);
        Player target = Main.player[NPC.target];

        NPC.ai[0]++;

        int burstStart = Main.expertMode ? 60 * 8 : 60 * 12;
        int shotInterval = 6;
        int burstCount = 8;
        int burstEnd = burstStart + (shotInterval * burstCount);

        if(Main.rand.NextBool(60)) {
            var particle = SmokeParticle.Pool.RequestParticle();

            Vector2 randomVelocity = new Vector2(
                Main.rand.NextFloat(-1.5f, 1.5f),
                Main.rand.NextFloat(-2f, -0.5f)
            );

            Color smokeColor = Color.Lerp(Color.DarkGray, Color.DarkGray, Main.rand.NextFloat());
            float scale = Main.rand.NextFloat(0.1f, 1.2f);
            int lifetime = Main.rand.Next(40, 90);

            particle.Spawn(NPC.Center + Main.rand.NextVector2Circular(15, 45), randomVelocity, smokeColor, scale, lifetime);
            var ember = GlowEmberParticle.NewParticle(NPC.Bottom + Main.rand.NextVector2Circular(11, 11), Main.rand.NextVector2Circular(11, 11), Main.rand.NextFloat(0.5f, 1f), glowColor with { A = 0 }, Color.White with { A = 0 });
            ember.Randomness *= 2f;
            ember.LossPerSecond *= 2f;
            ParticleEngine.PARTICLES.Add(ember);
        }


        if(NPC.ai[0] >= burstStart && NPC.ai[0] < burstEnd && (NPC.ai[0] - burstStart) % shotInterval == 0 && !dead) {
            if(Main.netMode != NetmodeID.MultiplayerClient) {
                var position = NPC.Center;
                var velocity = Helper.InitialVelocityRequiredToHitPosition(
                    position,
                    Target.Center + Target.velocity * 40f + 40f * Vector2.UnitX * Main.rand.NextFloatDirection(),
                    SpiritFireball.Gravity,
                    15f
                );

                Projectile.NewProjectile(
                    NPC.GetSource_FromAI(),
                    NPC.Center - new Vector2(0f, 16 * 4f),
                    velocity.RotatedBy(Math.PI * Main.rand.NextFloat(-0.07f, 0.07f)),
                    ModContent.ProjectileType<SpiritFireball>(),
                    16,
                    0.3f
                );
                squashStretch = new Vector2(1.05f, 0.96f);

                SoundEngine.PlaySound(SoundID.Zombie3 with
                {
                    Pitch = 1.5f + Main.rand.NextFloatDirection() * 0.3f,
                    Volume = 0.35f,
                    MaxInstances = 50,
                    SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest
                },
                NPC.Center);

                SoundEngine.PlaySound(SoundID.DD2_BetsyFireballShot with
                {
                    Pitch = 1f + Main.rand.NextFloatDirection() * 0.5f,
                    Volume = 0.4f
                },
                NPC.Center);
            }
        }

        // Reset the timer
        if(NPC.ai[0] >= burstEnd) {
            NPC.ai[0] = 0f;
            NPC.netUpdate = true; // Keep multiplayer synced
        }

        if(dead) {
            deadTimer++;
            animCounter++;
            Lighting.AddLight(NPC.Center, glowColor.ToVector3());
            
            if ((int)NPC.frameCounter == 8) {
                for(int i = 0; i < 2; i++) {
                    SoundEngine.PlaySound(
                        Assets.Sounds.EffigyBurn.Asset with
                        {
                            PitchVariance = 0.3f,
                            Volume = 1.1f,
                            MaxInstances = 50,
                        },
                        NPC.Center
                    );
                }
            }
            
            if ((int)NPC.frameCounter == 9) {
        
                for(int i = 0; i < Main.rand.Next(10, 15); i++) {
                    var ember = GlowEmberParticle.NewParticle(NPC.Center + Main.rand.NextVector2Circular(11, 11), Main.rand.NextVector2Circular(11, 11), Main.rand.NextFloat(0.5f, 1f), glowColor with { A = 0 }, Color.White with { A = 0 });
                    ember.Randomness *= 2f;
                    ember.LossPerSecond *= 2f;
                    ParticleEngine.PARTICLES.Add(ember);
                }
            }

            if ((int)NPC.frameCounter is 18 or 19) {
                var particle = SmokeParticle.Pool.RequestParticle();

                Vector2 randomVelocity = new Vector2(
                    Main.rand.NextFloat(-1.5f, 1.5f),
                    Main.rand.NextFloat(-2f, -0.5f)
                );

                Color smokeColor = Color.Lerp(Color.DarkGray, Color.DarkGray, Main.rand.NextFloat());
                float scale = Main.rand.NextFloat(0.1f, 1.2f);
                int lifetime = Main.rand.Next(40, 90);

                particle.Spawn(NPC.Center + Main.rand.NextVector2Circular(15, 45), randomVelocity, smokeColor, scale, lifetime);
            }
        
            if(deadTimer >= DEATH_TIME) {
                if(ContentSamples.NpcBestiaryCreditIdsByNpcNetIds.TryGetValue(ModContent.NPCType<EffigyNPC>(), out string bestiaryId)) { // Uhm I hope this works?????????
                    Main.BestiaryTracker.Kills.RegisterKill(NPC);
                }
                NPC.life = 0;
                NPC.active = false;
            }
        }
        
        if(spawnedSprits >= 4 * DifficultyScaler) { // Can spawn up to 4, 6, or 8 spirits depending on difficulty
            dead = true;
        }

        if (spawnTimer > 0) {
            spawnTimer--;
        }
    }

    void SpawnSpirit(Entity attacker) {
        if(!dead) {
            var position = NPC.position + Vector2.UnitX * NPC.width / 2f;
            NPC.NewNPC(NPC.GetSource_OnHurt(attacker), (int)position.X, (int)position.Y, ModContent.NPCType<CursedSpiritNPC>());

            spawnedSprits++;

            squashStretch = new Vector2(0.75f, 1.35f);

            SoundEngine.PlaySound(SoundID.Item74 with
            {
                Pitch = 1.2f + Main.rand.NextFloatDirection() * 0.3f,
                Volume = 1.2f,
                MaxInstances = 50,
                SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest
            },
                NPC.Center);

            SoundEngine.PlaySound(SoundID.Zombie4 with
            {
                Pitch = 1.8f + Main.rand.NextFloatDirection() * 0.3f,
                Volume = 0.4f,
                MaxInstances = 50,
                SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest
            },
                NPC.Center);

            for(int i = 0; i < Main.rand.Next(15, 20); i++) {
                var ember = GlowEmberParticle.NewParticle(NPC.Center + Main.rand.NextVector2Circular(11, 21), Main.rand.NextVector2Circular(5, 11), Main.rand.NextFloat(0.5f, 1f), glowColor with { A = 0 }, Color.White with { A = 0 });
                ember.Randomness *= 2f;
                ember.LossPerSecond *= 2f;
                ParticleEngine.PARTICLES.Add(ember);
            }
        }
    }

    public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone) {
        if(Main.rand.NextBool(5) && spawnTimer == 0) {
            SpawnSpirit(projectile);
            spawnTimer = 60;
        }
    }

    public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone) {
        if(Main.rand.NextBool(5) && spawnTimer == 0) {
            SpawnSpirit(player);
            spawnTimer = 60;
        }
    }
    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        if(NPC.IsABestiaryIconDummy) {
            drawColor = Color.White;
        }
            
        var texture = TextureAssets.Npc[Type].Value;
        var noiseTexture = Assets.Images.Sample.DissolveNoise.Asset.Value;
        var shader = Assets.Shaders.Pixel.EffigyDecay.CreateDecayPass();

        float fadeProgress = 0f;
        if (dead && (int)NPC.frameCounter >= 13) {
            fadeProgress = MathHelper.Clamp((deadTimer - 65f) / (DEATH_TIME - 65f), 0f, 1f);
        }


        var frameUvStart = new Vector2(0f, (float)NPC.frame.Y / texture.Height);
        var frameUvSize = new Vector2((float)NPC.frame.Width / texture.Width, (float)NPC.frame.Height / texture.Height);
        var drawPosition = new Vector2(NPC.Center.X, NPC.position.Y + NPC.height) - screenPos - new Vector2(0, -44);

        SpriteEffects effects;
        if(lookLeft || dead && (int)NPC.frameCounter >= 12) {
            effects = SpriteEffects.None;
        }
        else {
            effects = SpriteEffects.FlipHorizontally;
            drawPosition += new Vector2(-2, 0 );
        }

        
        var Lookatplayer = (Target.Center - NPC.Center).SafeNormalize(Vector2.Zero) * Math.Min((Target.Center - NPC.Center).Length(), 4f);
        shader.Parameters.fadeProgress = fadeProgress;
        shader.Parameters.sampleColor = drawColor.ToVector4();
        shader.Parameters.frameUVStart = frameUvStart;
        shader.Parameters.frameUVSize = frameUvSize;

        shader.Parameters.noiseStretch = Vector2.One;
        shader.Parameters.noiseOffset = new Vector2(-(float)Main.timeForVisualEffects * 0.006f, -(float)Main.timeForVisualEffects * 0.009f);
    
        shader.Parameters.framePixelSize = new Vector2(NPC.frame.Width, NPC.frame.Height);
        shader.Parameters.dissolvePixelSize = 2f;

        shader.Parameters.noise = new HlslSampler
        {
            Texture = noiseTexture,
            Sampler = SamplerState.LinearWrap,
        };

        spriteBatch.End(out var ss);
        spriteBatch.Begin(ss with { SortMode = SpriteSortMode.Immediate });
        {
            shader.Apply();
    
            spriteBatch.Draw(new DrawParameters(Assets.Images.Corruption.NPCs.Effigy.EffigyNPC.Asset)
            {
                Position = drawPosition + new Vector2((MathF.Sin(Main.GameUpdateCount * 0.02f) * 4f), 0) + Lookatplayer,
                Source = NPC.frame,
                Color = drawColor,
                Origin = new Vector2(NPC.frame.Width / 2f, NPC.frame.Height),
                Scale = NPC.scale * squashStretch,
                Effects = effects,
            });
            spriteBatch.Draw(new DrawParameters(Assets.Images.Corruption.NPCs.Effigy.Thorns.Asset)
            {
                Position = drawPosition + new Vector2(squashStretch.X * 10f, squashStretch.X * 10f) - new Vector2(10, 10),
                Source = new(0, 0,196,290),
                Color = drawColor,
                Origin = new Vector2(NPC.frame.Width / 2f, NPC.frame.Height),
                Scale = Vector2.One * 0.65f + Vector2.One * (squashStretch) * 0.35f,
                Rotation = Angle.FromRadians((MathF.Sin(Main.GameUpdateCount * 0.02f) * 0.04f)),

            });
        }

        spriteBatch.Restart(ss with { BlendState = BlendState.Additive });
        {
            if(!dead) { // Counteracts some visual bugs
                spriteBatch.Draw(new DrawParameters(Assets.Images.Corruption.NPCs.Effigy.Thorns_Glow.Asset)
                {
                    Position = drawPosition + new Vector2(squashStretch.X * 5f, squashStretch.X * 5f) - new Vector2(5, 5),
                    Source = new(0, 0, 196, 290),
                    Color = Color.White * (MathF.Sin(Main.GameUpdateCount * 0.01f) * 0.9f),
                    Origin = new Vector2(NPC.frame.Width / 2f, NPC.frame.Height),
                    Scale = Vector2.One * 0.65f + Vector2.One * (squashStretch) * 0.35f,
                    Rotation = Angle.FromRadians((MathF.Sin(Main.GameUpdateCount * 0.02f) * 0.04f)),

                });
            }
            spriteBatch.Draw(new DrawParameters(Assets.Images.Corruption.NPCs.Effigy.EffigyNPC_Glow.Asset)
            {
                Position = drawPosition + new Vector2((MathF.Sin(Main.GameUpdateCount * 0.02f) * 4f), 0) + Lookatplayer,
                Source = NPC.frame,
                Color = Color.White *(MathF.Sin(Main.GameUpdateCount * 0.01f) * 0.7f),
                Origin = new Vector2(NPC.frame.Width / 2f, NPC.frame.Height),
                Scale = NPC.scale * squashStretch,
                Effects = effects,
            });   
            
            spriteBatch.Draw(new DrawParameters(Assets.Images.Corruption.NPCs.Effigy.EffigyNPC_Bloom.Asset)
            {
                Position = drawPosition + new Vector2((MathF.Sin(Main.GameUpdateCount * 0.02f) * 4f), 0) + Lookatplayer,
                Source = NPC.frame,
                Color = glowColor * 0.5f,
                Origin = new Vector2(NPC.frame.Width / 2f, NPC.frame.Height),
                Scale = NPC.scale * squashStretch,
                Effects = effects,
            });   
        }
        spriteBatch.Restart(ss);

        return false;
    }

    public override bool CheckDead() {
        if(dead) return true;
        
        dead = true;
        deadTimer = 0; 
        
        NPC.dontTakeDamage = true;
        NPC.life = 1;
        
        return false;
    }

    public override void FindFrame(int frameHeight) {
        if(dead) {
            NPC.frameCounter += 0.16f;
            if(NPC.frameCounter >= 22)
                NPC.frameCounter = 22;
        }
        else {
            NPC.frameCounter += 0.10f;
            if(NPC.frameCounter >= 6)
                NPC.frameCounter = 0;
        }

        NPC.frame.Y = (int)NPC.frameCounter * frameHeight;
    }
}