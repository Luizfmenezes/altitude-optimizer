// Altitude Optimizer. Limpeza, memória, reparo do Windows e teste de DNS.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Altitude {
    public static class Versao {
        public const string Atual = "2.0";
        public const string Pagina = "https://github.com/Luizfmenezes/altitude-optimizer";

        /// <summary>Versão mais nova publicada, ou nulo se esta já é a última.</summary>
        public static string Nova()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/Luizfmenezes/altitude-optimizer/releases/latest");
            r.UserAgent = "AltitudeOptimizer"; r.Timeout = 15000; r.Accept = "application/vnd.github+json";
            using (WebResponse w = r.GetResponse()) using (StreamReader s = new StreamReader(w.GetResponseStream(), Encoding.UTF8))
            {
                object o; new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(s.ReadToEnd()).TryGetValue("tag_name", out o);
                System.Version la, aqui; string t = ((string)o ?? "").TrimStart('v', 'V');
                return System.Version.TryParse(t, out la) && System.Version.TryParse(Atual, out aqui) && la > aqui ? t : null;
            }
        }
    }

    // ==================================================================== Limpeza

    public sealed class Categoria {
        public string Id, Pt, En, SobrePt, SobreEn;
        /// <summary>Pastas e o tempo mínimo, em dias, para um arquivo poder ser apagado.</summary>
        internal string[] Pastas = new string[0]; internal int Dias; internal string Filtro = "*";
        internal Func<long> MedirEspecial, ApagarEspecial;
        public string Nome { get { return Idioma.T(Pt, En); } }
        public string Sobre { get { return Idioma.T(SobrePt, SobreEn); } }

        public long Medir()
        {
            if (MedirEspecial != null) return MedirEspecial();
            long t = 0; foreach (FileInfo f in Arquivos()) try { t += f.Length; } catch { }
            return t;
        }

        /// <summary>Apaga o que puder e devolve quantos bytes saíram. Arquivos em uso ficam.</summary>
        public long Apagar()
        {
            if (ApagarEspecial != null) return ApagarEspecial();
            long t = 0;
            foreach (FileInfo f in Arquivos()) try { long n = f.Length; if (f.IsReadOnly) f.IsReadOnly = false; f.Delete(); t += n; } catch { }
            if (Filtro == "*") foreach (string p in Pastas) Vazias(new DirectoryInfo(p), false);
            return t;
        }

        bool Velho(FileSystemInfo f) { DateTime limite = DateTime.UtcNow.AddDays(-Dias); return Dias == 0 || f.LastWriteTimeUtc < limite && f.CreationTimeUtc < limite; }

        IEnumerable<FileInfo> Arquivos()
        {
            Stack<DirectoryInfo> fila = new Stack<DirectoryInfo>(Pastas.Where(Directory.Exists).Select(p => new DirectoryInfo(p)));
            while (fila.Count > 0)
            {
                DirectoryInfo d = fila.Pop(); FileInfo[] fs; DirectoryInfo[] ds;
                try { fs = d.GetFiles(Filtro); ds = Filtro == "*" ? d.GetDirectories() : new DirectoryInfo[0]; } catch { continue; }
                foreach (FileInfo f in fs) if (Velho(f)) yield return f;
                // Um atalho de pasta pode apontar para os arquivos do usuário. Nunca entra nele.
                foreach (DirectoryInfo x in ds) if ((x.Attributes & FileAttributes.ReparsePoint) == 0) fila.Push(x);
            }
        }

        void Vazias(DirectoryInfo d, bool apagar)
        {
            try
            {
                if (!d.Exists) return;
                foreach (DirectoryInfo x in d.GetDirectories()) if ((x.Attributes & FileAttributes.ReparsePoint) == 0) Vazias(x, true);
                if (apagar && Velho(d) && !d.EnumerateFileSystemInfos().Any()) d.Delete();
            }
            catch { }
        }
    }

    public static class Limpeza {
        static readonly string Win = Environment.GetFolderPath(Environment.SpecialFolder.Windows), Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Comum = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

        public static readonly Categoria[] Todas =
        {
            new Categoria { Id = "temp", Pt = "Arquivos temporários", En = "Temporary files", SobrePt = "Sobras de programas e instalações com mais de um dia.", SobreEn = "Leftovers from programs and installers, older than one day.", Pastas = new[] { Path.GetTempPath(), Path.Combine(Win, "Temp") }, Dias = 1 },
            new Categoria { Id = "atualizacoes", Pt = "Instaladores antigos de atualização", En = "Old update installers", SobrePt = "Baixados há mais de dez dias. As atualizações já instaladas continuam.", SobreEn = "Downloaded over ten days ago. Installed updates stay.", Pastas = new[] { Path.Combine(Win, @"SoftwareDistribution\Download"), Path.Combine(Win, @"ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache") }, Dias = 10 },
            new Categoria { Id = "erros", Pt = "Relatórios de erro", En = "Error reports", SobrePt = "Registros de programas que travaram e de telas azuis.", SobreEn = "Records of crashed programs and blue screens.", Pastas = new[] { Path.Combine(Local, @"Microsoft\Windows\WER"), Path.Combine(Comum, @"Microsoft\Windows\WER\ReportArchive"), Path.Combine(Comum, @"Microsoft\Windows\WER\ReportQueue"), Path.Combine(Win, "Minidump"), Path.Combine(Local, "CrashDumps") } },
            new Categoria { Id = "shaders", Pt = "Cache de vídeo", En = "Graphics cache", SobrePt = "O Windows recria sozinho. O primeiro carregamento de um jogo pode demorar mais.", SobreEn = "Windows recreates it. The first load of a game may take longer.", Pastas = new[] { Path.Combine(Local, "D3DSCache") }, Dias = 7 },
            new Categoria { Id = "lixeira", Pt = "Lixeira", En = "Recycle Bin", SobrePt = "Apaga de vez o que está na Lixeira. Confira antes se não há nada importante.", SobreEn = "Deletes what is in the Recycle Bin for good. Check it first.", MedirEspecial = TamanhoLixeira, ApagarEspecial = () => { long n = TamanhoLixeira(); SHEmptyRecycleBin(IntPtr.Zero, null, 7); return n; } },
        };

        /// <summary>O que pode sair sem perguntar: nada aqui é arquivo do usuário.</summary>
        public static IEnumerable<Categoria> Rapidas { get { return Todas.Where(c => c.Id != "lixeira" && c.Id != "shaders"); } }

        public static string Tamanho(long b)
        {
            double mb = b / 1048576.0;
            return mb >= 1024 ? (mb / 1024).ToString("0.0", Idioma.Cultura) + " GB" : mb >= 1 || b == 0 ? mb.ToString("0", Idioma.Cultura) + " MB" : "1 MB";
        }

        public static long Apagar(IEnumerable<Categoria> quais)
        {
            long t = 0; foreach (Categoria c in quais.ToList()) t += c.Apagar();
            Preferencias.Atual.ultimaLimpeza = DateTime.Now.ToString("yyyy-MM-dd HH:mm"); Preferencias.Salvar();
            if (t > 0) Historico.Acao("Limpeza: " + Tamanho(t) + " apagados", "Cleanup: " + Tamanho(t) + " deleted");
            return t;
        }

        public static string Rapida()
        {
            long t = Apagar(Rapidas);
            return t == 0 ? Idioma.T("Os arquivos que restam estão em uso.", "The remaining files are in use.") : Tamanho(t) + Idioma.T(" liberados.", " freed.");
        }

        const string Tarefa = "Altitude Optimizer Limpeza";
        public static bool Semanal { get { return Preferencias.Atual.limpezaSemanal; } }

        public static void DefinirSemanal(bool sim)
        {
            Sistema.TarefaAoEntrar(Tarefa, sim ? "/limpeza=semanal" : null, "0005:00");
            Preferencias.Atual.limpezaSemanal = sim; Preferencias.Salvar();
        }

        /// <summary>Chamada ao entrar no Windows. Só limpa se a última limpeza tem mais de seis dias.</summary>
        public static bool HoraDaSemanal
        {
            get { DateTime d; return !DateTime.TryParse(Preferencias.Atual.ultimaLimpeza, out d) || (DateTime.Now - d).TotalDays > 6; }
        }

        static long TamanhoLixeira() { SHQUERYRBINFO i = new SHQUERYRBINFO(); i.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)); return SHQueryRecycleBin(null, ref i) == 0 ? i.i64Size : 0; }
        [StructLayout(LayoutKind.Sequential)] struct SHQUERYRBINFO { public int cbSize; public long i64Size, i64NumItems; }
        // 7: sem confirmar, sem janela e sem som.
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHEmptyRecycleBinW")] static extern int SHEmptyRecycleBin(IntPtr h, string raiz, uint opcoes);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHQueryRecycleBinW")] static extern int SHQueryRecycleBin(string raiz, ref SHQUERYRBINFO i);
    }

    // ==================================================================== Memória e programas abertos

    public sealed class ProgramaAberto { public string Processo, Nome, Caminho; public long Bytes; public int Quantos; }

    public static class Manutencao {
        /// <summary>Recupera memória parada e devolve quantos MB a mais ficaram livres.</summary>
        public static int LiberarMemoria()
        {
            int antes = ModoJogo.MemoriaLivreMB;
            if (!ModoJogo.LimparMemoria(true)) throw new InvalidOperationException(Idioma.T("O Windows não deixou limpar a memória.", "Windows did not allow clearing memory."));
            System.Threading.Thread.Sleep(600);
            return Math.Max(0, ModoJogo.MemoriaLivreMB - antes);
        }

        public static string LimparMemoria() { return Frase(LiberarMemoria()); }
        public static string Frase(int mb) { return mb < 50 ? Idioma.T("A memória já estava limpa.", "Memory was already clear.") : Limpeza.Tamanho((long)mb << 20) + Idioma.T(" de memória liberados.", " of memory freed."); }

        static readonly Dictionary<string, string> Nomes = new Dictionary<string, string>();

        /// <summary>Programas do usuário, do mais pesado para o mais leve. O que é do Windows fica de fora.</summary>
        public static List<ProgramaAberto> Abertos()
        {
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\"; int eu = Process.GetCurrentProcess().Id;
            Dictionary<string, ProgramaAberto> m = new Dictionary<string, ProgramaAberto>(StringComparer.OrdinalIgnoreCase);
            foreach (Process p in Process.GetProcesses())
                using (p)
                {
                    try
                    {
                        if (p.Id == eu || p.Id < 5) continue;
                        ProgramaAberto a;
                        if (!m.TryGetValue(p.ProcessName, out a))
                        {
                            string c = ModoJogo.Caminho(p.Id); if (c == null || c.StartsWith(win, StringComparison.OrdinalIgnoreCase) || c.IndexOf("\\Windows Defender\\", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                            m[p.ProcessName] = a = new ProgramaAberto { Processo = p.ProcessName, Nome = Nome(p.ProcessName, c), Caminho = c };
                        }
                        a.Bytes += p.WorkingSet64; a.Quantos++;
                    }
                    catch { }
                }
            return m.Values.OrderByDescending(a => a.Bytes).ToList();
        }

        static string Nome(string processo, string caminho)
        {
            lock (Nomes)
            {
                string n; if (Nomes.TryGetValue(caminho, out n)) return n;
                try { n = FileVersionInfo.GetVersionInfo(caminho).FileDescription; } catch { }
                return Nomes[caminho] = string.IsNullOrWhiteSpace(n) || n.Length > 40 ? processo : n.Trim();
            }
        }

        /// <summary>Pede para o programa fechar, como se o usuário clicasse no X. Verdadeiro se ele saiu.</summary>
        public static bool Fechar(string processo)
        {
            Process[] l = Process.GetProcessesByName(processo); bool pediu = false;
            foreach (Process p in l) try { if (p.MainWindowHandle != IntPtr.Zero) pediu |= p.CloseMainWindow(); } catch { }
            for (int i = 0; pediu && i < 16; i++) { System.Threading.Thread.Sleep(250); if (Process.GetProcessesByName(processo).Length == 0) return true; }
            return Process.GetProcessesByName(processo).Length == 0;
        }

        public static void Encerrar(string processo) { foreach (Process p in Process.GetProcessesByName(processo)) try { p.Kill(); } catch { } System.Threading.Thread.Sleep(500); }

        // ---------------------------------------------------------------- Reparo do Windows

        /// <summary>Confere e conserta os arquivos do Windows. Devolve verdadeiro se tudo terminou bem.</summary>
        public static bool RepararWindows(Action<string, double> andamento)
        {
            string a = Idioma.T("Conferindo a cópia de segurança do Windows", "Checking the Windows component store"), b = Idioma.T("Conferindo os arquivos do Windows", "Checking Windows files"), s;
            andamento(a, 0);
            int r1 = Sistema.Rodar("dism.exe", "/online /cleanup-image /restorehealth", out s, 3600, null, l => Porcento(l, p => andamento(a, p / 2)));
            andamento(b, 50);
            // O sfc escreve em UTF-16.
            int r2 = Sistema.Rodar("sfc.exe", "/scannow", out s, 3600, Encoding.Unicode, l => Porcento(l, p => andamento(b, 50 + p / 2)));
            Historico.Acao("Arquivos do Windows conferidos", "Windows files checked");
            if (r1 != 0) Log.Erro("Reparo.dism", "código " + r1, ""); if (r2 != 0) Log.Erro("Reparo.sfc", "código " + r2 + " " + s, "");
            return r1 == 0 && r2 == 0;
        }

        static void Porcento(string linha, Action<double> f)
        {
            Match m = Regex.Match(linha ?? "", @"(\d{1,3})([.,]\d+)?\s*%"); if (m.Success) f(Math.Min(100, double.Parse(m.Groups[1].Value)));
        }

        public static void RepararInternet()
        {
            string f = ""; foreach (string c in new[] { "ipconfig.exe|/flushdns", "netsh.exe|winsock reset", "netsh.exe|int ip reset", "netsh.exe|winhttp reset proxy" })
            {
                string[] p = c.Split('|'); string s; int r = Sistema.Rodar(p[0], p[1], out s);
                // O "int ip reset" devolve 1 quando uma das chaves é protegida; o resto foi refeito.
                if (r != 0 && p[1] != "int ip reset") f += p[1] + " (" + r + ") ";
            }
            Historico.Acao("Configurações de rede refeitas", "Network settings rebuilt");
            if (f.Length > 0) throw new InvalidOperationException(Idioma.T("O Windows recusou: ", "Windows refused: ") + f.Trim());
        }
    }

    // ==================================================================== DNS

    public sealed class ServidorDns {
        public string Id, Nome, SobrePt, SobreEn; public string[] V4, V6;
        public string Sobre { get { return Idioma.T(SobrePt, SobreEn); } }
    }

    public static class Dns {
        public static readonly ServidorDns[] Servidores =
        {
            new ServidorDns { Id = "cloudflare", Nome = "Cloudflare", SobrePt = "Costuma ser o mais rápido. Não guarda o que você acessa.", SobreEn = "Usually the fastest. Does not keep what you visit.", V4 = new[] { "1.1.1.1", "1.0.0.1" }, V6 = new[] { "2606:4700:4700::1111", "2606:4700:4700::1001" } },
            new ServidorDns { Id = "google", Nome = "Google", SobrePt = "Estável e fácil de lembrar.", SobreEn = "Stable and easy to remember.", V4 = new[] { "8.8.8.8", "8.8.4.4" }, V6 = new[] { "2001:4860:4860::8888", "2001:4860:4860::8844" } },
            new ServidorDns { Id = "quad9", Nome = "Quad9", SobrePt = "Bloqueia sites conhecidos por golpes e vírus.", SobreEn = "Blocks sites known for scams and malware.", V4 = new[] { "9.9.9.9", "149.112.112.112" }, V6 = new[] { "2620:fe::fe", "2620:fe::9" } },
            new ServidorDns { Id = "adguard", Nome = "AdGuard", SobrePt = "Bloqueia anúncios em todos os programas.", SobreEn = "Blocks ads in every program.", V4 = new[] { "94.140.14.14", "94.140.15.15" }, V6 = new[] { "2a10:50c0::ad1:ff", "2a10:50c0::ad2:ff" } },
            new ServidorDns { Id = "opendns", Nome = "OpenDNS", SobrePt = "Da Cisco. Bloqueia páginas falsas.", SobreEn = "From Cisco. Blocks fake pages.", V4 = new[] { "208.67.222.222", "208.67.220.220" }, V6 = new[] { "2620:119:35::35", "2620:119:53::53" } },
            new ServidorDns { Id = "familia", Nome = "CleanBrowsing", SobrePt = "Para crianças. Bloqueia conteúdo adulto e força a busca segura.", SobreEn = "For children. Blocks adult content and forces safe search.", V4 = new[] { "185.228.168.168", "185.228.169.168" }, V6 = new[] { "2a0d:2a00:1::", "2a0d:2a00:2::" } },
        };

        /// <summary>Placas com internet, com fio ou sem fio.</summary>
        public static List<NetworkInterface> Placas()
        {
            return NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && (n.NetworkInterfaceType == NetworkInterfaceType.Ethernet || n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 || n.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet)
                && n.GetIPProperties().GatewayAddresses.Any(g => g.Address != null && !g.Address.Equals(IPAddress.Any))).ToList();
        }

        public static string[] EmUso(NetworkInterface n) { return n.GetIPProperties().DnsAddresses.Select(a => a.ToString()).ToArray(); }

        /// <summary>Servidor escolhido à mão no registro; vazio quando é o automático do provedor.</summary>
        static bool Fixo(NetworkInterface n) { string v = Reg.Ler(@"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\" + n.Id, "NameServer") as string; return !string.IsNullOrWhiteSpace(v); }

        /// <summary>"auto", o id de um servidor da lista ou "outro".</summary>
        public static string Atual()
        {
            NetworkInterface n = Placas().FirstOrDefault(); if (n == null || !Fixo(n)) return "auto";
            string[] d = EmUso(n); ServidorDns s = Servidores.FirstOrDefault(x => d.Contains(x.V4[0])); return s == null ? "outro" : s.Id;
        }

        static void Netsh(string a) { string s; int r = Sistema.Rodar("netsh.exe", a, out s, 30); if (r != 0) throw new InvalidOperationException(s.Trim()); }

        public static void Aplicar(IEnumerable<NetworkInterface> placas, string[] v4, string[] v6)
        {
            foreach (NetworkInterface n in placas)
            {
                string q = "\"" + n.Name + "\"";
                if (v4 == null) { Netsh("interface ipv4 set dnsservers name=" + q + " source=dhcp"); try { Netsh("interface ipv6 set dnsservers name=" + q + " source=dhcp"); } catch { } continue; }
                Netsh("interface ipv4 set dnsservers name=" + q + " source=static address=" + v4[0] + " validate=no");
                if (v4.Length > 1 && v4[1].Length > 0) Netsh("interface ipv4 add dnsservers name=" + q + " address=" + v4[1] + " index=2 validate=no");
                // Sem IPv6 na placa, estes comandos falham e não fazem falta.
                if (v6 != null && v6.Length > 0 && v6[0].Length > 0)
                    try { Netsh("interface ipv6 set dnsservers name=" + q + " source=static address=" + v6[0] + " validate=no"); if (v6.Length > 1 && v6[1].Length > 0) Netsh("interface ipv6 add dnsservers name=" + q + " address=" + v6[1] + " index=2 validate=no"); } catch { }
            }
            Sistema.Rodar("ipconfig.exe", "/flushdns");
        }

        /// <summary>Tempo de resposta em ms: a mediana de cinco consultas reais. Nulo se não respondeu.</summary>
        public static int? Medir(string servidor)
        {
            List<double> t = new List<double>(); string[] nomes = { "www.google.com", "www.youtube.com", "www.wikipedia.org", "www.microsoft.com", "www.mercadolivre.com.br" };
            foreach (string n in nomes)
                try
                {
                    using (UdpClient u = new UdpClient(AddressFamily.InterNetwork))
                    {
                        u.Client.ReceiveTimeout = 1200; byte[] q = Consulta(n); u.Connect(servidor, 53); Stopwatch c = Stopwatch.StartNew(); u.Send(q, q.Length);
                        IPEndPoint de = new IPEndPoint(IPAddress.Any, 0); byte[] r = u.Receive(ref de); if (r.Length > 3 && r[0] == q[0] && r[1] == q[1]) t.Add(c.Elapsed.TotalMilliseconds);
                    }
                }
                catch (SocketException) { }
            if (t.Count < 3) return null; t.Sort(); return Math.Max(1, (int)Math.Round(t[t.Count / 2]));
        }

        static readonly Random Sorte = new Random();
        static byte[] Consulta(string nome)
        {
            List<byte> b = new List<byte>(); byte[] id = new byte[2]; lock (Sorte) Sorte.NextBytes(id);
            b.AddRange(id); b.AddRange(new byte[] { 1, 0, 0, 1, 0, 0, 0, 0, 0, 0 });
            foreach (string p in nome.Split('.')) { b.Add((byte)p.Length); b.AddRange(Encoding.ASCII.GetBytes(p)); }
            b.AddRange(new byte[] { 0, 0, 1, 0, 1 }); return b.ToArray();
        }
    }
}
