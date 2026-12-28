using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using WF = System.Windows.Forms;
using GD = System.Drawing;
using Path = System.Windows.Shapes.Path;

// Uma linha do widget: icone do aparelho dentro de um anel de carga, porcentagem e nome.
class Linha : StackPanel
{
    const double Lado = 48, Traco = 4;
    static readonly FontFamily Icones = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    public readonly TextBlock Numero = new TextBlock(), Detalhe = new TextBlock();
    public string Estado = "";
    readonly Path anel = new Path();
    readonly Border raio;
    readonly FrameworkElement icone;
    readonly StackPanel textos;

    // Quanto o anel esta cheio; e uma propriedade animavel
    static readonly DependencyProperty NivelProperty = DependencyProperty.Register("Nivel", typeof(double), typeof(Linha),
        new PropertyMetadata(0.0, delegate(DependencyObject o, DependencyPropertyChangedEventArgs e) { ((Linha)o).anel.Data = Arco((double)e.NewValue); }));

    // Animacao de conexao: o icone salta, o anel enche e os textos deslizam
    public void Entrar()
    {
        if (!SystemParameters.ClientAreaAnimation) return; // respeita "Efeitos de animacao" do Windows
        var salto = new ScaleTransform(1, 1);
        icone.RenderTransformOrigin = new Point(0.5, 0.5); icone.RenderTransform = salto;
        var pulo = Anim(0.2, 1, 650, new BackEase { Amplitude = 0.7, EasingMode = EasingMode.EaseOut });
        salto.BeginAnimation(ScaleTransform.ScaleXProperty, pulo);
        salto.BeginAnimation(ScaleTransform.ScaleYProperty, pulo);
        BeginAnimation(NivelProperty, Anim(0, (double)GetValue(NivelProperty), 1100, new CubicEase { EasingMode = EasingMode.EaseInOut }));
        var desliza = new TranslateTransform(); textos.RenderTransform = desliza;
        desliza.BeginAnimation(TranslateTransform.XProperty, Anim(-18, 0, 500, new CubicEase { EasingMode = EasingMode.EaseOut }));
        textos.BeginAnimation(OpacityProperty, Anim(0, 1, 500, null));
    }

    // Ao terminar, volta para o valor normal da propriedade
    public static DoubleAnimation Anim(double de, double ate, int ms, IEasingFunction curva)
    {
        return new DoubleAnimation(de, ate, TimeSpan.FromMilliseconds(ms)) { EasingFunction = curva, FillBehavior = FillBehavior.Stop };
    }

    public static FrameworkElement IconeRelogio()
    {
        // pulseira, caixa redonda e ponteiros
        var g = Geometry.Parse("F0 M5,0 L13,0 L14,4.4 A8.5,8.5 0 0 0 4,4.4 Z M5,24 L13,24 L14,19.6 A8.5,8.5 0 0 1 4,19.6 Z M9,4.2 A7.8,7.8 0 1 1 8.99,4.2 Z M9,6.4 A5.6,5.6 0 1 0 9.01,6.4 Z M8.2,8.5 L9.8,8.5 L9.8,11.6 L12,12.9 L11.2,14.3 L8.2,12.5 Z");
        return new Path { Data = g, Fill = Cor("#E8ECF2"), Width = 19, Height = 24, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    public static FrameworkElement IconeCelular()
    {
        var g = Geometry.Parse("F0 M3,0 L11,0 A3,3 0 0 1 14,3 L14,21 A3,3 0 0 1 11,24 L3,24 A3,3 0 0 1 0,21 L0,3 A3,3 0 0 1 3,0 Z M2,4 L2,19 L12,19 L12,4 Z M5.5,21 L5.5,22 L8.5,22 L8.5,21 Z");
        return new Path { Data = g, Fill = Cor("#E8ECF2"), Width = 13, Height = 22, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    public static Brush Cor(string s) { return (Brush)new BrushConverter().ConvertFromString(s); }
    public static string HexCor(int p) { return p > 50 ? "#3DDC84" : p > 20 ? "#FFB020" : "#FF5A5A"; }

    static TextBlock Glifo(string g, double tam, string cor)
    {
        return new TextBlock { Text = g, FontFamily = Icones, FontSize = tam, Foreground = Cor(cor), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    public static FrameworkElement IconeControle() { return Glifo("\uE7FC", 23, "#E8ECF2"); }

    public static FrameworkElement IconeFone(string nome)
    {
        if (nome.IndexOf("buds", StringComparison.OrdinalIgnoreCase) < 0) return Glifo("\uE7F6", 21, "#E8ECF2");
        // par de fones intra-auriculares com haste
        var g = Geometry.Parse("F1 M5,0 A5,5 0 0 1 10,5 L10,17 A2,2 0 0 1 6,17 L6,9.9 A5,5 0 1 1 5,0 Z M19,0 A5,5 0 0 0 14,5 L14,17 A2,2 0 0 0 18,17 L18,9.9 A5,5 0 1 0 19,0 Z");
        return new Path { Data = g, Fill = Cor("#E8ECF2"), Width = 22, Height = 18, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    public static FrameworkElement IconeCase()
    {
        // estojo com a linha da tampa e o led
        var g = Geometry.Parse("F0 M6,0 L18,0 A6,6 0 0 1 24,6 L24,6.2 L0,6.2 L0,6 A6,6 0 0 1 6,0 Z M0,8 L24,8 L24,12 A6,6 0 0 1 18,18 L6,18 A6,6 0 0 1 0,12 Z M10.4,12 A1.6,1.6 0 1 0 13.6,12 A1.6,1.6 0 1 0 10.4,12 Z");
        return new Path { Data = g, Fill = Cor("#E8ECF2"), Width = 22, Height = 17, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    public Linha(FrameworkElement icone)
    {
        this.icone = icone;
        Orientation = Orientation.Horizontal;
        var disco = new Grid { Width = Lado, Height = Lado, VerticalAlignment = VerticalAlignment.Center };
        disco.Children.Add(new Ellipse { Stroke = Cor("#343B49"), StrokeThickness = Traco });
        anel.StrokeThickness = Traco; anel.StrokeStartLineCap = anel.StrokeEndLineCap = PenLineCap.Round;
        disco.Children.Add(anel);
        disco.Children.Add(icone);
        raio = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = Cor("#1B1F27"), Margin = new Thickness(0, 0, -3, -3),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Child = Glifo("\uE945", 12, "#FFD54A") };
        disco.Children.Add(raio);

        Numero.FontSize = 24; Numero.FontWeight = FontWeights.SemiBold; Numero.Foreground = Brushes.White;
        Numero.LineHeight = 28; Numero.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        Detalhe.FontSize = 12; Detalhe.Foreground = Cor("#A9B2C0");
        textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) };
        textos.Children.Add(Numero); textos.Children.Add(Detalhe);
        Children.Add(disco); Children.Add(textos);
    }

    public void Definir(int pct, string num, string estado, string detalhe, bool aoVivo, bool carregando)
    {
        Numero.Text = num; Estado = estado; Detalhe.Text = detalhe;
        Numero.Opacity = icone.Opacity = aoVivo ? 1 : 0.65; anel.Opacity = aoVivo ? 1 : 0.5;
        raio.Visibility = carregando ? Visibility.Visible : Visibility.Collapsed;
        anel.Stroke = Cor(HexCor(pct));
        SetValue(NivelProperty, (double)Math.Max(0, pct));
    }

    // Comeca no topo e enche no sentido horario
    static Geometry Arco(double pct)
    {
        double c = Lado / 2, raio = (Lado - Traco) / 2;
        if (pct <= 0) return Geometry.Empty;
        if (pct >= 100) return new EllipseGeometry(new Point(c, c), raio, raio);
        double a = 2 * Math.PI * pct / 100;
        var fig = new PathFigure { StartPoint = new Point(c, c - raio) };
        fig.Segments.Add(new ArcSegment(new Point(c + raio * Math.Sin(a), c - raio * Math.Cos(a)), new Size(raio, raio), 0, pct > 50, SweepDirection.Clockwise, true));
        var g = new PathGeometry(); g.Figures.Add(fig);
        return g;
    }
}

class Widget : Window
{
    const string ChaveRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string NomeRun = "BateriaControle";
    static readonly string Pasta = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string ArqEstado = System.IO.Path.Combine(Pasta, "estado.txt");

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    readonly Linha controle = new Linha(Linha.IconeControle());
    readonly StackPanel pilhaFones = new StackPanel();
    List<Fone> fones = new List<Fone>();
    List<Celular> celulares = new List<Celular>();
    readonly Dictionary<string, Linha> linhas = new Dictionary<string, Linha>(); // reaproveitadas, para nao cortar a animacao
    double posX, posY; // onde a pessoa deixou o widget
    bool haviaAlgo, fixado, haviaRelogio;
    readonly Dictionary<string, string> linhasCase = new Dictionary<string, string>(); // ultima leitura de cada case e do relogio
    readonly Border corpo = new Border();
    WF.NotifyIcon bandeja;
    Memoria mem = new Memoria();
    readonly Presenca presenca = new Presenca();
    readonly Carga ritmo = new Carga();
    readonly AlertaBaixa alerta = new AlertaBaixa();
    DateTime anterior = DateTime.UtcNow;
    string salvo = "";
    bool lendo, avisouCheia, avisouBaixa;

    static Brush Cor(string s) { return Linha.Cor(s); }

    public Widget()
    {
        Title = "Bateria do controle";
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; ShowActivated = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI");

        var fila = new StackPanel();
        fila.Children.Add(controle); fila.Children.Add(pilhaFones);
        corpo.Child = fila; corpo.Background = Cor("#F01B1F27"); corpo.BorderBrush = Cor("#3A4150");
        corpo.BorderThickness = new Thickness(1); corpo.CornerRadius = new CornerRadius(14);
        corpo.Padding = new Thickness(12, 11, 20, 11);
        Content = corpo;
        Mostrar(null);
    }

    void Iniciar()
    {
        var area = SystemParameters.WorkArea;
        posX = area.Right - 390; posY = area.Bottom - 80;
        CarregarEstado();
        Posicionar();
        SizeChanged += delegate { Posicionar(); };
        MouseLeftButtonDown += delegate
        {
            if (fixado) return;
            double x = Left, y = Top;
            DragMove();
            if (Left != x || Top != y) { posX = Left; posY = Top; Posicionar(); Salvar(); }
        };
        CriarMenus();
        Relogio.Iniciar();
        SystemEvents.PowerModeChanged += delegate { Dispatcher.BeginInvoke(new Action(delegate { anterior = DateTime.UtcNow; })); };
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        t.Tick += delegate { Atualizar(); };
        t.Start();
        Atualizar();
    }

    // Com mais de uma linha o widget cresce para baixo; sobe so o necessario para nao cobrir a barra de tarefas.
    void Posicionar()
    {
        Left = posX; Top = posY;
        var ps = PresentationSource.FromVisual(this);
        int linhas = (controle.Visibility == Visibility.Visible ? 1 : 0) + pilhaFones.Children.Count;
        if (ps == null) return;
        double esc = ps.CompositionTarget.TransformToDevice.M22;
        var tela = WF.Screen.FromPoint(new GD.Point((int)((posX + 20) * esc), (int)((posY + 20) * esc)));
        // Se o texto cresceu alem da borda direita, recua para continuar legivel
        double passou = posX + ActualWidth - tela.WorkingArea.Right / esc;
        if (passou > 0) Left = posX - passou;
        if (linhas < 2) return;
        double sobra = posY + ActualHeight - tela.WorkingArea.Bottom / esc;
        double extra = ActualHeight * (linhas - 1) / linhas;
        if (sobra > 0) Top = posY - Math.Min(sobra, extra);
    }

    void Atualizar()
    {
        if (lendo) return;
        lendo = true;
        ThreadPool.QueueUserWorkItem(delegate
        {
            Leitura l;
            try { l = Controle.Ler(); } catch (Exception) { l = new Leitura { Ligacao = Ligacao.SemResposta }; }
            List<Fone> f;
            try { f = Fones.Listar(true); FastPair.Acompanhar(f); } catch (Exception) { f = new List<Fone>(); }
            List<Celular> cel;
            try { cel = Celulares.Listar(); Iphone.Acompanhar(cel); } catch (Exception) { cel = new List<Celular>(); }
            Dispatcher.BeginInvoke(new Action(delegate { lendo = false; Aplicar(l, f, cel); }));
        });
    }

    void Aplicar(Leitura l, List<Fone> f, List<Celular> cel)
    {
        var agora = DateTime.UtcNow;
        double horas = Math.Min((agora - anterior).TotalHours, 30 / 3600.0); // ignora suspensao do PC
        anterior = agora;
        mem.Registrar(l, horas, DateTime.Now);
        ritmo.Registrar(l, agora);
        int mudou = presenca.Passo(l);
        var novos = new List<string>();
        foreach (var x in f) if (!fones.Exists(y => y.Endereco == x.Endereco)) { novos.Add(x.Endereco); novos.Add("case" + x.Endereco); }
        foreach (var x in cel) if (!celulares.Exists(y => y.Id == x.Id)) novos.Add(x.Id);
        bool haRelogio = RelogioPresente();
        if (haRelogio && !haviaRelogio) novos.Add(Relogio.Chave);
        haviaRelogio = haRelogio;
        fones = f; celulares = cel;
        Mostrar(l);
        AtualizarBandeja();
        if (mudou > 0)
        {
            Aparecer();
            controle.Entrar();
            if (l.Porcento < 100) bandeja.ShowBalloonTip(5000, "Controle carregando", "Bateria em " + l.Porcento + "%.", WF.ToolTipIcon.Info);
        }
        if (novos.Count > 0) Aparecer();
        foreach (var id in novos) if (linhas.ContainsKey(id)) linhas[id].Entrar();
        bool haAlgo = presenca.NoCabo || fones.Count > 0 || celulares.Count > 0 || haRelogio;
        if (haviaAlgo && !haAlgo) Hide();
        haviaAlgo = haAlgo;
        Avisar(l);
        Salvar();
    }

    static bool RelogioPresente() { var r = Relogio.Ultima; return r != null && r.Presente(DateTime.Now); }

    void Aparecer()
    {
        if (IsVisible) return;
        Show();
        if (!SystemParameters.ClientAreaAnimation) return;
        var sobe = new TranslateTransform(); corpo.RenderTransform = sobe;
        sobe.BeginAnimation(TranslateTransform.YProperty, Linha.Anim(24, 0, 450, new CubicEase { EasingMode = EasingMode.EaseOut }));
        corpo.BeginAnimation(OpacityProperty, Linha.Anim(0, 1, 350, null));
    }

    Linha Obter(string id, Func<FrameworkElement> icone)
    {
        Linha x;
        if (!linhas.TryGetValue(id, out x)) linhas[id] = x = new Linha(icone());
        return x;
    }

    void Mostrar(Leitura l)
    {
        int pct = -1; string num = "--", a = "Procurando...", b = "GameSir Nova Lite";
        if (l != null && l.Ligacao == Ligacao.Cabo)
        {
            pct = l.Porcento; num = pct + "%";
            a = pct >= 100 ? "Carga completa" : l.Carregando ? "Carregando" : "No cabo";
        }
        else if (l != null)
        {
            a = l.Ligacao == Ligacao.SemFio ? "Sem fio" : l.Ligacao == Ligacao.SemResposta ? "Sem resposta" : "Desconectado";
            int est = mem.Estimativa();
            if (est >= 0 && l.Ligacao == Ligacao.SemFio) { pct = est; num = "~" + est + "%"; b = "Estimativa pelo uso"; }
            else if (mem.Porcento >= 0)
            {
                pct = mem.Porcento; num = pct + "%";
                b = Lido(mem.Quando);
                if (l.Ligacao == Ligacao.SemFio && mem.HorasSemFio >= 1 / 60.0) b += " · " + Duracao(mem.HorasSemFio) + " de uso";
            }
            else b = "Conecte o cabo para ler";
        }
        bool aoVivo = l != null && l.Ligacao == Ligacao.Cabo;
        if (aoVivo && l.Carregando && pct < 100)
        {
            int min = ritmo.MinutosRestantes(DateTime.UtcNow);
            b += min < 0 ? " · calculando tempo" : " · 100% em ~" + Duracao((min + 0.01) / 60);
        }
        controle.Definir(pct, num, a, aoVivo ? b : a + " · " + b, aoVivo, aoVivo && l.Carregando && pct < 100);
        // Com outro aparelho conectado, a linha do controle so aparece quando ele esta no cabo.
        // So com o relogio, ela sai apenas se o controle estiver desconectado.
        bool soRelogio = l != null && l.Ligacao == Ligacao.Desconectado && RelogioPresente();
        controle.Visibility = aoVivo || presenca.NoCabo || (fones.Count + celulares.Count == 0 && !soRelogio) ? Visibility.Visible : Visibility.Collapsed;
        var visiveis = new List<Linha>();
        foreach (var c in celulares)
        {
            var x = Obter(c.Id, Linha.IconeCelular);
            x.Definir(c.Porcento, c.Porcento < 0 ? "No cabo" : c.Porcento + "%", "No cabo", c.Nome, true, c.Carregando && c.Porcento < 100);
            visiveis.Add(x);
        }
        foreach (var f in fones)
        {
            string nome = f.Nome;
            var x = Obter(f.Endereco, delegate { return Linha.IconeFone(nome); });
            int p = f.Principal();
            x.Definir(p, p < 0 ? "--" : p + "%", "Conectado", f.Detalhe(), true, false);
            visiveis.Add(x);
            if (f.Case == null || f.Case.Porcento < 0) continue;
            var k = f.Case;
            var y = Obter("case" + f.Endereco, Linha.IconeCase);
            y.Definir(k.Porcento, k.Porcento + "%", "", k.AoVivo ? "Case · " + f.Nome : "Case · " + Lido(k.Quando), k.AoVivo, k.Carregando);
            visiveis.Add(y);
        }
        var rel = Relogio.Ultima;
        if (rel != null && rel.Mostrar(DateTime.Now))
        {
            var x = Obter(Relogio.Chave, Linha.IconeRelogio);
            x.Definir(rel.Porcento, rel.Porcento + "%", "", rel.Nome + " · " + Lido(rel.Quando), rel.Recente(DateTime.Now), false);
            visiveis.Add(x);
        }
        bool igual = visiveis.Count == pilhaFones.Children.Count;
        for (int i = 0; igual && i < visiveis.Count; i++) igual = pilhaFones.Children[i] == visiveis[i];
        if (!igual)
        {
            pilhaFones.Children.Clear();
            foreach (var x in visiveis) pilhaFones.Children.Add(x);
        }
        for (int i = 0; i < visiveis.Count; i++)
            visiveis[i].Margin = new Thickness(0, i > 0 || controle.Visibility == Visibility.Visible ? 10 : 0, 0, 0);
    }

    static string Lido(DateTime q) { return "Lido " + (q.Date == DateTime.Today ? "às " + q.ToString("HH:mm") : "em " + q.ToString("dd/MM HH:mm")); }

    static string Duracao(double h)
    {
        int m = (int)(h * 60);
        return m < 60 ? m + " min" : (m / 60) + "h" + (m % 60).ToString("00");
    }

    void Avisar(Leitura l)
    {
        foreach (var f in fones)
        {
            int p = f.Principal();
            if (alerta.Checar(f.Endereco, p, true, DateTime.UtcNow))
                bandeja.ShowBalloonTip(5000, "Bateria do fone baixa", f.Nome + " está com " + p + "%.", WF.ToolTipIcon.Warning);
            var k = f.Case;
            if (k != null && alerta.Checar("case" + f.Endereco, k.Porcento, k.AoVivo && !k.Carregando, DateTime.UtcNow))
                bandeja.ShowBalloonTip(5000, "Bateria da case baixa", "A case do " + f.Nome + " está com " + k.Porcento + "%.", WF.ToolTipIcon.Warning);
        }
        // O iPhone so e lido no cabo: avisa se estiver baixo e sem carregar (porta fraca, cabo ruim).
        // 90 s garantem duas leituras, que sao feitas a cada 60 s.
        foreach (var x in celulares)
            if (alerta.Checar(x.Id, x.Porcento, x.Porcento >= 0 && !x.Carregando, DateTime.UtcNow, 90))
                bandeja.ShowBalloonTip(5000, "Bateria do " + x.Nome + " baixa", "Está com " + x.Porcento + "% e não está carregando.", WF.ToolTipIcon.Warning);
        var rel = Relogio.Ultima;
        if (rel != null && alerta.Checar(Relogio.Chave, rel.Porcento, rel.Recente(DateTime.Now), DateTime.UtcNow))
            bandeja.ShowBalloonTip(5000, "Bateria do relógio baixa", rel.Nome + " está com " + rel.Porcento + "%.", WF.ToolTipIcon.Warning);
        if (l.Ligacao == Ligacao.Cabo)
        {
            avisouBaixa = false;
            if (l.Porcento < 100) avisouCheia = false;
            else if (!avisouCheia) { avisouCheia = true; bandeja.ShowBalloonTip(5000, "Controle carregado", "A bateria chegou a 100%.", WF.ToolTipIcon.Info); }
        }
        else if (l.Ligacao == Ligacao.SemFio)
        {
            int e = mem.Estimativa();
            if (e >= 0 && e <= 20 && !avisouBaixa) { avisouBaixa = true; bandeja.ShowBalloonTip(5000, "Bateria do controle baixa", "Estimativa: cerca de " + e + "%.", WF.ToolTipIcon.Warning); }
        }
    }

    // ---- bandeja e menus ----
    void CriarMenus()
    {
        bandeja = new WF.NotifyIcon();
        var m = new WF.ContextMenuStrip();
        var mostrar = new WF.ToolStripMenuItem("Mostrar widget") { Checked = true };
        mostrar.Click += delegate { Alternar(); };
        var topo = new WF.ToolStripMenuItem("Sempre na frente");
        topo.Click += delegate { Topmost = !Topmost; Salvar(); };
        var fixar = new WF.ToolStripMenuItem("Fixar na área de trabalho");
        fixar.Click += delegate { fixado = !fixado; Salvar(); };
        var inicio = new WF.ToolStripMenuItem("Iniciar com o Windows");
        inicio.Click += delegate { AlternarInicio(); };
        var sair = new WF.ToolStripMenuItem("Sair");
        sair.Click += delegate { Salvar(); bandeja.Visible = false; Application.Current.Shutdown(); };
        m.Items.AddRange(new WF.ToolStripItem[] { mostrar, fixar, topo, inicio, new WF.ToolStripSeparator(), sair });
        m.Opening += delegate { mostrar.Checked = IsVisible; topo.Checked = Topmost; fixar.Checked = fixado; inicio.Checked = IniciaComWindows(); };
        bandeja.ContextMenuStrip = m;
        bandeja.MouseClick += delegate(object o, WF.MouseEventArgs e) { if (e.Button == WF.MouseButtons.Left) Alternar(); };
        MouseRightButtonUp += delegate { m.Show(WF.Cursor.Position); };
        AtualizarBandeja();
        bandeja.Visible = true;
    }

    void Alternar() { if (IsVisible) Hide(); else Show(); }

    static bool IniciaComWindows()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(ChaveRun)) return k != null && k.GetValue(NomeRun) != null;
    }

    static void AlternarInicio()
    {
        bool ligado = IniciaComWindows();
        using (var k = Registry.CurrentUser.CreateSubKey(ChaveRun))
        {
            if (ligado) k.DeleteValue(NomeRun, false);
            else k.SetValue(NomeRun, "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\"");
        }
    }

    void AtualizarBandeja()
    {
        bool usaFone = controle.Visibility != Visibility.Visible && pilhaFones.Children.Count > 0;
        string num = (usaFone ? (Linha)pilhaFones.Children[0] : controle).Numero.Text;
        string s = num.Trim('%', '~');
        int valor;
        bool temNumero = int.TryParse(s, out valor);
        if (!temNumero) s = "--";
        string hex = temNumero ? Linha.HexCor(valor) : "#C0C6D0";
        using (var bmp = new GD.Bitmap(32, 32))
        {
            using (var g = GD.Graphics.FromImage(bmp))
            using (var f = new GD.Font("Segoe UI", s.Length > 2 ? 17 : 24, GD.FontStyle.Bold, GD.GraphicsUnit.Pixel))
            using (var fundo = new GD.SolidBrush(GD.ColorTranslator.FromHtml("#1B1F27")))
            using (var p = new GD.SolidBrush(GD.ColorTranslator.FromHtml(hex)))
            using (var fmt = new GD.StringFormat(GD.StringFormat.GenericTypographic) { Alignment = GD.StringAlignment.Center, LineAlignment = GD.StringAlignment.Center })
            {
                g.TextRenderingHint = GD.Text.TextRenderingHint.AntiAlias;
                g.FillRectangle(fundo, 0, 0, 32, 32);
                g.DrawString(s, f, p, new GD.RectangleF(-4, 0, 40, 32), fmt);
            }
            IntPtr h = bmp.GetHicon();
            var velho = bandeja.Icon;
            using (var ic = GD.Icon.FromHandle(h)) bandeja.Icon = (GD.Icon)ic.Clone();
            DestroyIcon(h);
            if (velho != null) velho.Dispose();
        }
        var outros = new List<KeyValuePair<string, string>>();
        foreach (var x in celulares) outros.Add(new KeyValuePair<string, string>(x.Nome, x.Porcento < 0 ? "no cabo" : x.Porcento + "%"));
        foreach (var f in fones) outros.Add(new KeyValuePair<string, string>(f.Nome, f.Principal() < 0 ? "--" : f.Principal() + "%"));
        var rel = Relogio.Ultima; var hoje = DateTime.Now;
        if (rel != null && rel.Mostrar(hoje))
            outros.Add(new KeyValuePair<string, string>("Relógio", rel.Porcento + "%" + (rel.Recente(hoje) ? "" : rel.Quando.Date == hoje.Date ? rel.Quando.ToString(" (HH:mm)") : rel.Quando.ToString(" (dd/MM)"))));
        bandeja.Text = Dica.Montar(usaFone ? null : controle.Numero.Text, controle.Estado, outros);
    }

    // ---- estado ----
    void CarregarEstado()
    {
        try
        {
            if (!File.Exists(ArqEstado)) return;
            var ls = File.ReadAllLines(ArqEstado);
            mem = Memoria.DeTexto(ls[0]);
            var p = ls[1].Split(';'); var c = CultureInfo.InvariantCulture;
            double x = double.Parse(p[0], c), y = double.Parse(p[1], c);
            // So restaura se ainda cair dentro de algum monitor
            if (x >= SystemParameters.VirtualScreenLeft && y >= SystemParameters.VirtualScreenTop &&
                x < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 60 &&
                y < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 30) { posX = x; posY = y; }
            Topmost = p[2] == "1";
            fixado = p.Length > 3 && p[3] == "1";
            for (int i = 2; i < ls.Length; i++)
            {
                var k = ls[i].Split(';');
                var q = new DateTime(long.Parse(k[2], c));
                if (k[0] == Relogio.Chave) Relogio.Ultima = new LeituraRelogio { Porcento = int.Parse(k[1], c), Quando = q };
                else FastPair.Restaurar(k[0], int.Parse(k[1], c), q);
                linhasCase[k[0]] = ls[i];
            }
        }
        catch (Exception) { }
    }

    void Salvar()
    {
        var c = CultureInfo.InvariantCulture;
        // Grava so quando algo relevante muda (a cada ~6 min de uso sem fio), para nao ocupar o OneDrive
        foreach (var f in fones) if (f.Case != null && f.Case.Porcento >= 0) linhasCase[f.Endereco] = f.Endereco + ";" + f.Case.Porcento.ToString(c) + ";" + f.Case.Quando.Ticks.ToString(c);
        var rel = Relogio.Ultima;
        if (rel != null) linhasCase[Relogio.Chave] = Relogio.Chave + ";" + rel.Porcento.ToString(c) + ";" + rel.Quando.Ticks.ToString(c);
        string chave = string.Join("|", linhasCase.Values) + "|" + mem.Porcento + "|" + Math.Floor(mem.HorasSemFio * 10) + "|" + mem.GastoPorHora + "|" + posX + "|" + posY + "|" + Topmost + "|" + fixado;
        if (chave == salvo) return;
        try
        {
            var ls = new List<string> { mem.Texto(), posX.ToString("R", c) + ";" + posY.ToString("R", c) + ";" + (Topmost ? "1" : "0") + ";" + (fixado ? "1" : "0") };
            ls.AddRange(linhasCase.Values);
            File.WriteAllLines(ArqEstado, ls);
            salvo = chave;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // ---- teste: BateriaControle.exe --teste <pasta> ----
    static void Teste(string pasta)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < 3; i++)
        {
            var l = Controle.Ler();
            sb.AppendLine("leitura " + l.Ligacao + " " + l.Porcento + "% carregando=" + l.Carregando + " bruto=" + l.Bruto);
        }
        foreach (var f in Fones.Listar(false)) sb.AppendLine("fone " + f.Nome + " " + f.Porcento + "% conectado=" + f.Conectado);
        var m = new Memoria(); var t = DateTime.Now;
        m.Registrar(new Leitura { Ligacao = Ligacao.Cabo, Porcento = 90 }, 0, t);
        m.Registrar(new Leitura { Ligacao = Ligacao.SemFio }, 4, t);
        sb.AppendLine("sem gasto aprendido=" + m.Estimativa() + " (esperado -1)");
        m.Registrar(new Leitura { Ligacao = Ligacao.Cabo, Porcento = 50 }, 0, t);
        m.Registrar(new Leitura { Ligacao = Ligacao.SemFio }, 2, t);
        sb.AppendLine("estimativa=" + m.Estimativa() + " (esperado 30)");
        sb.AppendLine("ida e volta=" + (Memoria.DeTexto(m.Texto()).Estimativa() == 30) + " corrompido=" + Memoria.DeTexto("x").Porcento);
        var pr = new Presenca(); var passos = "";
        foreach (var g in new[] { Ligacao.Desconectado, Ligacao.Cabo, Ligacao.Cabo, Ligacao.SemResposta, Ligacao.Desconectado, Ligacao.Cabo, Ligacao.SemFio, Ligacao.SemFio, Ligacao.Cabo })
            passos += pr.Passo(new Leitura { Ligacao = g }) + " ";
        sb.AppendLine("presenca=" + passos + "(esperado 0 1 0 0 0 0 0 -1 1)");
        var fila = new List<byte>(new byte[] { 3, 1, 0, 3, 1, 2, 3, 3, 3, 0, 3, 0x64, 0x7F }); var ci = new CaseInfo();
        FastPair.Interpretar(fila, ci, t); sb.Append("case parcial=" + ci.Porcento);
        fila.Add(0x32); FastPair.Interpretar(fila, ci, t); sb.Append(" completa=" + ci.Porcento + "/" + ci.Carregando);
        fila.AddRange(new byte[] { 3, 3, 0, 3, 0x64, 0x64, 0xB3 }); FastPair.Interpretar(fila, ci, t); sb.Append(" carregando=" + ci.Porcento + "/" + ci.Carregando);
        fila.AddRange(new byte[] { 3, 3, 0, 3, 0x64, 0x64, 0x7F }); FastPair.Interpretar(fila, ci, t); sb.AppendLine(" desconhecida=" + ci.Porcento + "/" + ci.AoVivo + " (esperado -1 50/False 51/True 51/False)");
        ci = new CaseInfo(); FastPair.Interpretar(new List<byte>(new byte[] { 3, 3, 0, 3, 0x50, 0xDA, 0x32 }), ci, t);
        var fo = new Fone { Nome = "JBL", Porcento = 70, Case = ci };
        sb.AppendLine("lados=" + fo.Principal() + " " + fo.Detalhe() + " (esperado 80, E 80% D 90%, D carregando)");
        ci.Esquerdo = ci.Direito = -1; sb.AppendLine("sem lados=" + fo.Principal() + " " + fo.Detalhe() + " (esperado 70 JBL)");
        var cg = new Carga(); var tx = "";
        for (int i = 0; i <= 12; i++)
        {
            cg.Registrar(new Leitura { Ligacao = Ligacao.Cabo, Carregando = true, Porcento = 70 + i / 2 }, t.AddMinutes(i));
            tx += cg.MinutosRestantes(t.AddMinutes(i)) + " ";
        }
        cg.Registrar(new Leitura { Ligacao = Ligacao.Desconectado }, t.AddMinutes(13));
        sb.AppendLine("restante=" + tx + "tirou=" + cg.MinutosRestantes(t.AddMinutes(13)) + " (esperado -1 ate o minuto 5; 54 no 6, caindo 1 por minuto ate 48; tirou=-1)");
        var al = new AlertaBaixa(); tx = "";
        int[,] seq = { { 0, 10 }, { 3, 90 }, { 10, 20 }, { 60, 20 }, { 71, 20 }, { 90, 19 }, { 100, 22 }, { 200, 20 }, { 300, 20 }, { 310, 60 }, { 320, 15 }, { 390, 15 } };
        for (int i = 0; i < seq.GetLength(0); i++) tx += al.Checar("x", seq[i, 1], true, t.AddSeconds(seq[i, 0])) ? "1 " : "0 ";
        sb.AppendLine("alerta=" + tx + "(esperado 0 0 0 0 1 0 0 0 0 0 0 1)");
        al = new AlertaBaixa(); tx = "";
        for (int i = 0; i <= 120; i += 30) tx += al.Checar("i", 15, i != 30, t.AddSeconds(i), 90) ? "1 " : "0 ";
        sb.AppendLine("alerta iphone=" + tx + (al.Checar("i", 15, true, t.AddSeconds(150), 90) ? "1" : "0") + " (carregando aos 30 s; esperado 0 0 0 0 0 1)");
        var lr = new LeituraRelogio { Porcento = 30, Quando = t };
        sb.AppendLine("relogio presente=" + lr.Presente(t.AddMinutes(29)) + "/" + lr.Presente(t.AddMinutes(31)) + " (esperado True/False)");
        var dc = Dica.Montar("78%", "Carregando", new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("iPhone", "no cabo"),
            new KeyValuePair<string, string>("JBL Wave Buds 2", "70%"), new KeyValuePair<string, string>("Relógio", "30% (14:05)") });
        sb.AppendLine("dica=" + dc.Replace("\n", " | ") + " [" + dc.Length + "] (esperado os 4 aparelhos, ate 63 letras)");
        var cs = Celulares.Filtrar(new List<KeyValuePair<string, string>> {
            new KeyValuePair<string, string>(@"USB\VID_05AC&PID_12A8\X", null), new KeyValuePair<string, string>(@"USB\VID_05AC&PID_12A8&MI_00\6", "Apple iPhone"),
            new KeyValuePair<string, string>(@"USB\VID_04E8&PID_6860\Y", "Galaxy"), new KeyValuePair<string, string>(@"USB\VID_3537&PID_1040\5", null) });
        tx = ""; foreach (var x in cs) tx += x.Nome + " ";
        sb.AppendLine("celulares=" + tx + "(esperado iPhone Galaxy) agora=" + Celulares.Listar().Count);
        foreach (var x in Celulares.Listar()) if (x.Apple)
        {
            try { int pc; bool cg2; Iphone.Ler(x.Id.Substring(x.Id.LastIndexOf('\\') + 1), out pc, out cg2); sb.AppendLine("iphone " + pc + "% carregando=" + cg2); }
            catch (Exception ex) { sb.AppendLine("iphone erro " + ex.GetType().Name + " " + ex.Message + (ex.InnerException != null ? " / " + ex.InnerException.Message : "")); }
        }
        var tr = new Thread(delegate() // em segundo plano, como no uso normal
        {
            try { ulong er = Relogio.Procurar(12); sb.AppendLine(er == 0 ? "relogio nao esta livre" : "relogio " + Relogio.Ler(er) + "%"); }
            catch (Exception ex) { sb.AppendLine("relogio erro " + ex.GetType().Name + " " + ex.Message); }
        });
        tr.Start(); tr.Join();
        var bom = new byte[] { 0, 0xA5, 6, 4, 80, 1, 0, 0 }; bom[6] = unchecked((byte)(0xA5 + 6 + 4 + 80 + 1));
        var ruim = (byte[])bom.Clone(); ruim[6]++;
        sb.AppendLine("pacote bom=" + Controle.Interpretar(bom, new Leitura()) + " soma errada=" + Controle.Interpretar(ruim, new Leitura()));
        File.WriteAllText(System.IO.Path.Combine(pasta, "teste.txt"), sb.ToString());

        Relogio.Ultima = null;
        var casos = new[] {
            new Leitura { Ligacao = Ligacao.Cabo, Porcento = 78, Carregando = true }, new Leitura { Ligacao = Ligacao.Cabo, Porcento = 100 },
            new Leitura { Ligacao = Ligacao.SemFio }, new Leitura { Ligacao = Ligacao.SemFio }, new Leitura(),
            new Leitura { Ligacao = Ligacao.Cabo, Porcento = 78, Carregando = true }, new Leitura { Ligacao = Ligacao.SemFio }, new Leitura() }; // o ultimo: so o relogio
        var pilha = new StackPanel { Background = Brushes.SlateGray };
        for (int i = 0; i < casos.Length; i++)
        {
            var w = new Widget();
            if (i == 2) w.mem = new Memoria { Porcento = 64, Quando = t, HorasSemFio = 1.5 };
            if (i == 3) w.mem = m;
            if (i == 5 || i == 6) w.fones.Add(new Fone { Endereco = "A", Nome = "JBL Wave Buds 2", Porcento = i == 5 ? 70 : 20, Conectado = true, Case = new CaseInfo { Porcento = 50, Quando = t, Esquerdo = i == 5 ? 80 : 20, Direito = i == 5 ? 70 : -1, AoVivo = i == 5, Carregando = i == 5 } });
            if (i == 6) Relogio.Ultima = new LeituraRelogio { Porcento = 30, Quando = t };
            if (i == 6) w.celulares.Add(new Celular { Id = "C", Nome = "iPhone" });
            w.Mostrar(casos[i]);
            var v = w.corpo; w.Content = null; v.Margin = new Thickness(10); v.HorizontalAlignment = HorizontalAlignment.Left;
            System.Windows.Documents.TextElement.SetFontFamily(v, w.FontFamily);
            pilha.Children.Add(v);
        }
        pilha.Measure(new Size(420, 2000)); pilha.Arrange(new Rect(pilha.DesiredSize));
        var r = new RenderTargetBitmap((int)pilha.ActualWidth * 2, (int)pilha.ActualHeight * 2, 192, 192, PixelFormats.Pbgra32);
        r.Render(pilha);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r));
        using (var f = File.Create(System.IO.Path.Combine(pasta, "teste.png"))) e.Save(f);
    }

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--teste") { Teste(args[1]); return; }
        bool novo;
        using (var mx = new Mutex(true, "BateriaControleNovaLite", out novo))
        {
            if (!novo) return;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var w = new Widget();
            w.Iniciar();
            app.Run();
        }
    }
}
