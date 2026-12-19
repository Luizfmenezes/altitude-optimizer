// Altitude Optimizer. Animações curtas, todas em um lugar só.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Altitude {
    public static class Animar {
        static readonly IEasingFunction Sai = new ExponentialEase { EasingMode = EasingMode.EaseOut, Exponent = 5 };

        /// <summary>Opção do próprio programa. O Windows otimizado desliga as animações do sistema, não as daqui.</summary>
        public static bool Ligadas { get { return Preferencias.Atual.animacoes; } }

        static DoubleAnimation Para(double de, double ate, int ms, int atraso = 0) { return new DoubleAnimation(de, ate, TimeSpan.FromMilliseconds(ms)) { EasingFunction = Sai, BeginTime = TimeSpan.FromMilliseconds(atraso) }; }

        /// <summary>O elemento chega alguns pixels deslocado e assenta no lugar.</summary>
        public static void Entrar(FrameworkElement e, double dx = 0, double dy = 10, int atraso = 0)
        {
            if (!Ligadas) return;
            TranslateTransform t = new TranslateTransform(dx, dy); e.RenderTransform = t; e.Opacity = 0;
            DoubleAnimation o = Para(0, 1, 260, atraso); o.Completed += (s, a) => { e.BeginAnimation(UIElement.OpacityProperty, null); e.Opacity = 1; };
            e.BeginAnimation(UIElement.OpacityProperty, o);
            if (dx != 0) t.BeginAnimation(TranslateTransform.XProperty, Para(dx, 0, 340, atraso));
            if (dy != 0) t.BeginAnimation(TranslateTransform.YProperty, Para(dy, 0, 340, atraso));
        }

        /// <summary>Os primeiros itens de uma lista entram um após o outro. O resto já aparece.</summary>
        public static void Lista(Panel p, int max = 8)
        {
            for (int i = 0; i < p.Children.Count && i < max; i++) { FrameworkElement f = p.Children[i] as FrameworkElement; if (f != null) Entrar(f, 0, 8, i * 28); }
        }

        public static void Mover(TranslateTransform t, double y)
        {
            if (!Ligadas) { t.BeginAnimation(TranslateTransform.YProperty, null); t.Y = y; return; }
            t.BeginAnimation(TranslateTransform.YProperty, Para(t.Y, y, 320));
        }

        public static void Barra(RangeBase b, double valor)
        {
            if (!Ligadas) { b.BeginAnimation(RangeBase.ValueProperty, null); b.Value = valor; return; }
            b.BeginAnimation(RangeBase.ValueProperty, Para(b.Value, valor, 600));
        }

        /// <summary>Abre ou fecha um bloco, empurrando o que está abaixo.</summary>
        public static void Abrir(FrameworkElement e, bool abrir)
        {
            // O Uid diz qual foi o último pedido: uma animação antiga não pode fechar o que acabou de abrir.
            string pedido = Guid.NewGuid().ToString(); e.Uid = pedido;
            e.BeginAnimation(FrameworkElement.HeightProperty, null); e.BeginAnimation(UIElement.OpacityProperty, null);
            if (!Ligadas) { e.Visibility = abrir ? Visibility.Visible : Visibility.Collapsed; return; }
            e.ClipToBounds = true; e.Visibility = Visibility.Visible; e.Height = double.NaN;
            FrameworkElement pai = e.Parent as FrameworkElement; double largura = pai == null || pai.ActualWidth < 1 ? 800 : pai.ActualWidth;
            e.Measure(new Size(largura, double.PositiveInfinity)); double h = Math.Max(0, e.DesiredSize.Height - e.Margin.Top - e.Margin.Bottom);
            DoubleAnimation a = Para(abrir ? 0 : h, abrir ? h : 0, abrir ? 280 : 180);
            a.Completed += (s, x) => { if (e.Uid != pedido) return; e.BeginAnimation(FrameworkElement.HeightProperty, null); e.Height = double.NaN; if (!abrir) e.Visibility = Visibility.Collapsed; };
            e.BeginAnimation(FrameworkElement.HeightProperty, a); e.BeginAnimation(UIElement.OpacityProperty, Para(abrir ? 0 : 1, abrir ? 1 : 0, abrir ? 280 : 140));
        }

        /// <summary>Um salto pequeno para confirmar que algo terminou.</summary>
        public static void Confirmar(FrameworkElement e)
        {
            if (!Ligadas) return;
            ScaleTransform s = new ScaleTransform(1, 1); e.RenderTransformOrigin = new Point(0.5, 0.5); e.RenderTransform = s;
            s.BeginAnimation(ScaleTransform.ScaleXProperty, Para(0.6, 1, 360)); s.BeginAnimation(ScaleTransform.ScaleYProperty, Para(0.6, 1, 360));
        }

        /// <summary>Conta de um número até outro.</summary>
        public static void Numero(TextBlock t, double de, double ate, Func<double, string> formato)
        {
            DispatcherTimer velho = t.Tag as DispatcherTimer; if (velho != null) velho.Stop();
            if (!Ligadas || Math.Abs(ate - de) < 0.0001) { t.Text = formato(ate); return; }
            DateTime inicio = DateTime.Now; DispatcherTimer r = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) }; t.Tag = r;
            r.Tick += (s, e) => { double p = Math.Min(1, (DateTime.Now - inicio).TotalMilliseconds / 600); t.Text = formato(de + (ate - de) * Sai.Ease(p)); if (p >= 1) r.Stop(); };
            r.Start();
        }

        /// <summary>Gira sem parar enquanto algo está em andamento.</summary>
        public static void Girar(FrameworkElement e, bool sim)
        {
            RotateTransform r = e.RenderTransform as RotateTransform; if (r == null) { e.RenderTransformOrigin = new Point(0.5, 0.5); e.RenderTransform = r = new RotateTransform(); }
            r.BeginAnimation(RotateTransform.AngleProperty, sim ? new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1)) { RepeatBehavior = RepeatBehavior.Forever } : null);
        }
    }
}
