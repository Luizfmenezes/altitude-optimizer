// Altitude Optimizer. Peças de interface usadas por todas as páginas. GPL-3.0.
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
using Optimizer;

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
            Logger.LogError("Interface", e.Message, e.StackTrace); Avisos.Mostrar(e.Message, true);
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
        public static Border LinhaChave(string nome, string sobre, Func<bool> estado, Action ligar, Action desligar, Func<bool> confirmar = null, Action depois = null, bool primeira = false)
        {
            ToggleButton c = Chave(nome, Seguro(estado));
            c.Click += async (s, e) =>
            {
                bool quer = c.IsChecked == true;
                if (quer && confirmar != null && !confirmar()) { c.IsChecked = false; return; }
                c.IsEnabled = false;
                try { await Task.Run(quer ? ligar : desligar); if (depois != null) depois(); }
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

        public static Border LinhaAjuste(Ajuste a, bool primeira = false)
        {
            Func<bool> confirmar = a.RiscoPt == null ? (Func<bool>)null : () => Perguntar(a.Nome + "?", a.Risco, Idioma.T("Ligar mesmo assim", "Turn on anyway"));
            Action depois = () =>
            {
                if (a.Reinicia) Avisos.Reinicio();
                else if (a.Explorador) Avisos.Mostrar(Idioma.T("Reinicie o Explorador para ver a mudança. O botão fica em Ferramentas.", "Restart Explorer to see the change. The button is under Tools."));
            };
            return LinhaChave(a.Nome, a.Sobre, () => a.Ativo, a.Ligar, a.Desligar, confirmar, depois, primeira);
        }

        /// <summary>Cartões com os ajustes de uma aba, agrupados.</summary>
        public static IEnumerable<UIElement> Grupos(IEnumerable<Ajuste> ajustes)
        {
            foreach (IGrouping<string, Ajuste> g in ajustes.GroupBy(a => a.Grupo))
            {
                StackPanel s = Pilha(); bool p = true;
                foreach (Ajuste a in g) { s.Children.Add(LinhaAjuste(a, p)); p = false; }
                yield return Secao(g.Key, Cartao(s, new Thickness(20, 4, 20, 4)));
            }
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
            w.Loaded += (o, e) => { if (t != null) { t.Focus(); t.SelectAll(); } else nao.Focus(); };
            w.ShowDialog();
            return r;
        }
    }

    /// <summary>Base das páginas: título fixo e conteúdo com rolagem.</summary>
    public abstract class Pagina : UserControl {
        public Janela Janela;
        protected readonly StackPanel Corpo = new StackPanel();
        bool _pronta;

        protected Pagina(string titulo, string sobre)
        {
            StackPanel c = Pecas.Pilha(Pecas.Texto(titulo, "Titulo"));
            if (!string.IsNullOrEmpty(sobre)) c.Children.Add(Pecas.Texto(sobre, "Fraco", new Thickness(0, 4, 0, 0)));
            c.Margin = new Thickness(0, 0, 0, 22);
            StackPanel tudo = Pecas.Pilha(c, Corpo); tudo.Margin = new Thickness(32, 24, 32, 24); tudo.MaxWidth = 920; tudo.HorizontalAlignment = HorizontalAlignment.Stretch;
            Content = new ScrollViewer { Content = tudo, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        }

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

        public Abas Com(string nome, Func<UIElement> criar)
        {
            UIElement u = null;
            RadioButton r = new RadioButton { Style = (Style)Application.Current.FindResource("Aba"), Content = nome, GroupName = _grupo };
            r.Checked += (s, e) => { try { _c.Content = u ?? (u = criar()); } catch (Exception ex) { Pecas.Erro(ex); } };
            _b.Children.Add(r); if (_b.Children.Count == 1) r.IsChecked = true;
            return this;
        }
    }
}
