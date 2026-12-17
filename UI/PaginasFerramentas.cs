// Altitude Optimizer. Páginas de ferramentas. Port do Optimizer (hellzerg), GPL-3.0.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Optimizer;
using Forms = System.Windows.Forms;

namespace Altitude {
    // ==================================================================== Aplicativos
    public sealed class PaginaAplicativos : Pagina {
        public PaginaAplicativos() : base(Idioma.T("Aplicativos", "Apps"), Idioma.T("Instale programas da fonte oficial e remova apps que você não usa.", "Install programs from official sources and remove apps you do not use.")) { }
        protected override void Montar() { Por(new Abas().Com(Idioma.T("Instalar", "Install"), Instalar).Com(Idioma.T("Remover apps da Store", "Remove Store apps"), Remover)); }
        protected override void Atualizar() { }

        // Grupo pt | grupo en | Nome=Id do winget
        static readonly string[] Programas =
        {
            "Navegadores|Browsers|Google Chrome=Google.Chrome|Firefox=Mozilla.Firefox|Brave=Brave.Brave|Opera=Opera.Opera|Vivaldi=Vivaldi.Vivaldi|Tor Browser=TorProject.TorBrowser",
            "Conversa|Chat|Discord=Discord.Discord|Telegram=Telegram.TelegramDesktop|Signal=OpenWhisperSystems.Signal|Zoom=Zoom.Zoom|Slack=SlackTechnologies.Slack|Thunderbird=Mozilla.Thunderbird",
            "Jogos|Games|Steam=Valve.Steam|Epic Games=EpicGames.EpicGamesLauncher|EA app=ElectronicArts.EADesktop|Ubisoft Connect=Ubisoft.Connect|GOG Galaxy=GOG.Galaxy|VALORANT (Brasil)=RiotGames.Valorant.BR|Playnite=Playnite.Playnite|CurseForge=Overwolf.CurseForge",
            "Áudio e vídeo|Audio and video|VLC=VideoLAN.VLC|Spotify=Spotify.Spotify|OBS Studio=OBSProject.OBSStudio|HandBrake=HandBrake.HandBrake|Audacity=Audacity.Audacity|MPC-HC=clsid2.mpc-hc|AIMP=AIMP.AIMP|Kdenlive=KDE.Kdenlive",
            "Imagem|Images|GIMP=GIMP.GIMP.3|Inkscape=Inkscape.Inkscape|Blender=BlenderFoundation.Blender|Paint.NET=dotPDN.PaintDotNet|IrfanView=IrfanSkiljan.IrfanView|ShareX=ShareX.ShareX|Lightshot=Skillbrains.Lightshot",
            "Escritório|Office|ONLYOFFICE=ONLYOFFICE.DesktopEditors|LibreOffice=TheDocumentFoundation.LibreOffice|Obsidian=Obsidian.Obsidian|Notion=Notion.Notion|Adobe Reader=Adobe.Acrobat.Reader.64-bit|SumatraPDF=SumatraPDF.SumatraPDF",
            "Utilitários|Utilities|7-Zip=7zip.7zip|WinRAR=RARLab.WinRAR|qBittorrent=qBittorrent.qBittorrent|Everything=voidtools.Everything|PowerToys=Microsoft.PowerToys|Rufus=Rufus.Rufus|Bitwarden=Bitwarden.Bitwarden|AnyDesk=AnyDesk.AnyDesk|Tailscale=Tailscale.Tailscale|WinDirStat=WinDirStat.WinDirStat",
            "Hardware|Hardware|CPU-Z=CPUID.CPU-Z|GPU-Z=TechPowerUp.GPU-Z|HWiNFO=REALiX.HWiNFO|CrystalDiskInfo=CrystalDewWorld.CrystalDiskInfo|MSI Afterburner=Guru3D.Afterburner|DDU=Wagnardsoft.DisplayDriverUninstaller|Logitech G HUB=Logitech.GHUB|SteelSeries GG=SteelSeries.GG",
            "Desenvolvimento|Development|VS Code=Microsoft.VisualStudioCode|Notepad++=Notepad++.Notepad++|Git=Git.Git|GitHub Desktop=GitHub.GitHubDesktop|Node.js LTS=OpenJS.NodeJS.LTS|Python=Python.PythonInstallManager|Docker Desktop=Docker.DockerDesktop|Claude=Anthropic.Claude|PuTTY=PuTTY.PuTTY|WinSCP=WinSCP.WinSCP|Postman=Postman.Postman|Rustup=Rustlang.Rustup|VirtualBox=Oracle.VirtualBox",
            "Componentes|Components|Visual C++ x64=Microsoft.VCRedist.2015+.x64|Visual C++ x86=Microsoft.VCRedist.2015+.x86|.NET Desktop 8=Microsoft.DotNet.DesktopRuntime.8|Java 21=EclipseAdoptium.Temurin.21.JRE",
        };

        public static IEnumerable<string> Ids { get { return Programas.SelectMany(g => g.Split('|').Skip(2)).Select(p => p.Substring(p.IndexOf('=') + 1)); } }

        static string Winget
        {
            get
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe");
                return File.Exists(p) || new FileInfo(p).Attributes != (FileAttributes)(-1) ? p : null;
            }
        }

        /// <summary>Cartão com o ícone e o nome do programa. O cartão inteiro marca e desmarca.</summary>
        static CheckBox Programa(string nome, string id)
        {
            CheckBox c = new CheckBox { Style = (Style)Application.Current.FindResource("CartaoPrograma"), Content = nome, Tag = id, DataContext = Icone(id) };
            System.Windows.Automation.AutomationProperties.SetName(c, nome); return c;
        }

        static ImageSource Icone(string id)
        {
            using (Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("icone." + id + ".png"))
            {
                if (s == null) return null;
                BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = s; b.EndInit(); b.Freeze(); return b;
            }
        }

        UIElement Instalar()
        {
            StackPanel s = Pecas.Pilha(); List<CheckBox> todas = new List<CheckBox>();
            TextBlock log = Pecas.Texto("", "Fraco"); ProgressBar barra = new ProgressBar { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 10) };
            foreach (string g in Programas)
            {
                string[] p = g.Split('|'); WrapPanel w = new WrapPanel();
                foreach (string i in p.Skip(2)) { int e = i.IndexOf('='); CheckBox c = Programa(i.Substring(0, e), i.Substring(e + 1)); w.Children.Add(c); todas.Add(c); }
                StackPanel sec = Pecas.Secao(Idioma.T(p[0], p[1]), w); sec.Margin = new Thickness(0, 0, 0, 14); s.Children.Add(sec);
            }
            Button b = null;
            b = Pecas.BotaoTarefa(Idioma.T("Instalar selecionados", "Install selected"), async () =>
            {
                List<CheckBox> e = todas.Where(c => c.IsChecked == true).ToList();
                if (e.Count == 0) { Avisos.Mostrar(Idioma.T("Marque ao menos um programa.", "Select at least one program."), true); return; }
                if (Winget == null) { Avisos.Mostrar(Idioma.T("O winget não está pronto. Atualize o \"Instalador de Aplicativo\" na Microsoft Store.", "winget is not ready. Update \"App Installer\" in the Microsoft Store."), true); return; }
                if (!Pecas.Perguntar(Idioma.T("Instalar " + e.Count + (e.Count == 1 ? " programa?" : " programas?"), "Install " + e.Count + (e.Count == 1 ? " program?" : " programs?")), string.Join(", ", e.Select(c => (string)c.Content)) + Idioma.T(".\n\nAo continuar, você aceita os contratos de uso de cada programa.", ".\n\nBy continuing, you accept each program's license terms."), Idioma.T("Aceitar e instalar", "Accept and install"))) return;
                List<string> f = new List<string>(); barra.Visibility = Visibility.Visible; barra.Maximum = e.Count; barra.Value = 0;
                foreach (CheckBox c in e)
                {
                    string id = (string)c.Tag, nome = (string)c.Content; log.Text = Idioma.T("Instalando ", "Installing ") + nome + "…";
                    int r = await Task.Run(() => { string o; return Sistema.Rodar(Winget, "install --id " + id + " -e --source winget --silent --accept-package-agreements --accept-source-agreements --disable-interactivity", out o, 1800, Encoding.UTF8); });
                    // 0x8A15002B: já instalado, sem versão mais nova.
                    if (r == 0 || r == unchecked((int)0x8A15002B)) c.IsChecked = false; else f.Add(nome);
                    barra.Value++;
                }
                barra.Visibility = Visibility.Collapsed; log.Text = f.Count == 0 ? Idioma.T("Tudo instalado.", "Everything installed.") : Idioma.T("Não instalou: ", "Not installed: ") + string.Join(", ", f);
                Avisos.Mostrar(log.Text, f.Count > 0);
            }, "Principal");
            s.Children.Insert(0, Pecas.Pilha(Pecas.Fila(b, Pecas.Botao(Idioma.T("Limpar seleção", "Clear selection"), () => todas.ForEach(c => c.IsChecked = false))), barra, log));
            ((StackPanel)s.Children[0]).Margin = new Thickness(0, 0, 0, 14);
            return s;
        }

        UIElement Remover()
        {
            StackPanel lista = Pecas.Pilha(); CheckBox todos = Pecas.Caixa(Idioma.T("Mostrar também os apps do sistema", "Also show system apps")); Dictionary<CheckBox, UwpApp> m = new Dictionary<CheckBox, UwpApp>();
            Func<Task> carregar = async () =>
            {
                lista.Children.Clear(); m.Clear(); lista.Children.Add(Pecas.Texto(Idioma.T("Carregando…", "Loading…"), "Fraco"));
                bool t = todos.IsChecked == true; List<UwpApp> l = await Task.Run(() => UWPHelper.GetUWPApps(t)); lista.Children.Clear();
                foreach (UwpApp a in l.Where(x => t || x.IsRemovable).OrderBy(x => x.Title))
                {
                    CheckBox c = Pecas.Caixa(null); c.Content = null; c.VerticalAlignment = VerticalAlignment.Center; c.IsEnabled = a.IsRemovable; System.Windows.Automation.AutomationProperties.SetName(c, a.Title); m[c] = a;
                    Image im = new Image { Width = 28, Height = 28, Margin = new Thickness(0, 0, 12, 0), Source = Converter(a.Logo) };
                    DockPanel d = new DockPanel { Margin = new Thickness(0, 5, 0, 5), Background = Brushes.Transparent }; d.Children.Add(c); d.Children.Add(im); d.Children.Add(Pecas.Pilha(Pecas.Texto(a.Title), Pecas.Texto(a.Name, "Fraco")));
                    d.MouseLeftButtonUp += (s, e) => { if (c.IsEnabled) c.IsChecked = c.IsChecked != true; }; lista.Children.Add(d);
                }
            };
            todos.Click += async (s, e) => { try { await carregar(); } catch (Exception ex) { Pecas.Erro(ex); } };
            Button b = Pecas.BotaoTarefa(Idioma.T("Remover selecionados", "Remove selected"), async () =>
            {
                List<UwpApp> e = m.Where(x => x.Key.IsChecked == true).Select(x => x.Value).ToList(); if (e.Count == 0) { Avisos.Mostrar(Idioma.T("Marque ao menos um app.", "Select at least one app."), true); return; }
                if (!Pecas.Perguntar(Idioma.T("Remover " + e.Count + (e.Count == 1 ? " app?" : " apps?"), "Remove " + e.Count + (e.Count == 1 ? " app?" : " apps?")), string.Join(", ", e.Select(a => a.Title)) + Idioma.T(". Você pode instalar de novo pela Store.", ". You can reinstall from the Store."), Idioma.T("Remover", "Remove"))) return;
                List<string> f = await Task.Run(() => e.Where(a => !UWPHelper.UninstallUWPApp(a)).Select(a => a.Title).ToList());
                Avisos.Mostrar(f.Count == 0 ? Idioma.T("Apps removidos.", "Apps removed.") : Idioma.T("Não removeu: ", "Not removed: ") + string.Join(", ", f), f.Count > 0); await carregar();
            }, "Principal");
            Button r = Pecas.BotaoTarefa(Idioma.T("Restaurar todos", "Restore all"), async () =>
            {
                if (!Pecas.Perguntar(Idioma.T("Restaurar os apps do Windows?", "Restore the Windows apps?"), Idioma.T("Registra de novo os apps que ainda estão no disco. Pode levar alguns minutos.", "Registers again the apps still on disk. This can take a few minutes."), Idioma.T("Restaurar", "Restore"))) return;
                bool ok = await Task.Run(() => UWPHelper.RestoreAllUWPApps()); Avisos.Mostrar(ok ? Idioma.T("Apps restaurados.", "Apps restored.") : Idioma.T("Alguns apps não foram restaurados.", "Some apps were not restored."), !ok); await carregar();
            });
            carregar().ContinueWith(t => { if (t.Exception != null) Dispatcher.Invoke(() => Pecas.Erro(t.Exception)); });
            return Pecas.Pilha(Pecas.Fila(b, r, Pecas.BotaoTarefa(Idioma.T("Atualizar lista", "Refresh list"), carregar)), todos, Pecas.Cartao(lista));
        }

        static ImageSource Converter(System.Drawing.Image i)
        {
            if (i == null) return null;
            try { using (MemoryStream s = new MemoryStream()) { i.Save(s, System.Drawing.Imaging.ImageFormat.Png); s.Position = 0; BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = s; b.EndInit(); b.Freeze(); return b; } } catch { return null; }
        }
    }

    // ==================================================================== Inicialização
    public sealed class PaginaInicializacao : Pagina {
        StackPanel _l = Pecas.Pilha();
        public PaginaInicializacao() : base(Idioma.T("Inicialização", "Startup"), Idioma.T("Programas que abrem junto com o Windows.", "Programs that open with Windows.")) { }

        public sealed class Copia { public string nome, raiz, chave, valor; }

        protected override void Montar()
        {
            Por(Pecas.Fila(Pecas.Botao(Idioma.T("Atualizar", "Refresh"), Carregar), Pecas.Botao(Idioma.T("Salvar cópia", "Back up"), Salvar), Pecas.Botao(Idioma.T("Restaurar cópia", "Restore backup"), Restaurar)), Pecas.Cartao(_l, new Thickness(20, 4, 20, 4)));
            ((FrameworkElement)Corpo.Children[1]).Margin = new Thickness(0, 6, 0, 0); Carregar();
        }
        protected override void Atualizar() { Carregar(); }

        void Carregar()
        {
            _l.Children.Clear(); List<StartupItem> itens = StartupHelper.GetStartupItems(); bool p = true;
            if (itens.Count == 0) _l.Children.Add(Pecas.Linha(Idioma.T("Nenhum programa abre com o Windows.", "No program opens with Windows."), null, null, true));
            foreach (StartupItem x in itens.OrderBy(i => i.Name))
            {
                StartupItem i = x; StartupApproval.Refresh(i);
                StackPanel d = new StackPanel { Orientation = Orientation.Horizontal };
                Button local = Pecas.Botao("", () => { if (i is RegistryStartupItem) i.LocateKey(); else i.LocateFile(); }, "Discreto"); local.FontFamily = (FontFamily)FindResource("FonteIcone"); local.ToolTip = Idioma.T("Mostrar onde fica", "Show where it is"); System.Windows.Automation.AutomationProperties.SetName(local, (string)local.ToolTip);
                Button del = Pecas.Botao("", () => { if (Pecas.Perguntar(Idioma.T("Excluir " + i.Name + "?", "Delete " + i.Name + "?"), Idioma.T("O programa continua instalado, só deixa de abrir com o Windows. Para poder voltar atrás, prefira desligar a chave.", "The program stays installed, it just stops opening with Windows. To be able to go back, turn the switch off instead."), Idioma.T("Excluir", "Delete"))) { i.Remove(); Carregar(); } }, "Discreto"); del.FontFamily = local.FontFamily; del.ToolTip = Idioma.T("Excluir", "Delete"); System.Windows.Automation.AutomationProperties.SetName(del, (string)del.ToolTip);
                d.Children.Add(local); d.Children.Add(del);
                if (i.CanToggle)
                {
                    var c = Pecas.Chave(i.Name, i.Enabled); c.Margin = new Thickness(10, 0, 0, 0);
                    c.Click += (s, e) => { if (!StartupApproval.SetEnabled(i, c.IsChecked == true)) Avisos.Mostrar(Idioma.T("O Windows não deixou mudar este item.", "Windows did not allow changing this item."), true); StartupApproval.Refresh(i); c.IsChecked = i.Enabled; };
                    d.Children.Add(c);
                }
                _l.Children.Add(Pecas.Linha(i.Name, i.FileLocation, d, p)); p = false;
            }
        }

        static string Arquivo { get { return Path.Combine(CoreHelper.StartupItemsBackupFolder, "inicializacao.json"); } }

        void Salvar()
        {
            List<Copia> l = StartupHelper.GetStartupItems().OfType<RegistryStartupItem>().Select(i => new Copia { nome = i.Name, raiz = i.Hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU", chave = i.RegistrySubKey, valor = i.FileLocation }).ToList();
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

    // ==================================================================== Limpeza
    public sealed class PaginaLimpeza : Pagina {
        TextBlock _r; ListBox _l; Button _limpar; bool _lixeira;
        public PaginaLimpeza() : base(Idioma.T("Limpeza", "Cleaner"), Idioma.T("Analise primeiro. Nada é apagado até você clicar em Limpar.", "Analyze first. Nothing is deleted until you click Clean.")) { }
        public static string Tamanho(ByteSize b) { double mb = b.Bytes / 1048576.0; return mb >= 1024 ? (mb / 1024).ToString("0.0", Idioma.Cultura) + " GB" : mb.ToString("0", Idioma.Cultura) + " MB"; }
        protected override void Atualizar() { }

        protected override void Montar()
        {
            CheckBox temp = Pecas.Caixa(Idioma.T("Arquivos temporários", "Temporary files"), true), dumps = Pecas.Caixa(Idioma.T("Registros de tela azul", "Blue screen dumps"), true), erros = Pecas.Caixa(Idioma.T("Relatórios de erro", "Error reports"), true), lixo = Pecas.Caixa(Idioma.T("Lixeira", "Recycle Bin")), ie = Pecas.Caixa(Idioma.T("Cache antigo da internet", "Old internet cache"), true);
            WrapPanel w = new WrapPanel(); foreach (CheckBox c in new[] { temp, dumps, erros, ie, lixo }) { c.Width = 220; w.Children.Add(c); }
            Por(Pecas.Secao("Windows", Pecas.Cartao(w)));

            string[] nomes = { Idioma.T("Cache", "Cache"), "Cookies", Idioma.T("Histórico", "History"), Idioma.T("Sessão", "Session"), Idioma.T("Senhas salvas", "Saved passwords") };
            Func<string, int, CheckBox[]> nav = (n, q) =>
            {
                WrapPanel x = new WrapPanel(); CheckBox[] v = new CheckBox[q];
                for (int i = 0; i < q; i++) { v[i] = Pecas.Caixa(nomes[i]); v[i].Width = 150; System.Windows.Automation.AutomationProperties.SetName(v[i], n + " " + nomes[i]); x.Children.Add(v[i]); }
                _nav.Children.Add(Pecas.Linha(n, null, null, _nav.Children.Count == 0)); ((DockPanel)((Border)_nav.Children[_nav.Children.Count - 1]).Child).Children.Insert(0, x); DockPanel.SetDock(x, Dock.Bottom); return v;
            };
            CheckBox[] ch = nav("Google Chrome", 5), ed = nav("Microsoft Edge", 4), fx = nav("Mozilla Firefox", 3), br = nav("Brave", 5);
            Por(Pecas.Secao(Idioma.T("Navegadores", "Browsers"), Pecas.Cartao(_nav, new Thickness(20, 4, 20, 8))));

            _r = Pecas.Texto("", "Secao", new Thickness(0, 4, 0, 10)); _l = new ListBox { Height = 240, Visibility = Visibility.Collapsed };
            Func<CheckBox, bool> m = c => c.IsChecked == true;
            Button analisar = Pecas.BotaoTarefa(Idioma.T("Analisar", "Analyze"), async () =>
            {
                bool a = m(temp), b = m(dumps), c = m(erros), d = m(ie); _lixeira = m(lixo); bool[] h = ch.Select(m).ToArray(), e = ed.Select(m).ToArray(), f = fx.Select(m).ToArray(), g = br.Select(m).ToArray();
                _r.Text = Idioma.T("Analisando…", "Analyzing…");
                await Task.Run(() =>
                {
                    CleanHelper.PreviewCleanList.Clear(); CleanHelper.PreviewSizeToBeFreed = new ByteSize(0);
                    if (a) CleanHelper.PreviewTemp(); if (b) CleanHelper.PreviewMinidumps(); if (c) CleanHelper.PreviewErrorReports(); if (d) CleanHelper.PreviewInternetExplorerCache();
                    if (h.Any(x => x)) CleanHelper.PreviewChromeClean(h[0], h[1], h[2], h[3], h[4]); if (e.Any(x => x)) CleanHelper.PreviewEdgeClean(e[0], e[1], e[2], e[3]);
                    if (f.Any(x => x)) CleanHelper.PreviewFireFoxClean(f[0], f[1], f[2]); if (g.Any(x => x)) CleanHelper.PreviewBraveClean(g[0], g[1], g[2], g[3], g[4]);
                });
                _senhas = h[4] || g[4]; int n = CleanHelper.PreviewCleanList.Count;
                _r.Text = n == 0 && !_lixeira ? Idioma.T("Nada para limpar.", "Nothing to clean.") : Idioma.T("Até ", "Up to ") + Tamanho(CleanHelper.PreviewSizeToBeFreed) + Idioma.T(" em " + n.ToString("N0", Idioma.Cultura) + " itens", " in " + n.ToString("N0", Idioma.Cultura) + " items") + (_lixeira ? Idioma.T(", mais a Lixeira", ", plus the Recycle Bin") : "");
                _l.ItemsSource = CleanHelper.PreviewCleanList.ToArray(); _l.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed; _limpar.IsEnabled = n > 0 || _lixeira;
            }, "Principal");
            _limpar = Pecas.BotaoTarefa(Idioma.T("Limpar", "Clean"), async () =>
            {
                string aviso = Idioma.T("Os arquivos são apagados de vez, sem passar pela Lixeira.", "Files are deleted for good, without going to the Recycle Bin.") + (_senhas ? Idioma.T(" Você marcou as senhas salvas do navegador: elas serão perdidas.", " You selected saved browser passwords: they will be lost.") : "");
                if (!Pecas.Perguntar(Idioma.T("Limpar agora?", "Clean now?"), aviso, Idioma.T("Limpar", "Clean"))) return;
                long antes = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)).AvailableFreeSpace;
                await Task.Run(() => { CleanHelper.PreviewCleanList.Sort((x, y) => y.Length.CompareTo(x.Length)); CleanHelper.Clean(); if (_lixeira) CleanHelper.EmptyRecycleBin(); });
                long livre = Math.Max(0, new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)).AvailableFreeSpace - antes);
                _l.ItemsSource = null; _l.Visibility = Visibility.Collapsed; _limpar.IsEnabled = false; _r.Text = Idioma.T("Liberado: ", "Freed: ") + Tamanho(ByteSize.FromBytes(livre)) + Idioma.T(". Arquivos em uso foram mantidos.", ". Files in use were kept.");
            }); _limpar.IsEnabled = false;
            Por(Pecas.Fila(analisar, _limpar, Pecas.Botao(Idioma.T("Limpeza de Disco do Windows", "Windows Disk Cleanup"), () => Sistema.Abrir("cleanmgr.exe"))), _r, _l);
        }
        bool _senhas; readonly StackPanel _nav = Pecas.Pilha();
    }

    // ==================================================================== Rede
    public sealed class PaginaRede : Pagina {
        public PaginaRede() : base(Idioma.T("Rede e DNS", "Network and DNS"), null) { }
        protected override void Atualizar() { }
        protected override void Montar() { Por(new Abas().Com("DNS", Dns).Com(Idioma.T("Teste de conexão", "Connection test"), Teste)); }

        static readonly string[][] Provedores = { PingerHelper.CloudflareDNSv4, PingerHelper.GoogleDNSv4, PingerHelper.Quad9DNSv4, PingerHelper.OpenDNSv4, PingerHelper.AdguardDNSv4, PingerHelper.AlternateDNSv4, PingerHelper.CleanBrowsingDNSv4, PingerHelper.CleanBrowsingAdultDNSv4 };
        static readonly string[][] ProvedoresV6 = { PingerHelper.CloudflareDNSv6, PingerHelper.GoogleDNSv6, PingerHelper.Quad9DNSv6, PingerHelper.OpenDNSv6, PingerHelper.AdguardDNSv6, PingerHelper.AlternateDNSv6, PingerHelper.CleanBrowsingDNSv6, PingerHelper.CleanBrowsingAdultDNSv6 };

        UIElement Dns()
        {
            NetworkInterface[] nics = PingerHelper.GetActiveNetworkAdapters() ?? new NetworkInterface[0];
            ComboBox a = Pecas.Lista(Idioma.T("Adaptador", "Adapter"), new[] { Idioma.T("Todos os adaptadores", "All adapters") }.Concat(nics.Select(n => n.Name)), nics.Length == 1 ? 1 : 0, 320);
            ComboBox p = Pecas.Lista(Idioma.T("Servidor", "Server"), new[] { Idioma.T("Automático (do provedor)", "Automatic (from your provider)"), "Cloudflare", "Google", Idioma.T("Quad9 (bloqueia sites perigosos)", "Quad9 (blocks dangerous sites)"), "OpenDNS", Idioma.T("AdGuard (bloqueia anúncios)", "AdGuard (blocks ads)"), "Alternate DNS", "CleanBrowsing", Idioma.T("CleanBrowsing (sem conteúdo adulto)", "CleanBrowsing (no adult content)"), Idioma.T("Personalizado", "Custom") }, 0, 320);
            TextBox v4a = Pecas.Campo(Idioma.T("IPv4 preferencial", "Preferred IPv4"), 200), v4b = Pecas.Campo(Idioma.T("IPv4 alternativo", "Alternate IPv4"), 200), v6a = Pecas.Campo(Idioma.T("IPv6 preferencial", "Preferred IPv6"), 200), v6b = Pecas.Campo(Idioma.T("IPv6 alternativo", "Alternate IPv6"), 200);
            StackPanel custom = Pecas.Pilha(Pecas.Fila(v4a, v4b), Pecas.Fila(v6a, v6b)); custom.Visibility = Visibility.Collapsed; custom.Margin = new Thickness(0, 12, 0, 0);
            TextBlock atual = Pecas.Texto("", "Fraco", new Thickness(0, 0, 0, 12));
            Action ver = () => { PingerHelper.GetActiveNetworkAdapters(); atual.Text = string.Join("\n", (PingerHelper.NetworkAdapters ?? new NetworkInterface[0]).Select(n => n.Name + ": " + string.Join(", ", PingerHelper.GetDNSFromNetworkAdapter(n) ?? new string[0]))); };
            p.SelectionChanged += (s, e) => custom.Visibility = p.SelectedIndex == p.Items.Count - 1 ? Visibility.Visible : Visibility.Collapsed; ver();
            Button ok = Pecas.BotaoTarefa(Idioma.T("Aplicar", "Apply"), async () =>
            {
                int i = p.SelectedIndex, n = a.SelectedIndex; string[] q4, q6;
                if (i == p.Items.Count - 1)
                {
                    q4 = new[] { v4a.Text.Trim(), v4b.Text.Trim() }; q6 = new[] { v6a.Text.Trim(), v6b.Text.Trim() }; System.Net.IPAddress ip;
                    if (q4[0].Length == 0 || q4.Concat(q6).Any(x => x.Length > 0 && !System.Net.IPAddress.TryParse(x, out ip))) { Avisos.Mostrar(Idioma.T("Preencha ao menos o IPv4 preferencial com um endereço válido, como 1.1.1.1.", "Enter at least a valid preferred IPv4 address, such as 1.1.1.1."), true); return; }
                }
                else { q4 = i == 0 ? null : Provedores[i - 1]; q6 = i == 0 ? null : ProvedoresV6[i - 1]; }
                await Task.Run(() =>
                {
                    if (i == 0) { if (n == 0) PingerHelper.ResetDefaultDNSForAllNICs(); else PingerHelper.ResetDefaultDNS(nics[n - 1].Name); }
                    else if (n == 0) PingerHelper.SetDNSForAllNICs(q4, q6); else PingerHelper.SetDNS(nics[n - 1].Name, q4, q6);
                    PingerHelper.FlushDNSCache();
                });
                await Task.Delay(1200); ver(); Avisos.Mostrar(Idioma.T("DNS atualizado.", "DNS updated."));
            }, "Principal"); ok.Margin = new Thickness(0, 16, 0, 0);
            return Pecas.Pilha(
                Pecas.Secao(Idioma.T("Trocar o servidor DNS", "Change the DNS server"), Pecas.Cartao(Pecas.Pilha(a, new Border { Height = 10 }, p, custom, ok))),
                Pecas.Secao(Idioma.T("Em uso agora", "In use now"), Pecas.Cartao(Pecas.Pilha(atual, Pecas.Fila(Pecas.Botao(Idioma.T("Copiar", "Copy"), () => Clipboard.SetText(atual.Text)), Pecas.Botao(Idioma.T("Limpar cache de DNS", "Flush DNS cache"), () => { PingerHelper.FlushDNSCache(); Avisos.Mostrar(Idioma.T("Cache de DNS limpo.", "DNS cache flushed.")); }), Pecas.Botao(Idioma.T("Conexões de rede", "Network connections"), () => Sistema.Abrir("ncpa.cpl")))))));
        }

        UIElement Teste()
        {
            TextBox t = Pecas.Campo(Idioma.T("IP ou site, como google.com", "IP or site, such as google.com"), 340); ListBox l = new ListBox { Height = 280 }; TextBlock r = Pecas.Texto("", "Secao", new Thickness(0, 6, 0, 10)); string ip = null;
            Button b = Pecas.BotaoTarefa(Idioma.T("Testar", "Test"), async () =>
            {
                string h = t.Text.Trim(); if (h.Length == 0) { Avisos.Mostrar(Idioma.T("Digite um IP ou site.", "Enter an IP or site."), true); return; }
                l.Items.Clear(); r.Text = Idioma.T("Testando…", "Testing…"); List<long> ms = new List<long>(); ip = null;
                for (int i = 0; i < 10; i++)
                {
                    PingReply x = await Task.Run(() => PingerHelper.PingHost(h));
                    if (x != null && x.Status == IPStatus.Success) { ms.Add(x.RoundtripTime); ip = x.Address.ToString(); l.Items.Add(ip + "   " + x.RoundtripTime + " ms"); } else l.Items.Add(Idioma.T("Sem resposta", "No reply"));
                    await Task.Delay(400);
                }
                r.Text = ms.Count == 0 ? Idioma.T("O endereço não respondeu.", "The address did not reply.") : Idioma.T("Média ", "Average ") + ms.Average().ToString("0", Idioma.Cultura) + " ms, " + Idioma.T("variação ", "jitter ") + (ms.Max() - ms.Min()) + " ms, " + Idioma.T("perda ", "loss ") + (10 - ms.Count) * 10 + "%";
            }, "Principal");
            Func<string> txt = () => string.Join("\r\n", l.Items.Cast<string>()) + "\r\n" + r.Text;
            return Pecas.Pilha(Pecas.Fila(t, b), r, l, new Border { Height = 12 }, Pecas.Fila(
                Pecas.Botao(Idioma.T("Copiar IP", "Copy IP"), () => { if (ip != null) Clipboard.SetText(ip); }),
                Pecas.Botao(Idioma.T("Salvar resultado", "Save result"), () => { SaveFileDialog d = new SaveFileDialog { Filter = "TXT|*.txt", FileName = "ping.txt" }; if (d.ShowDialog() == true) File.WriteAllText(d.FileName, txt()); }),
                Pecas.Botao(Idioma.T("Consultar no Shodan", "Look up on Shodan"), () => { if (ip == null) Avisos.Mostrar(Idioma.T("Faça um teste primeiro.", "Run a test first."), true); else Sistema.Abrir("https://www.shodan.io/host/" + ip); })));
        }
    }

    // ==================================================================== Hosts
    public sealed class PaginaHosts : Pagina {
        ListBox _l = new ListBox { Height = 260, SelectionMode = SelectionMode.Extended };
        public PaginaHosts() : base("Hosts", Idioma.T("Bloqueie sites ou aponte um nome para o IP que você quiser.", "Block sites or point a name to any IP.")) { }
        protected override void Atualizar() { Carregar(); }
        void Carregar() { _l.ItemsSource = null; _l.ItemsSource = HostsHelper.GetHostsEntries(); }

        protected override void Montar()
        {
            TextBox ip = Pecas.Campo(Idioma.T("Endereço IP", "IP address"), 180), dom = Pecas.Campo(Idioma.T("Site, como exemplo.com", "Site, such as example.com"), 260); CheckBox bloq = Pecas.Caixa(Idioma.T("Bloquear este site", "Block this site"), true), www = Pecas.Caixa(Idioma.T("Incluir www", "Include www"), true);
            ip.IsEnabled = false; ip.Text = "0.0.0.0"; bloq.Click += (s, e) => { ip.IsEnabled = bloq.IsChecked != true; ip.Text = bloq.IsChecked == true ? "0.0.0.0" : ""; };
            Button add = Pecas.Botao(Idioma.T("Adicionar", "Add"), () =>
            {
                System.Net.IPAddress x; string d = Regex.Replace(dom.Text.Trim(), "^https?://", "").TrimEnd('/');
                if (!System.Net.IPAddress.TryParse(ip.Text.Trim(), out x) || !Regex.IsMatch(d, @"^[A-Za-z0-9]([A-Za-z0-9.\-]*[A-Za-z0-9])?$")) { Avisos.Mostrar(Idioma.T("Digite um IP válido e um site sem espaços.", "Enter a valid IP and a site with no spaces."), true); return; }
                HostsHelper.AddEntry(x + " " + d); if (www.IsChecked == true && !d.StartsWith("www.")) HostsHelper.AddEntry(x + " www." + d); dom.Text = ""; Carregar();
            }, "Principal");
            Por(Pecas.Secao(Idioma.T("Nova entrada", "New entry"), Pecas.Cartao(Pecas.Pilha(Pecas.Fila(dom, ip, add), Pecas.Fila(bloq, www)))));
            Por(Pecas.Secao(Idioma.T("Entradas", "Entries"), _l, new Border { Height = 12 }, Pecas.Fila(
                Pecas.Botao(Idioma.T("Excluir selecionadas", "Delete selected"), () => { List<string> e = _l.SelectedItems.Cast<string>().Select(x => x.Replace(" : ", " ")).ToList(); if (e.Count > 0) { HostsHelper.RemoveAllEntries(e); Carregar(); } }),
                Pecas.Botao(Idioma.T("Editar no Bloco de Notas", "Edit in Notepad"), () => Sistema.Abrir("notepad.exe", "\"" + HostsHelper.HostsFile + "\"")), Pecas.Botao(Idioma.T("Abrir a pasta", "Open the folder"), HostsHelper.LocateHosts),
                Pecas.Botao(Idioma.T("Voltar ao padrão", "Restore default"), () => { if (Pecas.Perguntar(Idioma.T("Voltar ao arquivo padrão?", "Restore the default file?"), Idioma.T("Todas as entradas acima serão apagadas.", "All entries above will be deleted."), Idioma.T("Voltar ao padrão", "Restore"))) { HostsHelper.RestoreDefaultHosts(); Carregar(); } }))));
            Por(Pecas.Cartao(Pecas.LinhaChave(Idioma.T("Proteger o arquivo", "Protect the file"), Idioma.T("Deixa o hosts somente leitura.", "Makes the hosts file read-only."), HostsHelper.GetReadOnly, () => HostsHelper.ReadOnly(true), () => HostsHelper.ReadOnly(false), null, null, true), new Thickness(20, 4, 20, 4)));
            Carregar();
        }
    }

    // ==================================================================== Registro
    public sealed class PaginaRegistro : Pagina {
        public PaginaRegistro() : base(Idioma.T("Registro", "Registry"), Idioma.T("Vírus e programas de bloqueio podem esconder partes do Windows. Marque o que quer recuperar.", "Viruses and lockdown tools can hide parts of Windows. Select what to bring back.")) { }
        protected override void Montar()
        {
            KeyValuePair<CheckBox, Action>[] c =
            {
                P("Gerenciador de Tarefas", "Task Manager", Utilities.EnableTaskManager), P("Prompt de Comando", "Command Prompt", Utilities.EnableCommandPrompt), P("Painel de Controle", "Control Panel", Utilities.EnableControlPanel), P("Opções de Pasta", "Folder Options", Utilities.EnableFolderOptions),
                P("Executar (Win+R)", "Run dialog (Win+R)", Utilities.EnableRunDialog), P("Menu do botão direito", "Right-click menu", Utilities.EnableContextMenu), P("Firewall do Windows", "Windows Firewall", Utilities.EnableFirewall), P("Editor do Registro", "Registry Editor", Utilities.EnableRegistryEditor)
            };
            WrapPanel w = new WrapPanel(); foreach (var x in c) { x.Key.Width = 260; w.Children.Add(x.Key); } CheckBox ex = Pecas.Caixa(Idioma.T("Reiniciar o Explorador para aplicar", "Restart Explorer to apply"), true);
            ex.Margin = new Thickness(0, 16, 0, 16); Por(Pecas.Cartao(w), ex, Pecas.Fila(Pecas.BotaoTarefa(Idioma.T("Recuperar", "Fix"), async () =>
            {
                List<Action> a = c.Where(x => x.Key.IsChecked == true).Select(x => x.Value).ToList(); if (a.Count == 0) { Avisos.Mostrar(Idioma.T("Marque ao menos um item.", "Select at least one item."), true); return; }
                bool r = ex.IsChecked == true; await Task.Run(() => { a.ForEach(f => f()); if (r) Utilities.RestartExplorer(); }); Avisos.Mostrar(Idioma.T("Itens recuperados.", "Items restored."));
            }, "Principal"), Pecas.Botao(Idioma.T("Marcar todos", "Select all"), () => { foreach (var x in c) x.Key.IsChecked = true; })));
        }
        static KeyValuePair<CheckBox, Action> P(string pt, string en, Action a) { return new KeyValuePair<CheckBox, Action>(Pecas.Caixa(Idioma.T(pt, en)), a); }
    }

    // ==================================================================== Hardware
    public sealed class PaginaHardware : Pagina {
        readonly StringBuilder _txt = new StringBuilder();
        public PaginaHardware() : base("Hardware", null) { }
        protected override void Atualizar() { }
        protected override async void Montar()
        {
            try
            {
                TextBlock c = Pecas.Texto(Idioma.T("Lendo o hardware…", "Reading hardware…"), "Fraco"); Por(c); var l = await Task.Run(() => Ler()); Corpo.Children.Remove(c);
                Por(Pecas.Fila(Pecas.Botao(Idioma.T("Copiar tudo", "Copy all"), () => { Clipboard.SetText(_txt.ToString()); Avisos.Mostrar(Idioma.T("Copiado.", "Copied.")); }), Pecas.Botao(Idioma.T("Salvar em arquivo", "Save to file"), () => { SaveFileDialog d = new SaveFileDialog { Filter = "TXT|*.txt", FileName = "hardware.txt" }; if (d.ShowDialog() == true) File.WriteAllText(d.FileName, _txt.ToString()); })), new Border { Height = 10 });
                foreach (var g in l)
                {
                    StackPanel s = Pecas.Pilha(); bool p = true; _txt.AppendLine(g.Key);
                    foreach (string[] i in g.Value)
                    {
                        string nome = i[0]; _txt.AppendLine("  " + nome + (i[1].Length > 0 ? " | " + i[1].Replace("\n", " | ") : ""));
                        Button b = Pecas.Botao("", () => Sistema.Abrir("https://www.google.com/search?q=" + Uri.EscapeDataString(nome)), "Discreto"); b.FontFamily = (FontFamily)FindResource("FonteIcone"); b.ToolTip = Idioma.T("Pesquisar no Google", "Search Google"); System.Windows.Automation.AutomationProperties.SetName(b, b.ToolTip + " " + nome);
                        s.Children.Add(Pecas.Linha(nome, i[1], b, p)); p = false;
                    }
                    if (g.Value.Count > 0) Por(Pecas.Secao(g.Key, Pecas.Cartao(s, new Thickness(20, 4, 20, 4))));
                }
            }
            catch (Exception ex) { Pecas.Erro(ex); }
        }

        static string[] I(string nome, params string[] d) { return new[] { string.IsNullOrWhiteSpace(nome) ? "–" : nome.Trim(), string.Join("\n", d.Where(x => !string.IsNullOrWhiteSpace(x) && !Regex.IsMatch(x, @":\s*$"))) }; }
        static readonly Dictionary<int, string> Ddr = new Dictionary<int, string> { { 20, "DDR" }, { 21, "DDR2" }, { 24, "DDR3" }, { 26, "DDR4" }, { 30, "LPDDR4" }, { 34, "DDR5" }, { 35, "LPDDR5" } };
        static List<System.Management.ManagementObject> Wmi(string escopo, string consulta) { using (var b = new System.Management.ManagementObjectSearcher(escopo, consulta)) return b.Get().Cast<System.Management.ManagementObject>().ToList(); }
        static string N(System.Management.ManagementObject o, string p) { object v = o == null ? null : o[p]; return v == null ? "" : v.ToString().Trim(); }
        static long L(System.Management.ManagementObject o, string p) { object v = o[p]; return v == null ? 0 : Convert.ToInt64(v); }

        /// <summary>O WMI limita a memória de vídeo a 4 GB; o registro do driver guarda o valor certo.</summary>
        static long MemoriaVideo(string nome)
        {
            const string c = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
            using (RegistryKey b = Reg.Base("HKLM")) using (RegistryKey k = b.OpenSubKey(c))
                foreach (string n in k.GetSubKeyNames().Where(x => Regex.IsMatch(x, @"^\d{4}$")))
                    using (RegistryKey s = k.OpenSubKey(n)) if (nome.Equals(s.GetValue("DriverDesc") as string, StringComparison.OrdinalIgnoreCase)) { object v = s.GetValue("HardwareInformation.qwMemorySize"); if (v is long) return (long)v; }
            return 0;
        }

        static string T(ByteSize b) { double g = b.Bytes / 1073741824.0; return g >= 1 ? g.ToString("0.#", Idioma.Cultura) + " GB" : (b.Bytes / 1048576.0).ToString("0.#", Idioma.Cultura) + " MB"; }

        static List<KeyValuePair<string, List<string[]>>> Ler()
        {
            var r = new List<KeyValuePair<string, List<string[]>>>(); Action<string, Func<IEnumerable<string[]>>> g = (n, f) => { try { r.Add(new KeyValuePair<string, List<string[]>>(n, f().ToList())); } catch (Exception ex) { Logger.LogError("Hardware." + n, ex.Message, ex.StackTrace); } };
            g(Idioma.T("Processador", "Processor"), () => Wmi(@"root\cimv2", "SELECT * FROM Win32_Processor").Select(c => I(N(c, "Name"), Idioma.T(N(c, "NumberOfCores") + " núcleos, " + N(c, "NumberOfLogicalProcessors") + " threads", N(c, "NumberOfCores") + " cores, " + N(c, "NumberOfLogicalProcessors") + " threads"), "Cache L2 " + L(c, "L2CacheSize") / 1024 + " MB, L3 " + L(c, "L3CacheSize") / 1024 + " MB", N(c, "Description"))));
            g(Idioma.T("Memória", "Memory"), () => { VirtualMemory v = IndiciumHelper.GetVM(); return Wmi(@"root\cimv2", "SELECT * FROM Win32_PhysicalMemory").Select(m => { string t; Ddr.TryGetValue((int)L(m, "SMBIOSMemoryType"), out t); long v1 = L(m, "ConfiguredClockSpeed"); return I(T(ByteSize.FromBytes(L(m, "Capacity"))) + " " + (t ?? "") + " " + (v1 > 0 ? v1 : L(m, "Speed")) + " MT/s", (N(m, "Manufacturer").Replace("Unknown", "") + " " + N(m, "PartNumber")).Trim(), N(m, "DeviceLocator")); }).Concat(new[] { I(Idioma.T("Memória virtual", "Virtual memory"), Idioma.T("Total ", "Total ") + T(v.TotalVirtualMemory) + Idioma.T(", em uso ", ", in use ") + T(v.UsedVirtualMemory)) }); });
            g(Idioma.T("Placa de vídeo", "Graphics"), () => Wmi(@"root\cimv2", "SELECT * FROM Win32_VideoController").Select(x => { long v = MemoriaVideo(N(x, "Name")); return I(N(x, "Name"), v > 0 ? Idioma.T("Memória ", "Memory ") + T(ByteSize.FromBytes(v)) : "", "Driver " + N(x, "DriverVersion"), L(x, "CurrentHorizontalResolution") > 0 ? L(x, "CurrentHorizontalResolution") + " × " + L(x, "CurrentVerticalResolution") + ", " + L(x, "CurrentRefreshRate") + " Hz" : ""); }));
            g(Idioma.T("Placa-mãe e BIOS", "Motherboard and BIOS"), () => Wmi(@"root\cimv2", "SELECT * FROM Win32_BaseBoard").Select(m => { System.Management.ManagementObject b = Wmi(@"root\cimv2", "SELECT * FROM Win32_BIOS").FirstOrDefault(); return I(N(m, "Manufacturer") + " " + N(m, "Product"), "BIOS " + N(b, "SMBIOSBIOSVersion") + ", " + N(b, "Manufacturer")); }));
            g(Idioma.T("Discos", "Drives"), () => Wmi(@"root\Microsoft\Windows\Storage", "SELECT * FROM MSFT_PhysicalDisk").Select(d => I(N(d, "FriendlyName"), T(ByteSize.FromBytes(L(d, "Size"))) + ", " + (L(d, "BusType") == 17 ? "SSD NVMe" : L(d, "MediaType") == 4 ? "SSD" : L(d, "MediaType") == 3 ? "HDD" : Idioma.T("tipo não informado", "type not reported")), Idioma.T("Saúde: ", "Health: ") + (L(d, "HealthStatus") == 0 ? Idioma.T("boa", "good") : L(d, "HealthStatus") == 1 ? Idioma.T("atenção, faça backup", "warning, back up now") : Idioma.T("ruim, faça backup", "bad, back up now")))));
            g(Idioma.T("Partições", "Volumes"), () => { IndiciumHelper.Volumes.Clear(); IndiciumHelper.Opticals.Clear(); IndiciumHelper.Removables.Clear(); IndiciumHelper.GetVolumes(); return IndiciumHelper.Volumes.Concat(IndiciumHelper.Removables).Concat(IndiciumHelper.Opticals).Select(v => I((v.DriveLetter + " " + v.Label).Trim(), T(v.FreeSpace) + Idioma.T(" livres de ", " free of ") + T(v.Capacity) + ", " + v.FileSystem)); });
            g(Idioma.T("Rede", "Network"), () => { IndiciumHelper.PhysicalAdapters.Clear(); IndiciumHelper.VirtualAdapters.Clear(); IndiciumHelper.GetNetworkAdapters(); return IndiciumHelper.PhysicalAdapters.Select(n => I(n.ProductName, n.Manufacturer, "MAC: " + n.MacAddress)); });
            g(Idioma.T("Áudio", "Audio"), () => IndiciumHelper.GetAudioDevices().Select(a => I(a.ProductName, a.Manufacturer)));
            g(Idioma.T("Teclado e mouse", "Keyboard and mouse"), () => { IndiciumHelper.Keyboards.Clear(); IndiciumHelper.PointingDevices.Clear(); IndiciumHelper.GetPeripherals(); return IndiciumHelper.Keyboards.Select(k => I(k.Name)).Concat(IndiciumHelper.PointingDevices.Select(p => I(p.Name, p.Manufacturer))); });
            return r;
        }
    }

    // ==================================================================== Integração
    public sealed class PaginaIntegracao : Pagina {
        public PaginaIntegracao() : base(Idioma.T("Integração", "Integrator"), Idioma.T("Menu da área de trabalho, comandos do Executar, PATH e fonte do Windows.", "Desktop menu, Run commands, PATH and Windows font.")) { }
        protected override void Atualizar() { }
        protected override void Montar() { Por(new Abas().Com(Idioma.T("Menus prontos", "Ready menus"), Prontos).Com(Idioma.T("Meus itens", "My items"), Itens).Com(Idioma.T("Comandos do Executar", "Run commands"), Comandos).Com("PATH", Caminhos).Com(Idioma.T("Fonte", "Font"), Fonte)); }

        UIElement Prontos()
        {
            Func<string, string, string, string, string, bool, Border> m = (pt, en, spt, sen, chave, primeira) => { string arq = chave.Replace(" ", "") + ".reg"; return Pecas.LinhaChave(Idioma.T(pt, en), Idioma.T(spt, sen), () => Reg.Existe(@"HKCR\DesktopBackground\Shell\" + chave), () => { Utilities.ImportRegistryScript(CoreHelper.ReadyMadeMenusFolder + arq); Esperar(() => Reg.Existe(@"HKCR\DesktopBackground\Shell\" + chave)); }, () => IntegratorHelper.RemoveItem(chave), null, null, primeira); };
            return Pecas.Pilha(
                Pecas.Secao(Idioma.T("Botão direito na área de trabalho", "Right-click on the desktop"), Pecas.Cartao(Pecas.Pilha(
                    m("Energia", "Power", "Desligar, reiniciar, suspender e bloquear.", "Shut down, restart, sleep and lock.", "Power Menu", true), m("Ferramentas do sistema", "System tools", "Gerenciador de Tarefas, Serviços, Registro e outras.", "Task Manager, Services, Registry and more.", "SystemTools", false),
                    m("Apps do Windows", "Windows apps", "Calculadora, Bloco de Notas, Paint e outros.", "Calculator, Notepad, Paint and more.", "WindowsApps", false), m("Atalhos do sistema", "System shortcuts", "Painel de Controle, rede, energia e outros.", "Control Panel, network, power and more.", "SystemShortcuts", false), m("Atalhos da área de trabalho", "Desktop shortcuts", "Pastas do usuário e locais comuns.", "User folders and common places.", "DesktopShortcuts", false)), new Thickness(20, 4, 20, 4))),
                Pecas.Secao(Idioma.T("Botão direito em arquivos e pastas", "Right-click on files and folders"), Pecas.Cartao(Pecas.Pilha(
                    Pecas.LinhaChave(Idioma.T("Assumir propriedade", "Take ownership"), Idioma.T("Libera arquivos que o Windows não deixa alterar.", "Unlocks files Windows will not let you change."), IntegratorHelper.TakeOwnershipExists, () => { IntegratorHelper.InstallTakeOwnership(false); Esperar(IntegratorHelper.TakeOwnershipExists); }, () => { IntegratorHelper.InstallTakeOwnership(true); Esperar(() => !IntegratorHelper.TakeOwnershipExists()); }, null, null, true),
                    Pecas.LinhaChave(Idioma.T("Abrir o Prompt aqui", "Open Command Prompt here"), null, IntegratorHelper.OpenWithCMDExists, () => { IntegratorHelper.InstallOpenWithCMD(); Esperar(IntegratorHelper.OpenWithCMDExists); }, IntegratorHelper.DeleteOpenWithCMD)), new Thickness(20, 4, 20, 4))));
        }

        static void Esperar(Func<bool> f) { for (int i = 0; i < 25 && !f(); i++) System.Threading.Thread.Sleep(200); }

        UIElement Itens()
        {
            ListBox l = new ListBox { Height = 180 }; Action c = () => l.ItemsSource = IntegratorHelper.GetDesktopItems(); c();
            ComboBox tipo = Pecas.Lista(Idioma.T("Tipo", "Type"), new[] { Idioma.T("Programa", "Program"), Idioma.T("Pasta", "Folder"), Idioma.T("Site", "Website"), Idioma.T("Arquivo", "File"), Idioma.T("Comando", "Command") }, 0, 180), pos = Pecas.Lista(Idioma.T("Posição", "Position"), new[] { Idioma.T("No topo", "Top"), Idioma.T("No meio", "Middle"), Idioma.T("No fim", "Bottom") }, 1, 180);
            TextBox nome = Pecas.Campo(Idioma.T("Nome no menu", "Name in the menu"), 250), alvo = Pecas.Campo(Idioma.T("Programa, pasta, site ou comando", "Program, folder, website or command"), 400); CheckBox shift = Pecas.Caixa(Idioma.T("Mostrar só com Shift apertado", "Show only while holding Shift"));
            Button proc = Pecas.Botao(Idioma.T("Procurar", "Browse"), () =>
            {
                if (tipo.SelectedIndex == 1) using (Forms.FolderBrowserDialog d = new Forms.FolderBrowserDialog()) { if (d.ShowDialog() == Forms.DialogResult.OK) alvo.Text = d.SelectedPath; }
                else { OpenFileDialog d = new OpenFileDialog { Filter = tipo.SelectedIndex == 0 ? "EXE|*.exe" : "*.*|*.*" }; if (d.ShowDialog() == true) alvo.Text = d.FileName; }
            });
            Button ok = Pecas.BotaoTarefa(Idioma.T("Salvar no menu", "Save to the menu"), async () =>
            {
                string n = nome.Text.Trim(), a = alvo.Text.Trim(); if (n.Length == 0 || a.Length == 0 || n.Contains("\\")) { Avisos.Mostrar(Idioma.T("Preencha o nome, sem barras, e o que abrir.", "Fill in the name, without slashes, and what to open."), true); return; }
                DesktopItemType t = (DesktopItemType)new[] { DesktopItemType.Program, DesktopItemType.Folder, DesktopItemType.Link, DesktopItemType.File, DesktopItemType.Command }[tipo.SelectedIndex]; DesktopTypePosition p = (DesktopTypePosition)pos.SelectedIndex; bool s = shift.IsChecked == true;
                await Task.Run(() =>
                {
                    string ic = ""; if (t == DesktopItemType.Program) ic = IntegratorHelper.ExtractIconFromExecutable(n, a); else if (t == DesktopItemType.Folder) ic = IntegratorHelper.FolderDefaultIcon; else if (t == DesktopItemType.Link) { if (!Regex.IsMatch(a, "^https?://")) a = "https://" + a; ic = IntegratorHelper.DownloadFavicon(a, n); }
                    IntegratorHelper.AddItem(n, a, ic, p, s, t);
                }); nome.Text = alvo.Text = ""; c(); Avisos.Mostrar(Idioma.T("Item salvo.", "Item saved."));
            }, "Principal");
            return Pecas.Pilha(Pecas.Secao(Idioma.T("Adicionar ou alterar", "Add or change"), Pecas.Cartao(Pecas.Pilha(Pecas.Fila(tipo, pos), Pecas.Fila(nome), Pecas.Fila(alvo, proc), shift, new Border { Height = 8 }, ok))),
                Pecas.Secao(Idioma.T("Itens no menu", "Items in the menu"), l, new Border { Height = 12 }, Pecas.Fila(Pecas.Botao(Idioma.T("Excluir selecionado", "Delete selected"), () => { if (l.SelectedItem != null) { IntegratorHelper.RemoveItem((string)l.SelectedItem); c(); } }), Pecas.Botao(Idioma.T("Atualizar", "Refresh"), c))));
        }

        UIElement Comandos()
        {
            ListBox l = new ListBox { Height = 240 }; Action c = () => l.ItemsSource = IntegratorHelper.GetCustomCommands(); c(); TextBox k = Pecas.Campo(Idioma.T("Palavra, como nota", "Keyword, such as note"), 200), f = Pecas.Campo(Idioma.T("Programa que ela abre", "Program it opens"), 380);
            return Pecas.Pilha(Pecas.Secao(Idioma.T("Novo comando", "New command"), Pecas.Cartao(Pecas.Pilha(Pecas.Texto(Idioma.T("Digite a palavra em Executar (Win+R) para abrir o programa.", "Type the keyword in Run (Win+R) to open the program."), "Fraco", new Thickness(0, 0, 0, 12)), Pecas.Fila(k, f, Pecas.Botao(Idioma.T("Procurar", "Browse"), () => { OpenFileDialog d = new OpenFileDialog { Filter = "EXE|*.exe" }; if (d.ShowDialog() == true) f.Text = d.FileName; })),
                Pecas.Botao(Idioma.T("Criar comando", "Create command"), () => { string p = k.Text.Trim(); if (!Regex.IsMatch(p, @"^[\w.\-]+$") || !File.Exists(f.Text.Trim())) { Avisos.Mostrar(Idioma.T("Use uma palavra sem espaços e escolha um programa que exista.", "Use a keyword with no spaces and pick an existing program."), true); return; } IntegratorHelper.CreateCustomCommand(f.Text.Trim(), p); k.Text = f.Text = ""; c(); Avisos.Mostrar(Idioma.T("Comando criado.", "Command created.")); }, "Principal")))),
                Pecas.Secao(Idioma.T("Comandos existentes", "Existing commands"), l, new Border { Height = 12 }, Pecas.Botao(Idioma.T("Excluir selecionado", "Delete selected"), () => { if (l.SelectedItem != null && Pecas.Perguntar(Idioma.T("Excluir ", "Delete ") + l.SelectedItem + "?", Idioma.T("O programa continua instalado.", "The program stays installed."), Idioma.T("Excluir", "Delete"))) { IntegratorHelper.DeleteCustomCommand((string)l.SelectedItem); c(); } })));
        }

        UIElement Caminhos()
        {
            ListBox l = new ListBox { Height = 300 }; List<string> v = IntegratorHelper.GetPathSystemVariables().ToList(); Action c = () => { l.ItemsSource = null; l.ItemsSource = v.ToArray(); }; c(); TextBox t = Pecas.Campo(Idioma.T("Nova pasta", "New folder"), 420);
            Action salvar = () => { IntegratorHelper.UpdatePathSystemVariables(v.ToArray()); IntegratorHelper.ApplyPathSystemVariables(); c(); };
            return Pecas.Pilha(Pecas.Texto(Idioma.T("Pastas em que o Windows procura programas digitados no terminal.", "Folders where Windows looks for programs typed in the terminal."), "Fraco", new Thickness(0, 0, 0, 12)), l, new Border { Height = 12 }, Pecas.Fila(t, Pecas.Botao(Idioma.T("Adicionar", "Add"), () => { string p = t.Text.Trim().Trim('"'); if (!Directory.Exists(Environment.ExpandEnvironmentVariables(p)) || p.Contains(";")) { Avisos.Mostrar(Idioma.T("Essa pasta não existe.", "That folder does not exist."), true); return; } if (!v.Contains(p, StringComparer.OrdinalIgnoreCase)) { v.Add(p); salvar(); } t.Text = ""; }, "Principal"),
                Pecas.Botao(Idioma.T("Excluir selecionada", "Delete selected"), () => { string p = l.SelectedItem as string; if (p != null && Pecas.Perguntar(Idioma.T("Tirar do PATH?", "Remove from PATH?"), p, Idioma.T("Tirar", "Remove"))) { v.Remove(p); salvar(); } })));
        }

        UIElement Fonte()
        {
            ListBox l = new ListBox { Height = 300, ItemsSource = FontHelper.GetAvailableFonts() }; Func<string> at = () => { string f = FontHelper.GetCurrentGlobalFont(); return Idioma.T("Fonte atual: ", "Current font: ") + (string.IsNullOrEmpty(f) ? "Segoe UI" : f); }; TextBlock a = Pecas.Texto(at(), "Texto", new Thickness(0, 0, 0, 12));
            return Pecas.Pilha(a, l, new Border { Height = 12 }, Pecas.Fila(Pecas.Botao(Idioma.T("Usar no Windows", "Use in Windows"), () => { string f = l.SelectedItem as string; if (f != null && Pecas.Perguntar(Idioma.T("Usar ", "Use ") + f + Idioma.T(" no Windows?", " in Windows?"), Idioma.T("Alguns textos e ícones podem ficar desalinhados.", "Some text and icons may look misaligned."), Idioma.T("Usar", "Use"))) { FontHelper.ChangeGlobalFont(f); a.Text = at(); Avisos.Reinicio(); } }, "Principal"), Pecas.Botao(Idioma.T("Voltar à Segoe UI", "Back to Segoe UI"), () => { FontHelper.RestoreDefaultGlobalFont(); a.Text = at(); Avisos.Reinicio(); })));
        }
    }

    // ==================================================================== Ferramentas
    public sealed class PaginaFerramentas : Pagina {
        DiskActivityMonitor _m;
        public PaginaFerramentas() : base(Idioma.T("Ferramentas", "Tools"), null) { }
        protected override void Montar() { Por(new Abas().Com(Idioma.T("Sistema", "System"), Sis).Com(Idioma.T("Avançado", "Advanced"), () => { StackPanel s = Pecas.Pilha(); foreach (UIElement u in Pecas.Grupos(Catalogo.Todos.Where(a => a.Aba == Aba.Avancado))) s.Children.Add(u); return s; }).Com(Idioma.T("Atividade do disco", "Disk activity"), Disco).Com(Idioma.T("Arquivo em uso", "File in use"), EmUso).Com(Idioma.T("Bloquear programa", "Block a program"), Bloquear)); }
        public override void AoFechar() { if (_m != null) _m.Dispose(); }

        UIElement Sis()
        {
            return Pecas.Cartao(Pecas.Pilha(
                Pecas.Linha(Idioma.T("Reiniciar o Explorador", "Restart Explorer"), Idioma.T("Fecha e abre de novo a barra de tarefas e as pastas.", "Closes and reopens the taskbar and folders."), Pecas.BotaoTarefa(Idioma.T("Reiniciar", "Restart"), () => Task.Run(() => Utilities.RestartExplorer())), true),
                Pecas.Linha(Idioma.T("Reiniciar em Modo de Segurança", "Restart in Safe Mode"), Idioma.T("O PC fica nesse modo até você escolher o modo normal.", "The PC stays in this mode until you choose normal mode."), Pecas.Botao(Idioma.T("Reiniciar", "Restart"), () => { if (Pecas.Perguntar(Idioma.T("Reiniciar em Modo de Segurança?", "Restart in Safe Mode?"), Idioma.T("O PC reinicia agora. Para voltar, abra este programa e escolha o modo normal.", "The PC restarts now. To go back, open this program and choose normal mode."), Idioma.T("Reiniciar", "Restart"))) LinhaDeComando.ReiniciarEm(true); })),
                Pecas.Linha(Idioma.T("Reiniciar em modo normal", "Restart in normal mode"), null, Pecas.Botao(Idioma.T("Reiniciar", "Restart"), () => { if (Pecas.Perguntar(Idioma.T("Reiniciar agora?", "Restart now?"), Idioma.T("Salve seu trabalho antes.", "Save your work first."), Idioma.T("Reiniciar", "Restart"))) LinhaDeComando.ReiniciarEm(false); })),
                Pecas.Linha(Idioma.T("Restauração do Sistema", "System Restore"), Idioma.T("Volta o Windows a um ponto salvo.", "Takes Windows back to a saved point."), Pecas.Botao(Idioma.T("Abrir", "Open"), () => Sistema.Abrir("rstrui.exe"))),
                Pecas.Linha(Idioma.T("Desinstalar o OneDrive", "Uninstall OneDrive"), Idioma.T("Remove o programa e apaga a pasta OneDrive deste PC.", "Removes the program and deletes this PC's OneDrive folder."), Pecas.BotaoTarefa(Idioma.T("Desinstalar", "Uninstall"), async () => { if (Pecas.Perguntar(Idioma.T("Desinstalar o OneDrive?", "Uninstall OneDrive?"), Idioma.T("A pasta OneDrive deste PC será apagada. O que ainda não foi enviado para a nuvem será perdido.", "This PC's OneDrive folder will be deleted. Anything not yet uploaded will be lost."), Idioma.T("Desinstalar", "Uninstall"))) { await Task.Run(() => OptimizeHelper.UninstallOneDrive()); Avisos.Mostrar(Idioma.T("OneDrive removido.", "OneDrive removed.")); } })),
                Pecas.Linha(Idioma.T("Reinstalar o OneDrive", "Reinstall OneDrive"), null, Pecas.BotaoTarefa(Idioma.T("Reinstalar", "Reinstall"), () => Task.Run(() => OptimizeHelper.InstallOneDrive())))), new Thickness(20, 4, 20, 4));
        }

        UIElement Disco()
        {
            TextBox p = Pecas.Campo(Idioma.T("Pasta a observar", "Folder to watch"), 380, Path.GetPathRoot(Environment.SystemDirectory)); ListBox l = new ListBox { Height = 320, FontSize = 12.5 }; TextBlock r = Pecas.Texto("", "Fraco", new Thickness(0, 0, 0, 10)); Button b = null; _m = new DiskActivityMonitor();
            string[] k = { Idioma.T("criado", "created"), Idioma.T("alterado", "changed"), Idioma.T("apagado", "deleted"), Idioma.T("renomeado", "renamed") };
            _m.Updated += (s, e) => { l.ItemsSource = _m.Entries.OrderByDescending(x => x.LastSeen).Take(400).Select(x => x.LastSeen.ToString("HH:mm:ss") + "   " + k[(int)x.Kind] + (x.Count > 1 ? " ×" + x.Count : "") + "   " + x.Path).ToArray(); r.Text = _m.TotalEvents.ToString("N0", Idioma.Cultura) + Idioma.T(" mudanças em ", " changes in ") + _m.Entries.Count.ToString("N0", Idioma.Cultura) + Idioma.T(" arquivos", " files"); };
            Action rot = () => b.Content = _m.Running ? Idioma.T("Parar", "Stop") : Idioma.T("Observar", "Watch"); _m.Faulted += (s, e) => rot();
            b = Pecas.Botao("", () => { if (_m.Running) _m.Stop(); else if (Directory.Exists(p.Text.Trim())) _m.Start(p.Text.Trim()); else Avisos.Mostrar(Idioma.T("Essa pasta não existe.", "That folder does not exist."), true); rot(); }, "Principal"); rot();
            return Pecas.Pilha(Pecas.Texto(Idioma.T("Mostra quais arquivos estão sendo criados, alterados e apagados.", "Shows which files are being created, changed and deleted."), "Fraco", new Thickness(0, 0, 0, 12)), Pecas.Fila(p, b, Pecas.Botao(Idioma.T("Limpar", "Clear"), () => { _m.Clear(); l.ItemsSource = null; r.Text = ""; }), Pecas.Botao(Idioma.T("Salvar", "Save"), () => { SaveFileDialog d = new SaveFileDialog { Filter = "TXT|*.txt", FileName = "disco.txt" }; if (d.ShowDialog() == true) File.WriteAllLines(d.FileName, _m.Entries.Select(x => x.LastSeen.ToString("s") + "\t" + k[(int)x.Kind] + "\t" + x.Count + "\t" + x.Path)); })), r, l);
        }

        UIElement EmUso()
        {
            TextBox p = Pecas.Campo(Idioma.T("Arquivo que não apaga ou não abre", "File that will not delete or open"), 400); StackPanel l = Pecas.Pilha(); Func<Task> ver = null;
            ver = async () =>
            {
                l.Children.Clear(); string f = p.Text.Trim().Trim('"'); if (!File.Exists(f)) { Avisos.Mostrar(Idioma.T("Escolha um arquivo que exista.", "Pick an existing file."), true); return; }
                List<Process> q = await Task.Run(() => FileHandleHelper.GetProcessesLockingFile(f)); if (q.Count == 0) l.Children.Add(Pecas.Texto(Idioma.T("Nenhum programa está usando este arquivo.", "No program is using this file.")));
                foreach (Process x in q) { Process y = x; string c = ""; try { c = y.MainModule.FileName; } catch { } l.Children.Add(Pecas.Linha(y.ProcessName, c, Pecas.BotaoTarefa(Idioma.T("Encerrar", "End"), async () => { if (!Pecas.Perguntar(Idioma.T("Encerrar ", "End ") + y.ProcessName + "?", Idioma.T("O que não foi salvo nesse programa será perdido.", "Unsaved work in that program will be lost."), Idioma.T("Encerrar", "End"))) return; y.Kill(); await Task.Delay(500); await ver(); }))); }
            };
            return Pecas.Pilha(Pecas.Texto(Idioma.T("Descobre qual programa está segurando um arquivo.", "Finds which program is holding a file."), "Fraco", new Thickness(0, 0, 0, 12)), Pecas.Fila(p, Pecas.Botao(Idioma.T("Procurar", "Browse"), () => { OpenFileDialog d = new OpenFileDialog(); if (d.ShowDialog() == true) p.Text = d.FileName; }), Pecas.BotaoTarefa(Idioma.T("Verificar", "Check"), ver, "Principal")), l);
        }

        UIElement Bloquear()
        {
            const string ifeo = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options"; StackPanel l = Pecas.Pilha(); TextBox t = Pecas.Campo(Idioma.T("Nome do executável, como jogo.exe", "Executable name, such as game.exe"), 320); Action c = null;
            string[] proibidos = { "explorer.exe", "winlogon.exe", "csrss.exe", "lsass.exe", "services.exe", "svchost.exe", "smss.exe", "wininit.exe", "userinit.exe", "dwm.exe", "altitudeoptimizer.exe", "taskkill.exe" };
            c = () =>
            {
                l.Children.Clear(); using (RegistryKey b = Reg.Base("HKLM")) using (RegistryKey k = b.OpenSubKey(ifeo)) foreach (string n in k.GetSubKeyNames()) using (RegistryKey s = k.OpenSubKey(n)) { string d = s.GetValue("Debugger") as string; if (d == null || d.IndexOf("taskkill", StringComparison.OrdinalIgnoreCase) < 0) continue; string x = n; l.Children.Add(Pecas.Linha(x, null, Pecas.Botao(Idioma.T("Liberar", "Allow"), () => { Utilities.AllowProcessToRun(x); c(); }))); }
                if (l.Children.Count == 0) l.Children.Add(Pecas.Texto(Idioma.T("Nenhum programa bloqueado.", "No blocked programs."), "Fraco"));
            }; c();
            return Pecas.Pilha(Pecas.Texto(Idioma.T("O programa fecha assim que tenta abrir.", "The program closes as soon as it tries to open."), "Fraco", new Thickness(0, 0, 0, 12)), Pecas.Fila(t, Pecas.Botao(Idioma.T("Bloquear", "Block"), () => { string n = t.Text.Trim(); if (!Regex.IsMatch(n, @"^[^\\/:*?""<>|]+\.exe$", RegexOptions.IgnoreCase)) { Avisos.Mostrar(Idioma.T("Digite só o nome, terminando em .exe.", "Enter just the name, ending in .exe."), true); return; } if (proibidos.Contains(n.ToLowerInvariant())) { Avisos.Mostrar(Idioma.T("O Windows precisa deste programa. Ele não pode ser bloqueado.", "Windows needs this program. It cannot be blocked."), true); return; } Utilities.PreventProcessFromRunning(n); t.Text = ""; c(); }, "Principal")), l);
        }
    }
}
