// Altitude Optimizer. Escolher um perfil, conferir cada mudança e aplicar.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Altitude {
    public sealed class PaginaPerfis : Pagina {
        sealed class Item { public Ajuste A; public CheckBox Marca; public TextBlock Estado, Icone; public bool Ativo; }

        readonly Dictionary<string, RadioButton> _botoes = new Dictionary<string, RadioButton>(); readonly StackPanel _detalhe = Pecas.Pilha(); List<Item> _itens = new List<Item>();
        PerfilDeUso _perfil; Button _aplicar; TextBlock _resumo; ProgressBar _barra; CheckBox _ponto; Border _desfazer; TextBlock _desfazerTexto; bool _ocupado;

        public PaginaPerfis() : base(Idioma.T("Perfis", "Profiles"), Idioma.T("Um perfil liga vários ajustes de uma vez. Escolha o seu uso e confira a lista antes de aplicar.", "A profile turns on many settings at once. Pick your use and check the list before applying.")) { }

        protected override void Montar()
        {
            string motivo; PerfilDeUso indicado = Perfis.Indicado(out motivo);
            _desfazerTexto = Pecas.Texto("", "Fraco"); _desfazerTexto.VerticalAlignment = VerticalAlignment.Center;
            Button volta = Pecas.BotaoIcone("\uE7A7", Idioma.T("Desfazer", "Undo"), Desfazer); DockPanel dd = new DockPanel(); DockPanel.SetDock(volta, Dock.Right); dd.Children.Add(volta); dd.Children.Add(_desfazerTexto);
            _desfazer = Pecas.Cartao(dd, new Thickness(20, 12, 14, 12)); _desfazer.Margin = new Thickness(0, 0, 0, 20); Por(_desfazer);

            StackPanel l = Pecas.Pilha();
            foreach (PerfilDeUso p in Perfis.Todos)
            {
                PerfilDeUso q = p; TextBlock i = Pecas.Icone(p.Icone, 20); i.Width = 36; StackPanel n = Pecas.Pilha(Pecas.Texto(p.Nome)); n.VerticalAlignment = VerticalAlignment.Center;
                if (p == indicado) { TextBlock t = Pecas.Texto(Idioma.T("Indicado para este PC", "Suggested for this PC"), "Fraco", new Thickness(0, 1, 0, 0)); t.Foreground = Pecas.Cor("Verde"); n.Children.Add(t); }
                DockPanel d = new DockPanel { MinHeight = 36 }; d.Children.Add(i); d.Children.Add(n);
                RadioButton r = new RadioButton { Style = (Style)FindResource("Escolha"), Content = d, GroupName = "perfil" }; System.Windows.Automation.AutomationProperties.SetName(r, p.Nome);
                r.Checked += (s, e) => Escolher(q, q == indicado ? motivo : null); _botoes[p.Id] = r; l.Children.Add(r);
            }
            Grid g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.Children.Add(l); _detalhe.Margin = new Thickness(28, 0, 0, 0); Grid.SetColumn(_detalhe, 1); g.Children.Add(_detalhe); Por(g);

            _resumo = Pecas.Texto(""); _barra = new ProgressBar { Maximum = 1, Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
            _ponto = Pecas.Caixa(Idioma.T("Criar um ponto de restauração antes", "Create a restore point first"), Preferencias.Atual.pontoAntesDoPerfil); _ponto.VerticalAlignment = VerticalAlignment.Center; _ponto.Margin = new Thickness(0, 0, 20, 0);
            _ponto.ToolTip = Idioma.T("Demora cerca de um minuto. Serve para voltar o Windows inteiro se algo der errado.", "Takes about a minute. Lets you roll back all of Windows if something goes wrong.");
            _ponto.Click += (s, e) => { Preferencias.Atual.pontoAntesDoPerfil = _ponto.IsChecked == true; Preferencias.Salvar(); };
            _aplicar = Pecas.BotaoTarefa("", Aplicar, "Principal"); StackPanel dir = Pecas.Lado(_ponto, _aplicar); DockPanel rod = new DockPanel(); DockPanel.SetDock(dir, Dock.Right); rod.Children.Add(dir); StackPanel esq = Pecas.Pilha(_resumo, _barra); esq.VerticalAlignment = VerticalAlignment.Center; esq.Margin = new Thickness(0, 0, 24, 0); rod.Children.Add(esq); Rodape(rod);
            _botoes[indicado.Id].IsChecked = true; MostrarRodape(true); Ultimo();
        }

        protected override void Atualizar() { _ponto.IsChecked = Preferencias.Atual.pontoAntesDoPerfil; Ultimo(); if (!_ocupado) Escolher(_perfil, null); }
        public override void IrPara(string id) { RadioButton r; if (_botoes.TryGetValue(id, out r)) r.IsChecked = true; }

        async void Escolher(PerfilDeUso p, string motivo)
        {
            if (_ocupado) { if (p != _perfil) _botoes[_perfil.Id].IsChecked = true; return; }
            try
            {
                _perfil = p; List<KeyValuePair<Ajuste, bool>> l = await Task.Run(() => p.Ajustes.Select(a => new KeyValuePair<Ajuste, bool>(a, a.Ativo)).ToList()); if (_perfil != p) return;
                _detalhe.Children.Clear(); _itens = new List<Item>();
                _detalhe.Children.Add(Pecas.Texto(p.Nome, "Secao")); _detalhe.Children.Add(Pecas.Texto((motivo == null ? "" : motivo + " ") + p.Sobre, "Fraco", new Thickness(0, 4, 0, 18)));
                List<KeyValuePair<Ajuste, bool>> falta = l.Where(x => !x.Value).ToList(), pronto = l.Where(x => x.Value).ToList();
                if (falta.Count > 0) Grupo(Idioma.T("O que vai mudar", "What will change"), falta);
                if (pronto.Count > 0) Grupo(Idioma.T("Já está assim neste PC", "Already set on this PC"), pronto);
                Contar(); Animar.Entrar(_detalhe, 14, 0);
            }
            catch (Exception ex) { Pecas.Erro(ex); }
        }

        void Grupo(string nome, List<KeyValuePair<Ajuste, bool>> l)
        {
            StackPanel s = Pecas.Pilha(); bool primeira = true;
            foreach (KeyValuePair<Ajuste, bool> x in l)
            {
                Ajuste a = x.Key; Item i = new Item { A = a, Ativo = x.Value }; Explicacao e = Ajuda.De(a.Id);
                StackPanel t = Pecas.Pilha(Pecas.Lado(Pecas.Texto(a.Nome)), Pecas.Texto(a.Sobre, "Fraco", new Thickness(0, 2, 0, 0)));
                if (e != null && !x.Value && e.EviteSe.Length > 0) { TextBlock v = Pecas.Texto(e.EviteSe, "Fraco", new Thickness(0, 4, 0, 0)); if (a.Id == "vbs" || a.Id == "onedrive" || a.RiscoPt != null) v.Foreground = Pecas.Cor("Ambar"); t.Children.Add(v); }
                i.Icone = Pecas.Icone(x.Value ? "\uE73E" : "", 16, "Verde"); i.Icone.Width = 30; i.Icone.VerticalAlignment = VerticalAlignment.Top; i.Icone.Margin = new Thickness(2, 3, 0, 0); i.Icone.Visibility = x.Value ? Visibility.Visible : Visibility.Collapsed;
                DockPanel d = new DockPanel { Background = System.Windows.Media.Brushes.Transparent };
                if (!x.Value)
                {
                    i.Marca = Pecas.Caixa(null, true); i.Marca.Content = null; i.Marca.Margin = new Thickness(0, 1, 2, 0); i.Marca.VerticalAlignment = VerticalAlignment.Top; System.Windows.Automation.AutomationProperties.SetName(i.Marca, a.Nome); i.Marca.Click += (o, ev) => Contar(); d.Children.Add(i.Marca);
                    d.Cursor = System.Windows.Input.Cursors.Hand; d.MouseLeftButtonUp += (o, ev) => { if (i.Marca.IsEnabled && !i.Marca.IsMouseOver) { i.Marca.IsChecked = i.Marca.IsChecked != true; Contar(); } };
                }
                d.Children.Add(i.Icone); d.Children.Add(t); s.Children.Add(new Border { BorderBrush = Pecas.Cor("Borda"), BorderThickness = new Thickness(0, primeira ? 0 : 1, 0, 0), Padding = new Thickness(0, 12, 0, 12), Child = d }); primeira = false; _itens.Add(i);
            }
            _detalhe.Children.Add(Pecas.Secao(nome, Pecas.Cartao(s, new Thickness(18, 4, 18, 4))));
        }

        void Contar()
        {
            int n = _itens.Count(i => i.Marca != null && i.Marca.IsChecked == true && !i.Ativo), tem = _itens.Count(i => i.Ativo), falta = _itens.Count - tem;
            _aplicar.Content = n == 1 ? Idioma.T("Aplicar 1 ajuste", "Apply 1 setting") : Idioma.T("Aplicar " + n + " ajustes", "Apply " + n + " settings"); _aplicar.IsEnabled = n > 0; _aplicar.Visibility = _ponto.Visibility = falta == 0 ? Visibility.Collapsed : Visibility.Visible;
            _resumo.Text = falta == 0 ? Idioma.T("Este perfil já está completo neste PC.", "This profile is already complete on this PC.") : Idioma.T(tem + " de " + _itens.Count + " já estão como o perfil pede.", tem + " of " + _itens.Count + " already match the profile.");
        }

        async Task Aplicar()
        {
            List<Item> l = _itens.Where(i => !i.Ativo && i.Marca.IsChecked == true).ToList(); _ocupado = true; foreach (RadioButton b in _botoes.Values) b.IsEnabled = false; foreach (Item i in _itens) if (i.Marca != null) i.Marca.IsEnabled = false; _ponto.IsEnabled = false;
            try
            {
                if (_ponto.IsChecked == true)
                {
                    _resumo.Text = Idioma.T("Criando o ponto de restauração…", "Creating the restore point…"); _barra.IsIndeterminate = true; _barra.Visibility = Visibility.Visible; bool ok = await PaginaInicio.CriarPontoOk(); _barra.IsIndeterminate = false;
                    if (!ok && !Pecas.Perguntar(Idioma.T("Continuar sem o ponto de restauração?", "Continue without the restore point?"), Idioma.T("O Windows não conseguiu criar. Você ainda pode desfazer cada ajuste pelo Histórico.", "Windows could not create it. You can still undo each setting in History."), Idioma.T("Continuar", "Continue"))) return;
                }
                _barra.Visibility = Visibility.Visible; _barra.BeginAnimation(System.Windows.Controls.Primitives.RangeBase.ValueProperty, null); _barra.Maximum = l.Count; _barra.Value = 0; int feito = 0;
                Dictionary<Ajuste, Item> por = l.ToDictionary(i => i.A);
                List<string> falhas = await Task.Run(() => Perfil.Aplicar(l.Select(i => i.A),
                    a => Dispatcher.Invoke(() => { _resumo.Text = a.Nome; }),
                    (a, certo) => Dispatcher.Invoke(() =>
                    {
                        Item i = por[a]; i.Marca.Visibility = Visibility.Collapsed; i.Icone.Text = certo ? "\uE73E" : "\uE7BA"; i.Icone.Foreground = Pecas.Cor(certo ? "Verde" : "Ambar"); i.Icone.Visibility = Visibility.Visible; Animar.Confirmar(i.Icone); Animar.Barra(_barra, ++feito);
                    })));
                await Task.Delay(700); int n = l.Count - falhas.Count;
                Avisos.Mostrar(falhas.Count == 0 ? Idioma.T(n + (n == 1 ? " ajuste aplicado." : " ajustes aplicados."), n + (n == 1 ? " setting applied." : " settings applied.")) + Idioma.T(" Para desfazer, use o Histórico.", " To undo, use History.") : Idioma.T("Não aplicou: ", "Not applied: ") + string.Join(", ", falhas), falhas.Count > 0);
                if (l.Any(i => i.A.Reinicia || i.A.Explorador)) Avisos.Reinicio();
            }
            finally { _ocupado = false; _barra.IsIndeterminate = false; _barra.Visibility = Visibility.Collapsed; _ponto.IsEnabled = true; foreach (RadioButton b in _botoes.Values) b.IsEnabled = true; Ultimo(); Escolher(_perfil, null); }
        }

        async Task Desfazer()
        {
            if (!Pecas.Perguntar(Idioma.T("Desfazer o último perfil?", "Undo the last profile?"), Idioma.T("Só os ajustes que o perfil ligou voltam ao padrão.", "Only the settings the profile turned on go back to default."), Idioma.T("Desfazer", "Undo"))) return;
            await Task.Run(() => Perfil.Desfazer(n => Avisos.Mostrar(Idioma.T("Desfazendo: ", "Undoing: ") + n)));
            Avisos.Mostrar(Idioma.T("Perfil desfeito.", "Profile undone.")); Avisos.Reinicio(); Atualizar();
        }

        void Ultimo()
        {
            int n = Preferencias.Atual.ultimoPerfil.Count; _desfazer.Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible; if (n == 0) return;
            DateTime q; string quando = DateTime.TryParse(Preferencias.Atual.ultimoPerfilData, CultureInfo.InvariantCulture, DateTimeStyles.None, out q) ? q.ToString("g", Idioma.Cultura) : "";
            _desfazerTexto.Text = Idioma.T("Último perfil aplicado em " + quando + ", com " + n + (n == 1 ? " ajuste." : " ajustes."), "Last profile applied on " + quando + ", with " + n + (n == 1 ? " setting." : " settings."));
        }
    }
}
