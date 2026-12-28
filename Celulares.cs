// Celulares e tablets ligados no cabo USB. So le a lista de dispositivos do Windows,
// por isso funciona mesmo sem permitir a transferencia de dados.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

class Celular
{
    public string Id, Nome;
    public bool Apple, Carregando;
    public int Porcento = -1; // -1 = o aparelho nao informou
}

static class Celulares
{
    public static List<Celular> Listar()
    {
        var ids = new List<KeyValuePair<string, string>>();
        IntPtr s = Fones.SetupDiGetClassDevsW(IntPtr.Zero, "USB", IntPtr.Zero, 0x06);
        if (s == new IntPtr(-1)) return new List<Celular>();
        try
        {
            for (int i = 0; ; i++)
            {
                var d = new Fones.DevInfo(); d.Size = Marshal.SizeOf(typeof(Fones.DevInfo));
                if (!Fones.SetupDiEnumDeviceInfo(s, i, ref d)) break;
                var sb = new StringBuilder(400); int n;
                if (!Fones.SetupDiGetDeviceInstanceIdW(s, ref d, sb, sb.Capacity, out n)) continue;
                // Android e outros aparecem na classe "dispositivos portateis"
                bool portatil = d.Classe == new Guid("eec5ad98-8080-425f-922a-dabf3de3f69a");
                ids.Add(new KeyValuePair<string, string>(sb.ToString().ToUpperInvariant(), portatil ? Fones.Texto(Fones.Ler(s, ref d, Fones.kNome)) : null));
            }
        }
        finally { Fones.SetupDiDestroyDeviceInfoList(s); }
        return Filtrar(ids);
    }

    // Recebe (id do dispositivo, nome se for portatil)
    public static List<Celular> Filtrar(List<KeyValuePair<string, string>> ids)
    {
        var lista = new List<Celular>();
        foreach (var k in ids)
        {
            string nome = null;
            if (k.Key.StartsWith("USB\\VID_05AC&PID_12"))
            {
                if (k.Key.Contains("&MI_")) continue; // partes do mesmo aparelho
                nome = k.Key.Contains("PID_12AB") ? "iPad" : k.Key.Contains("PID_12A8") ? "iPhone" : null;
            }
            else if (k.Value != null) nome = k.Value == "" ? "Celular" : k.Value;
            if (nome != null) lista.Add(new Celular { Id = k.Key, Nome = nome, Apple = k.Key.StartsWith("USB\\VID_05AC") });
        }
        return lista;
    }
}
