// Altitude Optimizer. Instalar, atualizar e remover programas, e o que abre com o Windows.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Altitude {
    public sealed class PaginaAplicativos : Pagina {
        sealed class Cartao1 { public Programa P; public CheckBox C; public TextBlock Estado; public Border Barra; public bool Instalado; }

        Abas _abas; readonly List<Cartao1> _cartoes = new List<Cartao1>(); StackPanel _grupos, _kits; TextBox _busca; string _filtro = ""; readonly WrapPanel _filtros = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        TextBlock _escolhidos; StackPanel _icones; ProgressBar _barra; Button _instalar, _limpar; bool _instalando, _parar; int _aba;

        public PaginaAplicativos() : base(Idioma.T("Aplicativos", "Apps"), null) { }

        protected override void Montar()
        {
            _escolhidos = Pecas.Texto(""); _escolhidos.VerticalAlignment = VerticalAlignment.Center; _icones = Pecas.Lado(); _icones.Margin = new Thickness(0, 0, 14, 0); _barra = new ProgressBar { Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
            _limpar = Pecas.Botao(Idioma.T("Limpar escolha", "Clear selection"), () => { if (_instalando) { _parar = true; _limpar.IsEnabled = false; _limpar.Content = Idioma.T("Parando…", "Stopping…"); } else { foreach (Cartao1 c in _cartoes) c.C.IsChecked = false; } }, "Discreto"); _limpar.Margin = new Thickness(0, 0, 8, 0);
            _instalar = Pecas.BotaoIcone("\uE896", Idioma.T("Instalar", "Install"), InstalarEscolhidos, "Principal"); StackPanel dir = Pecas.Lado(_limpar, _instalar); dir.VerticalAlignment = VerticalAlignment.Center;
            DockPanel r = new DockPanel(); DockPanel.SetDock(dir, Dock.Right); r.Children.Add(dir); r.Children.Add(_icones); StackPanel meio = Pecas.Pilha(_escolhidos, _barra); meio.VerticalAlignment = VerticalAlignment.Center; meio.Margin = new Thickness(0, 0, 24, 0); r.Children.Add(meio); Rodape(r);

            _abas = new Abas { AoTrocar = n => { _aba = n; Escolha(); } };
            _abas.Com(Idioma.T("Instalar", "Install"), Instalar).Com(Idioma.T("Atualizar", "Update"), Novas).Com(Idioma.T("Abrem com o Windows", "Open with Windows"), () => new Inicializacao()).Com(Idioma.T("Remover", "Remove"), Remover); Por(_abas);
        }

        protected override void Atualizar() { }

        public override void IrPara(string aba)
        {
            if (aba.StartsWith("buscar:")) { _abas.Abrir(0); _busca.Text = aba.Substring(7); return; }
            int i = Array.IndexOf(new[] { "instalar", "atualizar", "inicio", "remover" }, aba); if (i >= 0) _abas.Abrir(i);
        }

        // ==================================================================== Instalar

        public static ImageSource Icone(string id)
        {
            using (Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("icone." + id + ".png"))
            {
                if (s == null) return null;
                BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = s; b.EndInit(); b.Freeze(); return b;
            }
        }

        static Image Figura(ImageSource f, double lado, Thickness margem)
        {
            Image i = new Image { Source = f, Width = lado, Height = lado, Margin = margem, VerticalAlignment = VerticalAlignment.Center }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i;
        }

        Cartao1 Criar(Programa p)
        {
            TextBlock nome = Pecas.Texto(p.Nome); nome.FontWeight = FontWeights.Medium; nome.TextWrapping = TextWrapping.NoWrap; nome.TextTrimming = TextTrimming.CharacterEllipsis;
            TextBlock sobre = Pecas.Texto(p.Sobre, "Fraco", new Thickness(0, 2, 0, 0)); sobre.FontSize = 12.5; sobre.MaxHeight = 34; sobre.TextTrimming = TextTrimming.CharacterEllipsis;
            StackPanel t = Pecas.Pilha(nome, sobre); t.VerticalAlignment = VerticalAlignment.Center; DockPanel d = new DockPanel(); d.Children.Add(Figura(Icone(p.Id), 36, new Thickness(0, 0, 14, 0))); d.Children.Add(t);
            Cartao1 c = new Cartao1 { P = p, Estado = sobre, C = new CheckBox { Style = (Style)FindResource("CartaoPrograma"), Content = d, ToolTip = p.Sobre } };
            System.Windows.Automation.AutomationProperties.SetName(c.C, p.Nome + ". " + p.Sobre); c.C.Checked += (s, e) => Escolha(); c.C.Unchecked += (s, e) => Escolha(); return c;
        }

        static void Situacao(Cartao1 c, string texto, string cor) { c.Estado.Text = texto; c.Estado.Foreground = Pecas.Cor(cor); }

        UIElement Instalar()
        {
            foreach (Programa p in Catalogo2.Todos) _cartoes.Add(Criar(p));

            // Kits: um clique escolhe um conjunto. Nada é instalado antes de conferir.
            UniformGrid kits = Pecas.Grade(176);
            foreach (Kit k in Catalogo2.Kits)
            {
                Kit q = k; StackPanel figuras = Pecas.Lado(); foreach (Programa p in k.Programas.Take(4)) figuras.Children.Add(Figura(Icone(p.Id), 24, new Thickness(0, 0, 7, 0)));
                Button b = new Button { Style = (Style)FindResource("Superficie"), Padding = new Thickness(14, 13, 14, 12), Margin = new Thickness(0, 0, 10, 10), Content = Pecas.Pilha(figuras, Pecas.Texto(k.Nome, "Texto", new Thickness(0, 10, 0, 0)), Pecas.Texto(k.Programas.Count + Idioma.T(" programas", " programs"), "Fraco")), ToolTip = string.Join(", ", k.Programas.Select(p => p.Nome)) };
                System.Windows.Automation.AutomationProperties.SetName(b, k.Nome + ": " + b.ToolTip);
                b.Click += (s, e) =>
                {
                    if (_instalando) return; List<Cartao1> l = _cartoes.Where(c => q.Ids.Contains(c.P.Id)).ToList(), novos = l.Where(c => !c.Instalado).ToList(); foreach (Cartao1 c in _cartoes) c.C.IsChecked = novos.Contains(c);
                    Avisos.Mostrar(novos.Count == 0 ? Idioma.T("Você já tem tudo deste kit.", "You already have everything in this kit.") : Idioma.T("Escolhi ", "Selected ") + string.Join(", ", novos.Select(c => c.P.Nome)) + Idioma.T(". Confira e clique em Instalar.", ". Check and click Install."));
                }; kits.Children.Add(b);
            }

            _busca = Pecas.Campo(Idioma.T("Buscar entre ", "Search ") + _cartoes.Count + Idioma.T(" programas", " programs")); _busca.Margin = new Thickness(0, 0, 0, 20); _busca.TextChanged += (s, e) => Filtrar();
            string grupo = Guid.NewGuid().ToString(); Action<string, string> f = (nome, valor) => { RadioButton r = new RadioButton { Style = (Style)FindResource("Filtro"), Content = nome, GroupName = grupo, IsChecked = valor == "" }; r.Checked += (s, e) => { _filtro = valor; Filtrar(); }; _filtros.Children.Add(r); };
            f(Idioma.T("Todos", "All"), ""); foreach (string g in Catalogo2.Todos.Select(p => p.Grupo).Distinct()) f(g, g);
            _grupos = Pecas.Pilha(); Filtrar(); Marcar();
            _kits = Pecas.Secao(Idioma.T("Kits prontos", "Ready kits"), kits); return Pecas.Pilha(_busca, _kits, _filtros, _grupos);
        }

        void Filtrar()
        {
            foreach (UIElement u in _grupos.Children) { Panel w = u as Panel; if (w != null) foreach (Panel g in w.Children.OfType<UniformGrid>()) g.Children.Clear(); }
            _grupos.Children.Clear(); string t = _busca.Text.Trim(); if (_kits != null) _kits.Visibility = t.Length > 0 || _filtro != "" ? Visibility.Collapsed : Visibility.Visible; Func<string, bool> bate = PaginaBusca.Filtro(t);
            List<Cartao1> l = _cartoes.Where(c => (_filtro == "" || c.P.Grupo == _filtro) && (t.Length == 0 || bate(c.P.Nome + " " + c.P.Sobre + " " + c.P.Grupo))).ToList();
            foreach (IGrouping<string, Cartao1> g in l.GroupBy(c => c.P.Grupo)) { UniformGrid w = Pecas.Grade(262); foreach (Cartao1 c in g) w.Children.Add(c.C); StackPanel s = Pecas.Secao(g.Key, w); s.Margin = new Thickness(0, 0, 0, 14); _grupos.Children.Add(s); }
            if (l.Count == 0) _grupos.Children.Add(Pecas.Pilha(Pecas.Texto(Idioma.T("Não tenho \"" + t + "\" na lista. Você pode procurar na Microsoft Store.", "\"" + t + "\" is not on the list. You can look in the Microsoft Store."), "Fraco", new Thickness(0, 6, 0, 12)), Pecas.Botao(Idioma.T("Procurar na Store", "Search the Store"), () => Sistema.Abrir("ms-windows-store://search/?query=" + Uri.EscapeDataString(t)))));
        }

        /// <summary>Descobre em segundo plano o que já está no PC.</summary>
        async void Marcar()
        {
            try { HashSet<string> h = await Task.Run(() => { HashSet<string> x = Winget.Instalados(); List<string> n = Winget.NomesNoWindows(); foreach (Programa p in Catalogo2.Todos) if (Winget.TemPeloNome(p.Nome, n)) x.Add(p.Id); return x; }); foreach (Cartao1 c in _cartoes) if (h.Contains(c.P.Id)) JaTem(c); Escolha(); } catch (Exception ex) { Log.Erro("Aplicativos.Marcar", ex.Message, ex.StackTrace); }
        }

        static void JaTem(Cartao1 c) { c.Instalado = true; c.C.IsChecked = false; c.C.IsEnabled = false; Situacao(c, Idioma.T("Instalado", "Installed"), "Verde"); }

        void Escolha()
        {
            if (_escolhidos == null) return; List<Cartao1> l = _cartoes.Where(c => c.C.IsChecked == true).ToList();
            if (!_instalando)
            {
                _icones.Children.Clear(); foreach (Cartao1 c in l.Take(7)) _icones.Children.Add(Figura(Icone(c.P.Id), 26, new Thickness(0, 0, 6, 0)));
                if (l.Count > 0) _escolhidos.Text = l.Count == 1 ? l[0].P.Nome : Idioma.T(l.Count + " programas escolhidos", l.Count + " programs selected");
            }
            MostrarRodape(_aba == 0 && (l.Count > 0 || _instalando));
        }

        async Task InstalarEscolhidos()
        {
            List<Cartao1> l = _cartoes.Where(c => c.C.IsChecked == true).ToList(); if (l.Count == 0) return;
            if (Winget.Caminho == null) { Avisos.Mostrar(Idioma.T("Falta o \"Instalador de Aplicativo\". Atualize-o na Microsoft Store e tente de novo.", "\"App Installer\" is missing. Update it in the Microsoft Store and try again."), true); return; }
            if (!Pecas.Perguntar(Idioma.T("Instalar " + l.Count + (l.Count == 1 ? " programa?" : " programas?"), "Install " + l.Count + (l.Count == 1 ? " program?" : " programs?")), string.Join(", ", l.Select(c => c.P.Nome)) + Idioma.T(".\n\nCada um é baixado da fonte oficial. Ao continuar, você aceita os contratos de uso deles.", ".\n\nEach one is downloaded from its official source. By continuing, you accept their license terms."), Idioma.T("Aceitar e instalar", "Accept and install"))) return;
            _instalando = true; _parar = false; _limpar.Content = Idioma.T("Parar depois deste", "Stop after this one"); _barra.BeginAnimation(RangeBase.ValueProperty, null); _barra.Maximum = l.Count; _barra.Value = 0; _barra.Visibility = Visibility.Visible;
            foreach (Cartao1 c in _cartoes) c.C.IsHitTestVisible = false; foreach (Cartao1 c in l) Situacao(c, Idioma.T("Na fila", "Queued"), "CinzaMedio");
            List<string> certos = new List<string>(), ruins = new List<string>(); int n = 0;
            try
            {
                foreach (Cartao1 c in l)
                {
                    if (_parar) { Situacao(c, c.P.Sobre, "CinzaMedio"); continue; }
                    _escolhidos.Text = Idioma.T("Instalando ", "Installing ") + c.P.Nome + " (" + ++n + Idioma.T(" de ", " of ") + l.Count + ")"; Situacao(c, Idioma.T("Baixando e instalando…", "Downloading and installing…"), "Gelo"); _barra.IsIndeterminate = l.Count == 1;
                    int r = await Task.Run(() => Winget.Instalar(c.P.Id)); _barra.IsIndeterminate = false;
                    if (r == 0) { JaTem(c); certos.Add(c.P.Nome); } else { Situacao(c, Idioma.T("Não instalou. Tente de novo.", "Not installed. Try again."), "Ambar"); ruins.Add(c.P.Nome); Log.Erro("Winget." + c.P.Id, "0x" + r.ToString("X8"), ""); }
                    Animar.Barra(_barra, n);
                }
            }
            finally { _instalando = false; foreach (Cartao1 c in _cartoes) c.C.IsHitTestVisible = true; _barra.Visibility = Visibility.Collapsed; _limpar.IsEnabled = true; _limpar.Content = Idioma.T("Limpar escolha", "Clear selection"); Escolha(); }
            if (certos.Count > 0) Historico.Acao("Instalado: " + string.Join(", ", certos), "Installed: " + string.Join(", ", certos));
            Avisos.Mostrar(ruins.Count > 0 ? Idioma.T("Não instalou: ", "Not installed: ") + string.Join(", ", ruins) : Idioma.T("Pronto. Os programas já estão no menu Iniciar.", "Done. The programs are in the Start menu."), ruins.Count > 0);
        }

        // ==================================================================== Atualizar

        UIElement Novas()
        {
            StackPanel lista = Pecas.Pilha(); TextBlock resumo = Pecas.Texto("", "Secao"); resumo.VerticalAlignment = VerticalAlignment.Center; ProgressBar espera = new ProgressBar { IsIndeterminate = true, Margin = new Thickness(0, 14, 0, 0) }; List<Novidade> l = new List<Novidade>(); Button todas = null, ver = null; Dictionary<string, Button> botoes = new Dictionary<string, Button>(); Dictionary<string, TextBlock> estados = new Dictionary<string, TextBlock>();
            Func<Task> procurar = null; Func<Novidade, Task<bool>> um = async x =>
            {
                botoes[x.Id].IsEnabled = false; estados[x.Id].Text = Idioma.T("Atualizando…", "Updating…"); int r = await Task.Run(() => Winget.Atualizar(x.Id));
                if (r == 0) { estados[x.Id].Text = x.Para; estados[x.Id].Foreground = Pecas.Cor("Verde"); botoes[x.Id].Visibility = Visibility.Collapsed; Historico.Acao("Atualizado: " + x.Nome, "Updated: " + x.Nome); return true; }
                estados[x.Id].Text = Idioma.T("Não atualizou. Feche o programa e tente de novo.", "Not updated. Close the program and try again."); estados[x.Id].Foreground = Pecas.Cor("Ambar"); botoes[x.Id].IsEnabled = true; Log.Erro("Winget.Atualizar." + x.Id, "0x" + r.ToString("X8"), ""); return false;
            };
            procurar = async () =>
            {
                lista.Children.Clear(); botoes.Clear(); estados.Clear(); todas.Visibility = Visibility.Collapsed; resumo.Text = Idioma.T("Procurando versões novas…", "Looking for new versions…"); espera.Visibility = Visibility.Visible;
                try { if (Winget.Caminho == null) throw new InvalidOperationException(Idioma.T("Falta o \"Instalador de Aplicativo\" da Microsoft Store.", "\"App Installer\" from the Microsoft Store is missing.")); l = await Task.Run(() => Winget.Novas()); } finally { espera.Visibility = Visibility.Collapsed; resumo.Text = Idioma.T("Versões novas", "New versions"); }
                resumo.Text = l.Count == 0 ? Idioma.T("Seus programas estão em dia", "Your programs are up to date") : l.Count == 1 ? Idioma.T("1 programa tem versão nova", "1 program has a new version") : l.Count + Idioma.T(" programas têm versão nova", " programs have a new version"); todas.Visibility = l.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
                StackPanel s = Pecas.Pilha();
                foreach (Novidade y in l)
                {
                    Novidade x = y; Button b = Pecas.BotaoTarefa(Idioma.T("Atualizar", "Update"), () => um(x)); Border linha = Pecas.Linha(x.Nome, x.De + "  →  " + x.Para, b, s.Children.Count == 0); DockPanel d = (DockPanel)linha.Child; botoes[x.Id] = b; estados[x.Id] = (TextBlock)d.Children.OfType<StackPanel>().First().Children[1];
                    ImageSource f = Icone(x.Id); d.Children.Insert(1, f != null ? (UIElement)Figura(f, 28, new Thickness(0, 0, 14, 0)) : new Border { Width = 28, Margin = new Thickness(0, 0, 14, 0), Child = Pecas.Icone("\uE71D", 20, "CinzaMedio") }); s.Children.Add(linha);
                }
                if (l.Count > 0) { lista.Children.Add(Pecas.Cartao(s, new Thickness(20, 4, 20, 4))); Animar.Lista(s); }
            };
            todas = Pecas.BotaoIcone("\uE896", Idioma.T("Atualizar todos", "Update all"), async () =>
            {
                ver.IsEnabled = false; int ruins = 0; foreach (Novidade x in l.Where(i => botoes[i.Id].IsVisible).ToList()) if (!await um(x)) ruins++;
                ver.IsEnabled = true; todas.Visibility = Visibility.Collapsed; Avisos.Mostrar(ruins == 0 ? Idioma.T("Programas atualizados.", "Programs updated.") : ruins + Idioma.T(" não atualizaram. Feche-os e tente de novo.", " did not update. Close them and try again."), ruins > 0);
            }, "Principal"); ver = Pecas.BotaoIcone("\uE72C", Idioma.T("Procurar de novo", "Check again"), () => procurar()); ver.Margin = new Thickness(0, 0, 10, 0);
            DockPanel topo = new DockPanel { Margin = new Thickness(0, 0, 0, 14) }; StackPanel bs = Pecas.Lado(ver, todas); DockPanel.SetDock(bs, Dock.Right); topo.Children.Add(bs); topo.Children.Add(Pecas.Pilha(resumo, Pecas.Texto(Idioma.T("Programas atualizados travam menos e são mais seguros.", "Updated programs crash less and are safer."), "Fraco", new Thickness(0, 4, 0, 0))));
            ComErro(procurar); return Pecas.Pilha(topo, espera, lista);
        }

        static async void ComErro(Func<Task> f) { try { await f(); } catch (Exception ex) { Pecas.Erro(ex); } }

        // ==================================================================== Remover

        UIElement Remover()
        {
            StackPanel lista = Pecas.Pilha(); CheckBox todos = Pecas.Caixa(Idioma.T("Mostrar também os que não podem ser removidos", "Also show the ones that cannot be removed")); Dictionary<CheckBox, AppDaStore> m = new Dictionary<CheckBox, AppDaStore>();
            TextBox busca = Pecas.Campo(Idioma.T("Buscar um app", "Search for an app")); Dictionary<FrameworkElement, string> linhas = new Dictionary<FrameworkElement, string>(); Button b = null; Action contar = () => { int n = m.Count(x => x.Key.IsChecked == true); Pecas.Rotular(b, "\uE74D", n == 0 ? Idioma.T("Remover", "Remove") : Idioma.T("Remover ", "Remove ") + n); b.IsEnabled = n > 0; };
            busca.TextChanged += (s, e) => { Func<string, bool> bate = PaginaBusca.Filtro(busca.Text); foreach (KeyValuePair<FrameworkElement, string> x in linhas) x.Key.Visibility = bate(x.Value) ? Visibility.Visible : Visibility.Collapsed; };
            Func<Task> carregar = async () =>
            {
                lista.Children.Clear(); m.Clear(); linhas.Clear(); lista.Children.Add(Pecas.Texto(Idioma.T("Carregando…", "Loading…"), "Fraco", new Thickness(0, 12, 0, 12)));
                bool t = todos.IsChecked == true; List<AppDaStore> l = await Task.Run(() => AppsDaStore.Listar()); lista.Children.Clear();
                foreach (AppDaStore a in l.Where(x => t || x.Removivel).OrderBy(x => x.Titulo))
                {
                    CheckBox c = Pecas.Caixa(null); c.Content = null; c.VerticalAlignment = VerticalAlignment.Center; c.IsEnabled = a.Removivel; System.Windows.Automation.AutomationProperties.SetName(c, a.Titulo); m[c] = a; c.Checked += (s, e) => contar(); c.Unchecked += (s, e) => contar();
                    DockPanel d = new DockPanel { Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand }; d.Children.Add(c); d.Children.Add(Figura(Converter(a.Figura), 28, new Thickness(0, 0, 14, 0))); TextBlock nome = Pecas.Texto(a.Titulo); nome.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(nome); d.ToolTip = a.Id;
                    d.MouseLeftButtonUp += (s, e) => { if (c.IsEnabled && !c.IsMouseOver) c.IsChecked = c.IsChecked != true; }; Border linha = new Border { Child = d, Padding = new Thickness(0, 9, 0, 9), BorderBrush = Pecas.Cor("Borda"), BorderThickness = new Thickness(0, lista.Children.Count == 0 ? 0 : 1, 0, 0) }; linhas[linha] = a.Titulo + " " + a.Id; lista.Children.Add(linha);
                }
                contar();
            };
            todos.Click += (s, e) => ComErro(carregar);
            b = Pecas.BotaoTarefa("", async () =>
            {
                List<AppDaStore> e = m.Where(x => x.Key.IsChecked == true).Select(x => x.Value).ToList(); if (e.Count == 0) return;
                if (!Pecas.Perguntar(Idioma.T("Remover " + e.Count + (e.Count == 1 ? " app?" : " apps?"), "Remove " + e.Count + (e.Count == 1 ? " app?" : " apps?")), string.Join(", ", e.Select(a => a.Titulo)) + Idioma.T(".\n\nVocê pode instalar de novo pela Store.", ".\n\nYou can reinstall from the Store."), Idioma.T("Remover", "Remove"))) return;
                List<string> f = await Task.Run(() => e.Where(a => !AppsDaStore.Remover(a)).Select(a => a.Titulo).ToList()); List<string> ok = e.Select(a => a.Titulo).Except(f).ToList(); if (ok.Count > 0) Historico.Acao("Removido: " + string.Join(", ", ok), "Removed: " + string.Join(", ", ok));
                Avisos.Mostrar(f.Count == 0 ? Idioma.T("Apps removidos.", "Apps removed.") : Idioma.T("Não removeu: ", "Not removed: ") + string.Join(", ", f), f.Count > 0); await carregar(); contar();
            }, "Principal");
            Button r = Pecas.BotaoTarefa(Idioma.T("Trazer de volta os do Windows", "Bring back Windows apps"), async () =>
            {
                if (!Pecas.Perguntar(Idioma.T("Trazer de volta os apps do Windows?", "Bring back the Windows apps?"), Idioma.T("Registra de novo os apps que ainda estão no disco. Pode levar alguns minutos.", "Registers again the apps still on disk. This can take a few minutes."), Idioma.T("Trazer de volta", "Bring back"))) return;
                bool ok = await Task.Run(() => AppsDaStore.Restaurar()); Avisos.Mostrar(ok ? Idioma.T("Apps restaurados.", "Apps restored.") : Idioma.T("Alguns apps não foram restaurados.", "Some apps were not restored."), !ok); await carregar();
            });
            contar(); ComErro(carregar); todos.Margin = new Thickness(0, 10, 0, 14); busca.Margin = new Thickness(0, 4, 0, 0);
            return Pecas.Pilha(
                Pecas.Destino("\uE770", Idioma.T("Remover programas comuns", "Remove regular programs"), Idioma.T("Chrome, Steam, Office e outros saem pela tela do Windows.", "Chrome, Steam, Office and others are removed from the Windows screen."), () => Sistema.Abrir("ms-settings:appsfeatures")),
                new Border { Height = 12 }, Pecas.Texto(Idioma.T("Apps que vieram com o Windows ou da Store", "Apps that came with Windows or the Store"), "Secao", new Thickness(0, 0, 0, 12)), Pecas.Fila(b, r), busca, todos, Pecas.Cartao(lista, new Thickness(20, 4, 20, 4)));
        }

        static ImageSource Converter(byte[] f)
        {
            if (f == null) return null;
            try { BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = new MemoryStream(f); b.EndInit(); b.Freeze(); return b; } catch { return null; }
        }

        // ==================================================================== Abrem com o Windows

        sealed class Inicializacao : StackPanel {
            readonly StackPanel _l = Pecas.Pilha(); Button _desligar;
            public sealed class Copia { public string nome, raiz, chave, valor; }

            public Inicializacao()
            {
                Children.Add(Pecas.Texto(Idioma.T("Quanto menos programas aqui, mais rápido o PC liga. Desligar não desinstala nada: o programa só deixa de abrir sozinho.", "The fewer programs here, the faster the PC starts. Turning one off does not uninstall it: it just stops opening by itself."), "Texto", new Thickness(0, 0, 0, 16)));
                _desligar = Pecas.BotaoIcone("\uE945", "", () =>
                {
                    List<ItemDeInicio> a = Itens().Where(Dispensavel).ToList(); if (!Pecas.Perguntar(Idioma.T("Desligar " + a.Count + " programas da inicialização?", "Turn off " + a.Count + " startup programs?"), string.Join(", ", a.Select(i => Nome(i))) + Idioma.T(".\n\nVocê pode ligar de novo quando quiser.", ".\n\nYou can turn them back on any time."), Idioma.T("Desligar", "Turn off"))) return Task.FromResult(0);
                    List<string> ok = a.Where(i => i.Mudar(false)).Select(i => Nome(i)).ToList(); if (ok.Count > 0) Historico.Acao("Não abre mais com o Windows: " + string.Join(", ", ok), "No longer opens with Windows: " + string.Join(", ", ok)); Avisos.Mostrar(ok.Count + Idioma.T(" programas não abrem mais com o Windows.", " programs no longer open with Windows.")); Carregar(); return Task.FromResult(0);
                }, "Principal");
                Children.Add(Pecas.Fila(_desligar, Pecas.Botao(Idioma.T("Salvar cópia da lista", "Back up the list"), Salvar), Pecas.Botao(Idioma.T("Restaurar cópia", "Restore backup"), Restaurar))); Children.Add(new Border { Height = 8 }); Children.Add(_l); IsVisibleChanged += (s, e) => { if (IsVisible) Carregar(); };
            }

            static List<ItemDeInicio> Itens() { return Partida.Listar(); }
            static bool Dispensavel(ItemDeInicio i) { return i.Ligado && ConselhoInicio.De(i.Nome, i.Comando) == Conselho.PodeDesligar; }

            static string Exe(string comando)
            {
                string c = Environment.ExpandEnvironmentVariables(comando ?? "").Trim(); Match m = Regex.Match(c, "^\"([^\"]+)\""); if (m.Success) return m.Groups[1].Value;
                m = Regex.Match(c, @"^(.+?\.exe)(\s|$)", RegexOptions.IgnoreCase); return m.Success ? m.Groups[1].Value : c;
            }

            /// <summary>Nome do produto, mais claro que o da chave do registro.</summary>
            static string Nome(ItemDeInicio i)
            {
                try { string e = Exe(i.Comando); if (File.Exists(e) && e.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { string d = System.Diagnostics.FileVersionInfo.GetVersionInfo(e).FileDescription; if (!string.IsNullOrWhiteSpace(d) && d.Length < 45 && !Regex.IsMatch(d, "update|host|rundll|launcher|electron|module|tray", RegexOptions.IgnoreCase)) return d.Trim(); } } catch { }
                return Regex.Replace(i.Nome, @"(_[0-9A-Fa-f]{16,}|\.lnk)$", "");
            }

            static ImageSource Figura1(ItemDeInicio i)
            {
                try
                {
                    string e = Exe(i.Comando); if (!File.Exists(e)) return null;
                    using (System.Drawing.Icon c = System.Drawing.Icon.ExtractAssociatedIcon(e)) { BitmapSource b = Imaging.CreateBitmapSourceFromHIcon(c.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); b.Freeze(); return b; }
                }
                catch { return null; }
            }

            void Carregar()
            {
                _l.Children.Clear(); List<ItemDeInicio> itens = Itens(); int n = itens.Count(Dispensavel); _desligar.Visibility = n < 2 ? Visibility.Collapsed : Visibility.Visible; Pecas.Rotular(_desligar, "\uE945", Idioma.T("Desligar os " + n + " dispensáveis", "Turn off the " + n + " unneeded ones"));
                if (itens.Count == 0) { _l.Children.Add(Pecas.Cartao(Pecas.Texto(Idioma.T("Nenhum programa abre com o Windows.", "No program opens with Windows.")))); return; }
                Parte(Idioma.T("Ligados", "On"), itens.Where(i => i.Ligado)); Parte(Idioma.T("Desligados", "Off"), itens.Where(i => !i.Ligado));
            }

            void Parte(string titulo, IEnumerable<ItemDeInicio> itens)
            {
                StackPanel s = Pecas.Pilha();
                foreach (ItemDeInicio x in itens.OrderBy(i => ConselhoInicio.De(i.Nome, i.Comando) == Conselho.PodeDesligar ? 0 : 1).ThenBy(i => Nome(i)))
                {
                    ItemDeInicio i = x; string nome = Nome(i); Conselho c = ConselhoInicio.De(i.Nome, i.Comando); StackPanel d = new StackPanel { Orientation = Orientation.Horizontal };
                    d.Children.Add(Pecas.SoIcone("\uE838", Idioma.T("Mostrar onde fica", "Show where it is"), () => { i.Mostrar(); }));
                    d.Children.Add(Pecas.SoIcone("\uE74D", Idioma.T("Tirar da lista", "Remove from the list"), () => { if (Pecas.Perguntar(Idioma.T("Tirar " + nome + " da lista?", "Remove " + nome + " from the list?"), Idioma.T("O programa continua instalado, mas some desta lista. Para poder voltar atrás, prefira desligar a chave.", "The program stays installed but leaves this list. To be able to go back, turn the switch off instead."), Idioma.T("Tirar", "Remove"))) { i.Remover(); Historico.Acao("Tirado da inicialização: " + nome, "Removed from startup: " + nome); Carregar(); } }));
                                        {
                        ToggleButton t = Pecas.Chave(nome, i.Ligado); t.Margin = new Thickness(10, 0, 0, 0); d.Children.Add(t);
                        t.Click += (o, e) => { bool quer = t.IsChecked == true; if (!i.Mudar(quer)) { Avisos.Mostrar(Idioma.T("O Windows não deixou mudar este item.", "Windows did not allow changing this item."), true); t.IsChecked = !quer; return; } Historico.Acao((quer ? "Abre com o Windows: " : "Não abre mais com o Windows: ") + nome, (quer ? "Opens with Windows: " : "No longer opens with Windows: ") + nome); DispatcherTimer w = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) }; w.Tick += (a, b) => { w.Stop(); Carregar(); }; w.Start(); };
                    }
                    Border l = Pecas.Linha(nome, !i.Ligado ? Idioma.T("Só abre quando você clica nele.", "Only opens when you click it.") : c == Conselho.PodeDesligar ? Idioma.T("Pode desligar. Ele abre normalmente quando você precisar.", "Safe to turn off. It opens normally when you need it.") : c == Conselho.DeixeLigado ? Idioma.T("Deixe ligado. Cuida do som, do mouse, do teclado ou da proteção do PC.", "Leave on. It handles sound, mouse, keyboard or protection.") : Exe(i.Comando), d, s.Children.Count == 0);
                    DockPanel q = (DockPanel)l.Child; ImageSource f = Figura1(i); q.Children.Insert(1, f != null ? (UIElement)Figura(f, 28, new Thickness(0, 0, 14, 0)) : new Border { Width = 28, Margin = new Thickness(0, 0, 14, 0), Child = Pecas.Icone("\uE71D", 20, "CinzaMedio") }); l.ToolTip = i.Comando; s.Children.Add(l);
                }
                if (s.Children.Count > 0) _l.Children.Add(Pecas.Secao(titulo, Pecas.Cartao(s, new Thickness(20, 4, 20, 4))));
            }

            static string Arquivo { get { return Path.Combine(Pastas.Dados, "inicializacao.json"); } }

            void Salvar()
            {
                List<Copia> l = Itens().Where(i => i.Atalho == null).Select(i => new Copia { nome = i.Nome, raiz = i.Raiz, chave = i.Chave, valor = i.Comando }).ToList();
                File.WriteAllText(Arquivo, new JavaScriptSerializer().Serialize(l), new UTF8Encoding(false)); Avisos.Mostrar(Idioma.T("Cópia salva com " + l.Count + " itens.", "Backup saved with " + l.Count + " items."));
            }

            void Restaurar()
            {
                if (!File.Exists(Arquivo)) { Avisos.Mostrar(Idioma.T("Nenhuma cópia salva ainda.", "No backup saved yet."), true); return; }
                List<Copia> l = new JavaScriptSerializer().Deserialize<List<Copia>>(File.ReadAllText(Arquivo, Encoding.UTF8)); int n = 0;
                foreach (Copia c in l) if (Reg.Ler(c.raiz + "\\" + c.chave, c.nome) == null) { Reg.Gravar(c.raiz + "\\" + c.chave, c.nome, c.valor); n++; }
                Avisos.Mostrar(Idioma.T(n + " itens restaurados.", n + " items restored.")); Carregar();
            }
        }
    }
}
