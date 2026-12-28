// Regras que dependem do tempo: quanto falta para carregar e quando avisar de bateria baixa.
using System;
using System.Collections.Generic;

// Mede o ritmo real da carga. So conta a partir da primeira mudanca de porcentagem,
// porque nao da para saber ha quanto tempo o valor inicial estava parado.
class Carga
{
    readonly List<KeyValuePair<DateTime, int>> pontos = new List<KeyValuePair<DateTime, int>>();
    int ultimo = -1;
    DateTime visto;

    public void Registrar(Leitura l, DateTime agora)
    {
        if (l.Ligacao == Ligacao.SemResposta) return;
        bool pausa = ultimo >= 0 && (agora - visto).TotalMinutes > 2; // PC suspenso
        visto = agora;
        if (l.Ligacao != Ligacao.Cabo || !l.Carregando || pausa || l.Porcento < ultimo - 1) { pontos.Clear(); ultimo = -1; }
        if (l.Ligacao != Ligacao.Cabo || !l.Carregando) return;
        if (ultimo >= 0 && l.Porcento > ultimo)
        {
            pontos.Add(new KeyValuePair<DateTime, int>(agora, l.Porcento));
            if (pontos.Count > 10) pontos.RemoveAt(0);
        }
        if (l.Porcento > ultimo) ultimo = l.Porcento;
    }

    public int MinutosRestantes(DateTime agora) // -1 = ainda calculando
    {
        if (pontos.Count < 2) return -1;
        var a = pontos[0]; var b = pontos[pontos.Count - 1];
        double min = (b.Key - a.Key).TotalMinutes;
        if (b.Value - a.Value < 2 || min <= 0) return -1;
        double falta = (100 - b.Value) * min / (b.Value - a.Value) - (agora - b.Key).TotalMinutes;
        return (int)Math.Max(1, Math.Round(falta));
    }
}

// Avisa uma vez quando a bateria fica em 20% ou menos por 1 minuto seguido (ao conectar, o Windows
// pode mostrar por instantes um valor antigo). Rearma quando passa de 25%.
class AlertaBaixa
{
    readonly Dictionary<string, DateTime> desde = new Dictionary<string, DateTime>();
    readonly HashSet<string> avisados = new HashSet<string>();

    public bool Checar(string id, int pct, bool valido, DateTime agora, int segundos = 60)
    {
        if (!valido || pct < 0 || pct > 20)
        {
            desde.Remove(id);
            if (valido && pct > 25) avisados.Remove(id);
            return false;
        }
        DateTime t;
        if (!desde.TryGetValue(id, out t)) { desde[id] = agora; return false; }
        return (agora - t).TotalSeconds >= segundos && avisados.Add(id);
    }
}

// Texto ao passar o mouse no icone da bandeja. O Windows Forms aceita no maximo 63 letras:
// se nao couber, tira o estado do controle e depois encurta os nomes, para nenhum aparelho sumir.
static class Dica
{
    public static string Montar(string controle, string estado, List<KeyValuePair<string, string>> outros)
    {
        for (int max = 40; ; max--)
        {
            string s = controle == null ? "" : "Controle: " + controle + (max == 40 ? " - " + estado : "");
            foreach (var x in outros)
                s += (s == "" ? "" : "\n") + (x.Key.Length > max ? x.Key.Substring(0, max - 1) + "…" : x.Key) + ": " + x.Value;
            if (s.Length <= 63) return s;
            if (max == 5) return s.Substring(0, 63);
        }
    }
}
