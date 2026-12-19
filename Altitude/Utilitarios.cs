// Altitude Optimizer. Hosts, navegadores, arquivo em uso, atividade do disco, bloqueios e OneDrive.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Altitude {
    // ==================================================================== Hosts

    public static class Hosts {
        public static readonly string Arquivo = Path.Combine(Environment.SystemDirectory, @"drivers\etc\hosts");
        const string Padrao = "# Arquivo hosts do Windows.\r\n# Cada linha liga um endereço IP a um nome: primeiro o IP, depois o nome, separados por espaço.\r\n# Linhas que começam com # são comentários.\r\n#\r\n# 127.0.0.1       localhost\r\n# ::1             localhost\r\n";

        static string[] Partes(string linha) { string t = linha.Split('#')[0].Trim(); return t.Length == 0 ? new string[0] : Regex.Split(t, @"\s+"); }
        static string[] Ler() { return File.Exists(Arquivo) ? File.ReadAllLines(Arquivo) : new string[0]; }

        /// <summary>Uma entrada por linha ativa, no formato "IP nome".</summary>
        public static List<string> Entradas { get { return Ler().Select(Partes).Where(p => p.Length > 1).Select(p => string.Join(" ", p)).ToList(); } }

        static void Escrever(string texto)
        {
            bool protegido = Protegido; if (protegido) Protegido = false;
            try
            {
                // O antivírus segura o arquivo por instantes depois de cada gravação.
                for (int i = 0; ; i++) try { File.WriteAllText(Arquivo, texto, new UTF8Encoding(false)); break; } catch (IOException) { if (i == 5) throw; System.Threading.Thread.Sleep(300); }
            }
            finally { if (protegido) Protegido = true; }
            Sistema.Rodar("ipconfig.exe", "/flushdns");
        }

        public static void Juntar(string ip, params string[] nomes)
        {
            List<string> tem = Entradas, novas = nomes.Select(n => ip + " " + n).Where(e => !tem.Contains(e, StringComparer.OrdinalIgnoreCase)).ToList(); if (novas.Count == 0) return;
            Escrever(string.Join("\r\n", Ler()).TrimEnd() + "\r\n" + string.Join("\r\n", novas) + "\r\n");
        }

        public static void Tirar(IEnumerable<string> entradas)
        {
            HashSet<string> sai = new HashSet<string>(entradas, StringComparer.OrdinalIgnoreCase); Escrever(string.Join("\r\n", Ler().Where(l => !sai.Contains(string.Join(" ", Partes(l))))).TrimEnd() + "\r\n");
        }

        public static void VoltarAoPadrao() { Escrever(Padrao); }

        public static bool Protegido
        {
            get { return File.Exists(Arquivo) && (File.GetAttributes(Arquivo) & FileAttributes.ReadOnly) != 0; }
            set { FileAttributes a = File.GetAttributes(Arquivo); File.SetAttributes(Arquivo, value ? a | FileAttributes.ReadOnly : a & ~FileAttributes.ReadOnly); }
        }
    }

    // ==================================================================== Navegadores

    public enum DadoDoNavegador { Cache, Cookies, Historico, Abas, Senhas }

    public sealed class Navegador {
        public string Nome, Processo; internal string Dados, Local; internal bool Firefox;
        public DadoDoNavegador[] Tem;
        public bool Existe { get { return Directory.Exists(Dados); } }
        public bool Aberto { get { return Process.GetProcessesByName(Processo).Length > 0; } }

        static readonly string L = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), R = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        static readonly DadoDoNavegador[] Tudo = (DadoDoNavegador[])Enum.GetValues(typeof(DadoDoNavegador));

        public static readonly Navegador[] Todos =
        {
            new Navegador { Nome = "Google Chrome", Processo = "chrome", Dados = Path.Combine(L, @"Google\Chrome\User Data"), Tem = Tudo },
            new Navegador { Nome = "Microsoft Edge", Processo = "msedge", Dados = Path.Combine(L, @"Microsoft\Edge\User Data"), Tem = Tudo },
            new Navegador { Nome = "Brave", Processo = "brave", Dados = Path.Combine(L, @"BraveSoftware\Brave-Browser\User Data"), Tem = Tudo },
            // No Firefox, o histórico e os favoritos ficam no mesmo arquivo: apagar um levaria o outro.
            new Navegador { Nome = "Mozilla Firefox", Processo = "firefox", Firefox = true, Dados = Path.Combine(R, @"Mozilla\Firefox\Profiles"), Local = Path.Combine(L, @"Mozilla\Firefox\Profiles"), Tem = new[] { DadoDoNavegador.Cache, DadoDoNavegador.Cookies } },
        };

        IEnumerable<string> Caminhos(DadoDoNavegador d)
        {
            if (Firefox)
            {
                string[] itens = d == DadoDoNavegador.Cache ? new[] { "cache2", "startupCache", "jumpListCache" } : new[] { "cookies.sqlite", "cookies.sqlite-wal", "cookies.sqlite-shm" }; string raiz = d == DadoDoNavegador.Cache ? Local : Dados;
                return Directory.Exists(raiz) ? Directory.GetDirectories(raiz).SelectMany(p => itens.Select(i => Path.Combine(p, i))) : new string[0];
            }
            string[] nomes;
            switch (d)
            {
                case DadoDoNavegador.Cache: nomes = new[] { "Cache", "Code Cache", "GPUCache", "DawnGraphiteCache", "DawnWebGPUCache", @"Service Worker\CacheStorage", @"Service Worker\ScriptCache" }; break;
                case DadoDoNavegador.Cookies: nomes = new[] { @"Network\Cookies", @"Network\Cookies-journal", "Cookies", "Cookies-journal" }; break;
                case DadoDoNavegador.Historico: nomes = new[] { "History", "History-journal", "Visited Links", "Top Sites", "Top Sites-journal" }; break;
                case DadoDoNavegador.Abas: nomes = new[] { "Sessions", "Session Storage" }; break;
                default: nomes = new[] { "Login Data", "Login Data-journal", "Login Data For Account", "Login Data For Account-journal" }; break;
            }
            // Uma pasta por pessoa: Default, Profile 1, Profile 2...
            IEnumerable<string> r = Directory.GetDirectories(Dados).Where(p => Regex.IsMatch(Path.GetFileName(p), @"^(Default|Profile \d+|Guest Profile)$")).SelectMany(p => nomes.Select(n => Path.Combine(p, n)));
            return d == DadoDoNavegador.Cache ? r.Concat(new[] { "ShaderCache", "GrShaderCache", "GraphiteDawnCache" }.Select(n => Path.Combine(Dados, n))) : r;
        }

        /// <summary>Apaga os itens escolhidos e devolve quantos bytes saíram. O que estiver em uso fica.</summary>
        public long Limpar(IEnumerable<DadoDoNavegador> quais)
        {
            long t = 0; if (!Existe) return t;
            foreach (string c in quais.SelectMany(Caminhos))
                if (Directory.Exists(c)) t += new Categoria { Pastas = new[] { c } }.Apagar();
                else try { FileInfo f = new FileInfo(c); if (f.Exists) { long n = f.Length; f.Delete(); t += n; } } catch { }
            return t;
        }
    }

    // ==================================================================== Arquivo em uso

    /// <summary>Pergunta ao Gerenciador de Reinicialização do Windows quem está com o arquivo aberto.</summary>
    public static class ArquivoEmUso {
        public static List<Process> Quem(string arquivo)
        {
            uint sessao; string chave = Guid.NewGuid().ToString("N"); int r = RmStartSession(out sessao, 0, chave); if (r != 0) throw new System.ComponentModel.Win32Exception(r);
            try
            {
                r = RmRegisterResources(sessao, 1, new[] { arquivo }, 0, null, 0, null); if (r != 0) throw new System.ComponentModel.Win32Exception(r);
                uint precisa = 0, tem = 0, motivo = 0; RM_PROCESS_INFO[] l = null;
                for (int i = 0; i < 5; i++)
                {
                    r = RmGetList(sessao, out precisa, ref tem, l, ref motivo); if (r == 0) break;
                    if (r != 234) throw new System.ComponentModel.Win32Exception(r); // 234: faltou espaço para a lista.
                    tem = precisa + 2; l = new RM_PROCESS_INFO[tem];
                }
                List<Process> p = new List<Process>(); for (int i = 0; l != null && i < tem; i++) try { p.Add(Process.GetProcessById(l[i].Process.dwProcessId)); } catch (ArgumentException) { }
                return p;
            }
            finally { RmEndSession(sessao); }
        }

        [StructLayout(LayoutKind.Sequential)] struct RM_UNIQUE_PROCESS { public int dwProcessId; public System.Runtime.InteropServices.ComTypes.FILETIME ProcessStartTime; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct RM_PROCESS_INFO {
            public RM_UNIQUE_PROCESS Process;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string strAppName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string strServiceShortName;
            public int ApplicationType; public uint AppStatus, TSSessionId; [MarshalAs(UnmanagedType.Bool)] public bool bRestartable;
        }
        [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmStartSession(out uint sessao, int f, string chave);
        [DllImport("rstrtmgr.dll")] static extern int RmEndSession(uint sessao);
        [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmRegisterResources(uint sessao, uint n, string[] arquivos, uint a, RM_UNIQUE_PROCESS[] p, uint s, string[] servicos);
        [DllImport("rstrtmgr.dll")] static extern int RmGetList(uint sessao, out uint precisa, ref uint tem, [In, Out] RM_PROCESS_INFO[] l, ref uint motivo);
    }

    // ==================================================================== Atividade do disco

    public enum TipoDeMudanca { Criado, Alterado, Apagado, Renomeado }
    public sealed class ArquivoMudado { public string Caminho; public TipoDeMudanca Tipo; public int Vezes; public DateTime Quando; }

    /// <summary>Observa uma pasta e soma as mudanças de cada arquivo. A tela consulta quando quiser.</summary>
    public sealed class Vigia : IDisposable {
        const int Maximo = 5000;
        readonly Dictionary<string, ArquivoMudado> _l = new Dictionary<string, ArquivoMudado>(StringComparer.OrdinalIgnoreCase); FileSystemWatcher _f;
        public long Total { get; private set; }
        public bool Rodando { get { return _f != null; } }

        public void Iniciar(string pasta)
        {
            Parar(); FileSystemWatcher f = new FileSystemWatcher(pasta) { IncludeSubdirectories = true, InternalBufferSize = 65536, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size };
            f.Created += (s, e) => Anotar(e.FullPath, TipoDeMudanca.Criado); f.Changed += (s, e) => Anotar(e.FullPath, TipoDeMudanca.Alterado); f.Deleted += (s, e) => Anotar(e.FullPath, TipoDeMudanca.Apagado); f.Renamed += (s, e) => Anotar(e.FullPath, TipoDeMudanca.Renomeado);
            // Mudanças demais de uma vez: alguns avisos se perdem, mas a observação segue.
            f.Error += (s, e) => { if (!(e.GetException() is InternalBufferOverflowException)) { Log.Erro("Vigia", e.GetException().Message, null); Parar(); } };
            f.EnableRaisingEvents = true; _f = f;
        }

        void Anotar(string caminho, TipoDeMudanca tipo)
        {
            lock (_l)
            {
                Total++; ArquivoMudado a; if (!_l.TryGetValue(caminho, out a)) { if (_l.Count >= Maximo) foreach (string k in _l.OrderBy(x => x.Value.Quando).Take(Maximo / 5).Select(x => x.Key).ToList()) _l.Remove(k); _l[caminho] = a = new ArquivoMudado { Caminho = caminho }; }
                a.Tipo = tipo; a.Vezes++; a.Quando = DateTime.Now;
            }
        }

        /// <summary>Cópia da lista, da mudança mais nova para a mais antiga.</summary>
        public List<ArquivoMudado> Lista(int max) { lock (_l) return _l.Values.OrderByDescending(a => a.Quando).Take(max).Select(a => new ArquivoMudado { Caminho = a.Caminho, Tipo = a.Tipo, Vezes = a.Vezes, Quando = a.Quando }).ToList(); }
        public int Arquivos { get { lock (_l) return _l.Count; } }
        public void Limpar() { lock (_l) { _l.Clear(); Total = 0; } }
        public void Parar() { FileSystemWatcher f = _f; _f = null; if (f != null) f.Dispose(); }
        public void Dispose() { Parar(); }
    }

    // ==================================================================== Bloquear programa

    /// <summary>Manda o Windows abrir o systray.exe, que sai na hora, no lugar do programa bloqueado.</summary>
    public static class Bloqueio {
        const string Chave = @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\", Marca = "AltitudeBloqueado";

        public static List<string> Lista
        {
            get
            {
                List<string> l = new List<string>(); using (RegistryKey b = Reg.Base("HKLM")) using (RegistryKey k = b.OpenSubKey(Chave.Substring(5).TrimEnd('\\')))
                    foreach (string n in k.GetSubKeyNames()) using (RegistryKey s = k.OpenSubKey(n)) if (s != null && s.GetValue(Marca) != null) l.Add(n);
                return l;
            }
        }

        public static void Bloquear(string exe) { Reg.Gravar(Chave + exe, "Debugger", "systray.exe"); Reg.Gravar(Chave + exe, Marca, 1); }
        public static void Liberar(string exe) { Reg.Apagar(Chave + exe, "Debugger"); Reg.Apagar(Chave + exe, Marca); }
    }

    // ==================================================================== Recuperar partes bloqueadas

    public sealed class ParteDoWindows {
        public string Pt, En; internal string[] Valores; internal Action Extra;
        public string Nome { get { return Idioma.T(Pt, En); } }

        const string Sis = @"Software\Microsoft\Windows\CurrentVersion\Policies\System", Exp = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", Cmd = @"Software\Policies\Microsoft\Windows\System";

        public static readonly ParteDoWindows[] Todas =
        {
            new ParteDoWindows { Pt = "Gerenciador de Tarefas", En = "Task Manager", Valores = new[] { Sis + "|DisableTaskMgr" } },
            new ParteDoWindows { Pt = "Prompt de Comando", En = "Command Prompt", Valores = new[] { Cmd + "|DisableCMD" } },
            new ParteDoWindows { Pt = "Painel de Controle", En = "Control Panel", Valores = new[] { Exp + "|NoControlPanel", Exp + "|SettingsPageVisibility", Exp + "|DisallowCpl" } },
            new ParteDoWindows { Pt = "Opções de Pasta", En = "Folder Options", Valores = new[] { Exp + "|NoFolderOptions" } },
            new ParteDoWindows { Pt = "Executar (Win+R)", En = "Run dialog (Win+R)", Valores = new[] { Exp + "|NoRun", Exp + "|NoWinKeys" } },
            new ParteDoWindows { Pt = "Menu do botão direito", En = "Right-click menu", Valores = new[] { Exp + "|NoViewContextMenu", Exp + "|NoTrayContextMenu" } },
            new ParteDoWindows { Pt = "Editor do Registro", En = "Registry Editor", Valores = new[] { Sis + "|DisableRegistryTools" } },
            new ParteDoWindows { Pt = "Firewall do Windows", En = "Windows Firewall", Valores = new string[0], Extra = Firewall },
        };

        static void Firewall()
        {
            foreach (string p in new[] { "DomainProfile", "StandardProfile", "PublicProfile" }) Reg.Apagar(@"HKLM\SOFTWARE\Policies\Microsoft\WindowsFirewall\" + p, "EnableFirewall");
            Servico.Inicio("mpssvc", 2, true); Sistema.Rodar("netsh.exe", "advfirewall set allprofiles state on");
        }

        /// <summary>Apaga a trava, para este usuário e para o PC inteiro.</summary>
        public void Recuperar()
        {
            foreach (string v in Valores) { string[] p = v.Split('|'); Reg.Apagar(@"HKCU\" + p[0], p[1]); Reg.Apagar(@"HKLM\" + p[0], p[1]); }
            if (Extra != null) Extra();
        }
    }

    // ==================================================================== OneDrive

    public static class OneDrive {
        const string Desinstalar = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\OneDriveSetup.exe";

        /// <summary>Tira o programa. Os arquivos que já estão na pasta OneDrive ficam.</summary>
        public static void Remover()
        {
            foreach (Process p in Process.GetProcessesByName("OneDrive")) using (p) try { p.Kill(); p.WaitForExit(3000); } catch { }
            List<string> c = new[] { @"HKCU\", @"HKLM\" }.Select(r => Reg.Ler(r + Desinstalar, "UninstallString") as string).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
            foreach (string d in new[] { "System32", "SysWOW64" }) { string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), d, "OneDriveSetup.exe"); if (c.Count == 0 && File.Exists(f)) c.Add("\"" + f + "\" /uninstall"); }
            if (c.Count == 0) throw new InvalidOperationException(Idioma.T("O OneDrive não está instalado.", "OneDrive is not installed."));
            foreach (string x in c) Sistema.Rodar("cmd.exe", "/s /c \"" + x + "\"");
            // Tira também o item do painel lateral do Explorador.
            foreach (string k in new[] { @"HKCR\CLSID\{018D5C66-4533-4307-9B53-224DE2ED1FE6}", @"HKCR\WOW6432Node\CLSID\{018D5C66-4533-4307-9B53-224DE2ED1FE6}" }) if (Reg.Existe(k)) try { Reg.Gravar(k, "System.IsPinnedToNameSpaceTree", 0); } catch (UnauthorizedAccessException) { }
        }

        public static void Reinstalar()
        {
            if (Winget.Caminho == null) throw new InvalidOperationException(Idioma.T("Falta o \"Instalador de Aplicativo\" da Microsoft Store.", "\"App Installer\" from the Microsoft Store is missing."));
            int r = Winget.Instalar("Microsoft.OneDrive"); if (r != 0) throw new InvalidOperationException(Idioma.T("O OneDrive não instalou (código 0x", "OneDrive did not install (code 0x") + r.ToString("X8") + ").");
        }
    }
}
