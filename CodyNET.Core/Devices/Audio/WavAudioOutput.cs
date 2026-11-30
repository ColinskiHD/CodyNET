using System;
using CodyNET.Core.Interfaces;
using NAudio.Wave;

namespace CodyNET.Core.Devices.Audio;

/// <summary>
/// Decorator that records every sample to a 16-bit mono PCM WAV file
/// and forwards it unchanged to the next output.
/// WaveFileWriter usage based on M. Heath, "How to use WaveFileWriter" (2011),
/// https://www.markheath.net/post/how-to-use-wavefilewriter
/// (WriteData was renamed to Write in NAudio 1.5).
/// </summary>
public sealed class WavAudioOutput : IAudioOutput, IDisposable
{
    private readonly IAudioOutput? _audioOutput;
    private readonly WaveFileWriter _writer;
    private readonly byte[] _buffer = new byte[2];
    private readonly object _lock = new();
    private bool _disposed;

    public WavAudioOutput(string path, int sampleRate, IAudioOutput? audioOutput = null)
    {
        _audioOutput = audioOutput;
        _writer = new WaveFileWriter(path, new WaveFormat(sampleRate, 16, 1)); // 16 bit, mono

        // Environment.Exit() does not call Dispose, but it does raise ProcessExit
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Dispose();
    }

    public void RenderSample(short sample)
    {
        lock (_lock)
        {
            if (!_disposed)
            {
                _buffer[0] = (byte)sample;        // little-endian: low byte first
                _buffer[1] = (byte)(sample >> 8);
                _writer.Write(_buffer, 0, 2);
            }
        }
        _audioOutput?.RenderSample(sample);
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed) return;
            _disposed = true;
            _writer.Dispose();                    // writes the final sizes into the WAV header
        }
    }
}