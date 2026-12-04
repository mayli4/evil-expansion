using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Content.Corruption;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using static EvilExpansionMod.Content.Dusts.Smoke;

namespace EvilExpansionMod.Content.Crimson;

public class MarrowEyeRingProjectile : ModProjectile, IPreDrawEverything {
    public override string Texture => Assets.Images.Crimson.NPCs.MarrowEye.Ring.KEY;
    public const int DisapearFrames = 120;

    public override void SetDefaults() {
        Projectile.width = 42;
        Projectile.height = 42;
        Projectile.aiStyle = -1;
        Projectile.friendly = false;
        Projectile.hostile = false;
        Projectile.penetrate = 1;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = false;
        Projectile.timeLeft = 180;
        Projectile.hide = true;
    }

    public override bool ShouldUpdatePosition() => false;

    public override void AI() {
        Projectile.alpha = 255 - (int)(255f * Projectile.timeLeft / DisapearFrames);
    }

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
        behindNPCs.Add(index);
    }

    public void PreDrawEverything() {
        using var pipeline = new RenderPipeline(Graphics.PreDrawTilesQueue, 1f, Graphics.WorldTransformMatrix);

        var texture = Assets.Images.Crimson.NPCs.MarrowEye.Ring.Asset.Value;
        pipeline.DrawTexture(new()
        {
            Texture = texture,
            Position = Projectile.position + new Vector2(0, texture.Height),
            Source = null,
            Rotation = Projectile.rotation - MathHelper.PiOver2,
            Color = Lighting.GetColor(Projectile.Center.ToTileCoordinates()) * (((255 - Projectile.alpha) / 255f) * 0.33f),
            Origin = new Vector2(0,0),
        });
    }
}
