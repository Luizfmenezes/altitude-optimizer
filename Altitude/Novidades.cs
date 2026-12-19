// Altitude Optimizer. Ajustes próprios, atualizações do Windows e ponto de restauração.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Altitude {
    public static class Novidades {
        public const string PerfilMidia = @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        public const string PlanoAltitude = "a1717de0-0511-4a17-8de0-a1717de00511";
        const string Adv = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        const string Desk = @"HKCU\Control Panel\Desktop";
        const string Dma = @"HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard";
        const string PolWin = @"HKLM\SOFTWARE\Policies\Microsoft\Windows\";

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SystemParametersInfo(uint acao, uint p1, int[] p2, uint aviso);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SystemParametersInfo(uint acao, uint p1, IntPtr p2, uint aviso);

        // ---------------------------------------------------------------- Desempenho

        const string Controle = @"HKLM\SYSTEM\CurrentControlSet\Control";
        public const string Servidor = @"HKLM\SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters";

        /// <summary>Menos espera por programa travado e mais processador para o que está na tela.</summary>
        public static void DesempenhoLigar()
        {
            // Quatro e cinco segundos: rápido, mas ainda dá tempo de um programa salvar ao fechar.
            Reg.Gravar(Desk, "HungAppTimeout", "4000"); Reg.Gravar(Desk, "WaitToKillAppTimeout", "5000"); Reg.Gravar(Controle, "WaitToKillServiceTimeout", "2000");
            // O Windows arredonda valores abaixo de 10; 10 é o menor que funciona.
            Reg.Gravar(PerfilMidia, "SystemResponsiveness", 10);
        }

        public static void DesempenhoDesligar()
        {
            Reg.Apagar(Desk, "HungAppTimeout"); Reg.Apagar(Desk, "WaitToKillAppTimeout"); Reg.Gravar(Controle, "WaitToKillServiceTimeout", "5000");
            // O ajuste de jogos usa o mesmo valor: se ele estiver ligado, fica.
            if (!Reg.E(PerfilMidia + @"\Tasks\Games", "Scheduling Category", "High")) Reg.Gravar(PerfilMidia, "SystemResponsiveness", 20);
        }

        public static void EfeitosLigar()
        {
            Reg.Gravar(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 3);
            Reg.Gravar(@"HKCU\Control Panel\Desktop\WindowMetrics", "MinAnimate", "0");
            Reg.Gravar(Adv, "TaskbarAnimations", 0);
            Reg.Gravar(Adv, "ListviewAlphaSelect", 1);
            Reg.Gravar(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0);
            Reg.Gravar(@"HKCU\Software\Microsoft\Windows\DWM", "EnableAeroPeek", 0);
            // SPI_SETCLIENTAREAANIMATION: aplica na sessão atual.
            SystemParametersInfo(0x1043, 0, IntPtr.Zero, 3);
        }

        public static void EfeitosDesligar()
        {
            Reg.Gravar(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 0);
            Reg.Gravar(@"HKCU\Control Panel\Desktop\WindowMetrics", "MinAnimate", "1");
            Reg.Gravar(Adv, "TaskbarAnimations", 1);
            Reg.Gravar(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1);
            Reg.Gravar(@"HKCU\Software\Microsoft\Windows\DWM", "EnableAeroPeek", 1);
            SystemParametersInfo(0x1043, 0, new IntPtr(1), 3);
        }

        public static string PlanoAtivo
        {
            get { return (Reg.Ler(@"HKLM\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes", "ActivePowerScheme") as string ?? "").ToLowerInvariant(); }
        }

        static bool PlanoExiste(string guid) { return Reg.Existe(@"HKLM\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes\" + guid); }

        public static void GarantirPlano()
        {
            if (!PlanoExiste(PlanoAltitude))
            {
                if (Sistema.Rodar("powercfg.exe", "/duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61 " + PlanoAltitude) != 0)
                    Sistema.Rodar("powercfg.exe", "/duplicatescheme 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c " + PlanoAltitude);
                Sistema.Rodar("powercfg.exe", "/changename " + PlanoAltitude + " \"Altitude\" \"Desempenho máximo, por Altitude Dev\"");
            }
            // Na tomada, não suspende portas USB nem o PCIe.
            Sistema.Rodar("powercfg.exe", "/setacvalueindex " + PlanoAltitude + " 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0");
            Sistema.Rodar("powercfg.exe", "/setacvalueindex " + PlanoAltitude + " 501a4d13-42af-4429-9fd1-a8218c268e20 ee12f906-d277-404b-b6da-e5fa1a576df5 0");
        }

        public static void PlanoLigar()
        {
            GarantirPlano();
            if (Sistema.Rodar("powercfg.exe", "/setactive " + PlanoAltitude) != 0) throw new InvalidOperationException("powercfg /setactive");
        }

        public static void PlanoDesligar() { Sistema.Rodar("powercfg.exe", "/setactive 381b4222-f694-41f0-9685-ff5bb260df2e"); }

        public static void VbsDesligada()
        {
            Reg.Gravar(Dma, "EnableVirtualizationBasedSecurity", 0);
            Reg.Gravar(Dma + @"\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", 0);
        }

        public static void VbsPadrao()
        {
            Reg.Gravar(Dma, "EnableVirtualizationBasedSecurity", 1);
            Reg.Gravar(Dma + @"\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", 1);
        }

        public static bool UltimoAcessoDesligado()
        {
            object v = Reg.Ler(@"HKLM\SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisableLastAccessUpdate");
            // O bit 0 desliga o registro; o bit 31 só diz quem decidiu (usuário ou sistema).
            return v is int && ((int)v & 1) == 1;
        }

        // ---------------------------------------------------------------- Jogos

        public static void JogosLigar()
        {
            string g = PerfilMidia + @"\Tasks\Games";
            Reg.Gravar(PerfilMidia, "SystemResponsiveness", 10);
            Reg.Gravar(g, "GPU Priority", 8);
            Reg.Gravar(g, "Priority", 6);
            Reg.Gravar(g, "Scheduling Category", "High");
            Reg.Gravar(g, "SFIO Priority", "High");
        }

        public static void JogosDesligar()
        {
            string g = PerfilMidia + @"\Tasks\Games";
            Reg.Gravar(PerfilMidia, "SystemResponsiveness", 20);
            Reg.Gravar(g, "Priority", 2);
            Reg.Gravar(g, "Scheduling Category", "Medium");
            Reg.Gravar(g, "SFIO Priority", "Normal");
        }

        public static void ModoJogoWindowsLigar()
        {
            Reg.Gravar(@"HKCU\Software\Microsoft\GameBar", "AllowAutoGameMode", 1);
            Reg.Gravar(@"HKCU\Software\Microsoft\GameBar", "AutoGameModeEnabled", 1);
        }

        public static void ModoJogoWindowsDesligar()
        {
            Reg.Gravar(@"HKCU\Software\Microsoft\GameBar", "AllowAutoGameMode", 0);
            Reg.Gravar(@"HKCU\Software\Microsoft\GameBar", "AutoGameModeEnabled", 0);
        }

        static void Mouse(int limiar1, int limiar2, int velocidade)
        {
            string k = @"HKCU\Control Panel\Mouse";
            Reg.Gravar(k, "MouseSpeed", velocidade.ToString());
            Reg.Gravar(k, "MouseThreshold1", limiar1.ToString());
            Reg.Gravar(k, "MouseThreshold2", limiar2.ToString());
            SystemParametersInfo(0x0004, 0, new[] { limiar1, limiar2, velocidade }, 3);
        }

        public static void MouseLigar() { Mouse(0, 0, 0); }
        public static void MouseDesligar() { Mouse(6, 10, 1); }

        // ---------------------------------------------------------------- Privacidade

        public static bool TarefasTelemetriaDesligadas()
        {
            return Tarefas.Desligada(@"Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser") && Tarefas.Desligada(@"Microsoft\Windows\Customer Experience Improvement Program\Consolidator");
        }

        static readonly string[] Copilot = { PolWin + "WindowsCopilot", @"HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot" };
        static readonly string[] Recall = { "DisableAIDataAnalysis", "DisableClickToDo", "TurnOffSavingSnapshots" };

        public static void IaDesligar()
        {
            foreach (string c in Copilot) Reg.Gravar(c, "TurnOffWindowsCopilot", 1);
            foreach (string n in Recall) Reg.Gravar(PolWin + "WindowsAI", n, 1);
            Reg.Gravar(PolWin + "WindowsAI", "AllowRecallEnablement", 0); Reg.Gravar(Adv, "ShowCopilotButton", 0);
        }

        public static void IaLigar()
        {
            foreach (string c in Copilot) Reg.Apagar(c, "TurnOffWindowsCopilot");
            foreach (string n in Recall) Reg.Apagar(PolWin + "WindowsAI", n);
            Reg.Apagar(PolWin + "WindowsAI", "AllowRecallEnablement"); Reg.Gravar(Adv, "ShowCopilotButton", 1);
        }

        const string Dsh = @"HKLM\SOFTWARE\Policies\Microsoft\Dsh";
        // O Windows protege o TaskbarDa em algumas versões; a política já basta.
        static void BotaoWidgets(int v) { try { Reg.Gravar(Adv, "TaskbarDa", v); } catch (UnauthorizedAccessException) { } }
        public static void WidgetsDesligar() { Reg.Gravar(Dsh, "AllowNewsAndInterests", 0); BotaoWidgets(0); }
        public static void WidgetsLigar() { Reg.Apagar(Dsh, "AllowNewsAndInterests"); BotaoWidgets(1); }

        // ---------------------------------------------------------------- Recursos e avançado

        public static void DesligarSd()
        {
            // Com o Windows instalado em eMMC, desligar este driver impediria o PC de iniciar.
            using (ManagementObjectSearcher b = new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage", "SELECT BusType FROM MSFT_PhysicalDisk"))
                foreach (ManagementObject d in b.Get())
                    if (Convert.ToInt32(d["BusType"]) == 12 || Convert.ToInt32(d["BusType"]) == 13)
                        throw new InvalidOperationException(Idioma.T("Há um disco SD ou eMMC em uso neste PC. Desligar o leitor poderia impedir o Windows de iniciar.", "An SD or eMMC drive is in use on this PC. Turning the reader off could keep Windows from starting."));
            Servico.Inicio("sdbus", 4);
        }

        const string Csp = @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\PersonalizationCSP";
        public static void BloqueioLivre() { Reg.ApagarChave(Csp); }

        public static void BloqueioAltitude()
        {
            string f = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Web\Wallpaper\Altitude\bloqueio.jpg");
            if (!System.IO.File.Exists(f)) throw new System.IO.FileNotFoundException(Idioma.T("A imagem da Altitude não está neste PC.", "The Altitude picture is not on this PC."));
            Reg.Gravar(Csp, "LockScreenImagePath", f); Reg.Gravar(Csp, "LockScreenImageUrl", f); Reg.Gravar(Csp, "LockScreenImageStatus", 1);
        }

        public static void HelloLigar()
        {
            Reg.Apagar(@"HKLM\SOFTWARE\Policies\Microsoft\PassportForWork", "Enabled");
            Reg.Apagar(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\System", "AllowDomainPINLogon");
            Reg.Apagar(@"HKLM\SOFTWARE\Policies\Microsoft\Biometrics", "Enabled");
        }

        public static void HelloDesligar()
        {
            Reg.Gravar(@"HKLM\SOFTWARE\Policies\Microsoft\PassportForWork", "Enabled", 0);
            Reg.Gravar(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\System", "AllowDomainPINLogon", 0);
            Reg.Gravar(@"HKLM\SOFTWARE\Policies\Microsoft\Biometrics", "Enabled", 0);
        }

        // No Windows 11, o SMBv1 é um recurso opcional que vem fora do sistema.
        static bool _smb1Pedido;
        public static bool Smb1Desligado() { return !_smb1Pedido && (!Servico.Existe("mrxsmb10") || Servico.Desativado("mrxsmb10")); }

        public static void Smb1Desligar()
        {
            _smb1Pedido = false; Mudancas.Fazer("smb1", true);
            Sistema.Rodar("dism.exe", "/online /disable-feature /featurename:SMB1Protocol /norestart");
        }

        public static void Smb1Ligar()
        {
            string s; int r = Sistema.Rodar("dism.exe", "/online /enable-feature /featurename:SMB1Protocol /all /norestart", out s, 600);
            if (r != 0 && r != 3010) throw new InvalidOperationException(Idioma.T("O Windows não instalou o SMBv1 (código ", "Windows did not install SMBv1 (code ") + r + ").");
            Mudancas.Fazer("smb1", false);
            _smb1Pedido = true;
        }

        public static bool HpetDesligado()
        {
            string s; Sistema.Rodar("bcdedit.exe", "/enum {current}", out s, 15);
            return Regex.IsMatch(s, @"disabledynamictick\s+(Yes|Sim)", RegexOptions.IgnoreCase);
        }

        public static void HpetDesligar()
        {
            Sistema.Rodar("bcdedit.exe", "/deletevalue useplatformclock");
            string s; if (Sistema.Rodar("bcdedit.exe", "/set disabledynamictick yes", out s) != 0) throw new InvalidOperationException(s.Trim());
        }

        public static void HpetPadrao()
        {
            // O padrão do Windows é não ter nenhum dos dois valores.
            Sistema.Rodar("bcdedit.exe", "/deletevalue useplatformclock");
            Sistema.Rodar("bcdedit.exe", "/deletevalue disabledynamictick");
        }

        // Porcentagem mínima de núcleos que o plano de energia mantém acordados, na tomada.
        const string GrupoCpu = "54533251-82be-4824-96c1-47b60b740d00", MinimoNucleos = "0cc5b647-c1df-4637-891a-dec35c318583", Guardado = @"HKLM\SOFTWARE\Altitude Optimizer";
        static int? Nucleos { get { string s; Sistema.Rodar("powercfg.exe", "/query scheme_current " + GrupoCpu + " " + MinimoNucleos, out s, 15); MatchCollection m = Regex.Matches(s, @"0x([0-9a-fA-F]{8})"); return m.Count < 2 ? (int?)null : Convert.ToInt32(m[m.Count - 2].Groups[1].Value, 16); } }
        static void Nucleos1(int v)
        {
            string s; if (Sistema.Rodar("powercfg.exe", "/setacvalueindex scheme_current " + GrupoCpu + " " + MinimoNucleos + " " + v, out s) != 0 || Sistema.Rodar("powercfg.exe", "/setactive scheme_current") != 0) throw new InvalidOperationException("powercfg " + s.Trim());
        }

        public static bool NucleosEstao() { return Nucleos == 100 && Reg.Ler(Guardado, "NucleosAntes") != null; }

        public static void NucleosAcordados()
        {
            // A opção vem escondida; sem mostrar, o powercfg não deixa ler.
            Sistema.Rodar("powercfg.exe", "/attributes " + GrupoCpu + " " + MinimoNucleos + " -ATTRIB_HIDE");
            int? antes = Nucleos; Nucleos1(100); if (Reg.Ler(Guardado, "NucleosAntes") == null) Reg.Gravar(Guardado, "NucleosAntes", antes ?? 10);
        }

        public static void NucleosPadrao() { object v = Reg.Ler(Guardado, "NucleosAntes"); Nucleos1(v is int ? (int)v : 10); Reg.Apagar(Guardado, "NucleosAntes"); }

        /// <summary>Juntos quando o limite passa da memória do PC.</summary>
        public static bool SvchostJunto() { object v = Reg.Ler(@"HKLM\SYSTEM\CurrentControlSet\Control", "SvcHostSplitThresholdInKB"); return v is int && (uint)(int)v > ModoJogo.MemoriaTotalGB * 1048576; }

        /// <summary>3,5 GB: o valor de fábrica do Windows 11, que dá um processo a cada serviço.</summary>
        public static void SvchostSeparar() { Reg.Gravar(@"HKLM\SYSTEM\CurrentControlSet\Control", "SvcHostSplitThresholdInKB", 0x380000); }

        public static void SvchostJuntar()
        {
            long kb = 0;
            using (ManagementObjectSearcher b = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
                foreach (ManagementObject o in b.Get()) kb = Convert.ToInt64(o["TotalPhysicalMemory"]) / 1024;
            Reg.Gravar(@"HKLM\SYSTEM\CurrentControlSet\Control", "SvcHostSplitThresholdInKB", unchecked((int)(kb + 1024 * 1024)));
        }
    }

    /// <summary>Atualizações automáticas do Windows. A Store e as vacinas do Defender usam outro caminho e continuam.</summary>
    public static class Atualizacoes {
        const string Wu = @"HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate";
        const string Au = Wu + @"\AU";

        public static bool Ligadas { get { return !Reg.E(Au, "NoAutoUpdate", 1); } }

        public static string Versao { get { return Reg.Ler(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DisplayVersion") as string ?? "26H2"; } }
        public static bool VersaoTravada { get { return Reg.E(Wu, "TargetReleaseVersion", 1); } }
        public static string VersaoAlvo { get { return Reg.Ler(Wu, "TargetReleaseVersionInfo") as string ?? ""; } }

        public static void Desligar()
        {
            Reg.Gravar(Au, "NoAutoUpdate", 1);
            Reg.Apagar(Au, "AUOptions"); Reg.Apagar(Au, "ScheduledInstallDay"); Reg.Apagar(Au, "ScheduledInstallTime");
            Reg.Gravar(Wu, "SetDisableUXWUAccess", 1);
            if (!VersaoTravada) TravarVersao(true);
            Aplicar();
        }

        public static void Ligar()
        {
            Reg.Gravar(Au, "NoAutoUpdate", 0);
            // 4: baixa e instala sozinho. Nunca reinicia com alguém usando o PC.
            Reg.Gravar(Au, "AUOptions", 4);
            Reg.Gravar(Au, "ScheduledInstallDay", 0);
            Reg.Gravar(Au, "ScheduledInstallTime", 3);
            Reg.Gravar(Au, "NoAutoRebootWithLoggedOnUsers", 1);
            Reg.Apagar(Wu, "SetDisableUXWUAccess");
            Aplicar();
        }

        public static void TravarVersao(bool sim)
        {
            if (sim)
            {
                Reg.Gravar(Wu, "TargetReleaseVersion", 1);
                Reg.Gravar(Wu, "ProductVersion", "Windows 11");
                Reg.Gravar(Wu, "TargetReleaseVersionInfo", Versao);
            }
            else foreach (string v in new[] { "TargetReleaseVersion", "ProductVersion", "TargetReleaseVersionInfo" }) Reg.Apagar(Wu, v);
        }

        static void Aplicar() { Servico.Parar("wuauserv"); }

        public sealed class Item {
            public string Titulo; public bool Driver; public decimal Tamanho; public object Objeto;
        }

        /// <summary>Procura atualizações sem instalar nada. Funciona mesmo com as automáticas desligadas.</summary>
        public static List<Item> Procurar(bool soDrivers)
        {
            dynamic sessao = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session"));
            dynamic busca = sessao.CreateUpdateSearcher();
            dynamic r = busca.Search("IsInstalled=0 and IsHidden=0" + (soDrivers ? " and Type='Driver'" : " and Type='Software'"));
            List<Item> l = new List<Item>();
            foreach (dynamic u in r.Updates) l.Add(new Item { Titulo = (string)u.Title, Driver = (int)u.Type == 2, Tamanho = (decimal)u.MaxDownloadSize, Objeto = u });
            return l;
        }

        /// <summary>Baixa e instala os itens escolhidos. Devolve verdadeiro se pedir reinício.</summary>
        public static bool Instalar(IEnumerable<Item> itens, Action<string> andamento)
        {
            dynamic sessao = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session"));
            bool reiniciar = false; List<string> falhas = new List<string>();
            foreach (Item i in itens)
            {
                dynamic lista = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.UpdateColl"));
                dynamic u = i.Objeto;
                if (!(bool)u.EulaAccepted) { falhas.Add(i.Titulo + Idioma.T(" (exige aceitar um contrato pelo Windows Update)", " (requires accepting a license in Windows Update)")); continue; }
                lista.Add(u);
                andamento(Idioma.T("Baixando ", "Downloading ") + i.Titulo);
                dynamic b = sessao.CreateUpdateDownloader(); b.Updates = lista; b.Download();
                andamento(Idioma.T("Instalando ", "Installing ") + i.Titulo);
                dynamic n = sessao.CreateUpdateInstaller(); n.Updates = lista;
                dynamic r = n.Install();
                if ((int)r.ResultCode != 2) falhas.Add(i.Titulo);
                if ((bool)r.RebootRequired) reiniciar = true;
            }
            if (falhas.Count > 0) throw new InvalidOperationException(Idioma.T("Não instalou: ", "Not installed: ") + string.Join(", ", falhas));
            return reiniciar;
        }
    }

    public static class PontoRestauracao {
        public static bool Criar(string nome)
        {
            try
            {
                // Sem isto, o Windows só aceita um ponto a cada 24 horas.
                Reg.Gravar(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore", "SystemRestorePointCreationFrequency", 0);
                using (ManagementClass c = new ManagementClass(@"\\.\root\default:SystemRestore"))
                {
                    ManagementBaseObject e = c.GetMethodParameters("Enable");
                    e["Drive"] = Environment.GetEnvironmentVariable("SystemDrive") + "\\"; c.InvokeMethod("Enable", e, null);
                    ManagementBaseObject p = c.GetMethodParameters("CreateRestorePoint");
                    p["Description"] = nome; p["RestorePointType"] = 12; p["EventType"] = 100;
                    return Convert.ToInt32(c.InvokeMethod("CreateRestorePoint", p, null)["ReturnValue"]) == 0;
                }
            }
            catch (Exception ex) { Log.Erro("PontoRestauracao.Criar", ex.Message, ex.StackTrace); return false; }
        }
    }
}
