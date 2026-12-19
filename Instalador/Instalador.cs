// Instalador do Altitude Optimizer.
// AltitudeOptimizer-Setup.exe             abre a janela
// AltitudeOptimizer-Setup.exe /S          instala sem janela
// Desinstalar.exe /desinstalar [/S]       remove
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

[assembly: AssemblyTitle("Instalador do Altitude Optimizer")]
[assembly: AssemblyProduct("Altitude Optimizer")]
[assembly: AssemblyCompany("Altitude Dev")]
[assembly: AssemblyCopyright("© 2026 Altitude Dev")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace AltitudeInstalador {
    public static class Instalacao {
        public const string Nome = "Altitude Optimizer";
        const string Chave = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\AltitudeOptimizer";
        public static readonly string Pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Nome);
        public static readonly string Programa = Path.Combine(Pasta, "AltitudeOptimizer.exe");
        static readonly string Menu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), Nome + ".lnk");
        static readonly string Mesa = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), Nome + ".lnk");

        public static bool Instalado { get { return File.Exists(Programa); } }

        public static void Instalar(bool atalhoNaMesa)
        {
            if (Environment.OSVersion.Version.Build < 22000) throw new InvalidOperationException("O Altitude Optimizer funciona só no Windows 11.");
            Fechar();
            Directory.CreateDirectory(Pasta);
            Extrair("AltitudeOptimizer.exe", Path.Combine(Pasta, "AltitudeOptimizer.exe"));
            // Arquivos que só a versão 1.0 usava.
            foreach (string a in new[] { "LICENSE", "CREDITOS.md" }) { string f = Path.Combine(Pasta, a); if (File.Exists(f)) File.Delete(f); }
            string remover = Path.Combine(Pasta, "Desinstalar.exe"), eu = Assembly.GetExecutingAssembly().Location;
            if (!string.Equals(eu, remover, StringComparison.OrdinalIgnoreCase)) File.Copy(eu, remover, true);
            Atalho(Menu);
            if (atalhoNaMesa) Atalho(Mesa);
            using (RegistryKey b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (RegistryKey k = b.CreateSubKey(Chave))
            {
                k.SetValue("DisplayName", Nome); k.SetValue("DisplayVersion", "2.0"); k.SetValue("Publisher", "Altitude Dev");
                k.SetValue("DisplayIcon", Programa); k.SetValue("InstallLocation", Pasta); k.SetValue("URLInfoAbout", "https://altitude.dev");
                k.SetValue("UninstallString", "\"" + remover + "\" /desinstalar"); k.SetValue("QuietUninstallString", "\"" + remover + "\" /desinstalar /S");
                k.SetValue("EstimatedSize", (int)(Directory.GetFiles(Pasta).Sum(f => new FileInfo(f).Length) / 1024), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        public static void Remover()
        {
            Fechar();
            foreach (string l in new[] { Menu, Mesa }) if (File.Exists(l)) File.Delete(l);
            Rodar("schtasks.exe", "/delete /f /tn \"" + Nome + "\"");
            Rodar("schtasks.exe", "/delete /f /tn \"" + Nome + " Limpeza\"");
            string dados = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), Nome);
            if (Directory.Exists(dados)) Directory.Delete(dados, true);
            using (RegistryKey b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) b.DeleteSubKeyTree(Chave, false);
            foreach (string a in new[] { "AltitudeOptimizer.exe", "LICENSE", "CREDITOS.md" }) { string f = Path.Combine(Pasta, a); if (File.Exists(f)) File.Delete(f); }
            // Este arquivo está em uso: o cmd apaga a pasta logo depois que ele fechar.
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 4 127.0.0.1 >nul & del /q \"" + Path.Combine(Pasta, "Desinstalar.exe") + "\" & rd \"" + Pasta + "\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
        }

        static void Fechar()
        {
            foreach (Process p in Process.GetProcessesByName("AltitudeOptimizer")) using (p) { p.CloseMainWindow(); if (!p.WaitForExit(3000)) { p.Kill(); p.WaitForExit(3000); } }
        }

        static void Rodar(string exe, string args) { using (Process p = Process.Start(new ProcessStartInfo(exe, args) { CreateNoWindow = true, UseShellExecute = false })) p.WaitForExit(15000); }

        static void Extrair(string nome, string destino)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(nome)) using (FileStream f = File.Create(destino)) s.CopyTo(f);
        }

        static void Atalho(string arquivo)
        {
            dynamic w = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic l = w.CreateShortcut(arquivo); l.TargetPath = Programa; l.WorkingDirectory = Pasta; l.Description = "Ajustes de desempenho e privacidade"; l.Save();
        }
    }

    public sealed class App : Application {
        [STAThread]
        public static int Main(string[] args)
        {
            bool mudo = args.Any(a => a.Equals("/S", StringComparison.OrdinalIgnoreCase)), remover = args.Any(a => a.Equals("/desinstalar", StringComparison.OrdinalIgnoreCase));
            if (mudo) { try { if (remover) Instalacao.Remover(); else Instalacao.Instalar(true); return 0; } catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; } }
            return new App().Run(new Janela(remover));
        }
    }

    sealed class Janela : Window {
        static Brush C(string h) { Brush b = (Brush)new BrushConverter().ConvertFromString(h); b.Freeze(); return b; }
        static readonly Brush Vermelho = C("#E3202B"), Tinta = C("#1B1416"), Painel = C("#33282B"), Gelo = C("#F3F2F3"), Cinza = C("#A7A2A4"), Branco = C("#FFFFFF");
        static readonly FontFamily Texto = new FontFamily(new Uri("pack://application:,,,/"), "./Fontes/#Red Hat Text"), Titulo = new FontFamily(new Uri("pack://application:,,,/"), "./Fontes/#Red Hat Display");
        readonly TextBlock _t, _s; readonly StackPanel _b = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; readonly CheckBox _mesa; readonly ProgressBar _p;

        public Janela(bool remover)
        {
            Title = remover ? "Desinstalar o Altitude Optimizer" : "Instalar o Altitude Optimizer"; Width = 560; Height = 440; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; FontFamily = Texto; FontSize = 14; UseLayoutRounding = true;
            Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/altitude.ico"));

            // Faixa vermelha com o símbolo grande recortado, como nas capas da marca.
            Geometry simbolo = Geometry.Parse("M182.63 16.11 47.13 218.34C18.45 196.01 0 161.16 0 122C0 54.62 54.62 0 122 0C144.07 0 164.77 5.86 182.63 16.11Z M244 122C244 161.76 224.98 197.08 195.54 219.35L152 154.36 104 226H62L196.44 25.34C225.37 47.65 244 82.65 244 122Z");
            Canvas arte = new Canvas { ClipToBounds = true, Height = 170 };
            System.Windows.Shapes.Path grande = new System.Windows.Shapes.Path { Data = simbolo, Fill = Branco, Stretch = Stretch.Uniform, Width = 330 }; Canvas.SetLeft(grande, 290); Canvas.SetTop(grande, -60); arte.Children.Add(grande);
            StackPanel marca = new StackPanel { Orientation = Orientation.Horizontal };
            marca.Children.Add(new System.Windows.Shapes.Path { Data = simbolo, Fill = Branco, Stretch = Stretch.Uniform, Width = 34, VerticalAlignment = VerticalAlignment.Center });
            marca.Children.Add(new TextBlock { Text = "Altitude Optimizer", FontFamily = Titulo, FontWeight = FontWeights.Bold, FontSize = 21, Foreground = Branco, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            Canvas.SetLeft(marca, 30); Canvas.SetTop(marca, 66); arte.Children.Add(marca);
            Button x = Botao("", Close, Brushes.Transparent, Vermelho); x.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"); x.FontSize = 11; x.Padding = new Thickness(12, 10, 12, 10); x.IsCancel = true; AutomationProperties.SetName(x, "Fechar"); Canvas.SetLeft(x, 514); Canvas.SetTop(x, 8); arte.Children.Add(x);
            Border topo = new Border { Background = Vermelho, CornerRadius = new CornerRadius(14, 14, 0, 0), Child = arte, Clip = new RectangleGeometry(new Rect(0, 0, 560, 190), 14, 14) };
            topo.MouseLeftButtonDown += (o, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };

            _t = new TextBlock { FontFamily = Titulo, FontWeight = FontWeights.Bold, FontSize = 23, Foreground = Gelo, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
            _s = new TextBlock { Foreground = Cinza, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 18) };
            _mesa = new CheckBox { Content = new TextBlock { Text = "Criar atalho na área de trabalho", Foreground = Gelo }, IsChecked = true, HorizontalAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 20), Visibility = remover ? Visibility.Collapsed : Visibility.Visible };
            _p = new ProgressBar { IsIndeterminate = true, Height = 4, Width = 260, Foreground = Vermelho, Background = Painel, BorderThickness = new Thickness(0), Visibility = Visibility.Collapsed, Margin = new Thickness(0, 6, 0, 0) };
            StackPanel corpo = new StackPanel { Margin = new Thickness(44, 0, 44, 0), VerticalAlignment = VerticalAlignment.Center }; foreach (UIElement u in new UIElement[] { _t, _s, _mesa, _b, _p }) corpo.Children.Add(u);
            DockPanel d = new DockPanel(); DockPanel.SetDock(topo, Dock.Top); d.Children.Add(topo); d.Children.Add(corpo);
            Content = new Border { Background = Tinta, CornerRadius = new CornerRadius(14), Child = d };
            if (remover) Inicio("Remover o Altitude Optimizer?", "O programa sai do PC. Os ajustes já feitos no Windows continuam como estão. Para desfazê-los, use o programa antes de remover.", "Remover", true);
            else if (Instalacao.Instalado) Inicio("Atualizar o Altitude Optimizer", "Já existe uma versão neste PC. Suas preferências são mantidas.", "Atualizar", false);
            else Inicio("Ajustes para o seu Windows 11", "Desempenho, privacidade e limpeza em um só lugar.", "Instalar", false);
        }

        void Inicio(string t, string s, string acao, bool remover)
        {
            _t.Text = t; _s.Text = s; _b.Children.Clear();
            Button ok = Botao(acao, async () =>
            {
                bool mesa = _mesa.IsChecked == true; _b.Children.Clear(); _mesa.Visibility = Visibility.Collapsed; _p.Visibility = Visibility.Visible; _t.Text = remover ? "Removendo…" : "Instalando…"; _s.Text = "Leva poucos segundos.";
                try { await Task.Run(() => { if (remover) Instalacao.Remover(); else Instalacao.Instalar(mesa); }); await Task.Delay(500); Fim(remover); }
                catch (Exception ex) { _p.Visibility = Visibility.Collapsed; _t.Text = remover ? "Não foi possível remover" : "Não foi possível instalar"; _s.Text = ex.Message; _b.Children.Add(Botao("Fechar", Close, Painel, Gelo)); }
            }, Vermelho, Branco); ok.IsDefault = true; ok.MinWidth = 150; _b.Children.Add(ok);
            Loaded += (o, e) => ok.Focus();
        }

        void Fim(bool remover)
        {
            _p.Visibility = Visibility.Collapsed; _t.Text = remover ? "Altitude Optimizer removido" : "Tudo pronto"; _s.Text = remover ? "Você pode instalar de novo quando quiser." : "O Altitude Optimizer está no menu Iniciar.";
            if (!remover) { Button a = Botao("Abrir agora", () => { Process.Start(new ProcessStartInfo(Instalacao.Programa) { UseShellExecute = true }); Close(); }, Vermelho, Branco); a.IsDefault = true; a.Margin = new Thickness(0, 0, 10, 0); _b.Children.Add(a); }
            _b.Children.Add(Botao("Fechar", Close, Painel, Gelo));
        }

        static Button Botao(string t, Action f, Brush fundo, Brush cor)
        {
            Button b = new Button { Content = t, Background = fundo, Foreground = cor, FontWeight = FontWeights.Medium, FontSize = 15, Padding = new Thickness(22, 11, 22, 11), Cursor = Cursors.Hand };
            b.Template = (ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'><Grid><Border Background='{TemplateBinding Background}' CornerRadius='8'/><Border x:Name='L' Background='#FFFFFF' Opacity='0' CornerRadius='8'/><Border x:Name='F' BorderBrush='#FFFFFF' BorderThickness='2' CornerRadius='10' Margin='-4' Visibility='Collapsed'/><ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='Center' VerticalAlignment='Center'/></Grid><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='L' Property='Opacity' Value='0.12'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='F' Property='Visibility' Value='Visible'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
            b.Click += (o, e) => f(); return b;
        }
    }
}
