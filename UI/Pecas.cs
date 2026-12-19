// Altitude Optimizer. Peças de interface usadas por todas as páginas.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Altitude {
    public static class Pecas {
        static object R(string n) { return Application.Current.FindResource(n); }
        public static Brush Cor(string n) { return (Brush)R(n); }

        public static TextBlock Texto(string t, string estilo = "Texto", Thickness? margem = null)
        {
            return new TextBlock { Text = t, Style = (Style)R(estilo), Margin = margem ?? new Thickness(0) };
        }

        public static TextBlock Icone(string glifo, double tamanho = 18, string cor = "Gelo")
        {
            return new TextBlock { Text = glifo, FontFamily = (FontFamily)R("FonteIcone"), FontSize = tamanho, Foreground = Cor(cor), VerticalAlignment = VerticalAlignment.Center };
        }

        public static Button Botao(string t, Action clique, string estilo = null)
        {
            Button b = new Button { Content = t, HorizontalAlignment = HorizontalAlignment.Left };
            if (estilo != null) b.Style = (Style)R(estilo);
            b.Click += (s, e) => clique();
            return b;
        }

        /// <summary>Botão com ícone e texto, para a ação não depender só de leitura.</summary>
        public static Button BotaoIcone(string glifo, string t, Func<Task> tarefa, string estilo = null)
        {
            Button b = BotaoTarefa(t, tarefa, estilo); Rotular(b, glifo, t); return b;
        }

        public static void Rotular(Button b, string glifo, string t)
        {
            StackPanel s = new StackPanel { Orientation = Orientation.Horizontal };
            s.Children.Add(new TextBlock { Text = glifo, FontFamily = (FontFamily)R("FonteIcone"), FontSize = 15, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 9, 0) });
            s.Children.Add(new TextBlock { Text = t, VerticalAlignment = VerticalAlignment.Center }); b.Content = s; AutomationProperties.SetName(b, t);
        }

        /// <summary>Botão pequeno só com ícone. O nome aparece ao passar o mouse.</summary>
        public static Button SoIcone(string glifo, string nome, Action clique)
        {
            Button b = Botao(glifo, clique, "Discreto"); b.FontFamily = (FontFamily)R("FonteIcone"); b.FontSize = 15; b.Foreground = Cor("CinzaMedio"); b.ToolTip = nome; AutomationProperties.SetName(b, nome); return b;
        }

        public static Border Etiqueta(string t, string cor)
        {
            return new Border { BorderBrush = Cor(cor), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Padding = new Thickness(6, 1, 6, 2), Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = t, FontSize = 11.5, Foreground = Cor(cor) } };
        }

        public static StackPanel Lado(params UIElement[] itens) { StackPanel s = new StackPanel { Orientation = Orientation.Horizontal }; foreach (UIElement i in itens) s.Children.Add(i); return s; }

        /// <summary>Linha clicável que leva a outra tela.</summary>
        public static Button Destino(string glifo, string nome, string sobre, Action ir)
        {
            DockPanel d = new DockPanel(); TextBlock i = Icone(glifo, 20); i.Width = 40; TextBlock seta = Icone("\uE76C", 12, "CinzaMedio");
            DockPanel.SetDock(seta, Dock.Right); d.Children.Add(seta); d.Children.Add(i); d.Children.Add(Pilha(Texto(nome), Texto(sobre, "Fraco", new Thickness(0, 2, 0, 0))));
            Button b = new Button { Style = (Style)R("Superficie"), Content = d, Padding = new Thickness(18, 13, 18, 13), Margin = new Thickness(0, 0, 0, 8) };
            AutomationProperties.SetName(b, nome); b.Click += (s, e) => ir(); return b;
        }

        /// <summary>Colunas iguais que se ajustam à largura disponível.</summary>
        public static UniformGrid Grade(double minimo)
        {
            UniformGrid g = new UniformGrid { Columns = 3, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, -10, 0) };
            g.SizeChanged += (s, e) => { if (e.WidthChanged) g.Columns = Math.Max(1, (int)(g.ActualWidth / minimo)); }; return g;
        }

        /// <summary>Botão que trabalha em segundo plano e fica desativado até terminar.</summary>
        public static Button BotaoTarefa(string t, Func<Task> tarefa, string estilo = null)
        {
            Button b = null;
            b = Botao(t, async () =>
            {
                b.IsEnabled = false;
                try { await tarefa(); } catch (Exception ex) { Erro(ex); } finally { b.IsEnabled = true; }
            }, estilo);
            return b;
        }

        public static void Erro(Exception ex)
        {
            Exception e = ex is AggregateException && ex.InnerException != null ? ex.InnerException : ex;
            Log.Erro("Interface", e.Message, e.StackTrace); Avisos.Mostrar(e.Message, true);
        }

        public static WrapPanel Fila(params UIElement[] itens)
        {
            WrapPanel w = new WrapPanel();
            foreach (UIElement i in itens) { FrameworkElement f = i as FrameworkElement; if (f != null) f.Margin = new Thickness(0, 0, 10, 10); w.Children.Add(i); }
            return w;
        }

        public static StackPanel Pilha(params UIElement[] itens) { StackPanel s = new StackPanel(); foreach (UIElement i in itens) s.Children.Add(i); return s; }

        public static Border Cartao(UIElement dentro, Thickness? espaco = null)
        {
            return new Border { Background = Cor("Painel"), CornerRadius = new CornerRadius(12), Padding = espaco ?? new Thickness(20, 16, 20, 16), Child = dentro };
        }

        /// <summary>Linha com texto à esquerda e um controle à direita.</summary>
        public static Border Linha(string nome, string sobre, UIElement direita, bool primeira = false)
        {
            DockPanel d = new DockPanel { LastChildFill = true };
            FrameworkElement f = direita as FrameworkElement;
            if (f != null) { f.Margin = new Thickness(20, 0, 0, 0); f.VerticalAlignment = VerticalAlignment.Center; }
            if (direita != null) { DockPanel.SetDock(direita, Dock.Right); d.Children.Add(direita); }
            StackPanel t = Pilha(Texto(nome)); t.VerticalAlignment = VerticalAlignment.Center;
            if (!string.IsNullOrEmpty(sobre)) t.Children.Add(Texto(sobre, "Fraco", new Thickness(0, 2, 0, 0)));
            d.Children.Add(t);
            return new Border { BorderBrush = Cor("Borda"), BorderThickness = new Thickness(0, primeira ? 0 : 1, 0, 0), Padding = new Thickness(0, 12, 0, 12), Child = d };
        }

        public static ToggleButton Chave(string nome, bool ligada)
        {
            ToggleButton t = new ToggleButton { Style = (Style)R("Chave"), IsChecked = ligada };
            AutomationProperties.SetName(t, nome);
            return t;
        }

        /// <summary>Chave ligada a uma ação. Depois de agir, relê o estado real do Windows.</summary>
        public static Border LinhaChave(string nome, string sobre, Func<bool> estado, Action ligar, Action desligar, Func<bool> confirmar = null, Action depois = null, bool primeira = false, string[] anotar = null)
        {
            ToggleButton c = Chave(nome, Seguro(estado));
            c.Click += async (s, e) =>
            {
                bool quer = c.IsChecked == true;
                if (quer && confirmar != null && !confirmar()) { c.IsChecked = false; return; }
                c.IsEnabled = false;
                try { await Task.Run(quer ? ligar : desligar); if (depois != null) depois(); if (anotar != null) Historico.Acao((quer ? "Ligado: " : "Desligado: ") + anotar[0], (quer ? "Turned on: " : "Turned off: ") + anotar[1]); }
                catch (Exception ex) { Erro(ex); }
                c.IsEnabled = true;
                bool real = await Task.Run(() => Seguro(estado));
                c.IsChecked = real;
                if (real != quer) Avisos.Mostrar(Idioma.T("O Windows não aceitou esta mudança: ", "Windows did not accept this change: ") + nome, true);
            };
            Border b = Linha(nome, sobre, c, primeira);
            b.Tag = new Action(async () => c.IsChecked = await Task.Run(() => Seguro(estado)));
            return b;
        }

        static bool Seguro(Func<bool> f) { try { return f(); } catch { return false; } }

        /// <summary>Um ajuste: nome, o que faz, estado por escrito, ajuda que abre na própria linha e a chave.</summary>
        public static Border LinhaAjuste(Ajuste a, bool primeira = false, bool marcarRecomendado = false)
        {
            bool recurso = a.Aba == Aba.Recursos; Explicacao x = Ajuda.De(a.Id);
            TextBlock estado = new TextBlock { FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            Action<bool> escrever = s => { estado.Text = recurso ? (s ? Idioma.T("Ligado", "On") : Idioma.T("Desligado", "Off")) : s ? Idioma.T("Aplicado", "Applied") : Idioma.T("Não aplicado", "Not applied"); estado.Foreground = Cor(s ? "Gelo" : "CinzaMedio"); };
            ToggleButton c = Chave(a.Nome, a.Ativo); escrever(c.IsChecked == true);
            c.Click += async (s, e) =>
            {
                bool quer = c.IsChecked == true, antes = !quer;
                if (quer && a.RiscoPt != null && !Perguntar(a.Nome + "?", a.Risco, Idioma.T("Ligar mesmo assim", "Turn on anyway"))) { c.IsChecked = false; return; }
                c.IsEnabled = false; estado.Text = Idioma.T("Mudando…", "Changing…"); Exception erro = null;
                try { await Task.Run(quer ? a.Ligar : a.Desligar); } catch (Exception ex) { erro = ex; }
                bool real = await Task.Run(() => a.Ativo); c.IsEnabled = true; c.IsChecked = real; escrever(real); Historico.Ajuste(a, antes, real);
                if (erro != null) Erro(erro); else if (real != quer) Avisos.Mostrar(Idioma.T("O Windows não aceitou esta mudança: ", "Windows did not accept this change: ") + a.Nome, true);
                else if (a.Reinicia) Avisos.Reinicio();
                else if (a.Explorador) Avisos.Mostrar(Idioma.T("Pronto. A mudança aparece depois de sair e entrar no Windows.", "Done. The change shows after you sign out and back in."));
            };

            StackPanel titulo = Lado(Texto(a.Nome));
            if (a.RiscoPt != null) titulo.Children.Add(Etiqueta(Idioma.T("Atenção", "Caution"), "Ambar"));
            else if (marcarRecomendado && a.Recomendado) titulo.Children.Add(Etiqueta(Idioma.T("Recomendado", "Recommended"), "CinzaMedio"));
            StackPanel texto = Pilha(titulo, Texto(a.Sobre, "Fraco", new Thickness(0, 2, 0, 0))); texto.VerticalAlignment = VerticalAlignment.Center;

            Border mais = null; Button ajuda = null; DockPanel d = new DockPanel { Background = Brushes.Transparent };
            StackPanel lado = Lado(estado); DockPanel.SetDock(lado, Dock.Right); lado.Margin = new Thickness(20, 0, 0, 0);
            if (x != null)
            {
                string voltar = Idioma.T(recurso ? "Mude a chave de novo quando quiser." : "Desligue a chave. O Windows volta ao padrão.", recurso ? "Flip the switch again any time." : "Turn the switch off. Windows goes back to default.") + (a.Reinicia ? Idioma.T(" Precisa reiniciar o PC.", " Needs a restart.") : "");
                Grid g = new Grid(); string[] t = { Idioma.T("Bom para", "Good for"), Idioma.T(recurso ? "Pode desligar se" : "Evite se", recurso ? "Turn off if" : "Avoid if"), Idioma.T("Para voltar atrás", "To go back") }, v = { x.Bom, x.Evite.Length > 0 ? x.Evite : Idioma.T("Não há motivo conhecido para evitar.", "There is no known reason to avoid it."), voltar };
                for (int i = 0; i < 3; i++)
                {
                    g.ColumnDefinitions.Add(new ColumnDefinition()); TextBlock r = Texto(t[i], "Fraco"); r.Foreground = Cor("CinzaClaro"); r.FontWeight = FontWeights.Bold;
                    StackPanel p = Pilha(r, Texto(v[i], "Fraco", new Thickness(0, 3, 0, 0))); p.Margin = new Thickness(i == 0 ? 0 : 20, 0, 0, 0); Grid.SetColumn(p, i); g.Children.Add(p);
                }
                mais = new Border { Child = g, Padding = new Thickness(0, 14, 0, 6), Visibility = Visibility.Collapsed };
                Action abrir = () => { bool ab = mais.Visibility != Visibility.Visible; Animar.Abrir(mais, ab); ajuda.Foreground = Cor(ab ? "Gelo" : "CinzaMedio"); };
                ajuda = SoIcone("\uE897", Idioma.T("Para que serve", "What it is for"), abrir); ajuda.VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetName(ajuda, ajuda.ToolTip + ": " + a.Nome);
                ajuda.Margin = new Thickness(0, 0, 10, 0); lado.Children.Add(ajuda);
                texto.Cursor = Cursors.Help; texto.Background = Brushes.Transparent; texto.MouseLeftButtonUp += (s, e) => abrir();
            }
            lado.Children.Add(c); d.Children.Add(lado); d.Children.Add(texto);
            StackPanel tudo = Pilha(d); if (mais != null) tudo.Children.Add(mais);
            return new Border
            {
                BorderBrush = Cor("Borda"), BorderThickness = new Thickness(0, primeira ? 0 : 1, 0, 0), Padding = new Thickness(0, 12, 0, 12), Child = tudo,
                Tag = new Action(async () => { bool r = await Task.Run(() => a.Ativo); c.IsChecked = r; escrever(r); })
            };
        }

        static StackPanel Cartoes(IEnumerable<Ajuste> ajustes, bool marcar)
        {
            StackPanel todos = Pilha();
            foreach (IGrouping<string, Ajuste> g in ajustes.GroupBy(a => a.Grupo))
            {
                StackPanel s = Pilha(); bool p = true;
                foreach (Ajuste a in g) { s.Children.Add(LinhaAjuste(a, p, marcar)); p = false; }
                todos.Children.Add(Secao(g.Key, Cartao(s, new Thickness(20, 4, 20, 4))));
            }
            return todos;
        }

        /// <summary>Cartões com os ajustes, agrupados.</summary>
        public static UIElement Grupos(IEnumerable<Ajuste> ajustes) { return Cartoes(ajustes, true); }

        /// <summary>Mostra primeiro os recomendados. O resto fica atrás de um botão, para não assustar.</summary>
        public static UIElement Essenciais(IEnumerable<Ajuste> ajustes)
        {
            List<Ajuste> r = ajustes.Where(a => a.Recomendado).ToList(), o = ajustes.Where(a => !a.Recomendado).ToList();
            if (r.Count == 0 || o.Count == 0) return Cartoes(ajustes, false);
            StackPanel tudo = Pilha(Cartoes(r, false)), resto = null; Button b = null; string ver = Idioma.T("Mostrar mais " + o.Count + (o.Count == 1 ? " ajuste" : " ajustes"), "Show " + o.Count + (o.Count == 1 ? " more setting" : " more settings"));
            b = Botao("", () =>
            {
                bool abrir = resto == null || resto.Visibility != Visibility.Visible;
                if (resto == null) { resto = Cartoes(o, false); resto.Visibility = Visibility.Collapsed; resto.Margin = new Thickness(0, 24, 0, 0); tudo.Children.Add(resto); }
                Animar.Abrir(resto, abrir); Rotular(b, abrir ? "\uE70E" : "\uE70D", abrir ? Idioma.T("Mostrar menos", "Show less") : ver);
            }); Rotular(b, "\uE70D", ver);
            tudo.Children.Add(b); return tudo;
        }

        public static StackPanel Secao(string titulo, params UIElement[] itens)
        {
            StackPanel s = new StackPanel { Margin = new Thickness(0, 0, 0, 24) };
            s.Children.Add(Texto(titulo, "Secao", new Thickness(0, 0, 0, 10)));
            foreach (UIElement i in itens) s.Children.Add(i);
            return s;
        }

        public static TextBox Campo(string dica, double largura = double.NaN, string texto = "")
        {
            TextBox t = new TextBox { Tag = dica, Text = texto, Width = largura, HorizontalAlignment = double.IsNaN(largura) ? HorizontalAlignment.Stretch : HorizontalAlignment.Left };
            AutomationProperties.SetName(t, dica); return t;
        }

        public static ComboBox Lista(string nome, IEnumerable<string> itens, int escolhido = 0, double largura = 260)
        {
            ComboBox c = new ComboBox { Width = largura, HorizontalAlignment = HorizontalAlignment.Left };
            foreach (string i in itens) c.Items.Add(i);
            if (c.Items.Count > 0) c.SelectedIndex = Math.Min(escolhido, c.Items.Count - 1);
            AutomationProperties.SetName(c, nome); return c;
        }

        public static CheckBox Caixa(string t, bool marcada = false) { return new CheckBox { Content = t, IsChecked = marcada, Margin = new Thickness(0, 6, 0, 6) }; }

        // ---------------------------------------------------------------- Perguntas

        public static bool Perguntar(string titulo, string texto, string sim) { return Dialogo(titulo, texto, sim, null) != null; }
        public static string Pedir(string titulo, string texto, string sim, string inicial) { return Dialogo(titulo, texto, sim, inicial ?? ""); }

        static string Dialogo(string titulo, string texto, string sim, string campo)
        {
            Window dono = Application.Current.Windows.OfType<Janela>().FirstOrDefault(j => j.IsVisible);
            Window w = new Window
            {
                Owner = dono, WindowStartupLocation = dono == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner, WindowStyle = WindowStyle.None, AllowsTransparency = true,
                Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.Height, Width = 460, ShowInTaskbar = false, Title = titulo,
                FontFamily = (FontFamily)R("FonteTexto"), UseLayoutRounding = true
            };
            string r = null; TextBox t = campo == null ? null : Campo(titulo, double.NaN, campo);
            Button ok = Botao(sim, () => { r = t == null ? "" : t.Text; w.Close(); }, "Principal"); ok.IsDefault = true;
            Button nao = Botao(Idioma.T("Cancelar", "Cancel"), () => w.Close()); nao.IsCancel = true;
            StackPanel s = Pilha(Texto(titulo, "Secao"), Texto(texto, "Fraco", new Thickness(0, 8, 0, 16)));
            if (t != null) { t.Margin = new Thickness(0, 0, 0, 16); s.Children.Add(t); }
            StackPanel b = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            nao.Margin = new Thickness(0, 0, 10, 0); b.Children.Add(nao); b.Children.Add(ok); s.Children.Add(b);
            w.Content = new Border { Background = Cor("Painel"), BorderBrush = Cor("CinzaEscuro"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(24), Child = s };
            w.Loaded += (o, e) => { Animar.Entrar((FrameworkElement)w.Content, 0, 14); if (t != null) { t.Focus(); t.SelectAll(); } else nao.Focus(); };
            w.ShowDialog();
            return r;
        }
    }

    /// <summary>Base das páginas: título, conteúdo com rolagem e um rodapé fixo opcional.</summary>
    public abstract class Pagina : UserControl {
        public Janela Janela;
        protected readonly StackPanel Corpo = new StackPanel();
        readonly StackPanel _cabeca; readonly Border _rodape; bool _pronta;

        protected Pagina(string titulo, string sobre)
        {
            _cabeca = Pecas.Pilha(Pecas.Texto(titulo, "Titulo"));
            if (!string.IsNullOrEmpty(sobre)) _cabeca.Children.Add(Pecas.Texto(sobre, "Fraco", new Thickness(0, 4, 0, 0)));
            _cabeca.Margin = new Thickness(0, 0, 0, 22);
            StackPanel tudo = Pecas.Pilha(_cabeca, Corpo); tudo.Margin = new Thickness(32, 24, 32, 24); tudo.MaxWidth = 960; tudo.HorizontalAlignment = HorizontalAlignment.Stretch;
            _rodape = new Border { Background = Pecas.Cor("Painel"), BorderBrush = Pecas.Cor("Borda"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(32, 14, 32, 14), Visibility = Visibility.Collapsed };
            DockPanel d = new DockPanel(); DockPanel.SetDock(_rodape, Dock.Bottom); d.Children.Add(_rodape);
            d.Children.Add(new ScrollViewer { Content = tudo, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); Content = d;
        }

        /// <summary>Barra que fica sempre à vista, com a ação principal da tela.</summary>
        protected void Rodape(UIElement conteudo) { _rodape.Child = conteudo; }
        protected void MostrarRodape(bool sim) { if ((_rodape.Visibility == Visibility.Visible && _rodape.Tag == null) == sim) return; _rodape.Tag = sim ? null : "saindo"; Animar.Abrir(_rodape, sim); }

        /// <summary>Caminho de volta, nas telas que ficam dentro de outra.</summary>
        public void Voltar(Definicao pai)
        {
            Button b = Pecas.Botao("", () => Janela.Ir(pai.Id), "Discreto"); Pecas.Rotular(b, "\uE72B", pai.Nome); b.Margin = new Thickness(-10, -8, 0, 8); _cabeca.Children.Insert(0, b);
        }

        /// <summary>Abre uma aba da página, pelo nome interno.</summary>
        public virtual void IrPara(string aba) { }

        public void AoAbrir()
        {
            try { if (!_pronta) { _pronta = true; Montar(); } else Atualizar(); }
            catch (Exception ex) { Pecas.Erro(ex); }
        }

        protected abstract void Montar();

        /// <summary>Relê as chaves ao voltar para a página.</summary>
        protected virtual void Atualizar() { Reler(Corpo); }
        public virtual void AoFechar() { }

        protected static void Reler(DependencyObject raiz)
        {
            foreach (object f in LogicalTreeHelper.GetChildren(raiz))
            {
                FrameworkElement e = f as FrameworkElement; if (e == null) continue;
                Action a = e.Tag as Action; if (a != null) a();
                Reler(e);
            }
        }

        protected void Por(params UIElement[] itens) { foreach (UIElement i in itens) Corpo.Children.Add(i); }
    }

    /// <summary>Abas simples dentro de uma página.</summary>
    public sealed class Abas : StackPanel {
        readonly ContentControl _c = new ContentControl { Focusable = false };
        readonly StackPanel _b = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 20) };
        readonly string _grupo = Guid.NewGuid().ToString();
        public Abas() { Children.Add(_b); Children.Add(_c); }

        /// <summary>Chamado com o número da aba aberta, a partir de zero.</summary>
        public Action<int> AoTrocar;
        public void Abrir(int n) { ((RadioButton)_b.Children[n]).IsChecked = true; }

        public Abas Com(string nome, Func<UIElement> criar)
        {
            UIElement u = null; int n = _b.Children.Count;
            RadioButton r = new RadioButton { Style = (Style)Application.Current.FindResource("Aba"), Content = nome, GroupName = _grupo };
            r.Checked += (s, e) => { try { _c.Content = u ?? (u = criar()); if (AoTrocar != null) AoTrocar(n); Animar.Entrar(_c, 0, 8); } catch (Exception ex) { Pecas.Erro(ex); } };
            _b.Children.Add(r); if (_b.Children.Count == 1) r.IsChecked = true;
            return this;
        }
    }
}
