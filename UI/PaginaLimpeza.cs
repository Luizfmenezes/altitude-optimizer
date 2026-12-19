// Altitude Optimizer. Limpeza do disco: mede sozinha, mostra o tamanho de cada item e limpa em um clique.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Altitude {
    public sealed class PaginaLimpeza : Pagina {
        readonly Dictionary<Categoria, CheckBox> _caixas = new Dictionary<Categoria, CheckBox>(); readonly Dictionary<Categoria, TextBlock> _tamanhos = new Dictionary<Categoria, TextBlock>(); readonly Dictionary<Categoria, long> _medidas = new Dictionary<Categoria, long>();
        TextBlock _total, _sobre; Button _limpar; ProgressBar _espera; double _antes;

        public PaginaLimpeza() : base(Idioma.T("Limpeza", "Cleaner"), Idioma.T("Nada aqui toca nos seus documentos, fotos ou programas.", "Nothing here touches your documents, photos or programs.")) { }

        protected override void Montar()
        {
            _total = Pecas.Texto("", "Titulo"); _total.FontSize = 30; _sobre = Pecas.Texto("", "Fraco", new Thickness(0, 2, 0, 0)); _espera = new ProgressBar { IsIndeterminate = true, Margin = new Thickness(0, 14, 0, 0) };
            _limpar = Pecas.BotaoIcone("\uEA99", Idioma.T("Limpar agora", "Clean now"), Limpar, "Principal"); _limpar.VerticalAlignment = VerticalAlignment.Center; _limpar.Padding = new Thickness(24, 13, 24, 13);
            DockPanel d = new DockPanel(); DockPanel.SetDock(_limpar, Dock.Right); d.Children.Add(_limpar); d.Children.Add(Pecas.Pilha(_total, _sobre));
            Border topo = Pecas.Cartao(Pecas.Pilha(d, _espera), new Thickness(24, 20, 24, 20)); topo.Margin = new Thickness(0, 0, 0, 24); Por(topo);

            StackPanel s = Pecas.Pilha();
            foreach (Categoria c in Limpeza.Todas)
            {
                CheckBox x = Pecas.Caixa(null, c.Id != "lixeira" && c.Id != "shaders"); x.Content = null; x.Margin = new Thickness(0, 0, 4, 0); x.VerticalAlignment = VerticalAlignment.Center; System.Windows.Automation.AutomationProperties.SetName(x, c.Nome); x.Checked += (o, e) => Somar(); x.Unchecked += (o, e) => Somar(); _caixas[c] = x;
                TextBlock t = Pecas.Texto("…"); t.FontWeight = FontWeights.Medium; _tamanhos[c] = t; Border l = Pecas.Linha(c.Nome, c.Sobre, t, s.Children.Count == 0); DockPanel q = (DockPanel)l.Child; q.Children.Insert(1, x); q.Background = System.Windows.Media.Brushes.Transparent; q.Cursor = System.Windows.Input.Cursors.Hand; q.MouseLeftButtonUp += (o, e) => { if (!x.IsMouseOver) x.IsChecked = x.IsChecked != true; }; s.Children.Add(l);
            }
            Por(Pecas.Secao(Idioma.T("O que limpar", "What to clean"), Pecas.Cartao(s, new Thickness(20, 4, 20, 4))));

            Por(Pecas.Cartao(Pecas.Pilha(
                Pecas.LinhaChave(Idioma.T("Limpar sozinho toda semana", "Clean by itself every week"), Idioma.T("Ao ligar o PC, sem abrir janela. A Lixeira fica de fora.", "When the PC starts, with no window. The Recycle Bin is left out."), () => Limpeza.Semanal, () => Limpeza.DefinirSemanal(true), () => Limpeza.DefinirSemanal(false), null, null, true, new[] { "limpeza semanal", "weekly cleanup" })), new Thickness(20, 4, 20, 4)), new Border { Height = 24 });
            Navegadores(); Medir();
        }

        protected override void Atualizar() { base.Atualizar(); Medir(); }

        async void Medir()
        {
            try
            {
                _limpar.IsEnabled = false; _espera.Visibility = Visibility.Visible; _sobre.Text = Idioma.T("Medindo…", "Measuring…"); if (_medidas.Count == 0) _total.Text = "…";
                foreach (Categoria x in Limpeza.Todas) { Categoria c = x; long n = await Task.Run(() => { try { return c.Medir(); } catch { return 0L; } }); _medidas[c] = n; _tamanhos[c].Text = Limpeza.Tamanho(n); }
                _espera.Visibility = Visibility.Collapsed; Somar();
            }
            catch (Exception ex) { Pecas.Erro(ex); }
        }

        void Somar()
        {
            if (_medidas.Count < Limpeza.Todas.Length) return; long t = _caixas.Where(x => x.Value.IsChecked == true).Sum(x => _medidas[x.Key]); Animar.Numero(_total, _antes, t, v => Limpeza.Tamanho((long)v)); _antes = t; _limpar.IsEnabled = t > 0;
            DriveInfo d = Diagnostico.DiscoDoWindows; _sobre.Text = t == 0 ? Idioma.T("Nada para limpar no que você marcou.", "Nothing to clean in what you selected.") : Idioma.T("podem sair. Hoje há ", "can go. There is ") + Limpeza.Tamanho(d.AvailableFreeSpace) + Idioma.T(" livres no disco do Windows.", " free on the Windows drive.");
        }

        async Task Limpar()
        {
            List<Categoria> l = _caixas.Where(x => x.Value.IsChecked == true).Select(x => x.Key).ToList();
            if (l.Any(c => c.Id == "lixeira") && !Pecas.Perguntar(Idioma.T("Esvaziar também a Lixeira?", "Empty the Recycle Bin too?"), Idioma.T("O que está nela será apagado de vez.", "What is in it will be deleted for good."), Idioma.T("Limpar tudo", "Clean it all"))) return;
            _espera.Visibility = Visibility.Visible; _sobre.Text = Idioma.T("Limpando…", "Cleaning…"); long t = await Task.Run(() => Limpeza.Apagar(l)); Animar.Confirmar(_total);
            Avisos.Mostrar(t == 0 ? Idioma.T("Os arquivos que restam estão em uso. Feche os programas ou reinicie o PC.", "The remaining files are in use. Close programs or restart the PC.") : Limpeza.Tamanho(t) + Idioma.T(" liberados. Arquivos em uso foram mantidos.", " freed. Files in use were kept.")); Medir();
        }

        // ---------------------------------------------------------------- Navegadores

        void Navegadores()
        {
            Dictionary<DadoDoNavegador, string> nomes = new Dictionary<DadoDoNavegador, string> { { DadoDoNavegador.Cache, "Cache" }, { DadoDoNavegador.Cookies, "Cookies" }, { DadoDoNavegador.Historico, Idioma.T("Histórico", "History") }, { DadoDoNavegador.Abas, Idioma.T("Abas abertas", "Open tabs") }, { DadoDoNavegador.Senhas, Idioma.T("Senhas salvas", "Saved passwords") } };
            List<Navegador> tem = Navegador.Todos.Where(n => n.Existe).ToList(); if (tem.Count == 0) return; StackPanel nav = Pecas.Pilha(); Dictionary<CheckBox, KeyValuePair<Navegador, DadoDoNavegador>> caixas = new Dictionary<CheckBox, KeyValuePair<Navegador, DadoDoNavegador>>(); Button b = null;
            foreach (Navegador n in tem)
            {
                WrapPanel w = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
                foreach (DadoDoNavegador d in n.Tem) { CheckBox c = Pecas.Caixa(nomes[d]); c.Width = 145; System.Windows.Automation.AutomationProperties.SetName(c, n.Nome + ": " + nomes[d]); c.Click += (s, e) => b.IsEnabled = caixas.Keys.Any(x => x.IsChecked == true); caixas[c] = new KeyValuePair<Navegador, DadoDoNavegador>(n, d); w.Children.Add(c); }
                nav.Children.Add(new Border { BorderBrush = Pecas.Cor("Borda"), BorderThickness = new Thickness(0, nav.Children.Count == 0 ? 0 : 1, 0, 0), Padding = new Thickness(0, 12, 0, 8), Child = Pecas.Pilha(Pecas.Texto(n.Nome), w) });
            }
            b = Pecas.BotaoTarefa(Idioma.T("Limpar navegadores", "Clean browsers"), async () =>
            {
                List<IGrouping<Navegador, DadoDoNavegador>> l = caixas.Where(x => x.Key.IsChecked == true).Select(x => x.Value).GroupBy(x => x.Key, x => x.Value).ToList(); Func<DadoDoNavegador, bool> marcou = d => l.Any(g => g.Contains(d)); string abertos = string.Join(", ", l.Where(g => g.Key.Aberto).Select(g => g.Key.Nome));
                string aviso = (abertos.Length > 0 ? Idioma.T("Feche antes: " + abertos + ". O que estiver em uso não sai.", "Close first: " + abertos + ". What is in use will not go.") : Idioma.T("Os itens marcados são apagados de vez.", "The selected items are deleted for good."))
                    + (marcou(DadoDoNavegador.Cookies) ? Idioma.T(" Sem os cookies, você terá de entrar de novo nos sites.", " Without cookies, you will have to sign in to sites again.") : "") + (marcou(DadoDoNavegador.Senhas) ? Idioma.T(" As senhas salvas serão perdidas e não há como recuperar.", " Saved passwords will be lost and cannot be recovered.") : "");
                if (!Pecas.Perguntar(Idioma.T("Limpar os navegadores?", "Clean the browsers?"), aviso, Idioma.T("Limpar", "Clean"))) return;
                string t = Limpeza.Tamanho(await Task.Run(() => l.Sum(g => g.Key.Limpar(g)))); Historico.Acao("Navegadores limpos: " + t, "Browsers cleaned: " + t); foreach (CheckBox c in caixas.Keys) c.IsChecked = false; b.IsEnabled = false; Avisos.Mostrar(t + Idioma.T(" liberados nos navegadores.", " freed from browsers."));
            }); b.IsEnabled = false; b.Margin = new Thickness(0, 8, 0, 12);
            StackPanel dentro = Pecas.Pilha(Pecas.Texto(Idioma.T("O cache pode sair sem problema. Os outros itens apagam coisas suas.", "Cache can go with no problem. The other items delete things of yours."), "Fraco", new Thickness(0, 0, 0, 10)), Pecas.Cartao(Pecas.Pilha(nav, b), new Thickness(20, 4, 20, 4))); dentro.Visibility = Visibility.Collapsed; dentro.Margin = new Thickness(0, 12, 0, 0);
            Button abrir = null; string mostrar = Idioma.T("Mostrar navegadores", "Show browsers"); abrir = Pecas.Botao("", () => { bool a = dentro.Visibility != Visibility.Visible; Animar.Abrir(dentro, a); Pecas.Rotular(abrir, a ? "\uE70E" : "\uE70D", a ? Idioma.T("Esconder navegadores", "Hide browsers") : mostrar); }); Pecas.Rotular(abrir, "\uE70D", mostrar);
            Por(Pecas.Fila(abrir, Pecas.Botao(Idioma.T("Limpeza de Disco do Windows", "Windows Disk Cleanup"), () => Sistema.Abrir("cleanmgr.exe"))), dentro);
        }
    }
}
