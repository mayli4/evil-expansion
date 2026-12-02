using Daybreak.Common.Rendering;
using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Content.Particles;
using EvilExpansionMod.Content.Projectiles;
using EvilExpansionMod.Content.Tiles.Banners;
using EvilExpansionMod.Utilities;
using Microsoft.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil;
using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.GameContent.Animations.Actions.Sprites;

namespace EvilExpansionMod.Content.Corruption;

public enum SpiritType {
    Splitter,
    Exploder,
    Ram,
}

public enum SplitterState {
    FlyToTarget,
    Splitting
}

public enum ExploderState {
    FlyToTarget,
    Exploding
}

public enum RamState {
    FlyAround,
    Dash,
    Concussion,
    Charge
}

[StructLayout(LayoutKind.Explicit)]
public struct SpiritData {
    [FieldOffset(0)]
    public SplitterData Splitter;

    [FieldOffset(0)]
    public RamData Ram;

    [FieldOffset(0)]
    public ExploderData Exploder;

    public struct SplitterData {
        public float FireballTimer;
        public int Depth;
    }

    public struct RamData {
        public Vector2 DashDirection;
    }

    public struct ExploderData {
        public float FireballTimer;
    }
}

public sealed class CursedSpiritNPC : ModNPC {
    const float ExploderExplosionTime = 100f;
    const float SplitterSplitTime = 90f;
    const float SplitterMaxDepth = 1;
    const int MaxLife = 100;
    int EyeFrame = 0;
    int Angry = 0;

    SpiritType SpiritType {
        get => Unsafe.BitCast<float, SpiritType>(NPC.ai[0]);
        set => NPC.ai[0] = Unsafe.BitCast<SpiritType, float>(value);
    }
    SpiritData _data;

    ref float Timer => ref NPC.ai[1];

    Vector2[] _trailPositions;

    float _lookOffset;
    Vector2 _lookDirection;

    Vector2 Angershake;
    Player Target => Main.player[NPC.target];
    static float DifficultyScaler => Main.expertMode ? (Main.masterMode ? 3f : 2f) : 1f;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    T State<T>() where T : struct => Unsafe.BitCast<float, T>(NPC.ai[2]);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void SetState<T>(T state) where T : struct {
        NPC.ai[2] = Unsafe.BitCast<T, float>(state);
        NPC.netUpdate = true;
        Timer = 0;
    }

    public override string Texture => Assets.Images.Corruption.NPCs.Effigy.CursedSpiritMasks.KEY;

    public readonly static Color GhostColor1 = new(214, 237, 5);
    public readonly static Color GhostColor2 = new(181, 200, 4);
    public readonly static Color GhostColor4 = new(181, 200, 4);
    public readonly static Color GhostColor3 = Color.Lerp(GhostColor1, Color.White, 0.75f);

    public override void SetDefaults() {
        NPC.width = 38;
        NPC.height = 38;
        NPC.lifeMax = MaxLife;
        NPC.defense = Main.expertMode ? (int)38 : (int)28;
        NPC.value = 450;
        NPC.noTileCollide = true;
        NPC.aiStyle = -1;
        NPC.noGravity = true;
        NPC.knockBackResist = 0.05f;
        NPC.friendly = false;
        NPC.damage = 50;

        NPC.HitSound = SoundID.NPCHit23;

        SpawnModBiomes = [ModContent.GetInstance<UnderworldCorruptionBiome>().Type];

        NPC.buffImmune[BuffID.CursedInferno] = true;
        NPC.buffImmune[BuffID.OnFire] = true;
        NPC.lavaImmune = true;

        Banner = NPC.type;
        BannerItem = ModContent.ItemType<CursedSpiritBannerItem>();
    }

    public override float SpawnChance(NPCSpawnInfo spawnInfo) {
        return spawnInfo.Player.InModBiome<UnderworldCorruptionBiome>() ? 0.20f : 0;
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot) {
        npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<RawShadowScalesItem>(), 2, 1, 3));
        npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ImputedFlameItem>(), 2, 1, 1));
    }
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
        bestiaryEntry.Info.AddRange([
            new FlavorTextBestiaryInfoElement(Mods.EvilExpansionMod.Bestiary.CursedSpiritNPCBestiary.KEY),
        ]);
    }
    public override void OnSpawn(IEntitySource source) {
        _trailPositions = new Vector2[12];
        for(int i = 0; i < _trailPositions.Length; i++) {
            _trailPositions[i] = NPC.Center;
        }

        SpiritType = (SpiritType)Main.rand.Next(0, 3);
        //SpiritType = (SpiritType)1; // FOR TESTING PURPOSES.
        switch(SpiritType) {
            case SpiritType.Splitter:
                _data.Splitter = new()
                {
                    Depth = 0,
                    FireballTimer = 0,
                };
                break;
            case SpiritType.Exploder:
                _data.Exploder = new()
                {
                    FireballTimer = 0,
                };
                SetState(ExploderState.FlyToTarget);
                break;
            case SpiritType.Ram:
                _data.Ram = new()
                {
                    DashDirection = Vector2.Zero,
                };
                SetState(RamState.FlyAround);
                break;
        }
    }

    public override void AI() {
        NPC.TargetClosest();

        var directionToTarget = Vector2.Zero;
        var distanceToTarget = 999_999f;
        if(Target != null) {
            var targetDelta = Target.Center - NPC.Center;
            distanceToTarget = targetDelta.Length();
            directionToTarget = targetDelta / distanceToTarget;
        }

        var moveSpeed = NPC.velocity.Length();
        var moveDirection = NPC.velocity / moveSpeed;

        Tile BlockInside = Framing.GetTileSafely((int)(NPC.Center.X / 16f), (int)(NPC.Center.Y / 16f));
        if(BlockInside.HasTile && Main.tileSolid[BlockInside.TileType]) {
            NPC.velocity += new Vector2(0.2f, 0.2f) * NPC.Center.DirectionTo(Target.Center) * 0.5f;
        }

        switch(SpiritType) {
        case SpiritType.Splitter:
            UpdateSplitter(moveDirection);
            break;
        case SpiritType.Exploder:
            UpdateExploder(moveDirection);
            break;
        case SpiritType.Ram:
            UpdateRam(moveDirection, distanceToTarget, directionToTarget, moveSpeed);
            break;
        }

        Timer += 1;

        _trailPositions ??= [.. Enumerable.Repeat(NPC.Center, 4)];

        var i = _trailPositions.Length - 1;
        while(i > 0) {
            _trailPositions[i] = _trailPositions[i - 1];
            i -= 1;
        }
        _trailPositions[0] = NPC.Center + NPC.velocity;

        if(!Main.dedServ) {
            if(Main.rand.NextBool(7)) {
                Dust.NewDust(
                    NPC.position,
                    NPC.width,
                    NPC.height,
                    DustID.CursedTorch,
                    newColor: Main.rand.NextFromList(GhostColor1, GhostColor2)
                );
            }
            if(Main.rand.NextBool(5)) {

                var particle = SmokeParticle.Pool.RequestParticle();

                Vector2 randomVelocity = new Vector2(
                    Main.rand.NextFloat(-1.5f, 1.5f),
                    Main.rand.NextFloat(-2f, -0.5f)
                );

                Color smokeColor = Color.Lerp(Color.White, Color.Black, Main.rand.NextFloat());
                float scale = Main.rand.NextFloat(0.2f, 1.0f);
                int lifetime = Main.rand.Next(20, 40);

                particle.Spawn(NPC.Left - Main.rand.NextVector2Circular(10, 0), randomVelocity, smokeColor, scale, lifetime);
            }
            if(Main.rand.NextBool(12)) {
                var ember = GlowEmberParticle.NewParticle(
                    NPC.Center + Main.rand.NextVector2Circular(11, 11),
                    Main.rand.NextVector2Circular(11, 11),
                    Main.rand.NextFloat(0.5f, 1f),
                    GhostColor1 with { A = 0 }, Color.White with { A = 0 }
                    );

                ember.Randomness *= 2f;
                ember.LossPerSecond *= 2f;
                ParticleEngine.PARTICLES.Add(ember);


                var emitDirection = NPC.velocity.LengthSquared() > 0.1f
                    ? -Vector2.Normalize(NPC.velocity)
                    : -_lookDirection;

                float coneAngle = Main.rand.NextFloat(-0.3f, 0.3f);
                float speed = Main.rand.NextFloat(3f, 7f);
                var flameVelocity = emitDirection.RotatedBy(coneAngle) * speed;

                var flame = DustFlameParticle.RequestNew(
                    NPC.Center + Main.rand.NextVector2Circular(6f, 6f),
                    flameVelocity,
                    GhostColor1,
                    GhostColor2,
                    Main.rand.NextFloat(0.8f, 1.4f),
                    Main.rand.Next(18, 28)
                );

                flame.LossPerFrame = 0.12f;
                flame.Swirly = true;
                flame.ApplyLighting = true;

                ParticleEngine.PARTICLES.Add(flame);
            }

            Lighting.AddLight(NPC.Center, GhostColor1.ToVector3() * 0.75f);
        }
    }

    void UpdateSplitter(Vector2 moveDirection) {
        switch(State<SplitterState>()) {
            case SplitterState.FlyToTarget:
                FlyToTarget(moveDirection);
                break;
            case SplitterState.Splitting:
                UpdateLookDirection(_lookDirection);
                _lookOffset *= 0.95f;

                if(Timer > SplitterSplitTime && Main.netMode != NetmodeID.MultiplayerClient) {
                    _data.Splitter.Depth += 1;
                    NPC.life = NPC.lifeMax = (int)(MaxLife / (1f + _data.Splitter.Depth));
                    NPC.dontTakeDamage = false;

                    var splitNPC = NPC.NewNPCDirect(
                        NPC.GetSource_FromAI(),
                        (int)NPC.Center.X, (int)NPC.Center.Y,
                        ModContent.NPCType<CursedSpiritNPC>()
                    ).ModNPC as CursedSpiritNPC;

                    splitNPC.NPC.life = splitNPC.NPC.lifeMax = NPC.life;
                    splitNPC.SpiritType = SpiritType.Splitter;
                    splitNPC._data.Splitter.Depth = _data.Splitter.Depth;

                    const float SplitSpeed = 15f;
                    NPC.velocity -= Vector2.UnitX * SplitSpeed;
                    splitNPC.NPC.velocity += Vector2.UnitX * SplitSpeed;

                    SetState(SplitterState.FlyToTarget);
                    splitNPC.NPC.netUpdate = true;

                    if(_data.Splitter.Depth == 1) {
                        Gore.NewGoreDirect(
                            NPC.GetSource_Death(),
                            NPC.Center,
                            Main.rand.NextVector2Unit() * 5f,
                            Mod.Find<ModGore>($"CursedSpiritSplitterGore").Type
                        );
                    }
                }
                break;
        }
    }

    void UpdateExploder(Vector2 moveDirection) {
        switch(State<ExploderState>()) {
            case ExploderState.FlyToTarget:
                FlyToTarget(moveDirection);
                break;
            case ExploderState.Exploding:
                UpdateLookDirection(_lookDirection);
                _lookOffset *= 0.95f;
                if (Timer == (int)(ExploderExplosionTime / 1.5)) {
                    SoundEngine.PlaySound(SoundID.Item151, NPC.Center);
                }
                if (Timer > ExploderExplosionTime / 2) {
                    for(int i = 0; i < 2; i++) {
                        var ember = GlowEmberParticle.NewParticle(NPC.Center + Main.rand.NextVector2Circular(15, 15), Main.rand.NextVector2Circular(11, 11), Main.rand.NextFloat(0.1f, 1f), GhostColor1 with { A = 0 }, Color.White with { A = 0 });
                        ember.Randomness *= 2f;
                        ember.LossPerSecond *= 3f;
                        ParticleEngine.PARTICLES.Add(ember);
                    }
                }
                if(Timer > ExploderExplosionTime) {
                    const int ExplosionRange = 300;
                    if(Main.netMode != NetmodeID.MultiplayerClient) {
                        ExplosionProjectile.New(
                            NPC.GetSource_Death(),
                            NPC.Center,
                            (int)(NPC.damage * 1.5 / DifficultyScaler),
                            Color.Yellow,
                            Color.LightGoldenrodYellow,
                            size: ExplosionRange,
                            timeLeft: 35,
                            friendly: true,
                            hostile: true
                        );
                        for(int i = 0; i < 15; i++) {
                            var ember = GlowEmberParticle.NewParticle(NPC.Center + Main.rand.NextVector2Circular(15, 15), Main.rand.NextVector2Circular(11, 11), Main.rand.NextFloat(1f, 2f), GhostColor1 with { A = 0 }, Color.White with { A = 0 });
                            ember.Randomness *= 2f;
                            ember.LossPerSecond *= 2f;
                            ParticleEngine.PARTICLES.Add(ember);
                        }
                        NPC.StrikeInstantKill();
                    }

                    Lighting.AddLight(NPC.Center, GhostColor1.ToVector3() * 3.5f);
                    SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode, NPC.Center);
                }
                break;
        }
    }

    void UpdateRam(Vector2 moveDirection, float distanceToTarget, Vector2 directionToTarget, float moveSpeed) {
        switch(State<RamState>()) {
            case RamState.FlyAround:
                UpdateLookDirection(directionToTarget);
                _lookOffset = MathF.Min(_lookOffset + 0.05f, 0.55f);

                const float CirclingRadius = 16 * 32;
                var targetPosition = PositionAroundTarget(CirclingRadius);
                NPC.velocity += NPC.Center.DirectionTo(targetPosition) * 0.3f;
                NPC.velocity *= 0.95f;

                if(Main.netMode != NetmodeID.MultiplayerClient && Timer > 60 * 2 && distanceToTarget < CirclingRadius + 16 * 3) {
                    SetState(RamState.Charge);
                }

                break;
            case RamState.Charge:
                UpdateLookDirection(directionToTarget);

                NPC.velocity *= 0.98f;

                if(Timer == 10) {
                    SoundEngine.PlaySound(SoundID.DD2_BetsyFlameBreath with { Pitch = Main.rand.NextFloat(-1f, -0.5f), Volume = 0.2f }, NPC.Center);
                }

                Dust.NewDust(
                    NPC.Center + Main.rand.NextVector2Circular(15, 15) + Main.rand.NextVector2Circular(15, 15),
                    2,
                    2,
                    DustID.CursedTorch,
                    Main.rand.NextFloat(-3f, 3f),
                    Main.rand.NextFloat(-3f, 3f),
                    0,
                    new Color(207, 255, 0));
                var particle = SmokeParticle.Pool.RequestParticle();

                Vector2 randomVelocity = new Vector2(
                    Main.rand.NextFloat(-1.5f, 1.5f),
                    Main.rand.NextFloat(-2f, -0.5f)
                );

                Color smokeColor = Color.Lerp(Color.White, Color.Black, Main.rand.NextFloat());
                float scale = Main.rand.NextFloat(0.1f, 1.2f);
                int lifetime = Main.rand.Next(40, 90);

                particle.Spawn(NPC.Center + Main.rand.NextVector2Circular(15, 45), randomVelocity, smokeColor, scale, lifetime);

                if(Timer > 60 * 1.5f && Main.netMode != NetmodeID.MultiplayerClient) {
                    _data.Ram.DashDirection = directionToTarget;
                    if(Main.expertMode) {
                        NPC.velocity = _data.Ram.DashDirection * 42f;
                    }
                    else {
                        NPC.velocity = _data.Ram.DashDirection * 30f;
                    }
                    float difficultyScaler = Main.expertMode ? (Main.masterMode ? 3f : 2f) : 1f;
                    Projectile.NewProjectile(
                        NPC.GetSource_FromAI(),
                        NPC.Center,
                        new Microsoft.Xna.Framework.Vector2(0f, 0f),
                        ModContent.ProjectileType<SpiritContactExplosion>(),
                        (int)(NPC.damage / difficultyScaler),
                        //For the projectile damage, I have no idea why it deals double the value of the damage given by the above equation! Compensate in equation
                        0.5f,
                        Main.myPlayer,
                        ai0: 1,
                        ai1: 1
                        );
                    SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode with { Volume = 1f }, NPC.Center);

                    NPC.width = 28;
                    NPC.height = 28;
                    NPC.position.X += (10) / 2f;
                    NPC.position.Y += (10) / 2f;
                    SetState(RamState.Dash);
                }

                break;
            case RamState.Dash:
                NPC.knockBackResist = 0f;

                UpdateLookDirection(moveDirection);
                _lookOffset = MathF.Min(moveSpeed * 0.25f, 0.75f);

                NPC.velocity += _data.Ram.DashDirection * 0.7f;
                NPC.velocity *= 0.95f;

                if(Timer > 120) {
                    NPC.width = 38;
                    NPC.height = 38;
                    NPC.position.X -= (10) / 2f;
                    NPC.position.Y -= (10) / 2f;
                    SetState(RamState.FlyAround);
                }
                NPC.width = 30;
                NPC.height = 30;
                break;
            case RamState.Concussion:
                NPC.rotation += 1.2f / (Timer * 0.1f + 1f);
                _lookOffset = 0f;

                NPC.velocity *= 0.97f;

                if(Timer > 120 && Main.netMode != NetmodeID.MultiplayerClient) {
                    NPC.width = 38;
                    NPC.height = 38;
                    NPC.position.X -= (10) / 2f;
                    NPC.position.Y -= (10) / 2f;
                    SetState(RamState.FlyAround);
                }

                break;
        }
    }

    void FlyToTarget(Vector2 moveDirection) {

        UpdateLookDirection(moveDirection);
        _lookOffset = MathF.Min(_lookOffset + 0.05f, 0.75f);

        var targetPosition = PositionAroundTarget(100);
        NPC.velocity += NPC.Center.DirectionTo(targetPosition) * 0.1f;
        NPC.velocity *= 0.98f;

        ref float fireballTimer = ref _data.Splitter.FireballTimer;
        switch(SpiritType) {
            case SpiritType.Splitter: break;
            case SpiritType.Exploder:
                fireballTimer = ref _data.Exploder.FireballTimer;
                break;
            default: throw new Exception();
        }

        fireballTimer -= 1;
        if(fireballTimer <= 0 && Target != null) {
            fireballTimer = Main.rand.Next(220 / (int)DifficultyScaler, 300 / (int)DifficultyScaler);
            Angry = 45;
            var position = NPC.Center;
            var velocity = Helper.InitialVelocityRequiredToHitPosition(
                position,
                Target.Center + Target.velocity * 40f + 40f * Vector2.UnitX * Main.rand.NextFloatDirection(),
                SpiritFireball.Gravity,
                12f
            );

            for(var i = -1; i < 1; i++) {
                Projectile.NewProjectile(
                    NPC.GetSource_FromAI(),
                    NPC.Center,
                    velocity.RotatedBy(Math.PI * Main.rand.NextFloat(0.015f, 0.03f) * i),
                    ModContent.ProjectileType<SpiritFireball>(),
                    20,
                    0.3f
                );
            }

            SoundEngine.PlaySound(SoundID.DD2_BetsyFlameBreath with // The FlameBreath sfx is more firey for sure, but it lacks the snappy "burst" sound of the FireballShot, so I decided to mix them -Waff
            {
                Pitch = 2.1f + Main.rand.NextFloatDirection() * 0.3f,
                Volume = 0.4f
            },
            NPC.Center);

            SoundEngine.PlaySound(SoundID.DD2_BetsyFireballShot with
            {
                Pitch = 2.1f + Main.rand.NextFloatDirection() * 0.3f,
                Volume = 0.6f
            },
            NPC.Center);
        }
    }

    Vector2 PositionAroundTarget(float radius) =>
        Target.Center + (Main.GameUpdateCount * 0.04f + NPC.whoAmI).ToRotationVector2() * radius;

    void UpdateLookDirection(Vector2 direction) {
        _lookDirection = direction;

        NPC.direction = _lookDirection.X > 0 ? 1 : -1;
        NPC.rotation = _lookDirection.ToRotation();
    }

    public override void HitEffect(NPC.HitInfo hit) {
        if(Main.netMode == NetmodeID.Server || NPC.life > 0) return;
        switch(SpiritType) {
            case SpiritType.Splitter:
                return;
            case SpiritType.Exploder:
                if(State<ExploderState>() != ExploderState.Exploding) return;
                break;
        }

        var name = SpiritType switch
        {
            SpiritType.Splitter => "Splitter",
            SpiritType.Exploder => "Exploder",
            SpiritType.Ram => "Ram",
        };

        Gore.NewGoreDirect(
            NPC.GetSource_Death(),
            NPC.Center,
            Main.rand.NextVector2Unit() * 5f,
            Mod.Find<ModGore>($"CursedSpirit{name}Gore").Type
        );

        for(var i = 0; i < 20; i += 1) Dust.NewDust(
            NPC.position,
            NPC.width,
            NPC.height,
            DustID.Pixie,
            newColor: Main.rand.NextFromList(GhostColor1, GhostColor2)
        );
    }

    public override bool CheckDead() {
        switch(SpiritType) {
            case SpiritType.Splitter:
                if(_data.Splitter.Depth == SplitterMaxDepth) return true;
                if(State<SplitterState>() == SplitterState.Splitting) return false;

                NPC.dontTakeDamage = true;
                NPC.life = 1;
                SetState(SplitterState.Splitting);

                return false;
            case SpiritType.Exploder:
                if(State<ExploderState>() == ExploderState.Exploding) return false;

                NPC.dontTakeDamage = true;
                NPC.life = 1;
                SetState(ExploderState.Exploding);

                return false;
        }

        return true;
    }

    public override void SendExtraAI(BinaryWriter writer) {
        unsafe {
            var ptr = Unsafe.AsPointer(ref _data);
            var span = new ReadOnlySpan<byte>(ptr, Unsafe.SizeOf<SpiritData>());
            writer.Write(span);
        }
    }

    public override void ReceiveExtraAI(BinaryReader reader) {
        var bytes = new byte[Unsafe.SizeOf<SpiritData>()];

        var len = reader.Read(bytes);
        if(len != bytes.Length) throw new Exception("Unexpected byte count..");

        unsafe {
            fixed(void* ptr = bytes) {
                _data = Unsafe.Read<SpiritData>(ptr);
            }
        }
    }

    public bool Concussed() {
        switch(SpiritType) {
            case SpiritType.Ram:
                if(State<RamState>() == RamState.Dash) {
                    SoundEngine.PlaySound(SoundID.Item178 with { Volume = 1f } with { PitchRange = (-1.0f, -0.5f) }, NPC.Center);
                    NPC.velocity = -NPC.velocity * 0.5f;
                //NPC.knockBackResist = 0.05f;
                SetState(RamState.Concussion);
            }
                break;
        }
        return true;
    }
    public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone) {
        Concussed();
        return;
    }
    public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone) {
        if(projectile.type != ModContent.ProjectileType<SpiritContactExplosion>()) {
            Concussed();
        }
        return;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) {
        switch(SpiritType) {
            case SpiritType.Ram:
                if(State<RamState>() == RamState.Dash) {
                    if(Main.expertMode) {
                        Projectile.NewProjectile(
                            NPC.GetSource_FromAI(),
                            NPC.Center,
                            new Vector2(0f, 0f),
                            ModContent.ProjectileType<SpiritContactExplosion>(),
                            (int)(NPC.damage * 0.4 / DifficultyScaler),
                            //For the projectile damage, I have no idea why it deals double the value of the damage given by the above equation! Compensate in equation 
                            0.5f,
                            Main.myPlayer,
                            ai0: 1,
                            ai1: 0);
                        SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode with { Volume = 1.2f }, NPC.Center);
                    }
                    else {
                        SoundEngine.PlaySound(SoundID.Item178 with { Volume = 1f } with { PitchRange = (-1.0f, -0.5f) }, NPC.Center);
                    }
                }
                Concussed();
                return;
        }
        Concussed();
        return;
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
        var EyeTexture = Assets.Images.Corruption.NPCs.Effigy.SpiritEye.Asset.Value;
        var glowTexture = Assets.Images.Sample.Glow1.Asset.Value;
        var blinker = (MathF.Sin(0.1f * Main.GameUpdateCount + 23.2f * NPC.whoAmI) + MathF.Cos(0.06f * Main.GameUpdateCount) + 2f) / 4f;
       
        var bigGlowColor = GhostColor2 * (0.3f + 0.3f * blinker);
        var smallGlowColor = GhostColor1;

        var glowScale = 1f;
        var maskScale = 1f;

        var moveDirection = NPC.velocity.SafeNormalize(Vector2.Zero);

        var spiritType = NPC.IsABestiaryIconDummy ? (SpiritType)((int)(Main.GameUpdateCount / 60f) % 3) : SpiritType;

        switch(spiritType) {
            case SpiritType.Splitter:
                glowScale /= 1f + _data.Splitter.Depth;
                break;
            case SpiritType.Exploder:
                if(State<ExploderState>() == ExploderState.Exploding) { // I don't know when this stopped working, but it would be much appreciated if we could get this up again. Nice red effect
                    var factor = Timer / ExploderExplosionTime;

                    bigGlowColor = Color.Lerp(bigGlowColor, Color.Red, factor * 1f);
                    smallGlowColor = Color.Lerp(smallGlowColor, Color.Red, factor * 0.6f);
                    glowScale = 1 + 0.75f * factor;
                    maskScale = 1 + 0.3f * MathF.Pow(factor, 2);
                }
                break;
        }

        var initialSnapshot = spriteBatch.CaptureEndBegin(new() { BlendState = BlendState.Additive });
        // OK I moved some spritebatch.draw code out of here
        spriteBatch.EndBegin(initialSnapshot);

        var effectMatrix = Graphics.WorldTransformMatrix;
        var trailPositions = _trailPositions;
        
        var Lookatplayer = (Target.Center - NPC.Center).SafeNormalize(Vector2.Zero) * Math.Min((Target.Center - NPC.Center).Length(), 3f);

        int EyeIdle = (int)(Main.GameUpdateCount / 10) % 6;
        if(EyeIdle >= 6) {
            EyeIdle = 1;
        }

        if(Angry >= 0) {
            Angry--;
            EyeFrame = 6;
            Angershake = new Vector2(Main.rand.NextFloat(-2, 2), Main.rand.NextFloat(-2, 2));
        }
        else {
            EyeFrame = (0 + EyeIdle);
            Angershake = new Vector2(0, 0);
        }
        SpriteEffects effects;
        if(NPC.position.X > Target.position.X) {
            effects = SpriteEffects.FlipHorizontally;
        }
        else {
            effects = SpriteEffects.None;
        }

        if(NPC.IsABestiaryIconDummy) {
            effectMatrix = Main.UIScaleMatrix;
            trailPositions = [NPC.Center, NPC.Center - Vector2.UnitY * 38f];
        }
        
        var irisPosition = NPC.Center + moveDirection * 2.5f + 0.5f * new Vector2(
            MathF.Sin(0.11f * Main.GameUpdateCount + NPC.whoAmI * 283.289f),
            MathF.Sin(0.17f * Main.GameUpdateCount + NPC.whoAmI * 133.289f));

        var trailEffect = Assets.Shaders.Pixel.CursedSpiritFire.Asset.Value;
        Graphics.BeginPixelated(effectMatrix)
            .SetTexture(0, Assets.Images.Sample.Noise2.Asset.Value)
            .SetTexture(1, Assets.Images.Sample.Noise6.Asset.Value)
            .SetEffectParams(
                trailEffect,
                ("uTime", 0.025f * Main.GameUpdateCount + NPC.whoAmI * 3.432f),
                ("uStepY", 0.095f),
                ("uColor1", new Color(115, 179, 22)),
                ("uColor2", new Color(101, 157, 19)),
                ("uStepColor", 0.05f),
                ("uScale", new Vector2(1,-1)))
            .DrawTrail(
                trailPositions,
                32,
                Color.White,
                trailEffect)
            .DrawTexture(new()
            {
                Texture = Assets.Images.Misc.WobblyCircle.Asset.Value,
                Position = NPC.Center,
                Color = new Color(101, 157, 19),
                Rotation = Main.GameUpdateCount * -0.080f,
                Origin = 16f * Vector2.One,
                Scale = Vector2.One * 0.800f,
            })
            .DrawTexture(new()
            {
                Texture = Assets.Images.Misc.WobblyCircle.Asset.Value,
                Position = NPC.Center,
                Color = new Color(101, 157, 19),
                Rotation = -Main.GameUpdateCount * -0.090f,
                Origin = 16f * Vector2.One,
                Scale = Vector2.One * 0.800f,
            })
            .DrawTexture(new()
            {
                Texture = Assets.Images.Misc.Circle.Asset.Value,
                Position = irisPosition,
                Color = new Color(125, 199, 32),
                Origin = 16f * Vector2.One,
                Scale = Vector2.One * 0.500f,
            })
            .DrawTexture(new()
            {
                Texture = Assets.Images.Misc.Circle.Asset.Value,
                Position = irisPosition,
                Color = GhostColor3,
                Origin = 16f * Vector2.One,
                Scale = Vector2.One * 0.400f,
            })

            .ApplyOutline(new Color(182, 199, 5))
            .ApplyOutline(new Color(182, 199, 5) *3)
            .ApplyOutline(new Color(217, 238, 5) * 0.7f)
            .ApplyOutline(new Color(217, 238, 5) *0.3f)
            .End();

        var maskShake = 0f;

        var maskRotation = NPC.velocity.X * 0.1f;
        if(NPC.IsABestiaryIconDummy) { 
            maskRotation = 0f;
            Lookatplayer = new Vector2(-1,-1) ;
        }

        var glowMultiplier = 0.3f;

        switch(spiritType) {
            case SpiritType.Ram:
                if(State<RamState>() == RamState.Charge) maskShake += Timer * 0.04f;
                if(State<RamState>() == RamState.Concussion) maskRotation = NPC.rotation; // At one point the concussion spinning effect stopped working. This is a fix -Waff
                break;
            case SpiritType.Exploder:
                if(State<ExploderState>() == ExploderState.Exploding) {
                    maskShake += (Main.GameUpdateCount % 4 == 0 ? 1f : 0f) * Timer * 0.07f;
                    maskRotation += Main.rand.NextFloat(-0.001f, 0.001f) * Timer;
                    glowMultiplier = 0.5f;
                }
                break;
            case SpiritType.Splitter:
                if(State<SplitterState>() == SplitterState.Splitting) {
                    maskShake += (Main.GameUpdateCount % 4 == 0 ? 1f : 0f) * Timer * 0.02f;
                    maskRotation += Main.rand.NextFloat(-0.001f, 0.001f) * Timer;
                }
                break;
        }

        spriteBatch.End(out var ss);
        spriteBatch.Begin(ss with { BlendState = BlendState.Additive });

        var maskPositionOffset = _lookDirection * _lookOffset * 10f + Main.rand.NextVector2Unit() * maskShake;

        spriteBatch.Draw(
            glowTexture,
            NPC.Center - screenPos - _lookDirection * _lookOffset * 12f,
            null,
            bigGlowColor * glowMultiplier,
            0f,
            glowTexture.Size() * 0.5f,
            0.35f * glowScale,
            SpriteEffects.None,
            0
        );

        spriteBatch.Draw(
            glowTexture,
            NPC.Center - screenPos - _lookDirection * _lookOffset * 12f,
            null,
            smallGlowColor * glowMultiplier,
            0f,
            glowTexture.Size() * 0.5f,
            0.15f * glowScale,
            SpriteEffects.None,
            0
        );

        if(spiritType == SpiritType.Ram && State<RamState>() == RamState.Dash) {
            var starTex = TextureAssets.Extra[ExtrasID.FallingStar].Value;
            float dashRotation = _data.Ram.DashDirection.ToRotation() + MathHelper.PiOver2;

            Vector2 drawPosition = NPC.Center - screenPos - (_data.Ram.DashDirection * 30f);

            float pulse = 1.5f + MathF.Sin(Main.GameUpdateCount * 0.35f) * 0.15f;
            float finalScale = NPC.scale * maskScale * pulse - 0.2f;

            float glowPulse = 0.4f + MathF.Sin(Main.GameUpdateCount * 0.5f) * 0.2f;
            spriteBatch.Draw(
                starTex,
                drawPosition,
                null,
                GhostColor1 * 0.7f,
                dashRotation,
                starTex.Size() * 0.5f,
                finalScale * 1f,
                SpriteEffects.None,
                0
            );

            spriteBatch.Draw(
                starTex,
                drawPosition - (_data.Ram.DashDirection * 10f),
                null,
                GhostColor1 * 0.5f,
                dashRotation,
                starTex.Size() * 0.5f,
                finalScale * 1.25f,
                SpriteEffects.None,
                0
            );
            
            spriteBatch.Draw(
                glowTexture,
                irisPosition - screenPos,
                null,
                GhostColor1 * 0.1f,
                0f,
                glowTexture.Size() * 0.5f,
                0.1f,
                SpriteEffects.None,
                0
            );

            spriteBatch.Draw(
                glowTexture,
                NPC.Center - screenPos + maskPositionOffset,
                null,
                GhostColor1 * 0.4f,
                0f,
                glowTexture.Size() * 0.5f,
                0.2f,
                SpriteEffects.None,
                0
            );
        }
        spriteBatch.Restart(ss);

        spriteBatch.Draw(
        EyeTexture,
        irisPosition - screenPos + new Vector2(0,8) + Angershake + Lookatplayer,
        new(0, (EyeFrame) * 18, 24, 18),
        Color.White,
        0f,
        new Vector2(EyeTexture.Width * 0.5f, 9),
        Vector2.One * ((Angry * 0.008f) + 1),
        effects,
        0
        );

        var maskTexture = TextureAssets.Npc[Type].Value;

        var maskSource = new Rectangle(
            spiritType switch
            {
                SpiritType.Splitter => 0,
                SpiritType.Exploder => 48,
                _ => 104,
            },
            0,
            spiritType switch
            {
                SpiritType.Splitter => 48,
                SpiritType.Exploder => 54,
                _ => 54,
            },
            44
        );

        var maskOrigin = spiritType switch
        {
            SpiritType.Splitter => new Vector2(26f, 18f),
            SpiritType.Exploder => new Vector2(28f, 22f),
            _ => new Vector2(28, 26),
        };

        if(spiritType != SpiritType.Splitter || _data.Splitter.Depth == 0) {
            Main.EntitySpriteDraw(
                maskTexture,
                NPC.Center - screenPos + maskPositionOffset + (Lookatplayer * 0.2f),
                maskSource,
                drawColor,
                maskRotation,
                maskOrigin,
                NPC.scale * new Vector2(1f - _lookOffset * 0.175f, 1) * maskScale,
                NPC.direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally
            );
        }

        switch(spiritType) {
            case SpiritType.Splitter:
            case SpiritType.Ram:
                spriteBatch.EndBegin(new() { BlendState = BlendState.Additive });
                spriteBatch.Draw(
                    glowTexture,
                    NPC.Center - screenPos + maskPositionOffset,
                    null,
                    Color.White,
                    0f,
                    glowTexture.Size() * 0.5f,
                    0.05f,
                    SpriteEffects.None,
                    0
                );
                spriteBatch.EndBegin(initialSnapshot);
                break;
            case SpiritType.Exploder:
                break;
        }

        return false;
    }
}

public class SpiritContactExplosion : ModProjectile {
    public override string Texture => Assets.Images.Corruption.NPCs.Effigy.CursedSpiritExplode.KEY;
    public override void SetDefaults() {
        Projectile.width = 98;
        Projectile.height = 98;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.knockBack = 0f;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 30;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        CooldownSlot = 0;

        Projectile.aiStyle = -1;
        Main.projFrames[Projectile.type] = 7;
    }
    public override void OnSpawn(IEntitySource source) {
        if(Projectile.ai[0] == 1) {
            Projectile.hostile = true;
        }
        else {
            Projectile.hostile = false;
        }
        if(Projectile.ai[1] == 1) {
            Projectile.friendly = true;
        }
        else {
            Projectile.friendly = false;
        }
    }
    public override void AI() {
        for(int i = 0; i < 5; i++) {
            Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.CursedTorch, Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-3f, 3f), 255, new Color(207, 255, 0));
        }
        Lighting.AddLight(Projectile.Center, 1.0f, 0.9f, 0.1f);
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

    public override void OnHitPlayer(Player target, Player.HurtInfo info) {
        base.OnHitPlayer(target, info);
        target.AddBuff(BuffID.CursedInferno, 60 * 2, false);
    }
}