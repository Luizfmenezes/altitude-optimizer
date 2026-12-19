// Altitude Optimizer. Início do programa e ícone ao lado do relógio.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("Altitude Optimizer")]
[assembly: AssemblyProduct("Altitude Optimizer")]
[assembly: AssemblyCompany("Altitude Dev")]
[assembly: AssemblyDescription("Ajustes de desempenho e privacidade para o Windows 11")]
[assembly: AssemblyCopyright("© 2026 Altitude Dev")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace Altitude {
    public partial class App : Application {
        const string NomeUnico = "Global\\AltitudeOptimizer";
        static Mutex _unico;
        static EventWaitHandle _mostrar;
        Janela _janela;
        Forms.NotifyIcon _bandeja;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            AppDomain.CurrentDomain.UnhandledException += (s, a) => Registrar(a.ExceptionObject as Exception);
            DispatcherUnhandledException += (s, a) => { Registrar(a.Exception); Avisos.Mostrar(a.Exception.Message, true); a.Handled = true; };
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (s, a) => { Registrar(a.Exception); a.SetObserved(); };

            if (Environment.OSVersion.Version.Build < 22000)
            {
                MessageBox.Show("O Altitude Optimizer funciona só no Windows 11.\nAltitude Optimizer only runs on Windows 11.", "Altitude Optimizer");
                Shutdown(2); return;
            }
            Pastas.Preparar();
            Idioma.Ingles = Preferencias.Atual.idioma == "en";

#if TESTE
            if (e.Args.Length > 0 && e.Args[0].StartsWith("/cliques=")) { Cliques(e.Args[0].Substring(9)); return; }
            if (e.Args.Length > 0 && e.Args[0].StartsWith("/telas=")) { Telas(e.Args[0].Substring(7)); return; }
#endif
            int? codigo = LinhaDeComando.Rodar(e.Args);
            if (codigo.HasValue) { Shutdown(codigo.Value); return; }

            bool novo; _unico = new Mutex(true, NomeUnico, out novo);
            _mostrar = new EventWaitHandle(false, EventResetMode.AutoReset, NomeUnico + ".Mostrar");
            if (!novo) { _mostrar.Set(); Shutdown(0); return; }
            ThreadPool.RegisterWaitForSingleObject(_mostrar, (o, t) => Dispatcher.BeginInvoke(new Action(Mostrar)), null, -1, false);

            if (Preferencias.Atual.modoJogoAuto) ModoJogo.Vigiar(true);
            CriarBandeja();
            if (!e.Args.Any(a => a.Equals("/bandeja", StringComparison.OrdinalIgnoreCase))) Mostrar();
        }

#if TESTE
        /// <summary>Fotografa todas as páginas nos dois idiomas. Só na versão de teste.</summary>
        async void Telas(string pasta)
        {
            Directory.CreateDirectory(pasta); List<string> erros = new List<string>();
            Avisos.Novo += (t, erro) => { if (erro) erros.Add(t); };
            foreach (bool en in new[] { false, true })
            {
                Idioma.Ingles = en; _janela = new Janela { Width = 1180, Height = 1300, WindowStartupLocation = WindowStartupLocation.Manual, Left = -3000, Top = 0, ShowActivated = false, ShowInTaskbar = false };
                _janela.Show(); await System.Threading.Tasks.Task.Delay(800);
                string[] destinos = Definicao.Todas.Select(d => d.Id).Concat(new[] { "ajustes/Privacidade", "ajustes/Windows11", "ajustes/Recursos", "ajustes/Avancado", "aplicativos/atualizar", "aplicativos/inicio", "aplicativos/remover", "aplicativos/buscar:foto", "rede/teste", "rede/consertar", "perfis/jogos", "perfis/leve" }).ToArray();
                foreach (string d in destinos)
                {
                    int n = erros.Count; _janela.Ir(d); await System.Threading.Tasks.Task.Delay(d == "hardware" || d.StartsWith("aplicativos") ? 9000 : d == "inicio" ? 6000 : 2200);
                    Foto(Path.Combine(pasta, (en ? "en-" : "pt-") + d.Replace('/', '-').Replace(':', '-') + ".png"));
                    foreach (string x in erros.Skip(n).ToList()) File.AppendAllText(Path.Combine(pasta, "erros.txt"), d + ": " + x + "\r\n");
                }
                _janela.Close(); _janela = null;
            }
            File.AppendAllText(Path.Combine(pasta, "fim.txt"), "ok"); Shutdown(0);
        }

        /// <summary>Clica em partes da interface que não mudam o Windows e fotografa, no tamanho mínimo da janela.</summary>
        async void Cliques(string pasta)
        {
            Directory.CreateDirectory(pasta); Idioma.Ingles = false; _janela = new Janela { Width = 940, Height = 620, WindowStartupLocation = WindowStartupLocation.Manual, Left = -3000, Top = 0, ShowActivated = false, ShowInTaskbar = false }; _janela.Show();
            Func<int, System.Threading.Tasks.Task> espera = ms => System.Threading.Tasks.Task.Delay(ms); Action<string> foto = n => Foto(Path.Combine(pasta, n + ".png"));
            Action<string> clicar = nome =>
            {
                System.Windows.Controls.Primitives.ButtonBase b = Achar(_janela).OfType<System.Windows.Controls.Primitives.ButtonBase>().FirstOrDefault(x => x.IsVisible && System.Windows.Automation.AutomationProperties.GetName(x).StartsWith(nome) || x.IsVisible && nome.Equals(x.Content as string));
                if (b == null) { File.AppendAllText(Path.Combine(pasta, "erros.txt"), "não achei: " + nome + "\r\n"); return; }
                b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            };
            await espera(5000); foto("inicio"); _janela.Ir("ajustes"); await espera(1200); clicar("Para que serve: Otimizar o Windows"); await espera(900); foto("ajuda"); clicar("Mostrar mais"); await espera(900); clicar("Para que serve: Desligar a Restauração"); await espera(900); foto("mais");
            _janela.Ir("aplicativos"); await espera(8000); clicar("Criar conteúdo"); await espera(1200); foto("kit"); _janela.Ir("aplicativos/buscar:video"); await espera(900); foto("busca-programa"); _janela.Ir("perfis"); await espera(1500); foto("perfis");
            _janela.Ir("limpeza"); await espera(3000); clicar("Mostrar navegadores"); await espera(900); foto("limpeza"); _janela.Ir("rede"); await espera(1000); clicar("Achar o mais"); await espera(6000); foto("dns"); _janela.Ir("rede/teste"); await espera(800); clicar("Testar"); await espera(8000); foto("teste");
            _janela.Busca.Text = "memoria"; await espera(900); foto("busca"); _janela.Ir("hardware"); await espera(8000); foto("hardware"); _janela.Ir("ferramentas"); await espera(1000); foto("ferramentas"); File.AppendAllText(Path.Combine(pasta, "fim.txt"), "ok"); Shutdown(0);
        }

        static IEnumerable<DependencyObject> Achar(DependencyObject d)
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(d); i++) { DependencyObject f = System.Windows.Media.VisualTreeHelper.GetChild(d, i); yield return f; foreach (DependencyObject n in Achar(f)) yield return n; }
        }

        void Foto(string arquivo)
        {
            FrameworkElement v = (FrameworkElement)_janela.Content; System.Windows.Media.Imaging.RenderTargetBitmap b = new System.Windows.Media.Imaging.RenderTargetBitmap((int)v.ActualWidth, (int)v.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            System.Windows.Media.DrawingVisual f = new System.Windows.Media.DrawingVisual(); using (System.Windows.Media.DrawingContext c = f.RenderOpen()) c.DrawRectangle(_janela.Background, null, new Rect(0, 0, v.ActualWidth, v.ActualHeight)); b.Render(f); b.Render(v);
            System.Windows.Media.Imaging.PngBitmapEncoder e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(b)); using (FileStream s = File.Create(arquivo)) e.Save(s);
        }
#endif
        static void Registrar(Exception ex) { if (ex != null) Log.Erro("App", ex.ToString(), ""); }

        public void Mostrar()
        {
            if (_janela == null) { _janela = new Janela(); _janela.Closed += (s, e) => { _janela = null; if (!ModoJogo.Vigiando && !ModoJogo.Ativo) Sair(); }; }
            _janela.Show();
            if (_janela.WindowState == WindowState.Minimized) _janela.WindowState = WindowState.Normal;
            _janela.Activate();
        }

        /// <summary>Recria a janela, por exemplo depois de trocar o idioma.</summary>
        public void Recriar(string pagina)
        {
            Janela antiga = _janela; _janela = null;
            Mostrar(); _janela.Ir(pagina);
            _janela.Left = antiga.Left; _janela.Top = antiga.Top; _janela.Width = antiga.Width; _janela.Height = antiga.Height;
            antiga.FecharSemSair(); MenuBandeja();
        }

        void CriarBandeja()
        {
            using (Stream s = GetResourceStream(new Uri("pack://application:,,,/AltitudeOptimizer;component/Recursos/altitude.ico")).Stream)
                _bandeja = new Forms.NotifyIcon { Icon = new Icon(s, 16, 16), Text = "Altitude Optimizer", Visible = true };
            _bandeja.DoubleClick += (s, e) => Mostrar();
            MenuBandeja();
        }

        void MenuBandeja()
        {
            Forms.ContextMenuStrip m = new Forms.ContextMenuStrip();
            m.Items.Add(Idioma.T("Abrir", "Open"), null, (s, e) => Mostrar());
            m.Items.Add(Idioma.T("Limpar memória", "Clear memory"), null, (s, e) => System.Threading.Tasks.Task.Run(() =>
            {
                string t; try { t = Manutencao.LimparMemoria(); } catch (Exception ex) { Registrar(ex); t = ex.Message; }
                Dispatcher.BeginInvoke(new Action(() => _bandeja.ShowBalloonTip(4000, "Altitude Optimizer", t, Forms.ToolTipIcon.None)));
            }));
            m.Items.Add(new Forms.ToolStripSeparator());
            foreach (string[] p in new[] { new[] { "jogo", "Jogos", "Games" }, new[] { "limpeza", "Limpeza", "Cleaner" }, new[] { "aplicativos/inicio", "Abrem com o Windows", "Open with Windows" }, new[] { "rede", "Internet", "Internet" } })
            {
                string id = p[0]; m.Items.Add(Idioma.T(p[1], p[2]), null, (s, e) => { Mostrar(); _janela.Ir(id); });
            }
            m.Items.Add(new Forms.ToolStripSeparator());
            m.Items.Add(Idioma.T("Reiniciar a barra de tarefas", "Restart the taskbar"), null, (s, e) => System.Threading.Tasks.Task.Run(() => Explorador.Reiniciar()));
            m.Items.Add(Idioma.T("Sair", "Exit"), null, (s, e) => Sair());
            _bandeja.ContextMenuStrip = m;
        }

        void Sair()
        {
            ModoJogo.Vigiar(false);
            if (_bandeja != null) { _bandeja.Visible = false; _bandeja.Dispose(); }
            Shutdown();
        }
    }
}
