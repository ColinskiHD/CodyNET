namespace CodyNET.Core.Devices.Audio;
/// <summary>
/// LFSR provides pseudo-random values for the noise waveform, shared by all voices.
/// </summary>
public class NoiseGenerator
{
    // Variable for the noise generator (Galois linear feedback shift register);
    public ushort Value = 0xACE1;
    public void Step() => Value = Next(Value);
    // Value to AND with the current LFSR value (for noise generation)
    private const ushort NOISE_BITS = 0xB400;
    // Shifts right by one, if the shifted-out bit was set the register is ANDed with NOISE_BITS
    internal static ushort Next(ushort value)
    {
        ushort temp = (ushort)(value & 0x0001);
        temp = (ushort)-temp; // 0x0000 or 0xFFFF depending on the lowest bit
        temp = (ushort)(temp & NOISE_BITS);
        value = (ushort)(value >> 1);
        value = (ushort)(value ^ temp);
        return value;
    }
}