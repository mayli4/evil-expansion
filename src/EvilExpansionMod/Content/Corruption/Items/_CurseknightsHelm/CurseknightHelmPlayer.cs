using EvilExpansionMod.Common;
using Microsoft.Xna.Framework;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Corruption;

public class CurseknightsHelmPlayer : ModPlayer {
    internal VerletChain FireChain = null!;

    public bool IsWearingHelm; // UpdateAccessory uses this to tell Modplayer if the helmet is in the accessory slot
    public bool HideVisual; // UpdateAccessory uses this to tell Modplayer if the accessory is hidden
    public bool IsBuffed;
    public bool IsBelowThreshold;
    public int ReformTimer;
    public int ActiveReformParticles;

    private Vector2 FireOrigin => Player.RotatedRelativePoint(Player.MountedCenter) + new Vector2(0f, -10f);

    public override void PostUpdate() {
        if(ReformTimer > 0) {
            ReformTimer--;
            if(ReformTimer <= 0) {
                CurseknightsHelm.HelmExploded = false;
            }
        }

        FireChain ??= new(FireOrigin, [.. Enumerable.Repeat(4f, 8)]);

        FireChain.Gravity = new Vector2(-Player.direction * 1.4f, -2.2f);
        FireChain.Damping = 0.75f;

        FireChain.Update(FireOrigin, null);

        int buffedIndex = Player.FindBuffIndex(ModContent.BuffType<CursedWrath>());
        if(buffedIndex >= 1) {
            IsBuffed = true;
        }
        else IsBuffed = false;
    }

    public override void ResetEffects() {
        IsWearingHelm = false;
        IsBuffed = false;
    }

    public override void FrameEffects() {
        if(IsWearingHelm && !HideVisual) {
            Player.head = (CurseknightsHelm.HelmExploded || ActiveReformParticles > 0)
                ? CurseknightsHelm.HelmOff
                : CurseknightsHelm.HelmOn;
        }
    }
    public override void OnHurt(Player.HurtInfo hurtInfo) { // Inflictng +8s Cursed Inferno when above HP threshold
        if(IsWearingHelm && !IsBelowThreshold) {
            int buffIndex = Player.FindBuffIndex(ModContent.BuffType<WeakCursedInferno>());
            if(buffIndex != -1) {
                int timeLeftInTicks = Player.buffTime[buffIndex];
                Player.AddBuff(ModContent.BuffType<WeakCursedInferno>(), (int)((8 * 60 + timeLeftInTicks) * CurseknightsHelm.DifficultylessDebuff), false);
            }
            else {
                Player.AddBuff(ModContent.BuffType<WeakCursedInferno>(), (int)(8 * 60 * CurseknightsHelm.DifficultylessDebuff), false);
            }

            for(int i = 0; i < 8; i++) { //On-hit VFX goes here
                var burstStrength = Main.rand.NextFloat(-10f, 10f) * 0.5f;
                Dust.NewDust(Player.position, Player.width, Player.height, DustID.CursedTorch, burstStrength, burstStrength, 255, default, Main.rand.NextFloat(0.5f, 2f));
            }
            SoundEngine.PlaySound(SoundID.Item73 with { Volume = 0.2f, Pitch = -0.5f }, Player.position);
        }
    }
}

