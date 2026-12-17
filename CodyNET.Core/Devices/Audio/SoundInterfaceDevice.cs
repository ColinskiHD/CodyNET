using CodyNET.Core.Cody;
using CodyNET.Core.Interfaces;
namespace CodyNET.Core.Devices.Audio;
/// <summary>
/// Emulates the Cody SID. Stores the SID registers, generates samples at 16 kHz
/// and passes them to the audio output.
/// </summary>
public class SoundInterfaceDevice : IAudioDevice
{
    // Store sound memory locally in the device, for easy access
    private readonly byte[] _soundMemory = new byte[0x100];
    private readonly Voice[] _voices;
    private readonly NoiseGenerator _noiseGenerator = new();
    public IReadOnlyList<Voice> Voices => _voices;
    private Mixer _mixer = new();
    private long _lastcycle;
    private long _cpuHz = 1_000_000;//1Mhz
    private long _sampleAcc;
    // 16Khz Sample rate
    private readonly long _SAMPLERATE = 16_000;
    // Maps each voice to the voice it depends on for sync and ring modulation (1 <- 3, 2 <- 1, 3 <- 2)
    private static readonly IReadOnlyDictionary<int, int> SecondaryVoice = new Dictionary<int, int> { { 0, 2 }, { 1, 0 }, { 2, 1 } };
    // === IMemoryMappedDevice ===
    public ushort StartAddress => SID_BASE;
    public ushort EndAddress => 0xD41C;
    public bool SupportsRead => true;
    public bool SupportsWrite => true;
    // === Address Constants ===
    public const ushort SID_BASE = 0xD400;
    public const ushort VOICE1_OFFSET = 0x00;
    public const ushort VOICE2_OFFSET = 0x07;
    public const ushort VOICE3_OFFSET = 0x0E;
    private const ushort VOLUME_REGISTER = 0x18;
    public const ushort VOICE3_OSC = 0x1B; // read-only oscillator output of voice 3
    public const ushort VOICE3_ENV = 0x1C; // read-only envelope output of voice 3
    private readonly IAudioOutput? _audioOutput;

    private ushort VolumeControl => _soundMemory[VOLUME_REGISTER];

    // Ring buffers for the oscilloscope view
    public const int ScopeSize = 320; // 20 ms
    public short[][] ScopeSamples { get; } = [
        new short[ScopeSize], // voice 1
        new short[ScopeSize], // voice 2
        new short[ScopeSize]  // voice 3
    ];
    private int _scopeIndex;

    public SoundInterfaceDevice(IAudioOutput? audioOutput = null)
    {
        _audioOutput = audioOutput;
        _voices = [new Voice(SID_BASE, _soundMemory, VOICE1_OFFSET),
                   new Voice(SID_BASE, _soundMemory, VOICE2_OFFSET),
                   new Voice(SID_BASE, _soundMemory, VOICE3_OFFSET)];
    }
    public void SetClockFrequency(long cyclesPerSecond)
    {
        _cpuHz = cyclesPerSecond;
    }
    // Called after each CPU instruction.   
    public Interrupt Update(long cycle)
    {
        var delta = cycle - _lastcycle;
        _lastcycle = cycle;
        if (delta <= 0)
        {
            return Interrupt.None;
        }
        // Remainder is carried over, similar to Bresenham's line algorithm
        _sampleAcc += delta * _SAMPLERATE;
        while (_sampleAcc >= _cpuHz)
        {
            _sampleAcc -= _cpuHz;
            GenerateSample();
        }
        return Interrupt.None;
    }

    public byte Read(ushort address)
    {
        if (address < StartAddress || address > EndAddress)
            throw new ArgumentOutOfRangeException(nameof(address), $"Address {address:X4} is out of range for SID device.");
        return _soundMemory[address - StartAddress];
    }

    public void Write(ushort address, byte value)
    {
        if (address < StartAddress || address > EndAddress)
            throw new ArgumentOutOfRangeException(nameof(address), $"Address {address:X4} is out of range for SID device.");
        _soundMemory[address - StartAddress] = value;
    }
    private void GenerateSample()
    {
        _noiseGenerator.Step();
        StepVoices();
        UpdateScope();
        // Upper eight bits of voice 3, readable by programs, e.g. for pseudo-random numbers
        _soundMemory[VOICE3_OSC] = (byte)(_voices[2].Wave >> 8);
        _soundMemory[VOICE3_ENV] = (byte)(_voices[2].Envelope >> 8);
        short sample = _mixer.Step(_voices[0].Output, _voices[1].Output, _voices[2].Output, VolumeControl);

        _audioOutput?.RenderSample(sample);
    }
    // Wave scaled by the envelope and shifted so that silence lies on the center line
    private void UpdateScope()
    {
        for (int i = 0; i < 3; i++)
        {
            ScopeSamples[i][_scopeIndex] = (short)(((_voices[i].Wave - 0x8000) * _voices[i].Envelope) >> 16);
        }
        _scopeIndex = (_scopeIndex + 1) % ScopeSize;
    }
    // Sync is checked before and ring modulation after each voice is stepped
    private void StepVoices()
    {
        for (int i = 0; i < 3; i++)
        {
            SyncVoiceAWithVoiceB(_voices, i, SecondaryVoice[i]);
            _voices[i].Step(_noiseGenerator.Value);
            RingModVoiceAWithVoiceB(_voices, i, SecondaryVoice[i]);
        }
    }
    // Resets the phase of voice a when the phase of voice b overflowed
    private static void SyncVoiceAWithVoiceB(Voice[] voices, int a, int b)
    {
        if (voices[a].Sync && voices[b].Overflowed)
        {
            voices[a].ResetPhase();
        }
    }
    // Inverts the wave of voice a while bit 15 of the phase of voice b is set.
    // Like the Cody SID, this is applied to every waveform, not only triangle.
    private static void RingModVoiceAWithVoiceB(Voice[] voices, int a, int b)
    {
        if (voices[a].RingMod && (voices[b].Phase & 0x8000) != 0)
        {
            voices[a].InvertWave();
        }
    }
}