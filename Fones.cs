// Bateria dos fones Bluetooth, como o Windows a recebe pelo perfil Hands-Free.
// So le propriedades do Windows; nao envia nada ao fone.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

class Fone
{
    public string Nome;
    public int Porcento = -1; // -1 = o fone nao informou
    public bool Conectado, TemFastPair;
    public string Endereco;
    public CaseInfo Case; // null = o fone nunca respondeu no Fast Pair

    public bool TemLados { get { return Case != null && (Case.Esquerdo >= 0 || Case.Direito >= 0); } }

    // O lado mais fraco em uso (fora do estojo); sem os lados, o valor unico do Windows.
    public int Principal()
    {
        if (!TemLados) return Porcento;
        int e = Case.Esquerdo, d = Case.Direito;
        if (e < 0) return d;
        if (d < 0) return e;
        if (Case.EsquerdoCarregando != Case.DireitoCarregando) return Case.EsquerdoCarregando ? d : e;
        return Math.Min(e, d);
    }

    public string Detalhe()
    {
        if (!TemLados) return Nome;
        return Nome + " · E " + Lado(Case.Esquerdo) + " · D " + Lado(Case.Direito);
    }

    static string Lado(int p) { return p < 0 ? "--" : p + "%"; }
}

static class Fones
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct DevInfo { public int Size; public Guid Classe; public int Inst; public IntPtr Reservado; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Chave { public Guid Guid; public int Id; public Chave(string g, int i) { Guid = new Guid(g); Id = i; } }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    internal static extern IntPtr SetupDiGetClassDevsW(IntPtr g, string enumerador, IntPtr h, int flags);
    [DllImport("setupapi.dll")] internal static extern bool SetupDiEnumDeviceInfo(IntPtr s, int i, ref DevInfo d);
    [DllImport("setupapi.dll")] internal static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    internal static extern bool SetupDiGetDeviceInstanceIdW(IntPtr s, ref DevInfo d, StringBuilder b, int n, out int req);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    internal static extern bool SetupDiGetDevicePropertyW(IntPtr s, ref DevInfo d, ref Chave k, out int tipo, byte[] b, int n, out int req, int flags);

    static Chave kBateria = new Chave("104EA319-6EE2-4701-BD47-8DDBF425BBE5", 2);
    static Chave kConectado = new Chave("83DA6326-97A6-4088-9453-A1923F573B29", 15);
    internal static Chave kNome = new Chave("B725F130-47EF-101A-A5F1-02608C9EEBAC", 10);

    internal static byte[] Ler(IntPtr s, ref DevInfo d, Chave k)
    {
        var b = new byte[512]; int tipo, n;
        if (!SetupDiGetDevicePropertyW(s, ref d, ref k, out tipo, b, b.Length, out n, 0) || n < 1) return null;
        Array.Resize(ref b, n);
        return b;
    }

    internal static string Texto(byte[] b) { return b == null ? "" : Encoding.Unicode.GetString(b).TrimEnd('\0'); }

    // O aparelho (BTHENUM\DEV_<endereco>) guarda nome e conexao; o servico Hands-Free dele guarda a bateria.
    public static List<Fone> Listar(bool soConectados)
    {
        var aparelhos = new Dictionary<string, Fone>();
        var baterias = new Dictionary<string, int>();
        var fastPair = new HashSet<string>();
        var lista = new List<Fone>();
        IntPtr s = SetupDiGetClassDevsW(IntPtr.Zero, "BTHENUM", IntPtr.Zero, 0x06); // presentes, todas as classes
        if (s == new IntPtr(-1)) return lista;
        try
        {
            for (int i = 0; ; i++)
            {
                var d = new DevInfo(); d.Size = Marshal.SizeOf(typeof(DevInfo));
                if (!SetupDiEnumDeviceInfo(s, i, ref d)) break;
                var sb = new StringBuilder(400); int n;
                if (!SetupDiGetDeviceInstanceIdW(s, ref d, sb, sb.Capacity, out n)) continue;
                string id = sb.ToString().ToUpperInvariant();
                if (id.StartsWith("BTHENUM\\DEV_") && id.Length >= 24)
                {
                    var con = Ler(s, ref d, kConectado);
                    aparelhos[id.Substring(12, 12)] = new Fone { Nome = Texto(Ler(s, ref d, kNome)), Conectado = con != null && con[0] != 0 };
                }
                else if (id.Contains("{DF21FE2C-"))
                {
                    int fim = id.LastIndexOf('_');
                    if (fim >= 12) fastPair.Add(id.Substring(fim - 12, 12));
                }
                else if (id.Contains("{0000111E-"))
                {
                    int fim = id.LastIndexOf('_');
                    if (fim < 12) continue;
                    var bat = Ler(s, ref d, kBateria);
                    baterias[id.Substring(fim - 12, 12)] = bat != null && bat[0] <= 100 ? bat[0] : -1;
                }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(s); }
        foreach (var b in baterias)
        {
            Fone f;
            if (!aparelhos.TryGetValue(b.Key, out f) || (soConectados && !f.Conectado)) continue;
            f.Porcento = b.Value; f.Endereco = b.Key; f.TemFastPair = fastPair.Contains(b.Key);
            lista.Add(f);
        }
        return lista;
    }
}
