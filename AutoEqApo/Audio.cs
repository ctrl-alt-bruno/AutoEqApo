using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace AutoEqApo;

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDeviceEnumerator { void EnumAudioEndpoints(int flow, int mask, out IDeviceCollection c); void GetDefaultAudioEndpoint(int flow, int role, out IDevice d); }
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDeviceCollection { void GetCount(out int n); void Item(int i, out IDevice d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevice { void Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); void OpenPropertyStore(int access, out IPropertyStore s); }
[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore { void GetCount(out int n); void GetAt(int i, out PropertyKey k); void GetValue(ref PropertyKey k, out PropVariant v); }
struct PropertyKey { public Guid Fmt; public int Id; }
[StructLayout(LayoutKind.Sequential)] struct PropVariant { public short Type, A, B, C; public IntPtr Value, Extra; }
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioClient
{
    void Initialize(int mode, uint flags, long buffer, long period, IntPtr format, IntPtr session);
    void GetBufferSize(out int n); void GetStreamLatency(out long l); void GetCurrentPadding(out int n);
    void IsFormatSupported(int mode, IntPtr f, IntPtr closest); void GetMixFormat(out IntPtr f); void GetDevicePeriod(out long a, out long b);
    void Start(); void Stop(); void Reset(); void SetEventHandle(IntPtr h);
    void GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}
[ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IRenderClient { void GetBuffer(int n, out IntPtr p); void ReleaseBuffer(int n, int flags); }
[ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ICaptureClient { [PreserveSig] int GetBuffer(out IntPtr p, out int n, out int flags, out long pos, out long qpc); void ReleaseBuffer(int n); void GetNextPacketSize(out int n); }

/// <summary>Uma saída ou entrada de som do Windows.</summary>
/// <param name="Name">Nome completo, como "Entrada (Realtek(R) Audio)".</param>
/// <param name="Adapter">O aparelho ou a placa, como "Realtek(R) Audio".</param>
/// <param name="Form">Tipo que o driver informa: 2 é entrada ou saída de linha; 8 e 9 são digitais.</param>
public record Endpoint(string Name, string Adapter, int Form)
{
    /// <summary>O Windows põe "2- " na frente quando o aparelho muda de porta USB.</summary>
    internal static string Clean(string s) => Regex.Replace(Regex.Replace(s, @"(^|\()\d+- ", "$1"), @"\s+", " ").Trim();
}

/// <summary>Toca no aparelho e grava a entrada do PC ao mesmo tempo, em 48 kHz, estéreo.</summary>
sealed unsafe class Duplex : IDisposable
{
    readonly IAudioClient _out, _in;
    readonly IRenderClient _render;
    readonly ICaptureClient _capture;
    readonly int _size;

    public Duplex(Func<Endpoint, bool> output, Func<Endpoint, bool> input, string outputMissing)
    {
        var o = Find(0, output) ?? throw new DeviceMissing(outputMissing);
        var i = Find(1, input) ?? throw new DeviceMissing(T("Ligue o cabo na entrada de linha do PC, em geral a azul."));
        _in = Open(i, 5_000_000);
        _out = Open(o, 1_000_000); // curto: a troca de volume do sinal precisa valer logo
        _out.GetBufferSize(out _size);
        _render = Service<IRenderClient>(_out);
        _capture = Service<ICaptureClient>(_in);
    }

    public void Start(Func<float> next) { Feed(next); _in.Start(); _out.Start(); }

    public void Feed(Func<float> next)
    {
        _out.GetCurrentPadding(out var pad);
        var n = _size - pad;
        if (n <= 0) return;
        _render.GetBuffer(n, out var p);
        var f = (float*)p;
        for (int k = 0; k < n; k++) f[2 * k] = f[2 * k + 1] = next();
        _render.ReleaseBuffer(n, 0);
    }

    /// <summary>Entrega cada amostra gravada. Retorna false se o Windows perdeu um pedaço da gravação.</summary>
    public bool Read(Action<float, float> sample)
    {
        var whole = true;
        for (;;)
        {
            _capture.GetNextPacketSize(out var size);
            if (size == 0) return whole;
            if (_capture.GetBuffer(out var p, out var n, out var flags, out _, out _) != 0) return false;
            if ((flags & 1) != 0) whole = false;
            var silent = (flags & 2) != 0;
            var f = (float*)p;
            for (int k = 0; k < n; k++) sample(silent ? 0 : f[2 * k], silent ? 0 : f[2 * k + 1]);
            _capture.ReleaseBuffer(n);
        }
    }

    public void Dispose()
    {
        try { _out.Stop(); _in.Stop(); } catch { /* o aparelho pode ter sido desligado */ }
        foreach (object c in new object[] { _render, _capture, _out, _in }) Marshal.FinalReleaseComObject(c);
    }

    public static List<Endpoint> Outputs() => All(0).Select(e => e.Info).ToList();
    public static List<Endpoint> Inputs() => All(1).Select(e => e.Info).ToList();

    static IDevice? Find(int flow, Func<Endpoint, bool> match) => All(flow).FirstOrDefault(e => match(e.Info)).Device;

    static List<(IDevice Device, Endpoint Info)> All(int flow)
    {
        var list = new List<(IDevice, Endpoint)>();
        ((IDeviceEnumerator)new MMDeviceEnumerator()).EnumAudioEndpoints(flow, 1, out var all);
        all.GetCount(out var n);
        for (int i = 0; i < n; i++)
        {
            all.Item(i, out var d);
            d.OpenPropertyStore(0, out var s);
            var name = Text(s, "a45c254e-df1c-4efd-8020-67d146a850e0", 14);
            var form = new PropertyKey { Fmt = new("1da5d803-d492-4edd-8c23-e0c0ffee7f0e"), Id = 0 };
            s.GetValue(ref form, out var v);
            list.Add((d, new(Endpoint.Clean(name), Endpoint.Clean(Text(s, "026e516e-b814-414b-83cd-856d6fef4822", 2)), (int)v.Value)));
        }
        return list;
    }

    static string Text(IPropertyStore s, string format, int id)
    {
        var k = new PropertyKey { Fmt = new(format), Id = id };
        s.GetValue(ref k, out var v);
        return v.Type == 31 ? Marshal.PtrToStringUni(v.Value) ?? "" : "";
    }

    /// <summary>O aparelho em que o Windows toca agora.</summary>
    public static IAudioClient OpenDefault(long buffer)
    {
        ((IDeviceEnumerator)new MMDeviceEnumerator()).GetDefaultAudioEndpoint(0, 1, out var d);
        return Open(d, buffer);
    }

    static IAudioClient Open(IDevice d, long buffer)
    {
        var iid = typeof(IAudioClient).GUID;
        d.Activate(ref iid, 23, IntPtr.Zero, out var o);
        var client = (IAudioClient)o;
        var f = Marshal.AllocHGlobal(18);
        try
        {
            var s = (short*)f;
            s[0] = 3; s[1] = 2; ((int*)f)[1] = Analyzer.Fs; ((int*)f)[2] = Analyzer.Fs * 8; s[6] = 8; s[7] = 32; s[8] = 0;
            client.Initialize(0, 0x88000000, buffer, 0, f, IntPtr.Zero);
        }
        finally { Marshal.FreeHGlobal(f); }
        return client;
    }

    internal static T Service<T>(IAudioClient c) { var iid = typeof(T).GUID; c.GetService(ref iid, out var o); return (T)o; }
}

sealed class DeviceMissing(string message) : Exception(message);
