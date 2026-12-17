// Altitude Optimizer. Port do Optimizer (hellzerg), GPL-3.0.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using Optimizer;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("Altitude Optimizer")]
[assembly: AssemblyProduct("Altitude Optimizer")]
[assembly: AssemblyCompany("Altitude Dev")]
[assembly: AssemblyDescription("Ajustes de desempenho e privacidade para o Windows 11")]
[assembly: AssemblyCopyright("Port do Optimizer, de hellzerg. Licença GNU GPL 3.0.")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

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
            Utilities.GetOS();
            Pastas.Preparar();
            Idioma.Ingles = Preferencias.Atual.idioma == "en";

#if TESTE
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
                Idioma.Ingles = en; _janela = new Janela { Width = 1120, Height = 1500, WindowStartupLocation = WindowStartupLocation.Manual, Left = -3000, Top = 0, ShowActivated = false, ShowInTaskbar = false };
                _janela.Show(); await System.Threading.Tasks.Task.Delay(800);
                foreach (Definicao d in Definicao.Todas)
                {
                    int n = erros.Count; _janela.Ir(d.Id); await System.Threading.Tasks.Task.Delay(d.Id == "hardware" || d.Id == "aplicativos" ? 9000 : 1500);
                    Foto(Path.Combine(pasta, (en ? "en-" : "pt-") + d.Id + ".png"));
                    foreach (string x in erros.Skip(n).ToList()) File.AppendAllText(Path.Combine(pasta, "erros.txt"), d.Id + ": " + x + "\r\n");
                }
                _janela.Close(); _janela = null;
            }
            File.AppendAllText(Path.Combine(pasta, "fim.txt"), "ok"); Shutdown(0);
        }

        void Foto(string arquivo)
        {
            FrameworkElement v = (FrameworkElement)_janela.Content; System.Windows.Media.Imaging.RenderTargetBitmap b = new System.Windows.Media.Imaging.RenderTargetBitmap((int)v.ActualWidth, (int)v.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            System.Windows.Media.DrawingVisual f = new System.Windows.Media.DrawingVisual(); using (System.Windows.Media.DrawingContext c = f.RenderOpen()) c.DrawRectangle(_janela.Background, null, new Rect(0, 0, v.ActualWidth, v.ActualHeight)); b.Render(f); b.Render(v);
            System.Windows.Media.Imaging.PngBitmapEncoder e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(b)); using (FileStream s = File.Create(arquivo)) e.Save(s);
        }
#endif
        static void Registrar(Exception ex) { if (ex != null) Logger.LogError("App", ex.ToString(), ""); }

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
            foreach (string[] p in new[] { new[] { "limpeza", "Limpeza", "Cleaner" }, new[] { "inicializacao", "Inicialização", "Startup" }, new[] { "rede", "Rede e DNS", "Network and DNS" } })
            {
                string id = p[0]; m.Items.Add(Idioma.T(p[1], p[2]), null, (s, e) => { Mostrar(); _janela.Ir(id); });
            }
            m.Items.Add(new Forms.ToolStripSeparator());
            m.Items.Add(Idioma.T("Reiniciar o Explorador", "Restart Explorer"), null, (s, e) => Utilities.RestartExplorer());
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
