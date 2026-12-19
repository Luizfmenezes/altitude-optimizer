// Altitude Optimizer. Examina o PC e devolve só o que vale a pena resolver.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;

namespace Altitude {
    public sealed class Achado {
        public string Id, Titulo, Texto, Botao;
        public bool Grave;
        /// <summary>Resolve na hora, sem risco. Devolve o resultado para mostrar ao usuário.</summary>
        public Func<string> Resolver;
        /// <summary>Página que trata do assunto, quando a decisão é do usuário.</summary>
        public string Pagina;
        /// <summary>Endereço das Configurações do Windows ou programa a abrir.</summary>
        public string Abrir;
    }

    public static class Diagnostico {
        public static List<Achado> Examinar()
        {
            List<Achado> l = new List<Achado>();
            foreach (Func<Achado> f in new Func<Achado>[] { Discos, Espaco, Memoria, Temporarios, Monitor, TempoLigado, Energia, Inicializacao, Recomendados })
                try { Achado a = f(); if (a != null && !Preferencias.Atual.ignorados.Contains(a.Id)) l.Add(a); }
                catch (Exception ex) { Log.Erro("Diagnostico." + f.Method.Name, ex.Message, ex.StackTrace); }
            return l;
        }

        static Achado Discos()
        {
            using (ManagementObjectSearcher b = new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage", "SELECT FriendlyName, HealthStatus FROM MSFT_PhysicalDisk"))
                foreach (ManagementObject d in b.Get())
                    if (d["HealthStatus"] != null && Convert.ToInt32(d["HealthStatus"]) != 0 && Convert.ToInt32(d["HealthStatus"]) != 5)
                        return new Achado { Id = "disco", Grave = true, Titulo = Idioma.T("Um disco pode estar falhando", "A drive may be failing"), Texto = d["FriendlyName"] + Idioma.T(" avisou que tem problemas. Copie seus arquivos importantes para outro lugar.", " reported problems. Copy your important files somewhere else."), Botao = Idioma.T("Ver o disco", "See the drive"), Pagina = "hardware" };
            return null;
        }

        public static DriveInfo DiscoDoWindows { get { return new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)); } }

        static Achado Espaco()
        {
            DriveInfo d = DiscoDoWindows; double livre = d.AvailableFreeSpace / (double)d.TotalSize; if (livre > 0.12) return null;
            return new Achado { Id = "espaco", Grave = livre < 0.05, Titulo = Idioma.T("O disco do Windows está quase cheio", "The Windows drive is almost full"), Texto = Idioma.T("Restam ", "Only ") + Limpeza.Tamanho(d.AvailableFreeSpace) + Idioma.T(". Com pouco espaço, o PC fica lento e as atualizações falham.", " left. With little space, the PC slows down and updates fail."), Botao = Idioma.T("Liberar espaço", "Free up space"), Pagina = "limpeza" };
        }

        static Achado Memoria()
        {
            double uso = ModoJogo.MemoriaEmUsoGB / ModoJogo.MemoriaTotalGB; if (uso < 0.8) return null;
            return new Achado { Id = "memoria", Titulo = Idioma.T("A memória está com ", "Memory is ") + Math.Round(uso * 100) + Idioma.T("% de uso", "% full"), Texto = Idioma.T("Dá para recuperar o que os programas reservaram e não estão usando.", "You can recover what programs reserved and are not using."), Botao = Idioma.T("Limpar", "Clear"), Resolver = () => Manutencao.LimparMemoria() };
        }

        static Achado Temporarios()
        {
            long t = Limpeza.Rapidas.Sum(c => c.Medir()); if (t < 1L << 30) return null;
            return new Achado { Id = "temporarios", Titulo = Limpeza.Tamanho(t) + Idioma.T(" em arquivos que podem ser apagados", " of files that can be deleted"), Texto = Idioma.T("Sobras de instalações e caches que o Windows recria quando precisa.", "Installer leftovers and caches Windows recreates when needed."), Botao = Idioma.T("Apagar", "Delete"), Resolver = () => Limpeza.Rapida() };
        }

        static Achado Monitor()
        {
            DEVMODE atual = Modo(-1); int melhor = atual.dmDisplayFrequency;
            for (int i = 0; ; i++) { DEVMODE m; if (!Ler(i, out m)) break; if (m.dmPelsWidth == atual.dmPelsWidth && m.dmPelsHeight == atual.dmPelsHeight) melhor = Math.Max(melhor, m.dmDisplayFrequency); }
            if (atual.dmDisplayFrequency < 30 || melhor - atual.dmDisplayFrequency < 10) return null;
            return new Achado { Id = "monitor", Titulo = Idioma.T("Seu monitor aceita ", "Your monitor supports ") + melhor + " Hz", Texto = Idioma.T("Ele está em ", "It is set to ") + atual.dmDisplayFrequency + Idioma.T(" Hz. Aumentar deixa tudo mais fluido, sem custo.", " Hz. Raising it makes everything smoother, at no cost."), Botao = Idioma.T("Mudar", "Change"), Abrir = "ms-settings:display-advanced" };
        }

        static Achado TempoLigado()
        {
            double dias = GetTickCount64() / 86400000.0; if (dias < 7) return null;
            return new Achado { Id = "reiniciar", Titulo = Idioma.T("Sem reiniciar há ", "Not restarted for ") + (int)dias + Idioma.T(" dias", " days"), Texto = Idioma.T("Reiniciar resolve boa parte da lentidão. Use Reiniciar, e não Desligar.", "Restarting fixes a lot of slowness. Use Restart, not Shut down."), Botao = Idioma.T("Reiniciar", "Restart"), Abrir = "reiniciar" };
        }

        static Achado Energia()
        {
            if (Sistema.TemBateria || Novidades.PlanoAtivo != "a1841308-3541-4fab-bc81-f71556f20b4a") return null;
            return new Achado { Id = "energia", Titulo = Idioma.T("O PC está no modo economia de energia", "The PC is in power saver mode"), Texto = Idioma.T("Em PC de mesa, isso só deixa tudo mais lento.", "On a desktop PC, this only makes everything slower."), Botao = Idioma.T("Corrigir", "Fix"), Resolver = () => { Novidades.PlanoDesligar(); return Idioma.T("Plano equilibrado ligado.", "Balanced plan on."); } };
        }

        static Achado Inicializacao()
        {
            List<ItemDeInicio> itens = Partida.Listar();
            int n = itens.Count(i => i.Ligado && ConselhoInicio.De(i.Nome, i.Comando) == Conselho.PodeDesligar); if (n < 3) return null;
            return new Achado { Id = "inicializacao", Titulo = n + Idioma.T(" programas abrem com o Windows sem precisar", " programs open with Windows for no reason"), Texto = Idioma.T("Eles deixam o PC mais lento para ligar e ocupam memória o dia todo.", "They make the PC slower to start and use memory all day."), Botao = Idioma.T("Escolher", "Choose"), Pagina = "aplicativos/inicio" };
        }

        static Achado Recomendados()
        {
            int falta = Perfil.Total - Perfil.Ativos; if (falta == 0) return null;
            return new Achado { Id = "perfil", Titulo = falta + Idioma.T(falta == 1 ? " ajuste recomendado ainda não foi aplicado" : " ajustes recomendados ainda não foram aplicados", falta == 1 ? " recommended setting is not applied yet" : " recommended settings are not applied yet"), Texto = Idioma.T("Você vê a lista antes e escolhe o que entra.", "You see the list first and choose what goes in."), Botao = Idioma.T("Ver perfis", "See profiles"), Pagina = "perfis" };
        }

        // ---------------------------------------------------------------- Tela

        static DEVMODE Modo(int n) { DEVMODE m; Ler(n, out m); return m; }
        static bool Ler(int n, out DEVMODE m) { m = new DEVMODE(); m.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE)); return EnumDisplaySettings(null, n, ref m); }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DEVMODE {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra; public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels; public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency, dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplaySettingsW")] static extern bool EnumDisplaySettings(string d, int n, ref DEVMODE m);
        [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
    }

    public enum Conselho { NaoSei, PodeDesligar, DeixeLigado }

    /// <summary>Diz se um programa da inicialização costuma ser dispensável.</summary>
    public static class ConselhoInicio {
        static readonly string[] Manter = { "securityhealth", "realtek", "rtkaud", "rthdv", "synaptics", "syntp", "etdctrl", "nahimic", "waves", "intelgraphics", "igfx", "altitude", "kaspersky", "avast", "avg", "bitdefender", "malwarebytes", "eset", "vanguard", "vgtray", "easyanticheat", "faceit", "lghub", "logitech", "steelseries", "razer", "corsair", "icue", "armoury", "hyperx" };
        static readonly string[] Dispensar = { "discord", "steam", "epicgames", "spotify", "teams", "skype", "onedrive", "googledrive", "dropbox", "opera", "chrome", "edge", "brave", "ccleaner", "adobe", "acrobat", "itunes", "eadesktop", "ea app", "ubisoft", "riot", "gog", "galaxy", "battle.net", "utorrent", "bittorrent", "qbittorrent", "zoom", "slack", "telegram", "whatsapp", "java", "sunjava", "cortana", "wallpaper", "overwolf", "curseforge", "docker", "notion", "claude", "ollama", "figma", "anydesk", "lightshot", "epson", "hpseu" };

        public static Conselho De(string nome, string caminho)
        {
            string n = (nome ?? "").ToLowerInvariant(), t = n + " " + (Path.GetFileName((caminho ?? "").Trim('"').Split('"')[0]) ?? "").ToLowerInvariant();
            if (Manter.Any(t.Contains)) return Conselho.DeixeLigado;
            return Dispensar.Any(t.Contains) ? Conselho.PodeDesligar : Conselho.NaoSei;
        }
    }
}
