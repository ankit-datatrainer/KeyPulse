using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using KeyPulse.Core.Models;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace KeyPulse.Audio;

/// <summary>
/// Plays synthesized key sounds through a small polyphonic mixer.
///
/// Built to stay out of the way when nothing is playing: the output device is opened on the
/// first sound, and closed down again after a short silence so Windows can let the audio
/// hardware sleep. Samples are synthesized per profile on demand rather than all up front.
/// </summary>
public sealed class PolyphonicSoundEngine : IDisposable
{
    private const int IdleStopMs = 2500;
    private const int VariantCount = 3;

    private readonly ConcurrentDictionary<(SoundProfile, AcousticGroup, bool, int), float[]> _cache = new();
    private readonly object _lock = new();
    private readonly ManualResetEventSlim _playbackEnded = new(initialState: true);
    private readonly Timer _idleTimer;
    private WaveOutEvent? _waveOut;
    private MixingSampleProvider? _mixer;
    private long _lastPlayTick;
    private int _warmProfile = -1;
    private bool _deviceFailed;
    private bool _disposed;

    public bool IsAudioDeviceAvailable => !_deviceFailed && waveOutGetNumDevs() > 0;

    public PolyphonicSoundEngine()
    {
        _idleTimer = new Timer(_ => StopIfIdle(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public void PlayKeySound(KeyCode key, bool isKeyDown, SoundSettings settings)
    {
        if (_disposed || !settings.Enabled || settings.Volume <= 0.001) return;
        if (!isKeyDown && !settings.PlayKeyUpSound) return;

        var group = KeyMapRegistry.Get(key).AcousticGroup;
        if (group == AcousticGroup.Mouse && !settings.PlayMouseClickSound) return;

        PlaySample(settings.Profile, group, isKeyDown, settings.Volume, settings.PitchVariation);
    }

    public void PlayTestBurst(SoundProfile profile, double volume, double pitchVariation)
    {
        PlaySample(profile, AcousticGroup.Standard, true, volume, pitchVariation);
    }

    public float[] GetCachedSample(SoundProfile profile, AcousticGroup group, bool isKeyDown, int variant = 0)
    {
        return _cache.GetOrAdd((profile, group, isKeyDown, variant),
            k => MechanicalSoundSynthesizer.Synthesize(k.Item1, k.Item2, k.Item3, k.Item4));
    }

    /// <summary>
    /// Synthesizes one profile's samples on a background thread so the first keystrokes are
    /// instant, and releases the samples of any profile that is no longer selected.
    /// </summary>
    public void Prewarm(SoundProfile profile)
    {
        if (_disposed || Interlocked.Exchange(ref _warmProfile, (int)profile) == (int)profile) return;

        Task.Run(() =>
        {
            foreach (var key in _cache.Keys)
            {
                if (key.Item1 != profile) _cache.TryRemove(key, out _);
            }

            foreach (var group in Enum.GetValues<AcousticGroup>())
            {
                for (var v = 0; v < VariantCount; v++)
                {
                    GetCachedSample(profile, group, true, v);
                    GetCachedSample(profile, group, false, v);
                }
            }
        });
    }

    private void PlaySample(SoundProfile profile, AcousticGroup group, bool isKeyDown, double volume, double pitchVariation)
    {
        if (_disposed || _deviceFailed) return;

        Prewarm(profile);

        var variant = Random.Shared.Next(0, VariantCount);
        var samples = GetCachedSample(profile, group, isKeyDown, variant);

        var gain = (float)Math.Clamp(volume, 0.0, 1.0);
        var jitter = pitchVariation > 0
            ? 1.0 + (Random.Shared.NextDouble() * 2.0 - 1.0) * Math.Clamp(pitchVariation, 0.0, 0.25)
            : 1.0;

        lock (_lock)
        {
            if (_disposed || !EnsureDevice()) return;

            _mixer!.AddMixerInput(new CachedSampleVoiceProvider(samples, gain, jitter, _mixer.WaveFormat));
            Volatile.Write(ref _lastPlayTick, Environment.TickCount64);

            if (_waveOut!.PlaybackState != PlaybackState.Playing)
            {
                try
                {
                    // Let a just-stopped playback thread finish before starting the next one.
                    _playbackEnded.Wait(120);
                    _playbackEnded.Reset();
                    _waveOut.Play();
                    _idleTimer.Change(IdleStopMs, IdleStopMs);
                }
                catch
                {
                    _playbackEnded.Set();
                }
            }
        }
    }

    /// <summary>Opens the output device the first time a sound is actually needed. Caller holds the lock.</summary>
    private bool EnsureDevice()
    {
        if (_waveOut is not null) return true;
        if (_deviceFailed) return false;

        // NAudio raises PlaybackStopped through the SynchronizationContext it captures at construction.
        // Constructing without one keeps that callback off the UI thread, which may be waiting on it.
        var previousContext = SynchronizationContext.Current;
        try
        {
            SynchronizationContext.SetSynchronizationContext(null);
            var format = WaveFormat.CreateIeeeFloatWaveFormat(MechanicalSoundSynthesizer.SampleRate, 2);
            var mixer = new MixingSampleProvider(format) { ReadFully = true };
            var waveOut = new WaveOutEvent { DesiredLatency = 45, NumberOfBuffers = 3 };
            waveOut.PlaybackStopped += (_, _) => _playbackEnded.Set();
            waveOut.Init(mixer);
            _mixer = mixer;
            _waveOut = waveOut;
            return true;
        }
        catch
        {
            // Headless / no sound output device attached: degrade gracefully
            _deviceFailed = true;
            _waveOut = null;
            _mixer = null;
            return false;
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }
    }

    private void StopIfIdle()
    {
        if (Environment.TickCount64 - Volatile.Read(ref _lastPlayTick) < IdleStopMs) return;

        lock (_lock)
        {
            if (_disposed || _waveOut is null) return;
            if (Environment.TickCount64 - Volatile.Read(ref _lastPlayTick) < IdleStopMs) return;

            _idleTimer.Change(Timeout.Infinite, Timeout.Infinite);
            if (_waveOut.PlaybackState == PlaybackState.Playing)
            {
                try { _waveOut.Stop(); } catch { _playbackEnded.Set(); }
            }
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed) return;
            _disposed = true;
            _idleTimer.Dispose();
            try
            {
                _waveOut?.Stop();
                _waveOut?.Dispose();
            }
            catch
            {
                // ignore shutdown audio exceptions
            }
        }
    }

    [DllImport("winmm.dll")]
    private static extern int waveOutGetNumDevs();

    private sealed class CachedSampleVoiceProvider : ISampleProvider
    {
        private readonly float[] _monoSamples;
        private readonly float _gain;
        private readonly double _step;
        private double _cursor;

        public CachedSampleVoiceProvider(float[] monoSamples, float gain, double pitchRatio, WaveFormat format)
        {
            _monoSamples = monoSamples;
            _gain = gain;
            _step = Math.Clamp(pitchRatio, 0.75, 1.35);
            WaveFormat = format;
        }

        public WaveFormat WaveFormat { get; }

        public int Read(float[] buffer, int offset, int count)
        {
            var written = 0;
            while (written + 1 < count)
            {
                var idx = (int)_cursor;
                if (idx >= _monoSamples.Length)
                {
                    break;
                }

                var frac = (float)(_cursor - idx);
                var s0 = _monoSamples[idx];
                var s1 = idx + 1 < _monoSamples.Length ? _monoSamples[idx + 1] : 0f;
                var val = (s0 + (s1 - s0) * frac) * _gain;

                buffer[offset + written] = val;
                buffer[offset + written + 1] = val;
                written += 2;
                _cursor += _step;
            }

            return written;
        }
    }
}
