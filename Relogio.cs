// Bateria do Haylou Watch 4S pelo servico padrao de bateria do Bluetooth (180F / 2A19).
// O relogio fala com um aparelho por vez: so da para ler quando ele nao esta conectado ao celular.
// Para nao segurar a conexao, escuta 10 s a cada 2 min; se o achar livre, le, solta e espera 10 min.
using System;
using System.Threading;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Foundation;
using Windows.Storage.Streams;

class LeituraRelogio
{
    public string Nome = "Haylou Watch 4S";
    public int Porcento;
    public DateTime Quando;
    public bool Recente(DateTime agora) { return (agora - Quando).TotalMinutes < 12; }
    // Por perto: com folga para uma ou duas leituras perdidas nao esconderem e reabrirem o widget
    public bool Presente(DateTime agora) { return (agora - Quando).TotalMinutes < 30; }
    public bool Mostrar(DateTime agora) { return (agora - Quando).TotalDays < 3; }
}

static class Relogio
{
    public const string Chave = "RELOGIO";
    static volatile LeituraRelogio ultima;
    public static LeituraRelogio Ultima { get { return ultima; } set { ultima = value; } }

    public static void Iniciar()
    {
        new Thread(delegate()
        {
            while (true)
            {
                bool leu = false;
                try
                {
                    ulong e = Procurar(10);
                    if (e != 0) { ultima = new LeituraRelogio { Porcento = Ler(e), Quando = DateTime.Now }; leu = true; }
                }
                catch (Exception) { } // Bluetooth desligado, relogio fora de alcance ou ocupado
                Thread.Sleep(leu ? 600000 : 110000);
            }
        }) { IsBackground = true }.Start();
    }

    // Devolve o endereco do relogio, ou 0 se ele nao estiver se anunciando
    public static ulong Procurar(int segundos)
    {
        long achado = 0;
        using (var sinal = new ManualResetEvent(false))
        {
            var w = new BluetoothLEAdvertisementWatcher { ScanningMode = BluetoothLEScanningMode.Active };
            TypedEventHandler<BluetoothLEAdvertisementWatcher, BluetoothLEAdvertisementReceivedEventArgs> f = delegate(BluetoothLEAdvertisementWatcher o, BluetoothLEAdvertisementReceivedEventArgs e)
            {
                if ((e.Advertisement.LocalName ?? "").IndexOf("HAYLOU Watch", StringComparison.OrdinalIgnoreCase) < 0) return;
                Interlocked.Exchange(ref achado, (long)e.BluetoothAddress);
                try { sinal.Set(); } catch (ObjectDisposedException) { }
            };
            w.Received += f;
            w.Start();
            sinal.WaitOne(segundos * 1000);
            w.Received -= f;
            w.Stop();
        }
        return (ulong)Interlocked.Read(ref achado);
    }

    public static int Ler(ulong endereco)
    {
        using (var d = Esperar(BluetoothLEDevice.FromBluetoothAddressAsync(endereco)))
        {
            if (d == null) throw new Exception("relogio indisponivel");
            var r = Esperar(d.GetGattServicesForUuidAsync(GattServiceUuids.Battery, BluetoothCacheMode.Uncached));
            try
            {
                foreach (var s in r.Services)
                {
                    var c = Esperar(s.GetCharacteristicsForUuidAsync(GattCharacteristicUuids.BatteryLevel, BluetoothCacheMode.Uncached));
                    foreach (var x in c.Characteristics)
                    {
                        var v = Esperar(x.ReadValueAsync(BluetoothCacheMode.Uncached));
                        if (v.Status != GattCommunicationStatus.Success || v.Value.Length < 1) continue;
                        byte p = DataReader.FromBuffer(v.Value).ReadByte();
                        if (p <= 100) return p;
                    }
                }
            }
            finally { foreach (var s in r.Services) s.Dispose(); } // solta a conexao
        }
        throw new Exception("bateria nao informada");
    }

    static T Esperar<T>(IAsyncOperation<T> o)
    {
        for (int i = 0; i < 500 && o.Status == AsyncStatus.Started; i++) Thread.Sleep(20);
        if (o.Status == AsyncStatus.Started) { o.Cancel(); throw new TimeoutException(); }
        return o.GetResults();
    }
}
