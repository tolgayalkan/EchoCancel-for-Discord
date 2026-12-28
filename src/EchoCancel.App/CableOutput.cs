using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using EchoCancel.Core;

namespace EchoCancel.App;

/// <summary>Sanal kabloya (CABLE Input) giden ses çıkışı.</summary>
internal interface ICableOutput : IDisposable
{
    /// <summary>Çıkış hata ya da aygıt kaybı nedeniyle durdu.</summary>
    event Action<Exception?>? Stopped;
    int SampleRate { get; }
    /// <summary>true: özel mod. Ses Windows karıştırıcısına uğramaz, Discord'un tam ekran paylaşımı yakalayamaz.</summary>
    bool Exclusive { get; }
    string Describe { get; }
}

/// <summary>
/// Özel mod (WASAPI exclusive) çıkış. Paylaşımlı modda kabloya yazılan ses, Windows ses motorundan geçtiği için
/// Discord'un "tüm ekranı paylaş" ses yakalamasına da giriyordu (yayında ses iki kez gidiyordu). Özel modda ses
/// doğrudan sürücüye gider; tam ekran yakalaması onu görmez. Kullanıcının bilgisayarında ölçüldü:
/// paylaşımlı modda ekran paylaşım sesinde −15 dBFS, özel modda −171 dBFS (sessizlik); Discord mikrofonu iki durumda da −15 dBFS.
/// </summary>
internal sealed class ExclusiveCableOutput : ICableOutput
{
    private readonly AudioClient _client;
    private readonly AudioRenderClient _render;
    private readonly DriftBuffer _buf;
    private readonly int _bufFrames, _bytesPerSample, _validBits;
    private readonly Thread _thread;
    private volatile bool _stop;
    private float[] _mono;
    private byte[] _tmp;

    public event Action<Exception?>? Stopped;
    public int SampleRate { get; }
    public bool Exclusive => true;
    public string Describe { get; }

    private ExclusiveCableOutput(AudioClient client, WaveFormat fmt, int validBits, Func<int, DriftBuffer> makeBuffer)
    {
        _client = client;
        SampleRate = fmt.SampleRate;
        _bytesPerSample = fmt.BitsPerSample / 8;
        _validBits = validBits;
        _bufFrames = client.BufferSize;
        _render = client.AudioRenderClient;
        _buf = makeBuffer(SampleRate);
        _mono = new float[_bufFrames];
        _tmp = new byte[_bufFrames * _bytesPerSample * 2];
        Describe = $"{SampleRate} Hz, 2 ch, {validBits} bit, {L.T("özel mod", "exclusive")}";
        Fill(_bufFrames); // başlamadan önce tamponu sessizlikle doldur
        _client.Start();
        _thread = new Thread(Loop) { IsBackground = true, Name = "EchoCancel.CableOut", Priority = ThreadPriority.Highest };
        _thread.Start();
    }

    /// <summary>Özel modda açmayı dener; kablo izin vermezse null döner (çağıran paylaşımlı moda geçer).</summary>
    public static ExclusiveCableOutput? TryOpen(MMDevice dev, Func<int, DriftBuffer> makeBuffer, out string reason)
    {
        reason = "";
        // Kullanıcının bilgisayarında 48 kHz/16 bit çalıştı; 32 bit float reddedildi (0x88890008).
        var candidates = new (int rate, int bits, int valid)[] { (48000, 16, 16), (48000, 32, 24), (48000, 24, 24), (44100, 16, 16), (96000, 16, 16) };
        foreach (var (rate, bits, valid) in candidates)
        {
            AudioClient? ac = null;
            try
            {
                var fmt = new PcmExtensible(rate, bits, valid, 2);
                ac = dev.AudioClient;
                const long period = 300_000; // 30 ms
                ac.Initialize(AudioClientShareMode.Exclusive, AudioClientStreamFlags.None, period, period, fmt, Guid.Empty);
                return new ExclusiveCableOutput(ac, fmt, valid, makeBuffer);
            }
            catch (Exception ex)
            {
                reason = $"{rate}/{valid}: {ex.Message}";
                try { ac?.Dispose(); } catch { }
            }
        }
        return null;
    }

    private void Loop()
    {
        Native.EnterProAudio();
        Native.timeBeginPeriod(1);
        Exception? error = null;
        try
        {
            while (!_stop)
            {
                Thread.Sleep(3);
                int free = _bufFrames - _client.CurrentPadding;
                if (free > 0) Fill(free);
            }
        }
        catch (Exception ex) { error = ex; }
        finally { Native.timeEndPeriod(1); }
        if (!_stop) try { Stopped?.Invoke(error); } catch { }
    }

    private void Fill(int frames)
    {
        if (_mono.Length < frames) _mono = new float[frames];
        int bytes = frames * _bytesPerSample * 2;
        if (_tmp.Length < bytes) _tmp = new byte[bytes];
        var m = _mono.AsSpan(0, frames);
        _buf.Read(m); // veri yoksa sessizlik
        var dst = _tmp.AsSpan(0, bytes);
        for (int i = 0; i < frames; i++)
        {
            float v = m[i];
            if (!(v >= -1f)) v = float.IsNaN(v) ? 0f : -1f; else if (v > 1f) v = 1f;
            int o = i * _bytesPerSample * 2;
            switch (_bytesPerSample)
            {
                case 2:
                    short s16 = (short)(v * 32767f);
                    MemoryMarshal.Write(dst[o..], in s16); MemoryMarshal.Write(dst[(o + 2)..], in s16);
                    break;
                case 3:
                    int s24 = (int)(v * 8388607f);
                    for (int c = 0; c < 2; c++) { int p = o + c * 3; dst[p] = (byte)s24; dst[p + 1] = (byte)(s24 >> 8); dst[p + 2] = (byte)(s24 >> 16); }
                    break;
                default:
                    int s32 = _validBits == 24 ? (int)(v * 8388607f) << 8 : (int)(v * 2147483520f);
                    MemoryMarshal.Write(dst[o..], in s32); MemoryMarshal.Write(dst[(o + 4)..], in s32);
                    break;
            }
        }
        IntPtr p0 = _render.GetBuffer(frames);
        Marshal.Copy(_tmp, 0, p0, bytes);
        _render.ReleaseBuffer(frames, AudioClientBufferFlags.None);
    }

    public void Dispose()
    {
        _stop = true;
        _thread.Join(500);
        try { _client.Stop(); } catch { }
        try { _client.Dispose(); } catch { }
    }

    /// <summary>Tamsayı PCM WAVEFORMATEXTENSIBLE (geçerli bit sayısı ayrı belirtilebilir).</summary>
    private sealed class PcmExtensible : WaveFormatExtensible
    {
        public PcmExtensible(int rate, int bits, int valid, int ch) : base(rate, bits, ch)
        {
            var t = typeof(WaveFormatExtensible);
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            t.GetField("wValidBitsPerSample", F)?.SetValue(this, (short)valid);
            t.GetField("subFormat", F)?.SetValue(this, NAudio.Dmo.AudioMediaSubtypes.MEDIASUBTYPE_PCM);
        }
    }
}

/// <summary>Paylaşımlı mod çıkış (eski yöntem; özel mod açılamazsa yedek).</summary>
internal sealed class SharedCableOutput : ICableOutput
{
    private readonly WasapiOut _out;
    public event Action<Exception?>? Stopped;
    public int SampleRate { get; }
    public bool Exclusive => false;
    public string Describe { get; }

    public SharedCableOutput(MMDevice dev, Func<int, DriftBuffer> makeBuffer)
    {
        int ch;
        using (var ac = dev.AudioClient) { var mf = ac.MixFormat; SampleRate = mf.SampleRate; ch = mf.Channels; Describe = $"{mf.SampleRate} Hz, {ch} ch, {L.T("paylaşımlı", "shared")}"; }
        var buf = makeBuffer(SampleRate);
        _out = new WasapiOut(dev, AudioClientShareMode.Shared, true, 20);
        _out.PlaybackStopped += (_, e) => Stopped?.Invoke(e.Exception);
        _out.Init(new CableProvider(buf, SampleRate, ch));
        _out.Play();
    }

    public void Dispose() => _out.Dispose();
}
