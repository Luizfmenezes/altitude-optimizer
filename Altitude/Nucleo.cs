// Altitude Optimizer. Parte de um port do Optimizer (hellzerg), GPL-3.0.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Optimizer;

namespace Altitude {
    /// <summary>Português é o idioma principal; inglês é opcional.</summary>
    public static class Idioma {
        public static bool Ingles;
        public static string T(string pt, string en) { return Ingles ? en : pt; }
        public static CultureInfo Cultura { get { return CultureInfo.GetCultureInfo(Ingles ? "en-US" : "pt-BR"); } }
    }

    /// <summary>Mensagens curtas mostradas na barra inferior da janela.</summary>
    public static class Avisos {
        public static event Action<string, bool> Novo;
        public static event Action PedirReinicio;
        public static void Mostrar(string texto, bool erro = false) { Action<string, bool> e = Novo; if (e != null) e(texto, erro); }
        public static void Reinicio() { Action e = PedirReinicio; if (e != null) e(); }
    }

    public sealed class Preferencias {
        public string idioma = "pt";
        public bool modoJogoAuto = false;
        public bool modoJogoPausarBusca = true;
        public bool modoJogoLimparMemoria = true;
        public int modoJogoMemoriaMinimaMB = 2048;
        public List<string> jogos = new List<string>();
        /// <summary>Ajustes que o último "Aplicar perfil" ligou, para o botão Desfazer.</summary>
        public List<string> ultimoPerfil = new List<string>();
        public string ultimoPerfilData = "";

        static Preferencias _atual;
        static string Arquivo { get { return Path.Combine(Pastas.Dados, "preferencias.json"); } }
        public static Preferencias Atual { get { return _atual ?? (_atual = Ler()); } }

        static Preferencias Ler()
        {
            try { if (File.Exists(Arquivo)) return new JavaScriptSerializer().Deserialize<Preferencias>(File.ReadAllText(Arquivo, Encoding.UTF8)) ?? new Preferencias(); }
            catch (Exception ex) { Logger.LogError("Preferencias.Ler", ex.Message, ex.StackTrace); }
            return new Preferencias();
        }

        public static void Salvar()
        {
            try { File.WriteAllText(Arquivo, new JavaScriptSerializer().Serialize(Atual), new UTF8Encoding(false)); }
            catch (Exception ex) { Logger.LogError("Preferencias.Salvar", ex.Message, ex.StackTrace); }
        }
    }

    public static class Pastas {
        public static readonly string Dados = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Altitude Optimizer");

        /// <summary>
        /// Cria a pasta de dados com acesso de escrita só para administradores. Os scripts dela rodam
        /// elevados, então nenhum programa comum pode trocá-los.
        /// </summary>
        public static void Preparar()
        {
            DirectorySecurity s = new DirectorySecurity();
            s.SetAccessRuleProtection(true, false);
            InheritanceFlags h = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
            SecurityIdentifier admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            s.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl, h, PropagationFlags.None, AccessControlType.Allow));
            s.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl, h, PropagationFlags.None, AccessControlType.Allow));
            s.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null), FileSystemRights.ReadAndExecute, h, PropagationFlags.None, AccessControlType.Allow));
            s.SetOwner(admins);
            if (!Directory.Exists(Dados)) Directory.CreateDirectory(Dados, s);
            else new DirectoryInfo(Dados).SetAccessControl(s);
            CoreHelper.Deploy();
        }
    }

    public static class Sistema {
        public static bool Administrador { get { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); } }

        /// <summary>Roda um programa sem janela e devolve o código de saída e o texto.</summary>
        public static int Rodar(string programa, string argumentos, out string saida, int segundos = 120, Encoding codificacao = null, Action<string> linha = null)
        {
            StringBuilder texto = new StringBuilder();
            ProcessStartInfo i = new ProcessStartInfo(programa, argumentos)
            {
                CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = codificacao ?? Encoding.Default, StandardErrorEncoding = codificacao ?? Encoding.Default
            };
            using (Process p = new Process { StartInfo = i })
            {
                DataReceivedEventHandler h = (o, e) =>
                {
                    if (e.Data == null) return;
                    lock (texto) texto.AppendLine(e.Data);
                    if (linha != null) linha(e.Data);
                };
                p.OutputDataReceived += h; p.ErrorDataReceived += h;
                p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                if (!p.WaitForExit(segundos * 1000)) { try { p.Kill(); } catch { } saida = texto.ToString(); return -1; }
                p.WaitForExit();
                lock (texto) saida = texto.ToString();
                return p.ExitCode;
            }
        }

        public static int Rodar(string programa, string argumentos) { string s; return Rodar(programa, argumentos, out s); }

        public static void Abrir(string alvo, string argumentos = "")
        {
            try { Process.Start(new ProcessStartInfo(alvo, argumentos) { UseShellExecute = true }); }
            catch (Exception ex) { Logger.LogError("Sistema.Abrir", ex.Message, ex.StackTrace); Avisos.Mostrar(ex.Message, true); }
        }

        public static bool TemBateria
        {
            get { return (System.Windows.Forms.SystemInformation.PowerStatus.BatteryChargeStatus & System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) == 0; }
        }

        public static string VersaoWindows
        {
            get
            {
                using (RegistryKey k = Reg.Base("HKLM").OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                    return "Windows 11 " + k.GetValue("DisplayVersion") + " (" + k.GetValue("CurrentBuild") + "." + k.GetValue("UBR") + ")";
            }
        }

        public static string LerRecurso(string nome)
        {
            using (StreamReader r = new StreamReader(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(nome))) return r.ReadToEnd();
        }
    }

    /// <summary>Acesso curto ao registro de 64 bits. Caminhos no formato HKLM\Chave.</summary>
    public static class Reg {
        public static RegistryKey Base(string raiz)
        {
            RegistryHive h = raiz == "HKLM" ? RegistryHive.LocalMachine : raiz == "HKCU" ? RegistryHive.CurrentUser : raiz == "HKCR" ? RegistryHive.ClassesRoot : RegistryHive.Users;
            return RegistryKey.OpenBaseKey(h, RegistryView.Registry64);
        }

        static void Separar(string caminho, out string raiz, out string resto)
        {
            int i = caminho.IndexOf('\\'); raiz = caminho.Substring(0, i); resto = caminho.Substring(i + 1);
        }

        public static object Ler(string caminho, string nome)
        {
            string r, c; Separar(caminho, out r, out c);
            try { using (RegistryKey b = Base(r)) using (RegistryKey k = b.OpenSubKey(c)) return k == null ? null : k.GetValue(nome); }
            catch { return null; }
        }

        /// <summary>Verdadeiro se o valor existe e é igual ao esperado.</summary>
        public static bool E(string caminho, string nome, object esperado)
        {
            object v = Ler(caminho, nome);
            return v != null && string.Equals(v.ToString(), esperado.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        public static bool Existe(string caminho)
        {
            string r, c; Separar(caminho, out r, out c);
            using (RegistryKey b = Base(r)) using (RegistryKey k = b.OpenSubKey(c)) return k != null;
        }

        public static void Gravar(string caminho, string nome, object valor)
        {
            string r, c; Separar(caminho, out r, out c);
            using (RegistryKey b = Base(r)) using (RegistryKey k = b.CreateSubKey(c))
                k.SetValue(nome, valor, valor is int ? RegistryValueKind.DWord : valor is byte[] ? RegistryValueKind.Binary : RegistryValueKind.String);
        }

        public static void Apagar(string caminho, string nome)
        {
            string r, c; Separar(caminho, out r, out c);
            using (RegistryKey b = Base(r)) using (RegistryKey k = b.OpenSubKey(c, true)) if (k != null) k.DeleteValue(nome, false);
        }

        public static void ApagarChave(string caminho)
        {
            string r, c; Separar(caminho, out r, out c);
            using (RegistryKey b = Base(r)) b.DeleteSubKeyTree(c, false);
        }
    }

    public static class Servico {
        const string Chave = @"HKLM\SYSTEM\CurrentControlSet\Services\";
        public static bool Existe(string nome) { return Reg.Existe(Chave + nome); }
        public static bool Desativado(string nome) { return Reg.E(Chave + nome, "Start", 4); }

        /// <summary>Muda o modo de início: 1 sistema, 2 automático, 3 manual, 4 desativado.</summary>
        public static void Inicio(string nome, int modo, bool iniciar = false)
        {
            if (!Existe(nome)) return;
            if (modo == 4) Utilities.StopService(nome);
            Reg.Gravar(Chave + nome, "Start", modo);
            if (iniciar && modo != 4)
            {
                // O gerenciador de serviços só enxerga o novo modo depois do sc config.
                Sistema.Rodar("sc.exe", "config " + nome + " start= " + (modo == 2 ? "auto" : "demand"));
                Utilities.StartService(nome);
            }
        }
    }
}
