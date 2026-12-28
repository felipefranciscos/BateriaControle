// Porcentagem do iPhone/iPad. Exige o programa "Dispositivos Apple", o "Confiar" no aparelho e o Node.js.
// A leitura em si fica no iphone-bateria.js: o Windows so aceitaria a chave de confianca gravada
// em disco, e no Node ela fica apenas na memoria. Sem algum desses itens, o widget mostra "No cabo".
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;

static class Iphone
{
    class Estado { public int Porcento = -1; public bool Carregando, Lendo; public DateTime Proxima; }
    static readonly Dictionary<string, Estado> estados = new Dictionary<string, Estado>();
    public static string UltimoErro = "";

    // Chamado a cada volta do widget; le em segundo plano, uma vez por minuto.
    public static void Acompanhar(List<Celular> celulares)
    {
        lock (estados)
        {
            foreach (var c in celulares)
            {
                if (!c.Apple) continue;
                Estado e;
                if (!estados.TryGetValue(c.Id, out e)) estados[c.Id] = e = new Estado();
                c.Porcento = e.Porcento; c.Carregando = e.Carregando;
                if (e.Lendo || DateTime.UtcNow < e.Proxima) continue;
                e.Lendo = true;
                string id = c.Id;
                new Thread(delegate() { Atualizar(id, e); }) { IsBackground = true }.Start();
            }
            // saiu do cabo: esquece, para nao mostrar valor velho na volta
            var fora = new List<string>();
            foreach (var k in estados) if (!k.Value.Lendo && !celulares.Exists(x => x.Id == k.Key)) fora.Add(k.Key);
            foreach (var k in fora) estados.Remove(k);
        }
    }

    static void Atualizar(string id, Estado e)
    {
        int p = -1; bool carga = false;
        try { Ler(id.Substring(id.LastIndexOf('\\') + 1), out p, out carga); UltimoErro = ""; }
        catch (Exception x) { p = -1; UltimoErro = x.GetType().Name + ": " + x.Message; }
        lock (estados)
        {
            e.Porcento = p; e.Carregando = carga; e.Lendo = false;
            e.Proxima = DateTime.UtcNow.AddSeconds(p >= 0 ? 60 : 10);
        }
    }

    // Roda o iphone-bateria.js, que responde "72 1" (porcentagem, carregando) ou "erro ..."
    public static void Ler(string serie, out int porcento, out bool carregando)
    {
        string js = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "iphone-bateria.js");
        var info = new ProcessStartInfo("node.exe", "\"" + js + "\" " + Regex.Replace(serie, "[^0-9A-Za-z]", ""))
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
        using (var p = Process.Start(info))
        {
            var saida = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(15000)) { p.Kill(); throw new IOException("tempo esgotado"); }
            var m = Regex.Match(saida.Result, @"^(\d{1,3}) ([01])\s*$");
            if (!m.Success || int.Parse(m.Groups[1].Value) > 100) throw new IOException(saida.Result.Trim());
            porcento = int.Parse(m.Groups[1].Value); carregando = m.Groups[2].Value == "1";
        }
    }
}
