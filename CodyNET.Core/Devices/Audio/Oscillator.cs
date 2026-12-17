namespace CodyNET.Core.Devices.Audio;
/// <summary>
/// Generates the raw waveform of a voice at a given frequency.
/// </summary>
public class Oscillator
{
    public ushort Phase { get; private set; }
    // Set when the phase wraps around, needed for sync
    public bool Overflowed { get; private set; }
    public ushort Wave { get; private set; }
    private const ushort MASK_16 = 0xFFFF;
    private const ushort PHASEBIT_NOISE = 0x4000;// Phase accumulator bit to check when generating noise values
    public void Step(ushort frequency, Waveform waveform, ushort noise, ushort pwm = 0)
    {
        // Cody approximates freq * 4000 / 16000
        int freq_coefficient = frequency >> 2;
        int temp_phase = Phase + freq_coefficient;
        Overflowed = temp_phase > 0xFFFF;
        switch (waveform)
        {
            case Waveform.Triangle:
                Wave = Triangle(Phase);
                break;
            case Waveform.Sawtooth:
                Wave = Sawtooth(Phase);
                break;
            case Waveform.Pulse:
                Wave = Pulse(Phase, pwm);
                break;
            case Waveform.Noise:
                Wave = Noise(Phase, noise, temp_phase, Wave);
                break;
            default:
                break;
        }
        // Cast keeps only the lower 16 bits, so the overflow wraps around.
        Phase = (ushort)temp_phase;
    }

    private static ushort Sawtooth(ushort Phase)
    {
        return Phase;
    }
    // Phase is doubled to cover the full range in half a period,
    // in the second half it is inverted so the wave falls again
    private static ushort Triangle(ushort Phase)
    {
        bool bit_15 = (Phase & 0x8000) != 0;
        ushort wave = (ushort)(Phase << 1);
        if (bit_15)
        {
            wave = (ushort)(MASK_16 ^ wave);
        }
        return wave;
    }
    // 12-bit pulse width shifted to 16 bits, high while the phase is below pwm
    private static ushort Pulse(ushort Phase, ushort pwm)
    {
        pwm = (ushort)(pwm << 4);
        bool high = Phase < pwm;
        ushort wave = 0x0000;
        if (high)
        {
            wave = MASK_16;
        }
        return wave;
    }
    // Keeps the last value and only takes a new one from the NoiseGenerator
    // when bit 14 of the phase changes
    private static ushort Noise(ushort Phase, ushort noise, int temp_phase, ushort lastWave)
    {
        ushort wave = lastWave;
        ushort temp = Phase;
        temp = (ushort)(temp ^ temp_phase);
        if ((temp & PHASEBIT_NOISE) != 0)
        {
            wave = noise;
        }
        return wave;
    }
    public void ResetPhase()
    {
        Phase = 0;
    }
}
public enum Waveform
{
    None,
    Triangle,
    Sawtooth,
    Pulse,
    Noise
}
