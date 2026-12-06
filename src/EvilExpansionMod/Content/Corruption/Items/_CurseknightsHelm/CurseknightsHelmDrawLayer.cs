using Daybreak.Common.Rendering;
using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Utilities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Corruption;

internal class CurseknightsHelmDrawLayer : PlayerDrawLayer {
    private static RenderTargetLease _targetLease = null!;

    public override void Load() {
        Main.QueueMainThreadAction(() =>
        {
            _targetLease = ScreenspaceTargetPool.Shared.Rent(Graphics.Device);
        });
    }

    public override void Unload() {
        Main.QueueMainThreadAction(() =>
        {
            _targetLease.Dispose();
        });
    }

    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.Head);

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) {
        if(drawInfo.drawPlayer.dead)
            return false;

        var modPlayer = drawInfo.drawPlayer.GetModPlayer<CurseknightsHelmPlayer>();
        return modPlayer.IsWearingHelm && !modPlayer.HideVisual;
    }

    protected override void Draw(ref PlayerDrawSet drawInfo) {
        var drawPlayer = drawInfo.drawPlayer;
        var modPlayer = drawPlayer.GetModPlayer<CurseknightsHelmPlayer>();

        var headPosition = new Vector2(
            (int)(drawInfo.Position.X - Main.screenPosition.X - drawPlayer.bodyFrame.Width / 2 + drawPlayer.width / 2),
            (int)(drawInfo.Position.Y - Main.screenPosition.Y + drawPlayer.height - drawPlayer.bodyFrame.Height + 4f)
        ) + drawPlayer.headPosition + drawInfo.headVect;

        var immuneAlphaMultiplier = ((255f - drawInfo.drawPlayer.immuneAlpha) / 255f);

        const float flameWidth = 22f;

        using(var scope = _targetLease.Scope(true, Color.Transparent)) {
            using var pipeline = Graphics.Begin(0.5f * Main.GameViewMatrix.Zoom.X, Matrix.Identity);
            pipeline.SetBlendState(BlendState.Additive);

            var glowTexture = Assets.Images.Sample.Glow1.Asset.Value;
            var circleTexture = Assets.Images.Misc.Circle.Asset.Value;

            if(CurseknightsHelm.HelmExploded) {
                var anchor = headPosition - drawInfo.headVect + new Vector2(drawPlayer.bodyFrame.Width * 0.5f, 18f) + Main.screenPosition;
                anchor += Main.OffsetsPlayerHeadgear[drawPlayer.bodyFrame.Y / drawPlayer.bodyFrame.Height] * drawPlayer.gravDir;

                const float anchorBoundsRadius = 50f;
                var flameStrength = modPlayer.IsBuffed ? 1f : 0.75f;
                var positions = modPlayer.FireChain.Positions;
                int activePoints = (int)(positions.Count() * flameStrength);

                var fireEffect = Assets.Shaders.Pixel.CursedSpiritFire.Asset.Value;
                pipeline
                    .SetTexture(0, Assets.Images.Sample.Noise2.Asset.Value)
                    .SetTexture(1, Assets.Images.Sample.Noise6.Asset.Value)
                    .SetEffectParams(
                        fireEffect,
                        ("uTime", 0.025f * Main.GameUpdateCount + drawPlayer.whoAmI * 3.432f),
                        ("uStepY", 0.085f),
                        ("uColor1", CursedSpiritNPC.GhostColor2 * immuneAlphaMultiplier),
                        ("uColor2", new Color(230, 255, 0) * immuneAlphaMultiplier),
                        ("uStepColor", 0.05f),
                        ("uScale", 0.65f))
                    .DrawTrail(
                        modPlayer.FireChain.Positions
                            .Take(Math.Max(2, activePoints))
                            .Select(p => p - Main.screenPosition)
                            .ToArray(),
                        t => flameWidth * flameStrength * (1f - t) + 10f, // Previously, this was static... I removed it so that I could mess with the width, I hope this didn't break anything -Waff
                        _ => Color.White * immuneAlphaMultiplier,
                        fireEffect)
                    // need this so the circle doesnt jitter? assuming due to aggressive viewport crop matrix
                    .DrawTexture(new DrawTextureOptions
                    {
                        Texture = TextureAssets.MagicPixel.Value,
                        Position = anchor - new Vector2(anchorBoundsRadius) - Main.screenPosition,
                        Size = new Vector2(anchorBoundsRadius * 2f) * flameStrength,
                        Color = Color.Transparent,
                    })
                    .DrawTexture(new DrawTextureOptions // This is the "circle" of flame around the player's head
                    {
                        Texture = circleTexture,
                        Position = anchor - Main.screenPosition,
                        Color = CursedSpiritNPC.GhostColor2 * immuneAlphaMultiplier * 1f,
                        Origin = 16f * Vector2.One,
                        Scale = Vector2.One * 0.70f * flameStrength,
                    })
                    .ApplyOutline(CursedSpiritNPC.GhostColor1 * immuneAlphaMultiplier * 0.5f)
                    .DrawTexture(new DrawTextureOptions // This is the glow
                    {
                        Texture = glowTexture,
                        Position = anchor - Main.screenPosition,
                        Color = CursedSpiritNPC.GhostColor1 * 0.45f * immuneAlphaMultiplier * 0.6f,
                        Origin = glowTexture.Size() / 2f,
                        Scale = Vector2.One * 0.13f * flameStrength,
                    })
                    .ApplyBloom(0.1f * flameStrength);
            }
        }

        drawInfo.DrawDataCache.Add(new DrawData(
            _targetLease.Target,
            Vector2.Zero,
            Color.White));

        var helmTexture = CurseknightsHelm.HelmExploded
            ? Assets.Images.Corruption.Items.CurseknightsHelm.CurseknightsHelmOff_HeadGlow.Asset
            : Assets.Images.Corruption.Items.CurseknightsHelm.CurseknightsHelmOn_HeadGlow.Asset;

        var drawData = new DrawData(
            helmTexture.Value,
            headPosition,
            drawPlayer.bodyFrame,
            Color.White * immuneAlphaMultiplier,
            drawPlayer.headRotation,
            drawInfo.headVect,
            1f,
            drawInfo.playerEffect)
        {
            shader = drawInfo.cHead,
        };

        drawInfo.DrawDataCache.Add(drawData);
    }
}
