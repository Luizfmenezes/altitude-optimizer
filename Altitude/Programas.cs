// Altitude Optimizer. Catálogo de programas e conversa com o winget.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Altitude {
    public sealed class Programa {
        public string Nome, Id, Pt, En, GrupoPt, GrupoEn;
        public string Sobre { get { return Idioma.T(Pt, En); } }
        public string Grupo { get { return Idioma.T(GrupoPt, GrupoEn); } }
    }

    public sealed class Kit {
        public string Pt, En; public string[] Ids;
        public string Nome { get { return Idioma.T(Pt, En); } }
        public List<Programa> Programas { get { return Ids.Select(i => Catalogo2.Um(i)).Where(p => p != null).ToList(); } }
    }

    public sealed class Novidade { public string Nome, Id, De, Para; }

    /// <summary>Programas da página Aplicativos.</summary>
    public static class Catalogo2 {
        // "# grupo pt | grupo en", depois nome | id do winget | descrição pt | descrição en.
        static readonly string[] Dados =
        {
            "# Navegadores|Browsers",
            "Google Chrome|Google.Chrome|O navegador mais usado|The most used browser", "Firefox|Mozilla.Firefox|Livre e com foco em privacidade|Open and privacy focused", "Brave|Brave.Brave|Já vem com bloqueio de anúncios|Blocks ads out of the box", "Opera|Opera.Opera|Com VPN e barra de mensagens|With VPN and messaging sidebar", "Vivaldi|Vivaldi.Vivaldi|Muitas opções para personalizar|Lots of customization", "Tor Browser|TorProject.TorBrowser|Navegação anônima de verdade|Truly anonymous browsing",
            "# Conversa|Chat",
            "Discord|Discord.Discord|Voz e texto para grupos e jogos|Voice and text for groups and games", "Telegram|Telegram.TelegramDesktop|Mensagens e arquivos grandes|Messages and large files", "Signal|OpenWhisperSystems.Signal|Mensagens com privacidade máxima|Messages with maximum privacy", "Zoom|Zoom.Zoom|Reuniões por vídeo|Video meetings", "Slack|SlackTechnologies.Slack|Conversa de equipes de trabalho|Team chat for work", "Thunderbird|Mozilla.Thunderbird|Todos os seus emails em um lugar|All your email in one place",
            "# Jogos|Games",
            "Steam|Valve.Steam|A maior loja de jogos para PC|The largest PC game store", "Epic Games|EpicGames.EpicGamesLauncher|Fortnite e jogos grátis toda semana|Fortnite and free games every week", "EA app|ElectronicArts.EADesktop|EA FC, Battlefield e The Sims|EA FC, Battlefield and The Sims", "Ubisoft Connect|Ubisoft.Connect|Assassin's Creed e Rainbow Six|Assassin's Creed and Rainbow Six", "GOG Galaxy|GOG.Galaxy|Jogos sem proteção contra cópia|DRM-free games", "VALORANT (Brasil)|RiotGames.Valorant.BR|Jogo de tiro tático da Riot|Riot's tactical shooter", "Playnite|Playnite.Playnite|Junta os jogos de todas as lojas|All your stores in one library", "CurseForge|Overwolf.CurseForge|Mods para Minecraft, WoW e outros|Mods for Minecraft, WoW and more",
            "# Áudio e vídeo|Audio and video",
            "VLC|VideoLAN.VLC|Abre qualquer vídeo ou música|Plays any video or music", "Spotify|Spotify.Spotify|Música e podcasts|Music and podcasts", "OBS Studio|OBSProject.OBSStudio|Grava a tela e transmite ao vivo|Records the screen and streams live", "HandBrake|HandBrake.HandBrake|Converte e diminui vídeos|Converts and shrinks videos", "Audacity|Audacity.Audacity|Grava e edita áudio|Records and edits audio", "MPC-HC|clsid2.mpc-hc|Reprodutor de vídeo bem leve|Very light video player", "AIMP|AIMP.AIMP|Reprodutor de música|Music player", "Kdenlive|KDE.Kdenlive|Editor de vídeo gratuito|Free video editor",
            "# Imagem|Images",
            "GIMP|GIMP.GIMP.3|Editor de fotos completo|Full photo editor", "Inkscape|Inkscape.Inkscape|Logos e desenhos em vetor|Logos and vector drawings", "Blender|BlenderFoundation.Blender|Modelagem e animação 3D|3D modeling and animation", "Paint.NET|dotPDN.PaintDotNet|Entre o Paint e o Photoshop|Between Paint and Photoshop", "IrfanView|IrfanSkiljan.IrfanView|Visualizador de fotos rápido|Fast photo viewer", "ShareX|ShareX.ShareX|Captura de tela com muitos recursos|Feature-rich screenshots", "Lightshot|Skillbrains.Lightshot|Captura de tela simples|Simple screenshots",
            "# Escritório|Office",
            "ONLYOFFICE|ONLYOFFICE.DesktopEditors|Documentos iguais aos do Office|Looks and works like Office", "LibreOffice|TheDocumentFoundation.LibreOffice|Pacote de escritório gratuito|Free office suite", "Obsidian|Obsidian.Obsidian|Anotações ligadas entre si|Notes linked together", "Notion|Notion.Notion|Anotações e projetos em equipe|Notes and team projects", "Adobe Reader|Adobe.Acrobat.Reader.64-bit|Lê e assina PDF|Reads and signs PDFs", "SumatraPDF|SumatraPDF.SumatraPDF|Leitor de PDF bem leve|Very light PDF reader",
            "# Utilitários|Utilities",
            "7-Zip|7zip.7zip|Abre ZIP, RAR e 7z|Opens ZIP, RAR and 7z", "WinRAR|RARLab.WinRAR|Cria e abre arquivos RAR|Creates and opens RAR files", "qBittorrent|qBittorrent.qBittorrent|Torrents sem anúncios|Torrents with no ads", "Everything|voidtools.Everything|Acha qualquer arquivo na hora|Finds any file instantly", "PowerToys|Microsoft.PowerToys|Ferramentas extras da Microsoft|Extra tools from Microsoft", "Rufus|Rufus.Rufus|Cria pendrive de instalação|Creates install USB drives", "Bitwarden|Bitwarden.Bitwarden|Guarda suas senhas|Stores your passwords", "AnyDesk|AnyDesk.AnyDesk|Acesso remoto a outro PC|Remote access to another PC", "Tailscale|Tailscale.Tailscale|Liga seus aparelhos em rede privada|Links your devices in a private network", "WinDirStat|WinDirStat.WinDirStat|Mostra o que ocupa o disco|Shows what fills the drive",
            "# Hardware|Hardware",
            "CPU-Z|CPUID.CPU-Z|Detalhes do processador e memória|Processor and memory details", "GPU-Z|TechPowerUp.GPU-Z|Detalhes da placa de vídeo|Graphics card details", "HWiNFO|REALiX.HWiNFO|Temperaturas e sensores|Temperatures and sensors", "CrystalDiskInfo|CrystalDewWorld.CrystalDiskInfo|Saúde do SSD e do HD|SSD and hard drive health", "MSI Afterburner|Guru3D.Afterburner|Controla a placa de vídeo e mostra FPS|Tunes the graphics card and shows FPS", "DDU|Wagnardsoft.DisplayDriverUninstaller|Remove por completo o driver de vídeo|Fully removes the graphics driver", "Logitech G HUB|Logitech.GHUB|Mouses e teclados Logitech|Logitech mice and keyboards", "SteelSeries GG|SteelSeries.GG|Aparelhos SteelSeries|SteelSeries devices",
            "# Programação|Development",
            "VS Code|Microsoft.VisualStudioCode|Editor de código mais usado|The most used code editor", "Notepad++|Notepad++.Notepad++|Bloco de notas com recursos|Notepad with features", "Git|Git.Git|Controle de versões|Version control", "GitHub Desktop|GitHub.GitHubDesktop|Git sem linha de comando|Git without a command line", "Node.js LTS|OpenJS.NodeJS.LTS|JavaScript fora do navegador|JavaScript outside the browser", "Python|Python.PythonInstallManager|Linguagem Python|The Python language", "Docker Desktop|Docker.DockerDesktop|Contêineres no Windows|Containers on Windows", "Claude|Anthropic.Claude|Assistente de IA da Anthropic|Anthropic's AI assistant", "PuTTY|PuTTY.PuTTY|Acesso SSH|SSH access", "WinSCP|WinSCP.WinSCP|Envia arquivos para servidores|Sends files to servers", "Postman|Postman.Postman|Testa APIs|Tests APIs", "Rustup|Rustlang.Rustup|Linguagem Rust|The Rust language", "VirtualBox|Oracle.VirtualBox|Roda outro sistema em uma janela|Runs another system in a window",
            "# Componentes|Components",
            "Visual C++ x64|Microsoft.VCRedist.2015+.x64|Exigido por muitos jogos e programas|Required by many games and programs", "Visual C++ x86|Microsoft.VCRedist.2015+.x86|Para programas de 32 bits|For 32-bit programs", ".NET Desktop 8|Microsoft.DotNet.DesktopRuntime.8|Exigido por alguns programas|Required by some programs", "Java 21|EclipseAdoptium.Temurin.21.JRE|Para programas feitos em Java|For programs made in Java",
        };

        static List<Programa> _l;
        public static List<Programa> Todos
        {
            get
            {
                if (_l != null) return _l;
                List<Programa> l = new List<Programa>(); string[] g = null;
                foreach (string d in Dados)
                {
                    if (d.StartsWith("# ")) { g = d.Substring(2).Split('|'); continue; }
                    string[] p = d.Split('|'); l.Add(new Programa { Nome = p[0], Id = p[1], Pt = p[2], En = p[3], GrupoPt = g[0], GrupoEn = g[1] });
                }
                return _l = l;
            }
        }

        public static Programa Um(string id) { return Todos.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)); }

        public static readonly Kit[] Kits =
        {
            new Kit { Pt = "PC novo", En = "New PC", Ids = new[] { "Google.Chrome", "7zip.7zip", "VideoLAN.VLC", "ONLYOFFICE.DesktopEditors", "Microsoft.VCRedist.2015+.x64", "Microsoft.VCRedist.2015+.x86" } },
            new Kit { Pt = "Para jogar", En = "For gaming", Ids = new[] { "Valve.Steam", "EpicGames.EpicGamesLauncher", "Discord.Discord", "Guru3D.Afterburner", "Microsoft.VCRedist.2015+.x64", "Microsoft.VCRedist.2015+.x86" } },
            new Kit { Pt = "Estudo e trabalho", En = "Study and work", Ids = new[] { "Google.Chrome", "ONLYOFFICE.DesktopEditors", "SumatraPDF.SumatraPDF", "Zoom.Zoom", "Obsidian.Obsidian" } },
            new Kit { Pt = "Criar conteúdo", En = "Create content", Ids = new[] { "OBSProject.OBSStudio", "KDE.Kdenlive", "GIMP.GIMP.3", "Audacity.Audacity", "ShareX.ShareX" } },
            new Kit { Pt = "Programar", En = "Programming", Ids = new[] { "Microsoft.VisualStudioCode", "Git.Git", "GitHub.GitHubDesktop", "OpenJS.NodeJS.LTS", "Python.PythonInstallManager" } },
        };
    }

    public static class Winget {
        const string Aceites = " --accept-source-agreements --disable-interactivity";

        public static string Caminho
        {
            get
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe");
                return File.Exists(p) || new FileInfo(p).Attributes != (FileAttributes)(-1) ? p : null;
            }
        }

        /// <summary>Ids dos programas já instalados neste PC.</summary>
        public static HashSet<string> Instalados()
        {
            HashSet<string> h = new HashSet<string>(StringComparer.OrdinalIgnoreCase); if (Caminho == null) return h;
            string f = Path.Combine(Pastas.Dados, "instalados.json"), s; File.Delete(f);
            Sistema.Rodar(Caminho, "export -o \"" + f + "\" --source winget" + Aceites, out s, 60, Encoding.UTF8);
            if (!File.Exists(f)) return h;
            foreach (Match m in Regex.Matches(File.ReadAllText(f, Encoding.UTF8), "\"PackageIdentifier\"\\s*:\\s*\"([^\"]+)\"")) h.Add(m.Groups[1].Value);
            File.Delete(f); return h;
        }

        /// <summary>Nomes da lista de programas do Windows. Pega o que foi instalado fora do winget.</summary>
        public static bool TemPeloNome(string nome, IEnumerable<string> lista) { Regex r = new Regex("^" + Regex.Escape(nome) + @"(\s+\(.*|\s+v?\d.*)?$", RegexOptions.IgnoreCase); return lista.Any(r.IsMatch); }

        public static List<string> NomesNoWindows()
        {
            List<string> l = new List<string>(); const string d = @"\Microsoft\Windows\CurrentVersion\Uninstall";
            foreach (string c in new[] { @"HKLM|SOFTWARE" + d, @"HKLM|SOFTWARE\WOW6432Node" + d, @"HKCU|Software" + d })
                using (RegistryKey b = Reg.Base(c.Substring(0, 4))) using (RegistryKey k = b.OpenSubKey(c.Substring(5)))
                    if (k != null) foreach (string n in k.GetSubKeyNames()) using (RegistryKey s = k.OpenSubKey(n)) { string v = s == null ? null : s.GetValue("DisplayName") as string; if (!string.IsNullOrWhiteSpace(v)) l.Add(v.Trim()); }
            return l;
        }

        /// <summary>0 certo; outro número é o código de erro do winget.</summary>
        public static int Instalar(string id)
        {
            string o; int r = Sistema.Rodar(Caminho, "install --id " + id + " -e --source winget --silent --accept-package-agreements" + Aceites, out o, 1800, Encoding.UTF8);
            // 0x8A15002B: já instalado, sem versão mais nova.
            return r == unchecked((int)0x8A15002B) ? 0 : r;
        }

        public static int Atualizar(string id) { string o; return Sistema.Rodar(Caminho, "upgrade --id " + id + " -e --source winget --silent --accept-package-agreements" + Aceites, out o, 1800, Encoding.UTF8); }

        public static List<Novidade> Novas()
        {
            string s; Sistema.Rodar(Caminho, "upgrade --source winget" + Aceites, out s, 120, Encoding.UTF8); return Ler(s);
        }

        /// <summary>
        /// Lê a tabela do "winget upgrade". As três últimas palavras são id, versão atual e versão nova,
        /// em qualquer idioma. O nome pode ter espaços e fica no começo.
        /// </summary>
        public static List<Novidade> Ler(string saida)
        {
            List<Novidade> l = new List<Novidade>(); bool dentro = false;
            foreach (string bruta in saida.Split('\n'))
            {
                string t = bruta.Substring(bruta.TrimEnd('\r').LastIndexOf('\r') + 1).Trim();
                if (Regex.IsMatch(t, "^-{10,}$")) { dentro = true; continue; }
                if (!dentro || t.Length == 0) continue;
                Match m = Regex.Match(t, @"^(?<n>.+?)\s+(?<id>[^\s.]+(\.[^\s.]+)+)\s+(?<de>(<\s)?\S+)\s+(?<para>\S*\d\S*)$");
                if (m.Success && m.Groups["id"].Value.IndexOf('…') < 0 && !l.Any(x => x.Id == m.Groups["id"].Value)) l.Add(new Novidade { Nome = m.Groups["n"].Value, Id = m.Groups["id"].Value, De = m.Groups["de"].Value, Para = m.Groups["para"].Value });
            }
            return l;
        }
    }
}
