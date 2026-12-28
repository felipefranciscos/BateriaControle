// Leitura da bateria do GameSir Nova Lite (VID 3537) pelo canal HID da GameSir (pagina FF7A).
// Comando somente de leitura documentado por Victor Fontenelle (MIT):
//   https://github.com/victorfontenelle/mouse-battery-tray
//   envia  00 A5 04 04 AD
//   cabo   00 A5 06 04 <porcentagem> <carregando> <soma>
//   dongle 00 A5 05 FF 04 AD   (comando recusado: sem fio nao ha porcentagem)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

enum Ligacao { Desconectado, Cabo, SemFio, SemResposta }

class Leitura
{
    public Ligacao Ligacao;
    public int Porcento = -1;
    public bool Carregando;
    public string Bruto = "";
}

static class Controle
{
    [StructLayout(LayoutKind.Sequential)]
    struct InterfaceData { public int Size; public Guid Guid; public int Flags; public IntPtr Reserved; }

    [StructLayout(LayoutKind.Sequential)]
    struct Caps
    {
        public ushort Usage, UsagePage, In, Out, Feature;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Resto;
    }

    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, out Caps c);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SetupDiGetClassDevsW(ref Guid g, IntPtr e, IntPtr h, int flags);
    [DllImport("setupapi.dll")]
    static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref InterfaceData o);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr s, ref InterfaceData d, IntPtr b, int n, out int req, IntPtr x);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern SafeFileHandle CreateFileW(string n, uint acesso, int share, IntPtr sec, int modo, int flags, IntPtr t);

    static List<string> Caminhos()
    {
        var lista = new List<string>();
        Guid g; HidD_GetHidGuid(out g);
        IntPtr s = SetupDiGetClassDevsW(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);
        if (s == new IntPtr(-1)) return lista;
        try
        {
            for (int i = 0; ; i++)
            {
                var d = new InterfaceData(); d.Size = Marshal.SizeOf(typeof(InterfaceData));
                if (!SetupDiEnumDeviceInterfaces(s, IntPtr.Zero, ref g, i, ref d)) break;
                int n; SetupDiGetDeviceInterfaceDetailW(s, ref d, IntPtr.Zero, 0, out n, IntPtr.Zero);
                if (n <= 0) continue;
                IntPtr b = Marshal.AllocHGlobal(n);
                try
                {
                    Marshal.WriteInt32(b, 8);
                    if (!SetupDiGetDeviceInterfaceDetailW(s, ref d, b, n, out n, IntPtr.Zero)) continue;
                    string p = Marshal.PtrToStringUni(b + 4).ToLowerInvariant();
                    // So os modos do Nova Lite. O 2106 (dongle em espera) fica de fora.
                    if (p.Contains("vid_3537&pid_1040") || p.Contains("vid_3537&pid_1041")) lista.Add(p);
                }
                finally { Marshal.FreeHGlobal(b); }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(s); }
        return lista;
    }

    public static Leitura Ler()
    {
        var melhor = new Leitura();
        foreach (string p in Caminhos())
        {
            Leitura l = null;
            try { l = Consultar(p); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            if (l == null) continue;
            if (l.Ligacao == Ligacao.Cabo) return l;
            if (melhor.Ligacao != Ligacao.SemFio) melhor = l;
        }
        return melhor;
    }

    static Leitura Consultar(string caminho)
    {
        using (var h = CreateFileW(caminho, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
        {
            if (h.IsInvalid) return null;
            IntPtr pp; Caps c;
            if (!HidD_GetPreparsedData(h, out pp)) return null;
            HidP_GetCaps(pp, out c);
            HidD_FreePreparsedData(pp);
            if (c.UsagePage != 0xFF7A || c.Out < 5 || c.In < 7) return null;

            var r = new Leitura(); r.Ligacao = Ligacao.SemResposta;
            using (var fs = new FileStream(h, FileAccess.ReadWrite, 1, true))
            {
                var pedido = new byte[c.Out];
                pedido[1] = 0xA5; pedido[2] = 0x04; pedido[3] = 0x04; pedido[4] = 0xAD;
                var w = fs.BeginWrite(pedido, 0, pedido.Length, null, null);
                if (!w.AsyncWaitHandle.WaitOne(500)) return r;
                fs.EndWrite(w);
                for (int t = 0; t < 4; t++)
                {
                    var b = new byte[c.In];
                    var a = fs.BeginRead(b, 0, b.Length, null, null);
                    if (!a.AsyncWaitHandle.WaitOne(400)) break;
                    fs.EndRead(a);
                    r.Bruto = BitConverter.ToString(b, 0, 8);
                    if (Interpretar(b, r)) break;
                }
            }
            return r;
        }
    }

    public static bool Interpretar(byte[] b, Leitura r)
    {
        if (b[1] != 0xA5) return false;
        if (b[2] == 0x06 && b[3] == 0x04)
        {
            if (b[6] != (byte)(b[1] + b[2] + b[3] + b[4] + b[5]) || b[4] > 100) return false;
            r.Ligacao = Ligacao.Cabo; r.Porcento = b[4]; r.Carregando = b[5] != 0;
            return true;
        }
        if (b[2] == 0x05 && b[3] == 0xFF) { r.Ligacao = Ligacao.SemFio; return true; }
        return false;
    }
}

// Percebe quando o cabo entra (1) e sai (-1). A saida exige 2 leituras seguidas,
// para uma falha momentanea nao esconder o widget nem repetir o aviso.
class Presenca
{
    bool noCabo; int fora;
    public bool NoCabo { get { return noCabo; } }
    public int Passo(Leitura l)
    {
        if (l.Ligacao == Ligacao.Cabo) { fora = 0; if (noCabo) return 0; noCabo = true; return 1; }
        if (l.Ligacao == Ligacao.SemResposta || !noCabo) return 0;
        if (++fora < 2) return 0;
        noCabo = false; fora = 0; return -1;
    }
}

// Guarda a ultima leitura do cabo e aprende quanto o controle gasta por hora sem fio.
class Memoria
{
    public int Porcento = -1;
    public DateTime Quando;
    public double HorasSemFio;
    public double GastoPorHora; // 0 = ainda nao aprendeu

    public void Registrar(Leitura l, double horasDesdeAnterior, DateTime agora)
    {
        if (l.Ligacao == Ligacao.SemFio) { HorasSemFio += horasDesdeAnterior; return; }
        if (l.Ligacao != Ligacao.Cabo) return;
        int queda = Porcento - l.Porcento;
        if (Porcento >= 0 && HorasSemFio >= 0.5 && queda >= 3)
        {
            double novo = queda / HorasSemFio;
            GastoPorHora = GastoPorHora > 0 ? (GastoPorHora + novo) / 2 : novo;
        }
        Porcento = l.Porcento; Quando = agora; HorasSemFio = 0;
    }

    public int Estimativa()
    {
        if (Porcento < 0 || GastoPorHora <= 0) return -1;
        return (int)Math.Max(0, Math.Round(Porcento - GastoPorHora * HorasSemFio));
    }

    public string Texto()
    {
        var c = CultureInfo.InvariantCulture;
        return string.Join(";", new[] { Porcento.ToString(c), Quando.Ticks.ToString(c), HorasSemFio.ToString("R", c), GastoPorHora.ToString("R", c) });
    }

    public static Memoria DeTexto(string s)
    {
        var m = new Memoria(); var c = CultureInfo.InvariantCulture;
        try
        {
            var p = s.Split(';');
            m.Porcento = int.Parse(p[0], c); m.Quando = new DateTime(long.Parse(p[1], c));
            m.HorasSemFio = double.Parse(p[2], c); m.GastoPorHora = double.Parse(p[3], c);
            return m;
        }
        catch (Exception) { return new Memoria(); }
    }
}
