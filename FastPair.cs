// Bateria da case, enviada pelo fone no canal de mensagens do Google Fast Pair (RFCOMM).
// O widget so conecta e escuta. Mensagem: grupo 03, codigo 03, tamanho 0003, [esquerdo, direito, case].
// Em cada valor: bit 7 = carregando; bits 0-6 = porcentagem (7F = desconhecida).
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;

class CaseInfo
{
    public int Porcento = -1;
    public bool Carregando, AoVivo;
    public int Esquerdo = -1, Direito = -1; // lados do fone; -1 = desconhecido
    public bool EsquerdoCarregando, DireitoCarregando;
    public DateTime Quando;
    public CaseInfo Copia() { return (CaseInfo)MemberwiseClone(); }
}

class PontoBluetooth : EndPoint
{
    static readonly Guid Servico = new Guid("df21fe2c-2515-4fdb-8886-f12c4d67927c");
    readonly ulong endereco;
    public PontoBluetooth(ulong e) { endereco = e; }
    public override AddressFamily AddressFamily { get { return (AddressFamily)32; } }
    public override SocketAddress Serialize()
    {
        var s = new SocketAddress((AddressFamily)32, 30);
        var e = BitConverter.GetBytes(endereco); var g = Servico.ToByteArray();
        for (int i = 0; i < 8; i++) s[2 + i] = e[i];
        for (int i = 0; i < 16; i++) s[10 + i] = g[i];
        for (int i = 26; i < 30; i++) s[i] = 0;
        return s;
    }
    public override EndPoint Create(SocketAddress s) { return this; }
}

static class FastPair
{
    static readonly object trava = new object();
    static readonly Dictionary<string, CaseInfo> cases = new Dictionary<string, CaseInfo>();
    static readonly HashSet<string> ativos = new HashSet<string>();
    static readonly Dictionary<string, DateTime> proxima = new Dictionary<string, DateTime>();

    // Mantem uma escuta por fone conectado; se cair, tenta de novo depois de 30 s.
    public static void Acompanhar(List<Fone> fones)
    {
        foreach (var f in fones)
        {
            lock (trava)
            {
                CaseInfo c;
                if (cases.TryGetValue(f.Endereco, out c)) f.Case = c.Copia();
                DateTime p;
                if (!f.TemFastPair || ativos.Contains(f.Endereco)) continue;
                if (proxima.TryGetValue(f.Endereco, out p) && DateTime.UtcNow < p) continue;
                ativos.Add(f.Endereco);
            }
            string e = f.Endereco;
            new Thread(delegate() { Escutar(e); }) { IsBackground = true }.Start();
        }
    }

    public static void Restaurar(string endereco, int pct, DateTime quando)
    {
        lock (trava) cases[endereco] = new CaseInfo { Porcento = pct, Quando = quando };
    }

    static void Escutar(string endereco)
    {
        try
        {
            using (var s = new Socket((AddressFamily)32, SocketType.Stream, (ProtocolType)3))
            {
                s.Connect(new PontoBluetooth(Convert.ToUInt64(endereco, 16)));
                var fila = new List<byte>(); var b = new byte[1024]; int n;
                while ((n = s.Receive(b)) > 0)
                {
                    for (int i = 0; i < n; i++) fila.Add(b[i]);
                    lock (trava)
                    {
                        CaseInfo c;
                        if (!cases.TryGetValue(endereco, out c)) c = new CaseInfo();
                        Interpretar(fila, c, DateTime.Now);
                        cases[endereco] = c;
                    }
                }
            }
        }
        catch (Exception) { } // fone desconectou ou recusou
        lock (trava)
        {
            CaseInfo c;
            if (cases.TryGetValue(endereco, out c)) { c.AoVivo = c.Carregando = false; c.Esquerdo = c.Direito = -1; }
            ativos.Remove(endereco);
            proxima[endereco] = DateTime.UtcNow.AddSeconds(30);
        }
    }

    static int Pct(byte v) { int p = v & 0x7F; return p <= 100 ? p : -1; }

    // Consome as mensagens completas da fila; o resto espera o proximo pacote.
    public static void Interpretar(List<byte> fila, CaseInfo c, DateTime agora)
    {
        while (fila.Count >= 4)
        {
            int tam = fila[2] << 8 | fila[3];
            if (fila.Count < 4 + tam) return;
            if (fila[0] == 3 && fila[1] == 3 && tam >= 3)
            {
                c.Esquerdo = Pct(fila[4]); c.EsquerdoCarregando = c.Esquerdo >= 0 && fila[4] >= 0x80;
                c.Direito = Pct(fila[5]); c.DireitoCarregando = c.Direito >= 0 && fila[5] >= 0x80;
                int v = fila[6], pct = v & 0x7F;
                c.AoVivo = pct <= 100; // desconhecida: guarda a ultima leitura
                c.Carregando = c.AoVivo && (v & 0x80) != 0;
                if (c.AoVivo) { c.Porcento = pct; c.Quando = agora; }
            }
            fila.RemoveRange(0, 4 + tam);
        }
    }
}
