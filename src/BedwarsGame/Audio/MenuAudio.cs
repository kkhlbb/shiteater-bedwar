using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

public static class MenuAudio
{
    private static SoundEffect? _move;
    private static SoundEffect? _confirm;
    private static SoundEffect? _back;

    public static float Volume { get; set; } = 0.6f;

    public static void Initialize()
    {
        Dispose();
        try
        {
            _move = CreateTone(0.055f, 480f, 620f, 0.28f);
            _confirm = CreateTone(0.12f, 620f, 920f, 0.42f);
            _back = CreateTone(0.11f, 440f, 280f, 0.35f);
        }
        catch (Exception ex) when (ex is NoAudioHardwareException or InvalidOperationException or ArgumentException or ExternalException)
        {
            Debug.WriteLine($"[MenuAudio] Failed to initialize menu audio: {ex.Message}");
            Dispose();
        }
    }

    public static void Dispose()
    {
        _move?.Dispose();
        _move = null;
        _confirm?.Dispose();
        _confirm = null;
        _back?.Dispose();
        _back = null;
    }

    public static void PlayMove() => Play(_move);

    public static void PlayConfirm() => Play(_confirm);

    public static void PlayBack() => Play(_back);

    private static void Play(SoundEffect? effect)
    {
        try
        {
            effect?.Play(MathHelper.Clamp(Volume, 0f, 1f), 0f, 0f);
        }
        catch (Exception ex) when (ex is NoAudioHardwareException or InstancePlayLimitException or InvalidOperationException or ExternalException)
        {
            Debug.WriteLine($"[MenuAudio] Failed to play sound effect: {ex.Message}");
        }
    }

    private static SoundEffect CreateTone(float duration, float startFrequency, float endFrequency, float volume)
    {
        const int sampleRate = 22050;
        int sampleCount = (int)(duration * sampleRate);
        byte[] data = new byte[sampleCount * 2];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float progress = t / duration;
            float frequency = MathHelper.Lerp(startFrequency, endFrequency, progress);
            float envelope = Math.Min(1f, progress * 10f) * Math.Min(1f, (1f - progress) * 6f);
            float sample = MathF.Sin(MathF.PI * 2f * frequency * t) * volume * envelope;
            short value = (short)(sample * short.MaxValue);
            data[i * 2] = (byte)(value & 0xFF);
            data[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
        }

        return new SoundEffect(data, sampleRate, AudioChannels.Mono);
    }
}
