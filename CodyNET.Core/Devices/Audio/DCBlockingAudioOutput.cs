using CodyNET.Core.Interfaces;

namespace CodyNET.Core.Devices.Audio;
///<summary> 
/// Removes constant DC offset before passing it on to the audio output.
///</summary>
public class DCBlockingAudioOutput : IAudioOutput
{
    private readonly IAudioOutput? _audioOutput;
    // Silence from the mixer is -0x8000, starting there avoids a click at startup
    private double _previousInput = short.MinValue;
    private double _previousOutput;
    // Cutoff of about 13 Hz at 16 kHz
    private const double P = 0.995;
    private const double MIN = short.MinValue;
    private const double MAX = short.MaxValue;
    public DCBlockingAudioOutput(IAudioOutput? audioOutput = null)
    {
        _audioOutput = audioOutput;
    }
    public void RenderSample(short inputSample)
    {   //y[n] = p · y[n–1] + x[n]–x[n–1]
        double output = P * _previousOutput + inputSample - _previousInput;
        // Clamped, as the output can briefly exceed 16 bits
        _audioOutput?.RenderSample((short)Math.Clamp(Math.Round(output), MIN, MAX));
        _previousInput = inputSample;
        _previousOutput = output;
    }
}