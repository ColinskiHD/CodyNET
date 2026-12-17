namespace CodyNET.Core.Devices.Audio;
/// <summary>
/// Combines the three voices into one sample and applies main volume.
/// </summary>
public class Mixer
{
    private ushort _volumeControl;
    public ushort MainVolume => (ushort)(_volumeControl & 0x0F);
    // Bit 7 mutes voice 3
    public bool Voice3Off => (_volumeControl & 0x80) != 0;
    public short Step(ushort voice1, ushort voice2, ushort voice3, ushort volumeControl)
    {
        _volumeControl = volumeControl;

        int sum = voice1 + voice2;
        if (!Voice3Off)
            sum += voice3;
        // Volume is 4 bits
        sum = (MainVolume * sum) >> 4;
        // Shift from unsigned to signed 16-bit
        return (short)(sum - 0x8000);
    }
}