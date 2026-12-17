// Altitude Optimizer. Port do Optimizer (hellzerg), GPL-3.0.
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
            Busca.Tag = Idioma.T("Buscar um ajuste", "Search settings");
            System.Windows.Automation.AutomationProperties.SetName(Busca, (string)Busca.Tag);
            AvisoFechar.Content = Idioma.T("Fechar", "Dismiss");
            BFechar.ToolTip = Idioma.T("Fechar", "Close"); BMinimizar.ToolTip = Idioma.T("Minimizar", "Minimize"); BMaximizar.ToolTip = Idioma.T("Maximizar", "Maximize");
            foreach (Definicao d in Definicao.Todas)
            {
                string id = d.Id;
                RadioButton r = new RadioButton { Style = (Style)FindResource("Menu"), Tag = d.Icone, Content = d.Nome, GroupName = "menu" };
                System.Windows.Automation.AutomationProperties.SetName(r, d.Nome);
                r.Checked += (s, e) => Abrir(id);
                _itens[id] = r; Menu.Children.Add(r);
            }
            BFechar.Click += (s, e) => Close();
            BMinimizar.Click += (s, e) => WindowState = WindowState.Minimized;
            BMaximizar.Click += (s, e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            StateChanged += (s, e) =>
            {
                bool max = WindowState == WindowState.Maximized;
                // Maximizada, a janela sem moldura passa da borda da tela.
                Moldura.Padding = max ? new Thickness(7) : new Thickness(0); BMaximizar.Content = max ? "" : "";
            };
            Busca.TextChanged += (s, e) => Buscar();
            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { Busca.Focus(); Busca.SelectAll(); e.Handled = true; }
                else if (e.Key == Key.Escape && Busca.Text.Length > 0) { Busca.Text = ""; e.Handled = true; }
            };
            AvisoFechar.Click += (s, e) => { _pedeReinicio = false; Aviso.Visibility = Visibility.Collapsed; };
            AvisoBotao.Click += (s, e) => { if (Pecas.Perguntar(Idioma.T("Reiniciar o PC agora?", "Restart the PC now?"), Idioma.T("Salve seu trabalho antes.", "Save your work first."), Idioma.T("Reiniciar", "Restart"))) Sistema.Rodar("shutdown.exe", "/r /t 0"); };
            _some.Tick += (s, e) => { _some.Stop(); if (_pedeReinicio) MostrarReinicio(); else Aviso.Visibility = Visibility.Collapsed; };
            Avisos.Novo += NoAviso; Avisos.PedirReinicio += NoReinicio;
            Closed += (s, e) => { Avisos.Novo -= NoAviso; Avisos.PedirReinicio -= NoReinicio; foreach (Pagina p in _abertas.Values) p.AoFechar(); };
            Loaded += (s, e) => Ir(_atual);
        }

        public void FecharSemSair() { Close(); }

        public void Ir(string id)
        {
            _atual = id; if (Busca.Text.Length > 0) Busca.Text = "";
            RadioButton r = _itens[id];
            if (r.IsChecked == true) Abrir(id); else r.IsChecked = true;
        }

        void Abrir(string id)
        {
            _atual = id;
            if (Busca.Text.Length > 0) { Busca.Text = ""; return; }
            Pagina p;
            if (!_abertas.TryGetValue(id, out p)) { p = Definicao.Todas.First(d => d.Id == id).Criar(); p.Janela = this; _abertas[id] = p; }
            Conteudo.Content = p; p.AoAbrir();
        }

        void Buscar()
        {
            string t = Busca.Text.Trim();
            if (t.Length == 0) { Abrir(_atual); return; }
            Conteudo.Content = new PaginaBusca(t) { Janela = this };
        }

        void NoAviso(string texto, bool erro) { Dispatcher.BeginInvoke(new Action(() => { AvisoTexto.Text = (erro ? "⚠  " : "") + texto; AvisoBotao.Visibility = Visibility.Collapsed; Aviso.Visibility = Visibility.Visible; _some.Stop(); _some.Start(); })); }
        void NoReinicio() { Dispatcher.BeginInvoke(new Action(() => { _pedeReinicio = true; if (!_some.IsEnabled) MostrarReinicio(); })); }

        void MostrarReinicio()
        {
            AvisoTexto.Text = Idioma.T("Reinicie o PC para concluir as mudanças.", "Restart the PC to finish applying changes.");
            AvisoBotao.Content = Idioma.T("Reiniciar agora", "Restart now"); AvisoBotao.Visibility = Visibility.Visible; Aviso.Visibility = Visibility.Visible;
        }
    }
}
