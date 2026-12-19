// Altitude Optimizer. Janela principal: menu lateral, busca e barra de avisos.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Altitude {
    public partial class Janela : Window {
        readonly Dictionary<string, Pagina> _abertas = new Dictionary<string, Pagina>();
        readonly Dictionary<string, RadioButton> _itens = new Dictionary<string, RadioButton>();
        readonly DispatcherTimer _some = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        bool _pedeReinicio;
        string _atual = "inicio";

        public Janela()
        {
            InitializeComponent();
            Busca.Tag = Idioma.T("O que você procura?", "What are you looking for?");
            System.Windows.Automation.AutomationProperties.SetName(Busca, (string)Busca.Tag); Busca.ToolTip = "Ctrl+F";
            AvisoFechar.Content = Idioma.T("Fechar", "Dismiss");
            BFechar.ToolTip = Idioma.T("Fechar", "Close"); BMinimizar.ToolTip = Idioma.T("Minimizar", "Minimize"); BMaximizar.ToolTip = Idioma.T("Maximizar", "Maximize");
            foreach (Definicao d in Definicao.Todas.Where(x => x.Pai == null))
            {
                string id = d.Id;
                RadioButton r = new RadioButton { Style = (Style)FindResource("Menu"), Tag = d.Icone, Content = d.Nome, GroupName = "menu", ToolTip = d.Sobre };
                System.Windows.Automation.AutomationProperties.SetName(r, d.Nome);
                // Clicar no item já marcado volta da subpágina para a página dele.
                r.Click += (s, e) => { if (_atual != id) Abrir(id); };
                _itens[id] = r; (d.NoFim ? MenuFim : Menu).Children.Add(r);
            }
            BFechar.Click += (s, e) => Close();
            BMinimizar.Click += (s, e) => WindowState = WindowState.Minimized;
            BMaximizar.Click += (s, e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            StateChanged += (s, e) =>
            {
                bool max = WindowState == WindowState.Maximized;
                // Maximizada, a janela sem moldura passa da borda da tela.
                Moldura.Padding = max ? new Thickness(7) : new Thickness(0); BMaximizar.Content = max ? "\uE923" : "\uE922";
            };
            Trilha.SizeChanged += (s, e) => Marcar(false);
            Busca.TextChanged += (s, e) => Buscar();
            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { Busca.Focus(); Busca.SelectAll(); e.Handled = true; }
                else if (e.Key == Key.Escape && Busca.Text.Length > 0) { Busca.Text = ""; e.Handled = true; }
            };
            AvisoFechar.Click += (s, e) => { _pedeReinicio = false; Esconder(); };
            AvisoBotao.Click += (s, e) => Reiniciar();
            _some.Tick += (s, e) => { _some.Stop(); if (_pedeReinicio) MostrarReinicio(); else Esconder(); };
            Avisos.Novo += NoAviso; Avisos.PedirReinicio += NoReinicio;
            Closed += (s, e) => { Avisos.Novo -= NoAviso; Avisos.PedirReinicio -= NoReinicio; foreach (Pagina p in _abertas.Values) p.AoFechar(); };
            Loaded += (s, e) => Ir(_atual);
        }

        public static void Reiniciar()
        {
            if (Pecas.Perguntar(Idioma.T("Reiniciar o PC agora?", "Restart the PC now?"), Idioma.T("Salve seu trabalho antes.", "Save your work first."), Idioma.T("Reiniciar", "Restart"))) Sistema.Rodar("shutdown.exe", "/r /t 0");
        }

        public void FecharSemSair() { Close(); }

        /// <summary>Abre uma página. "aplicativos/inicio" abre a aba "inicio" dela.</summary>
        public void Ir(string destino)
        {
            string[] p = destino.Split('/');
            Abrir(p[0]); if (p.Length > 1) _abertas[p[0]].IrPara(p[1]);
        }

        void Abrir(string id)
        {
            Definicao d = Definicao.Uma(id); _atual = id;
            if (Busca.Text.Length > 0) Busca.Text = "";
            _itens[d.Pai ?? id].IsChecked = true; Marcar(true);
            Pagina p;
            if (!_abertas.TryGetValue(id, out p)) { p = d.Criar(); p.Janela = this; if (d.Pai != null) p.Voltar(Definicao.Uma(d.Pai)); _abertas[id] = p; }
            if (Conteudo.Content == p) { p.AoAbrir(); return; }
            Conteudo.Content = p; p.AoAbrir(); Animar.Entrar(p, 0, 12);
        }

        /// <summary>Leva o destaque vermelho até o item escolhido.</summary>
        void Marcar(bool animar)
        {
            RadioButton r = _itens.Values.FirstOrDefault(x => x.IsChecked == true); if (r == null || r.ActualHeight == 0) return;
            double y = r.TranslatePoint(new Point(0, 0), Trilha).Y; Marcador.Height = r.ActualHeight;
            if (Marcador.Visibility != Visibility.Visible || !animar) { MarcadorY.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, null); MarcadorY.Y = y; Marcador.Visibility = Visibility.Visible; }
            else Animar.Mover(MarcadorY, y);
        }

        void Buscar()
        {
            string t = Busca.Text.Trim();
            if (t.Length == 0) { Pagina p; if (_abertas.TryGetValue(_atual, out p) && Conteudo.Content != p) { Conteudo.Content = p; p.AoAbrir(); } return; }
            Conteudo.Content = new PaginaBusca(this, t);
        }

        // ---------------------------------------------------------------- Avisos

        void Mostrar(string texto, string icone, string cor)
        {
            AvisoTexto.Text = texto; AvisoIcone.Text = icone; AvisoIcone.Foreground = Pecas.Cor(cor);
            if (Aviso.Visibility != Visibility.Visible || Aviso.Tag != null) { Aviso.Tag = null; Animar.Abrir(Aviso, true); }
        }

        void Esconder() { if (Aviso.Visibility != Visibility.Visible || Aviso.Tag != null) return; Aviso.Tag = "saindo"; Animar.Abrir(Aviso, false); }

        void NoAviso(string texto, bool erro) { Dispatcher.BeginInvoke(new Action(() => { AvisoBotao.Visibility = Visibility.Collapsed; Mostrar(texto, erro ? "\uE7BA" : "\uE73E", erro ? "Ambar" : "Verde"); _some.Stop(); _some.Interval = TimeSpan.FromSeconds(erro ? 10 : 6); _some.Start(); })); }
        void NoReinicio() { Dispatcher.BeginInvoke(new Action(() => { _pedeReinicio = true; if (!_some.IsEnabled) MostrarReinicio(); })); }

        void MostrarReinicio()
        {
            AvisoBotao.Content = Idioma.T("Reiniciar agora", "Restart now"); AvisoBotao.Visibility = Visibility.Visible;
            Mostrar(Idioma.T("Reinicie o PC para concluir as mudanças.", "Restart the PC to finish applying changes."), "\uE777", "Gelo");
        }
    }
}
