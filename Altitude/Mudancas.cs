// Altitude Optimizer. O que cada ajuste grava no Windows, e como volta ao padrão.
using System;
using System.IO;
using System.Management;

namespace Altitude {
    public static class Mudancas {
        const string Adv = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        const string Expl = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer";
        const string Win = @"HKLM\SOFTWARE\Policies\Microsoft\Windows\";
        const string Cdm = @"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
        const string Ctrl = @"HKLM\SYSTEM\CurrentControlSet\Control\";
        const string Edge = @"HKLM\SOFTWARE\Policies\Microsoft\Edge";
        const string Chrome = @"HKLM\SOFTWARE\Policies\Google\Chrome";
        const string Firefox = @"HKLM\SOFTWARE\Policies\Mozilla\Firefox";
        const string Fotos = @"HKLM\SOFTWARE\Microsoft\Windows Photo Viewer\Capabilities\FileAssociations";

        static readonly string[] TarefasDeColeta =
        {
            @"Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser", @"Microsoft\Windows\Application Experience\ProgramDataUpdater", @"Microsoft\Windows\Application Experience\StartupAppTask",
            @"Microsoft\Windows\Customer Experience Improvement Program\Consolidator", @"Microsoft\Windows\Customer Experience Improvement Program\UsbCeip", @"Microsoft\Windows\Autochk\Proxy",
            @"Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector", @"Microsoft\Windows\Feedback\Siuf\DmClient", @"Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload"
        };
        static readonly string[] Propagandas = { "SystemPaneSuggestionsEnabled", "SubscribedContent-338388Enabled", "SubscribedContent-338389Enabled", "SubscribedContent-338393Enabled", "SubscribedContent-353694Enabled", "SubscribedContent-353696Enabled", "SubscribedContent-310093Enabled", "SilentInstalledAppsEnabled", "SoftLandingEnabled", "PreInstalledAppsEnabled", "OemPreInstalledAppsEnabled" };
        static readonly string[] FotosAntigas = { ".jpg", ".jpeg", ".jpe", ".png", ".bmp", ".dib", ".gif", ".ico" };
        public static readonly string[] ServicosXbox = { "XblAuthManager", "XblGameSave", "XboxNetApiSvc", "XboxGipSvc" };

        /// <summary>Grava a política ao ligar e apaga ao desligar: sem política, vale o padrão do Windows.</summary>
        static void Politica(bool sim, string chave, string nome, object valor) { if (sim) Reg.Gravar(chave, nome, valor); else Reg.Apagar(chave, nome); }
        static void Valor(bool sim, string chave, string nome, object ligado, object padrao) { Reg.Gravar(chave, nome, sim ? ligado : padrao); }
        static void Servicos(bool desligar, int padrao, params string[] nomes) { foreach (string n in nomes) Servico.Inicio(n, desligar ? 4 : padrao, !desligar && padrao == 2); }

        static void Comando(string programa, string argumentos)
        {
            string s; int r = Sistema.Rodar(programa, argumentos, out s, 60);
            if (r != 0) throw new InvalidOperationException(programa + " " + argumentos + " (" + r + ") " + s.Trim());
        }

        /// <summary>Aplica o ajuste ("sim") ou volta ao padrão do Windows.</summary>
        public static void Fazer(string id, bool sim)
        {
            switch (id)
            {
                // ---------------------------------------------------------------- Desempenho
                case "menus": Valor(sim, @"HKCU\Control Panel\Desktop", "MenuShowDelay", "0", "400"); break;
                case "compatibilidade": Servicos(sim, 3, "PcaSvc"); Politica(sim, Win + "AppCompat", "DisablePCA", 1); break;
                case "errosWindows":
                    Politica(sim, Win + "Windows Error Reporting", "Disabled", 1);
                    Politica(sim, @"HKLM\SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", 1);
                    Servicos(sim, 3, "WerSvc"); break;
                case "hibernacao": Comando("powercfg.exe", "/hibernate " + (sim ? "off" : "on")); break;
                case "esperaModerna": Politica(sim, Ctrl + "Power", "PlatformAoAcOverride", 0); break;
                // 1: nunca registra. 2: o Windows decide, que é o padrão.
                case "ntfs": Comando("fsutil.exe", "behavior set disablelastaccess " + (sim ? "1" : "2")); break;
                case "superfetch": Servicos(sim, 2, "SysMain"); break;
                case "indexacao": Servicos(sim, 2, "WSearch"); break;
                case "restauracao": Politica(sim, @"HKLM\SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", "DisableSR", 1); Restauracao(!sim); break;

                // ---------------------------------------------------------------- Jogos
                case "gravacao":
                    Politica(sim, Win + "GameDVR", "AllowGameDVR", 0);
                    Valor(sim, @"HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0, 1); Valor(sim, @"HKCU\System\GameConfigStore", "GameDVR_Enabled", 0, 1); break;
                case "redeJogos": Valor(sim, Novidades.PerfilMidia, "NetworkThrottlingIndex", -1, 10); break;
                case "xbox": Servicos(sim, 3, ServicosXbox); Tarefas.Ligar(@"Microsoft\XblGameSave\XblGameSaveTask", !sim); break;

                // ---------------------------------------------------------------- Privacidade
                case "telemetriaServicos":
                    Servicos(sim, 2, "DiagTrack"); Servicos(sim, 3, "dmwappushservice");
                    Politica(sim, Win + "DataCollection", "AllowTelemetry", 0); Politica(sim, Win + "AppCompat", "AITEnable", 0); break;
                case "telemetriaTarefas": foreach (string t in TarefasDeColeta) Tarefas.Ligar(t, !sim); break;
                case "anuncios":
                    foreach (string n in Propagandas) Valor(sim, Cdm, n, 0, 1);
                    Valor(sim, Adv, "Start_IrisRecommendations", 0, 1); Politica(sim, Win + "CloudContent", "DisableWindowsConsumerFeatures", 1); break;
                case "buscaWeb":
                    Politica(sim, Win + "Windows Search", "DisableWebSearch", 1); Politica(sim, Win + "Windows Search", "ConnectedSearchUseWeb", 0); Politica(sim, Win + "Windows Search", "AllowCortana", 0);
                    Valor(sim, @"HKCU\Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0, 1); Politica(sim, @"HKCU\Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1); break;
                case "privacidade":
                    Politica(sim, Win + "LocationAndSensors", "DisableLocation", 1); Politica(sim, Win + "AdvertisingInfo", "DisabledByGroupPolicy", 1); Politica(sim, Win + "SettingSync", "DisableSettingSync", 2);
                    foreach (string n in new[] { "EnableCdp", "EnableActivityFeed", "PublishUserActivities", "UploadUserActivities" }) Politica(sim, Win + "System", n, 0);
                    Politica(sim, @"HKLM\SOFTWARE\Policies\Microsoft\Biometrics", "Enabled", 0); break;
                case "sensores": Servicos(sim, 3, "SensorService", "SensrSvc", "SensorDataService"); break;
                case "areaTransferencia": Politica(sim, Win + "System", "AllowClipboardHistory", 0); Politica(sim, Win + "System", "AllowCrossDeviceClipboard", 0); break;
                case "midia": Servicos(sim, 3, "WMPNetworkSvc"); break;
                case "defenderTelemetria":
                    // 2: nunca envia amostras.
                    Politica(sim, @"HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\Spynet", "SpynetReporting", 0); Politica(sim, @"HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\Spynet", "SubmitSamplesConsent", 2); break;
                case "chrome": foreach (string n in new[] { "MetricsReportingEnabled", "UserFeedbackAllowed", "UrlKeyedAnonymizedDataCollectionEnabled" }) Politica(sim, Chrome, n, 0); break;
                case "firefox": Politica(sim, Firefox, "DisableTelemetry", 1); Politica(sim, Firefox, "DisableDefaultBrowserAgent", 1); break;
                case "edge": foreach (string n in new[] { "MetricsReportingEnabled", "PersonalizationReportingEnabled", "DiagnosticData", "UserFeedbackAllowed", "UrlDiagnosticDataEnabled" }) Politica(sim, Edge, n, 0); break;
                case "edgeBarra": foreach (string n in new[] { "HubsSidebarEnabled", "EdgeShoppingAssistantEnabled", "ShowRecommendationsEnabled" }) Politica(sim, Edge, n, 0); break;
                case "office":
                    Politica(sim, @"HKCU\Software\Policies\Microsoft\Office\16.0\osm", "enablelogging", 0); Politica(sim, @"HKCU\Software\Policies\Microsoft\Office\16.0\osm", "EnableUpload", 0);
                    // 3: nenhum dado de diagnóstico.
                    Politica(sim, @"HKCU\Software\Policies\Microsoft\Office\Common\ClientTelemetry", "SendTelemetry", 3); Politica(sim, @"HKCU\Software\Microsoft\Office\Common\ClientTelemetry", "DisableTelemetry", 1); break;
                case "visualStudio":
                    Politica(sim, @"HKCU\Software\Microsoft\VisualStudio\Telemetry", "TurnOffSwitch", 1); Politica(sim, @"HKLM\SOFTWARE\Policies\Microsoft\VisualStudio\SQM", "OptIn", 0); Politica(sim, @"HKLM\SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", "DisableFeedbackDialog", 1); break;
                case "nvidia": Politica(sim, @"HKLM\SOFTWARE\NVIDIA Corporation\NvControlPanel2\Client", "OptInOrOutPreference", 0); Servicos(sim, 2, "NvTelemetryContainer"); break;

                // ---------------------------------------------------------------- Windows 11
                case "barraEsquerda": Valor(sim, Adv, "TaskbarAl", 0, 1); break;
                case "chat": Valor(sim, Adv, "TaskbarMn", 0, 1); break;
                case "caixaBusca": Politica(sim, @"HKCU\Software\Microsoft\Windows\CurrentVersion\Search", "SearchboxTaskbarMode", 0); break;
                case "iconesBandeja": Politica(sim, Expl, "EnableAutoTray", 0); break;
                case "menuClassico":
                    // Uma chave vazia faz o Explorador não achar o menu novo e usar o antigo.
                    if (sim) Reg.Gravar(@"HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32", "", ""); else Reg.ApagarChave(@"HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}"); break;
                case "compacto": Valor(sim, Adv, "UseCompactMode", 1, 0); break;
                case "historico": Politica(sim, Expl, "ShowRecent", 0); Politica(sim, Expl, "ShowFrequent", 0); Valor(sim, Adv, "LaunchTo", 1, 2); break;
                case "transmitir": Politica(sim, @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{7AD84985-87B4-4a16-BE58-8B72A5B390F7}", "Altitude"); break;
                case "caminhosLongos": Valor(sim, Ctrl + "FileSystem", "LongPathsEnabled", 1, 0); break;
                // O programa antigo continua no Windows 11, só não aparece na lista para estes formatos.
                case "fotosClassico": foreach (string e in FotosAntigas) Politica(sim, Fotos, e, "PhotoViewer.FileAssoc.Tiff"); break;
                case "encaixe": Valor(sim, Adv, "EnableSnapAssistFlyout", 0, 1); break;
                case "teclasAderencia":
                    Valor(sim, @"HKCU\Control Panel\Accessibility\StickyKeys", "Flags", "506", "510"); Valor(sim, @"HKCU\Control Panel\Accessibility\ToggleKeys", "Flags", "58", "62"); Valor(sim, @"HKCU\Control Panel\Accessibility\Keyboard Response", "Flags", "122", "126"); break;
                case "tinta": Politica(sim, @"HKLM\SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", "AllowWindowsInkWorkspace", 0); break;
                case "ortografia": foreach (string n in new[] { "EnableSpellchecking", "EnableAutocorrection", "EnableTextPrediction", "EnablePredictionSpaceInsertion", "EnableDoubleTapSpace" }) Valor(sim, @"HKCU\SOFTWARE\Microsoft\TabletTip\1.7", n, 0, 1); break;
                case "adesivos": Politica(!sim, @"HKLM\SOFTWARE\Microsoft\PolicyManager\current\device\Stickers", "EnableStickers", 1); break;
                case "volumeClassico": Politica(sim, @"HKLM\Software\Microsoft\Windows NT\CurrentVersion\MTCUVC", "EnableMtcUvc", 0); break;
                case "onedrive": Politica(sim, Win + "OneDrive", "DisableFileSyncNGSC", 1); break;
                // 2: a Store não baixa atualizações sozinha.
                case "storeAtualizacoes": Politica(sim, @"HKLM\SOFTWARE\Policies\Microsoft\WindowsStore", "AutoDownload", 2); break;
                case "insider": Servicos(sim, 3, "wisvc"); break;
                case "recFax": Servicos(!sim, 3, "Fax"); break;

                // ---------------------------------------------------------------- Avançado
                case "smartscreen": Politica(sim, Win + "System", "EnableSmartScreen", 0); Valor(sim, @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer", "SmartScreenEnabled", "Off", "Warn"); break;
                case "smb1": Politica(sim, Novidades.Servidor, "SMB1", 0); Servicos(sim, 2, "mrxsmb10"); break;
                case "smb2": Politica(sim, Novidades.Servidor, "SMB2", 0); Servicos(sim, 3, "mrxsmb20"); break;
                case "tpm": Politica(sim, @"HKLM\SYSTEM\Setup\MoSetup", "AllowUpgradesWithUnsupportedTPMOrCPU", 1); break;
                case "backupRegistro": Politica(sim, Ctrl + @"Session Manager\Configuration Manager", "EnablePeriodicBackup", 1); break;
                case "loginDetalhado": Politica(sim, @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "verbosestatus", 1); break;
                case "utc": Politica(sim, Ctrl + "TimeZoneInformation", "RealTimeIsUniversal", 1); break;
                case "drivers": Politica(sim, Win + "WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 1); break;
                default: throw new ArgumentException("ajuste sem ação: " + id);
            }
        }

        /// <summary>Liga ou desliga a proteção no disco do Windows. Desligar apaga os pontos existentes.</summary>
        public static void Restauracao(bool sim)
        {
            using (ManagementClass c = new ManagementClass(@"\\.\root\default:SystemRestore"))
            using (ManagementBaseObject p = c.GetMethodParameters(sim ? "Enable" : "Disable")) { p["Drive"] = Path.GetPathRoot(Environment.SystemDirectory); c.InvokeMethod(sim ? "Enable" : "Disable", p, null); }
        }
    }
}
