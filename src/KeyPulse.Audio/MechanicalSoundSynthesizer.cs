using KeyPulse.Core.Models;

namespace KeyPulse.Audio;

public static class MechanicalSoundSynthesizer
{
    public const int SampleRate = 44100;

    public static float[] Synthesize(SoundProfile profile, AcousticGroup group, bool isKeyDown, int variantIndex = 0)
    {
        var durationSec = profile == SoundProfile.Typewriter && group == AcousticGroup.EnterBackspace && isKeyDown
            ? 0.24
            : isKeyDown ? 0.085 : 0.055;

        var length = (int)(SampleRate * durationSec);
        var buffer = new float[length];
        var rng = new Random(HashCode.Combine(profile, group, isKeyDown, variantIndex));

        var baseFreq = GetBaseThockFrequency(profile, group, isKeyDown);
        var clickFreq = GetClickFrequency(profile, isKeyDown);
        var clickWeight = GetClickWeight(profile, isKeyDown);
        var thockWeight = GetThockWeight(profile, isKeyDown);
        var decayRate = GetDecayRate(profile, group, isKeyDown);

        double bpState1 = 0, bpState2 = 0;

        for (var i = 0; i < length; i++)
        {
            var t = i / (double)SampleRate;
            var noise = rng.NextDouble() * 2.0 - 1.0;

            // Band-pass shaped transient noise burst for mechanical switch contact
            bpState1 += 0.35 * (noise - bpState1);
            bpState2 += 0.14 * (bpState1 - bpState2);
            var crispNoise = bpState1 - bpState2;

            // 1. Sharp switch contact / click jacket transient (first 12ms)
            var clickEnv = Math.Exp(-t * (isKeyDown ? 360.0 : 480.0));
            var clickOsc = Math.Sin(2.0 * Math.PI * clickFreq * t + 0.6 * Math.Sin(2.0 * Math.PI * (clickFreq * 1.47) * t));
            var clickSignal = (clickOsc * 0.55 + crispNoise * 1.35) * clickEnv * clickWeight;

            // 2. Keycap / housing bottom-out body resonance ("thock")
            // Slight pitch drop over the first 18ms simulates physical bottom-out impact
            var pitchSweep = baseFreq * (1.0 + 0.55 * Math.Exp(-t * 140.0));
            var bodyEnv = Math.Exp(-t * decayRate);
            var bodyOsc = Math.Sin(2.0 * Math.PI * pitchSweep * t)
                        + 0.35 * Math.Sin(2.0 * Math.PI * (pitchSweep * 2.04) * t);
            var bodySignal = (bodyOsc * 0.72 + bpState2 * 0.65) * bodyEnv * thockWeight;

            // 3. Special Typewriter bell resonance on Enter keydown
            var bellSignal = 0.0;
            if (profile == SoundProfile.Typewriter && group == AcousticGroup.EnterBackspace && isKeyDown)
            {
                var bellEnv = Math.Exp(-t * 13.5);
                bellSignal = (0.35 * Math.Sin(2.0 * Math.PI * 2480.0 * t)
                            + 0.18 * Math.Sin(2.0 * Math.PI * 4960.0 * t)) * bellEnv;
            }

            // 4. Sci-fi UI chirp for CyberUiTick
            var cyberSignal = 0.0;
            if (profile == SoundProfile.CyberUiTick)
            {
                var cFreq = isKeyDown ? (group == AcousticGroup.Spacebar ? 620.0 : 940.0) : 720.0;
                var cEnv = Math.Exp(-t * 165.0);
                cyberSignal = Math.Sin(2.0 * Math.PI * cFreq * (1.0 - 0.3 * t) * t) * cEnv * 0.55;
            }

            // Mouse click micro-switch double-snap
            var mouseSnap = 0.0;
            if (group == AcousticGroup.Mouse)
            {
                var mFreq = isKeyDown ? 2900.0 : 2100.0;
                var mEnv = Math.Exp(-t * 520.0);
                mouseSnap = (Math.Sin(2.0 * Math.PI * mFreq * t) * 0.5 + crispNoise * 1.4) * mEnv * 0.75;
            }

            // Soft attack (0.4ms) to avoid digital speaker pop
            var attack = Math.Min(1.0, t / 0.0004);
            var sample = (clickSignal + bodySignal + bellSignal + cyberSignal + mouseSnap) * attack;

            // Soft limiter (tanh)
            buffer[i] = (float)Math.Tanh(sample * 0.95);
        }

        return buffer;
    }

    private static double GetBaseThockFrequency(SoundProfile profile, AcousticGroup group, bool isKeyDown)
    {
        var profileBase = profile switch
        {
            SoundProfile.CherryMxBlue => 270.0,
            SoundProfile.CherryMxBrown => 210.0,
            SoundProfile.CherryMxRed => 165.0,
            SoundProfile.HolyPanda => 185.0,
            SoundProfile.Typewriter => 295.0,
            SoundProfile.MarblyAsmr => 142.0,
            SoundProfile.CyberUiTick => 310.0,
            _ => 200.0
        };

        var groupMul = group switch
        {
            AcousticGroup.Spacebar => 0.68,
            AcousticGroup.EnterBackspace => 0.84,
            AcousticGroup.Modifier => 0.92,
            AcousticGroup.Mouse => 1.35,
            _ => 1.0
        };

        return profileBase * groupMul * (isKeyDown ? 1.0 : 1.18);
    }

    private static double GetClickFrequency(SoundProfile profile, bool isKeyDown)
    {
        var f = profile switch
        {
            SoundProfile.CherryMxBlue => 3400.0,
            SoundProfile.CherryMxBrown => 2250.0,
            SoundProfile.CherryMxRed => 1450.0,
            SoundProfile.HolyPanda => 1950.0,
            SoundProfile.Typewriter => 3800.0,
            SoundProfile.MarblyAsmr => 1150.0,
            SoundProfile.CyberUiTick => 2800.0,
            _ => 2000.0
        };
        return isKeyDown ? f : f * 0.82;
    }

    private static double GetClickWeight(SoundProfile profile, bool isKeyDown)
    {
        var w = profile switch
        {
            SoundProfile.CherryMxBlue => 0.72,
            SoundProfile.CherryMxBrown => 0.42,
            SoundProfile.CherryMxRed => 0.18,
            SoundProfile.HolyPanda => 0.45,
            SoundProfile.Typewriter => 0.85,
            SoundProfile.MarblyAsmr => 0.14,
            SoundProfile.CyberUiTick => 0.25,
            _ => 0.4
        };
        return isKeyDown ? w : w * 0.45;
    }

    private static double GetThockWeight(SoundProfile profile, bool isKeyDown)
    {
        var w = profile switch
        {
            SoundProfile.CherryMxBlue => 0.48,
            SoundProfile.CherryMxBrown => 0.68,
            SoundProfile.CherryMxRed => 0.82,
            SoundProfile.HolyPanda => 0.88,
            SoundProfile.Typewriter => 0.60,
            SoundProfile.MarblyAsmr => 0.96,
            SoundProfile.CyberUiTick => 0.18,
            _ => 0.65
        };
        return isKeyDown ? w : w * 0.36;
    }

    private static double GetDecayRate(SoundProfile profile, AcousticGroup group, bool isKeyDown)
    {
        var baseDecay = profile switch
        {
            SoundProfile.MarblyAsmr => 42.0,
            SoundProfile.HolyPanda => 48.0,
            SoundProfile.CherryMxRed => 54.0,
            SoundProfile.CherryMxBrown => 60.0,
            SoundProfile.CherryMxBlue => 68.0,
            SoundProfile.Typewriter => 52.0,
            SoundProfile.CyberUiTick => 90.0,
            _ => 58.0
        };
        if (group == AcousticGroup.Spacebar) baseDecay *= 0.82;
        if (!isKeyDown) baseDecay *= 1.45;
        return baseDecay;
    }
}
