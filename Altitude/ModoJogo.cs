// Altitude Optimizer. Modo jogo e limpeza de memória.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Altitude {
    /// <summary>
    /// Enquanto um jogo está aberto: plano de energia máximo, jogo em prioridade alta, programas de fundo em
    /// prioridade baixa e limpeza da memória em espera. Tudo volta ao normal quando o jogo fecha.
    /// </summary>
    public static class ModoJogo {
        static readonly string[] Fundo = { "chrome", "msedge", "firefox", "brave", "opera", "Spotify", "steamwebhelper", "EpicGamesLauncher", "EpicWebHelper", "OneDrive", "ms-teams", "Dropbox", "GoogleDriveFS", "WhatsApp", "Telegram" };
        static readonly string[] PastasDeJogos = { @"\steamapps\common\", @"\epic games\", @"\riot games\", @"\xboxgames\", @"\ea games\", @"\gog games\", @"\gog galaxy\games\", @"\ubisoft game launcher\games\", @"\rockstar games\", @"\battle.net\games\" };
        static readonly string[] NaoSaoJogos = { "epicgameslauncher", "epicwebhelper", "riotclientservices", "riotclientux", "riotclientuxrender", "riot client", "leagueclient", "leagueclientux", "leagueclientuxrender", "launcher", "rockstarservice", "eadesktop", "ealauncher", "unitycrashhandler64", "crashreportclient", "wallpaper32", "wallpaper64" };

        static readonly object Trava = new object();
        static Timer _relogio;
        static int _pid; static string _nome, _plano; static bool _buscaParada; static DateTime _limpeza;
        static readonly List<int> Baixados = new List<int>();

        public static bool Ativo { get { return _pid != 0; } }
        public static string Jogo { get { return _nome; } }
        public static event Action Mudou;

        // ---------------------------------------------------------------- Detecção automática

        public static bool Vigiando { get { return _relogio != null; } }

        public static void Vigiar(bool sim)
        {
            lock (Trava)
            {
                if (sim && _relogio == null) _relogio = new Timer(_ => Passo(), null, 1000, 4000);
                else if (!sim && _relogio != null) { _relogio.Dispose(); _relogio = null; }
            }
            if (!sim) Parar();
        }

        static int _dentro;
        static void Passo()
        {
            if (Interlocked.Exchange(ref _dentro, 1) == 1) return;
            try
            {
                if (_pid != 0) { Manter(); return; }
                uint pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid);
                string caminho = Caminho((int)pid);
                if (caminho != null && EhJogo(caminho)) Iniciar((int)pid);
            }
            catch (Exception ex) { Log.Erro("ModoJogo.Passo", ex.Message, ex.StackTrace); }
            finally { _dentro = 0; }
        }

        public static bool EhJogo(string caminho)
        {
            string c = caminho.ToLowerInvariant(), n = Path.GetFileNameWithoutExtension(c);
            if (Preferencias.Atual.jogos.Any(j => string.Equals(j, n, StringComparison.OrdinalIgnoreCase))) return true;
            if (NaoSaoJogos.Contains(n) || c.Contains(@"\launcher\")) return false;
            return PastasDeJogos.Any(c.Contains);
        }

        /// <summary>Programas com janela, para escolher um jogo à mão.</summary>
        public static List<KeyValuePair<int, string>> Janelas()
        {
            int eu = Process.GetCurrentProcess().Id;
            string[] fora = { "explorer", "ApplicationFrameHost", "TextInputHost", "SystemSettings", "ShellExperienceHost", "StartMenuExperienceHost", "SearchHost" };
            return Process.GetProcesses().Where(p => p.Id != eu && p.MainWindowHandle != IntPtr.Zero && p.MainWindowTitle.Length > 0 && !fora.Contains(p.ProcessName))
                .OrderBy(p => p.ProcessName).Select(p => new KeyValuePair<int, string>(p.Id, p.ProcessName + " · " + p.MainWindowTitle)).ToList();
        }

        // ---------------------------------------------------------------- Aplicar e desfazer

        public static void Iniciar(int pid)
        {
            lock (Trava)
            {
                if (_pid != 0) return;
                Process jogo = Process.GetProcessById(pid);
                _nome = jogo.ProcessName; _pid = pid; _limpeza = DateTime.MinValue;

                _plano = Novidades.PlanoAtivo;
                try { if (_plano != Novidades.PlanoAltitude) Novidades.PlanoLigar(); else _plano = null; }
                catch (Exception ex) { _plano = null; Log.Erro("ModoJogo.Plano", ex.Message, ex.StackTrace); }

                // Antitrapaças podem bloquear a mudança de prioridade; o resto continua valendo.
                try { jogo.PriorityClass = ProcessPriorityClass.High; } catch { }

                Baixados.Clear();
                foreach (string n in Fundo)
                    foreach (Process p in Process.GetProcessesByName(n))
                        try { if (p.PriorityClass == ProcessPriorityClass.Normal) { p.PriorityClass = ProcessPriorityClass.BelowNormal; Baixados.Add(p.Id); } } catch { }

                if (Preferencias.Atual.modoJogoPausarBusca)
                    try
                    {
                        using (var s = new System.ServiceProcess.ServiceController("WSearch"))
                            if (s.Status == System.ServiceProcess.ServiceControllerStatus.Running) { s.Stop(); _buscaParada = true; }
                    }
                    catch { }
            }
            // Sem a vigilância automática, um relógio próprio percebe quando o jogo fecha.
            if (_relogio == null) _relogio = new Timer(_ => { Passo(); if (_pid == 0 && !Preferencias.Atual.modoJogoAuto) { Timer t = _relogio; _relogio = null; if (t != null) t.Dispose(); } }, null, 4000, 4000);
            Manter(); Avisar();
        }

        static void Manter()
        {
            bool aberto;
            try { using (Process p = Process.GetProcessById(_pid)) aberto = !p.HasExited && p.ProcessName == _nome; } catch { aberto = false; }
            if (!aberto) { Parar(); return; }
            if (!Preferencias.Atual.modoJogoLimparMemoria || (DateTime.Now - _limpeza).TotalSeconds < 60) return;
            if (MemoriaLivreMB < Preferencias.Atual.modoJogoMemoriaMinimaMB) LimparMemoria();
            _limpeza = DateTime.Now;
        }

        public static void Parar()
        {
            lock (Trava)
            {
                if (_pid == 0) return;
                if (!string.IsNullOrEmpty(_plano)) Sistema.Rodar("powercfg.exe", "/setactive " + _plano);
                foreach (int id in Baixados) try { using (Process p = Process.GetProcessById(id)) p.PriorityClass = ProcessPriorityClass.Normal; } catch { }
                try { using (Process p = Process.GetProcessById(_pid)) if (p.ProcessName == _nome) p.PriorityClass = ProcessPriorityClass.Normal; } catch { }
                if (_buscaParada) Servico.Iniciar("WSearch");
                _pid = 0; _nome = null; _plano = null; _buscaParada = false; Baixados.Clear();
            }
            Avisar();
        }

        static void Avisar() { Action a = Mudou; if (a != null) a(); }

        // ---------------------------------------------------------------- Memória

        public static int MemoriaLivreMB { get { MEMORYSTATUSEX m = Memoria(); return (int)(m.ullAvailPhys / 1048576); } }
        public static double MemoriaEmUsoGB { get { MEMORYSTATUSEX m = Memoria(); return (m.ullTotalPhys - m.ullAvailPhys) / 1073741824.0; } }
        public static double MemoriaTotalGB { get { return Memoria().ullTotalPhys / 1073741824.0; } }

        static MEMORYSTATUSEX Memoria() { MEMORYSTATUSEX m = new MEMORYSTATUSEX(); m.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); GlobalMemoryStatusEx(ref m); return m; }

        /// <summary>
        /// Esvazia o cache de memória em espera. Com "completa", antes devolve ao Windows a memória que os
        /// programas reservaram e não estão usando. Não fecha nada.
        /// </summary>
        public static bool LimparMemoria(bool completa = false)
        {
            if (!Privilegio("SeProfileSingleProcessPrivilege")) return false;
            int comando;
            if (completa)
            {
                comando = 2; NtSetSystemInformation(80, ref comando, 4); // MemoryEmptyWorkingSets
                comando = 3; NtSetSystemInformation(80, ref comando, 4); // MemoryFlushModifiedList
            }
            comando = 4; // MemoryPurgeStandbyList
            return NtSetSystemInformation(80, ref comando, 4) == 0;
        }

        /// <summary>Liga, neste programa, uma permissão que o administrador tem mas vem desligada.</summary>
        internal static bool Privilegio(string nome)
        {
            IntPtr tok; long luid; if (!OpenProcessToken(GetCurrentProcess(), 0x28, out tok)) return false;
            try { if (!LookupPrivilegeValue(null, nome, out luid)) return false; TokPriv t = new TokPriv { Count = 1, Luid = luid, Attr = 2 }; return AdjustTokenPrivileges(tok, false, ref t, 0, IntPtr.Zero, IntPtr.Zero) && Marshal.GetLastWin32Error() == 0; }
            finally { CloseHandle(tok); }
        }

        internal static string Caminho(int pid)
        {
            IntPtr h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return null;
            try { StringBuilder b = new StringBuilder(1024); int n = b.Capacity; return QueryFullProcessImageName(h, 0, b, ref n) ? b.ToString() : null; }
            finally { CloseHandle(h); }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct TokPriv { public int Count; public long Luid; public int Attr; }
        [StructLayout(LayoutKind.Sequential)] struct MEMORYSTATUSEX { public uint dwLength, dwMemoryLoad; public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual; }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("ntdll.dll")] static extern int NtSetSystemInformation(int classe, ref int info, int tamanho);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int acesso, bool herdar, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder b, ref int n);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr p, uint acesso, out IntPtr tok);
        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool LookupPrivilegeValue(string s, string n, out long luid);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr tok, bool todos, ref TokPriv n, int t, IntPtr p, IntPtr r);
    }
}
