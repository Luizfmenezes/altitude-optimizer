// Altitude Optimizer. Lista de ajustes do programa.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Altitude {
    public enum Aba { Desempenho, ModoJogo, Privacidade, Windows11, Recursos, Avancado }

    public sealed class Ajuste {
        public string Id;
        public Aba Aba;
        public string GrupoPt, GrupoEn, Pt, En, SobrePt, SobreEn;
        public Action Ligar, Desligar;
        /// <summary>Lê no Windows se o ajuste está ligado agora.</summary>
        public Func<bool> Estado;
        public bool Recomendado, Reinicia, Explorador;
        /// <summary>Aviso mostrado antes de ligar, quando pode quebrar algo.</summary>
        public string RiscoPt, RiscoEn;

        public string Nome { get { return Idioma.T(Pt, En); } }
        public string Sobre { get { return Idioma.T(SobrePt, SobreEn); } }
        public string Grupo { get { return Idioma.T(GrupoPt, GrupoEn); } }
        public string Risco { get { return Idioma.T(RiscoPt, RiscoEn); } }
        public bool Ativo { get { try { return Estado(); } catch { return false; } } }
    }

    public static class Catalogo {
        const string Adv = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        const string PolWin = @"HKLM\SOFTWARE\Policies\Microsoft\Windows\";
        const string Cdm = @"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";

        static List<Ajuste> _todos;
        public static List<Ajuste> Todos { get { return _todos ?? (_todos = Criar()); } }
        public static Ajuste Um(string id) { return Todos.FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase)); }

        /// <summary>O que entra no perfil Altitude. Em notebook, o plano de energia fica de fora.</summary>
        public static IEnumerable<Ajuste> Perfil { get { return Todos.Where(a => a.Recomendado && !(a.Id == "planoEnergia" && Sistema.TemBateria)); } }

        static List<Ajuste> Criar()
        {
            List<Ajuste> l = new List<Ajuste>();
            Aba aba = Aba.Desempenho; string gp = "", ge = "";
            Action<Aba, string, string> grupo = (a, p, e) => { aba = a; gp = p; ge = e; };
            Func<string, string, string, string, string, Action, Action, Func<bool>, Ajuste> novo = (id, pt, en, spt, sen, lig, des, est) =>
            {
                Ajuste a = new Ajuste { Id = id, Aba = aba, GrupoPt = gp, GrupoEn = ge, Pt = pt, En = en, SobrePt = spt, SobreEn = sen, Ligar = lig, Desligar = des, Estado = est };
                l.Add(a); return a;
            };

            // ---------------------------------------------------------------- Desempenho
            grupo(Aba.Desempenho, "Resposta do sistema", "System response");
            novo("desempenho", "Otimizar o Windows", "Optimize Windows",
                "Fecha programas travados mais rápido e tira esperas do sistema.", "Closes hung programs sooner and removes system waits.",
                Novidades.DesempenhoLigar, Novidades.DesempenhoDesligar, () => Reg.E(@"HKLM\SYSTEM\CurrentControlSet\Control", "WaitToKillServiceTimeout", "2000")).Recomendado = true;
            novo("menus", "Abrir menus sem atraso", "Open menus instantly",
                "Os menus aparecem na hora, sem a espera padrão de 0,4 segundo.", "Menus show at once, without the default 0.4 second wait.",
                () => Mudancas.Fazer("menus", true), () => Mudancas.Fazer("menus", false), () => Reg.E(@"HKCU\Control Panel\Desktop", "MenuShowDelay", "0")).Recomendado = true;
            novo("efeitos", "Reduzir efeitos visuais", "Reduce visual effects",
                "Desliga animações e transparência. As fontes suaves e as miniaturas continuam.", "Turns off animations and transparency. Smooth fonts and thumbnails stay.",
                Novidades.EfeitosLigar, Novidades.EfeitosDesligar, () => Reg.E(@"HKCU\Control Panel\Desktop\WindowMetrics", "MinAnimate", "0") && Reg.E(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0))
                .Com(a => { a.Recomendado = true; a.Explorador = true; });
            novo("inicioRapido", "Iniciar programas sem espera", "Start programs without waiting",
                "Tira o atraso que o Windows aplica aos programas da inicialização.", "Removes the delay Windows applies to startup programs.",
                () => Reg.Gravar(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0),
                () => Reg.Apagar(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec"),
                () => Reg.E(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0)).Recomendado = true;
            novo("segundoPlano", "Impedir apps da Store em segundo plano", "Stop Store apps in the background",
                "Economiza memória. Alarmes e avisos desses apps só chegam com eles abertos.", "Saves memory. Alarms and alerts from these apps only arrive while they are open.",
                () => Reg.Gravar(PolWin + "AppPrivacy", "LetAppsRunInBackground", 2), () => Reg.Apagar(PolWin + "AppPrivacy", "LetAppsRunInBackground"),
                () => Reg.E(PolWin + "AppPrivacy", "LetAppsRunInBackground", 2)).Recomendado = true;
            novo("compatibilidade", "Desligar o assistente de compatibilidade", "Turn off the compatibility assistant",
                "Para de vigiar programas antigos em busca de problemas.", "Stops watching older programs for problems.",
                () => Mudancas.Fazer("compatibilidade", true), () => Mudancas.Fazer("compatibilidade", false), () => Servico.Desativado("PcaSvc"));
            novo("errosWindows", "Desligar relatórios de erro", "Turn off error reports",
                "Não grava nem envia relatórios quando um programa trava.", "Does not record or send reports when a program crashes.",
                () => Mudancas.Fazer("errosWindows", true), () => Mudancas.Fazer("errosWindows", false), () => Reg.E(PolWin + "Windows Error Reporting", "Disabled", 1)).Recomendado = true;

            grupo(Aba.Desempenho, "Processador e energia", "Processor and power");
            novo("planoEnergia", "Usar o plano de energia Altitude", "Use the Altitude power plan",
                "Desempenho máximo, sem suspender USB e PCIe. Gasta mais bateria em notebook.", "Maximum performance, with no USB or PCIe suspend. Uses more battery on laptops.",
                Novidades.PlanoLigar, Novidades.PlanoDesligar, () => Novidades.PlanoAtivo == Novidades.PlanoAltitude).Recomendado = true;
            novo("limitacaoEnergia", "Não limitar programas em segundo plano", "Do not throttle background programs",
                "O Windows deixa de reduzir a velocidade do processador para eles.", "Windows stops lowering processor speed for them.",
                () => Reg.Gravar(@"HKLM\SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1),
                () => Reg.Apagar(@"HKLM\SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff"),
                () => Reg.E(@"HKLM\SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1)).Com(a => { a.Recomendado = true; a.Reinicia = true; });
            novo("prioridadeJanela", "Priorizar a janela em uso", "Prioritize the active window",
                "O programa que você está usando recebe mais tempo de processador.", "The program you are using gets more processor time.",
                () => Reg.Gravar(@"HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38),
                () => Reg.Gravar(@"HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 2),
                () => Reg.E(@"HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38)).Recomendado = true;
            novo("vbs", "Desligar a segurança por virtualização", "Turn off virtualization-based security",
                "Ganha desempenho em jogos. Alguns antitrapaças pedem que ela esteja ligada.", "Improves game performance. Some anti-cheats require it on.",
                Novidades.VbsDesligada, Novidades.VbsPadrao, () => Reg.E(@"HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 0)).Com(a => { a.Recomendado = true; a.Reinicia = true; });
            novo("hibernacao", "Desligar a hibernação", "Turn off hibernation",
                "Libera vários GB no disco e desliga a inicialização rápida.", "Frees several GB and turns off fast startup.",
                () => Mudancas.Fazer("hibernacao", true), () => Mudancas.Fazer("hibernacao", false), () => Reg.E(@"HKLM\SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled", 0)).Recomendado = true;
            novo("esperaModerna", "Desligar o modo de espera moderno", "Turn off modern standby",
                "Em notebook, usa a suspensão clássica, que gasta menos bateria.", "On laptops, uses classic sleep, which drains less battery.",
                () => Mudancas.Fazer("esperaModerna", true), () => Mudancas.Fazer("esperaModerna", false), () => Reg.E(@"HKLM\SYSTEM\CurrentControlSet\Control\Power", "PlatformAoAcOverride", 0)).Reinicia = true;

            grupo(Aba.Desempenho, "Disco e memória", "Disk and memory");
            novo("ntfs", "Não registrar o último acesso a arquivos", "Do not record last file access",
                "Evita uma gravação no disco a cada arquivo aberto.", "Avoids one disk write for every file opened.",
                () => Mudancas.Fazer("ntfs", true), () => Mudancas.Fazer("ntfs", false), Novidades.UltimoAcessoDesligado).Recomendado = true;
            novo("superfetch", "Desligar o SysMain (Superfetch)", "Turn off SysMain (Superfetch)",
                "Útil em disco rígido antigo. Em SSD, quase não faz diferença.", "Useful on old hard drives. Makes little difference on an SSD.",
                () => Mudancas.Fazer("superfetch", true), () => Mudancas.Fazer("superfetch", false), () => Servico.Desativado("SysMain"));
            novo("indexacao", "Desligar a indexação da busca", "Turn off search indexing",
                "Menos uso de disco. A busca do Windows fica mais lenta.", "Less disk use. Windows search gets slower.",
                () => Mudancas.Fazer("indexacao", true), () => Mudancas.Fazer("indexacao", false), () => Servico.Desativado("WSearch"));
            novo("restauracao", "Desligar a Restauração do Sistema", "Turn off System Restore",
                "Libera espaço e apaga os pontos existentes.", "Frees space and deletes existing points.",
                () => Mudancas.Fazer("restauracao", true), () => Mudancas.Fazer("restauracao", false), () => Reg.E(@"HKLM\SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", "DisableSR", 1))
                .Com(a => { a.RiscoPt = "Todos os pontos de restauração serão apagados e você não poderá voltar o Windows a um estado anterior."; a.RiscoEn = "All restore points will be deleted and you will not be able to roll Windows back."; });

            // ---------------------------------------------------------------- Modo jogo (ajustes fixos)
            grupo(Aba.ModoJogo, "Ajustes para jogos", "Game settings");
            novo("jogosPrioridade", "Dar prioridade a jogos", "Prioritize games",
                "O Windows reserva mais processador e disco para jogos.", "Windows reserves more processor and disk time for games.",
                Novidades.JogosLigar, Novidades.JogosDesligar, () => Reg.E(Novidades.PerfilMidia + @"\Tasks\Games", "Scheduling Category", "High") && Reg.E(Novidades.PerfilMidia, "SystemResponsiveness", 10)).Recomendado = true;
            novo("gpuHardware", "Agendamento da GPU por hardware", "Hardware GPU scheduling",
                "A placa de vídeo cuida da própria fila. Necessário para geração de quadros.", "The graphics card manages its own queue. Required for frame generation.",
                () => Reg.Gravar(@"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2), () => Reg.Gravar(@"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 1),
                () => Reg.E(@"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2)).Com(a => { a.Recomendado = true; a.Reinicia = true; });
            novo("modoJogoWindows", "Modo de Jogo do Windows", "Windows Game Mode",
                "Evita atualizações e avisos durante o jogo.", "Avoids updates and notifications while you play.",
                Novidades.ModoJogoWindowsLigar, Novidades.ModoJogoWindowsDesligar, () => !Reg.E(@"HKCU\Software\Microsoft\GameBar", "AutoGameModeEnabled", 0)).Recomendado = true;
            novo("timer", "Temporizador preciso para todos os programas", "Precise timer for all programs",
                "Volta ao comportamento antigo do relógio do sistema, com quadros mais regulares.", "Restores the older system timer behavior, for steadier frames.",
                () => Reg.Gravar(@"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", 1),
                () => Reg.Apagar(@"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests"),
                () => Reg.E(@"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", 1)).Com(a => { a.Recomendado = true; a.Reinicia = true; });
            novo("gravacao", "Desligar a gravação da Game Bar", "Turn off Game Bar recording",
                "Para a captura em segundo plano. O OBS e similares continuam funcionando.", "Stops background capture. OBS and similar tools keep working.",
                () => Mudancas.Fazer("gravacao", true), () => Mudancas.Fazer("gravacao", false), () => Reg.E(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0)).Recomendado = true;
            novo("mouse", "Desligar a aceleração do mouse", "Turn off mouse acceleration",
                "O cursor anda sempre a mesma distância para o mesmo movimento.", "The pointer always travels the same distance for the same movement.",
                Novidades.MouseLigar, Novidades.MouseDesligar, () => Reg.E(@"HKCU\Control Panel\Mouse", "MouseSpeed", "0")).Reinicia = true;
            novo("redeJogos", "Não limitar a rede durante mídia", "Do not throttle the network during media",
                "Remove o limite de pacotes que o Windows aplica quando há som ou vídeo.", "Removes the packet limit Windows applies while audio or video plays.",
                () => Mudancas.Fazer("redeJogos", true), () => Mudancas.Fazer("redeJogos", false), () => Reg.E(Novidades.PerfilMidia, "NetworkThrottlingIndex", -1));
            novo("xbox", "Desligar os serviços do Xbox", "Turn off Xbox services",
                "Só para quem não usa Game Pass, Minecraft ou jogos da Store.", "Only if you do not use Game Pass, Minecraft or Store games.",
                () => Mudancas.Fazer("xbox", true), () => Mudancas.Fazer("xbox", false), () => Servico.Desativado("XblAuthManager"));

            // ---------------------------------------------------------------- Privacidade
            grupo(Aba.Privacidade, "Windows", "Windows");
            novo("telemetriaServicos", "Desligar serviços de telemetria", "Turn off telemetry services",
                "Para os serviços que enviam dados de uso à Microsoft.", "Stops the services that send usage data to Microsoft.",
                () => Mudancas.Fazer("telemetriaServicos", true), () => Mudancas.Fazer("telemetriaServicos", false), () => Servico.Desativado("DiagTrack") && Reg.E(PolWin + "AppCompat", "AITEnable", 0)).Recomendado = true;
            novo("telemetriaTarefas", "Desligar tarefas de telemetria", "Turn off telemetry tasks",
                "Desliga as tarefas agendadas que coletam dados.", "Turns off the scheduled tasks that collect data.",
                () => Mudancas.Fazer("telemetriaTarefas", true), () => Mudancas.Fazer("telemetriaTarefas", false), Novidades.TarefasTelemetriaDesligadas).Recomendado = true;
            novo("ia", "Desligar Copilot e Recall", "Turn off Copilot and Recall",
                "Também impede que o Windows guarde imagens da tela.", "Also keeps Windows from saving screen snapshots.",
                Novidades.IaDesligar, Novidades.IaLigar, () => Reg.E(PolWin + "WindowsCopilot", "TurnOffWindowsCopilot", 1) && Reg.E(PolWin + "WindowsAI", "DisableAIDataAnalysis", 1)).Recomendado = true;
            novo("anuncios", "Desligar anúncios e sugestões", "Turn off ads and suggestions",
                "Tira propagandas do menu Iniciar, das Configurações e dos avisos.", "Removes ads from Start, Settings and notifications.",
                () => Mudancas.Fazer("anuncios", true), () => Mudancas.Fazer("anuncios", false), () => Reg.E(Cdm, "SystemPaneSuggestionsEnabled", 0) && Reg.E(Cdm, "SubscribedContent-338388Enabled", 0)).Recomendado = true;
            novo("buscaWeb", "Tirar a web da busca do Windows", "Remove the web from Windows search",
                "A busca mostra só seus arquivos, apps e configurações.", "Search shows only your files, apps and settings.",
                () => Mudancas.Fazer("buscaWeb", true), () => Mudancas.Fazer("buscaWeb", false), () => Reg.E(PolWin + "Windows Search", "DisableWebSearch", 1) && Reg.E(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0)).Recomendado = true;
            novo("privacidade", "Privacidade reforçada", "Enhanced privacy",
                "Bloqueia localização, biometria, sincronização e dispositivos próximos.", "Blocks location, biometrics, sync and nearby devices.",
                () => Mudancas.Fazer("privacidade", true), () => Mudancas.Fazer("privacidade", false), () => Reg.E(PolWin + "LocationAndSensors", "DisableLocation", 1) && Reg.E(PolWin + "System", "EnableCdp", 0));
            novo("sensores", "Desligar serviços de sensores", "Turn off sensor services",
                "Rotação automática e brilho adaptável deixam de funcionar.", "Auto-rotate and adaptive brightness stop working.",
                () => Mudancas.Fazer("sensores", true), () => Mudancas.Fazer("sensores", false), () => Servico.Desativado("SensorService"));
            novo("areaTransferencia", "Desligar o histórico da área de transferência", "Turn off clipboard history",
                "O Win+V deixa de funcionar.", "Win+V stops working.",
                () => Mudancas.Fazer("areaTransferencia", true), () => Mudancas.Fazer("areaTransferencia", false), () => Reg.E(PolWin + "System", "AllowClipboardHistory", 0));
            novo("midia", "Desligar o compartilhamento de mídia", "Turn off media sharing",
                "Para o serviço de rede do Windows Media Player.", "Stops the Windows Media Player network service.",
                () => Mudancas.Fazer("midia", true), () => Mudancas.Fazer("midia", false), () => Servico.Desativado("WMPNetworkSvc"));
            novo("defenderTelemetria", "Não enviar amostras do Defender", "Do not send Defender samples",
                "Desliga a nuvem do Defender, que ajuda a barrar vírus novos.", "Turns off Defender cloud protection, which helps stop new viruses.",
                () => Mudancas.Fazer("defenderTelemetria", true), () => Mudancas.Fazer("defenderTelemetria", false), () => Reg.E(@"HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\Spynet", "SpynetReporting", 0))
                .Com(a => { a.RiscoPt = "O Defender continua ligado, mas demora mais para reconhecer vírus novos."; a.RiscoEn = "Defender stays on, but takes longer to recognize new viruses."; });

            grupo(Aba.Privacidade, "Programas", "Programs");
            novo("chrome", "Desligar telemetria do Chrome", "Turn off Chrome telemetry", "Para o envio de estatísticas de uso.", "Stops sending usage statistics.",
                () => Mudancas.Fazer("chrome", true), () => Mudancas.Fazer("chrome", false), () => Reg.E(@"HKLM\SOFTWARE\Policies\Google\Chrome", "MetricsReportingEnabled", 0));
            novo("firefox", "Desligar telemetria do Firefox", "Turn off Firefox telemetry", "Para o envio de estatísticas de uso.", "Stops sending usage statistics.",
                () => Mudancas.Fazer("firefox", true), () => Mudancas.Fazer("firefox", false), () => Reg.E(@"HKLM\SOFTWARE\Policies\Mozilla\Firefox", "DisableTelemetry", 1));
            novo("edge", "Desligar telemetria do Edge", "Turn off Edge telemetry", "Para o envio de estatísticas e de personalização.", "Stops sending statistics and personalization data.",
                () => Mudancas.Fazer("edge", true), () => Mudancas.Fazer("edge", false), () => Reg.E(@"HKLM\SOFTWARE\Policies\Microsoft\Edge", "MetricsReportingEnabled", 0));
            novo("edgeBarra", "Tirar a barra lateral do Edge", "Remove the Edge sidebar", "Remove a barra do Copilot e as campanhas do Edge.", "Removes the Copilot bar and Edge campaigns.",
                () => Mudancas.Fazer("edgeBarra", true), () => Mudancas.Fazer("edgeBarra", false), () => Reg.E(@"HKLM\SOFTWARE\Policies\Microsoft\Edge", "HubsSidebarEnabled", 0));
            novo("office", "Desligar telemetria do Office", "Turn off Office telemetry", "Vale para o Office 2016 ou mais novo.", "Applies to Office 2016 or newer.",
                () => Mudancas.Fazer("office", true), () => Mudancas.Fazer("office", false), () => Reg.E(@"HKCU\Software\Policies\Microsoft\Office\16.0\osm", "enablelogging", 0));
            novo("visualStudio", "Desligar telemetria do Visual Studio", "Turn off Visual Studio telemetry", "Para o envio de estatísticas e de comentários.", "Stops sending statistics and feedback.",
                () => Mudancas.Fazer("visualStudio", true), () => Mudancas.Fazer("visualStudio", false), () => Reg.E(@"HKCU\Software\Microsoft\VisualStudio\Telemetry", "TurnOffSwitch", 1));
            novo("nvidia", "Desligar telemetria da NVIDIA", "Turn off NVIDIA telemetry", "Só tem efeito com o driver da NVIDIA instalado.", "Only works with the NVIDIA driver installed.",
                () => Mudancas.Fazer("nvidia", true), () => Mudancas.Fazer("nvidia", false), () => Reg.E(@"HKLM\SOFTWARE\NVIDIA Corporation\NvControlPanel2\Client", "OptInOrOutPreference", 0));

            // ---------------------------------------------------------------- Windows 11
            grupo(Aba.Windows11, "Barra de tarefas e menu Iniciar", "Taskbar and Start");
            novo("barraEsquerda", "Alinhar a barra à esquerda", "Align the taskbar to the left", "O botão Iniciar vai para o canto, como no Windows 10.", "The Start button moves to the corner, as in Windows 10.",
                () => Mudancas.Fazer("barraEsquerda", true), () => Mudancas.Fazer("barraEsquerda", false), () => Reg.E(Adv, "TaskbarAl", 0));
            novo("widgets", "Desligar widgets e notícias", "Turn off widgets and news", "Remove o painel de widgets e o clima da barra.", "Removes the widgets panel and the taskbar weather.",
                Novidades.WidgetsDesligar, Novidades.WidgetsLigar, () => Reg.E(@"HKLM\SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0)).Com(a => { a.Recomendado = true; a.Explorador = true; });
            novo("chat", "Tirar o Chat da barra", "Remove Chat from the taskbar", "Esconde o ícone do Teams pessoal.", "Hides the personal Teams icon.",
                () => Mudancas.Fazer("chat", true), () => Mudancas.Fazer("chat", false), () => Reg.E(Adv, "TaskbarMn", 0)).Recomendado = true;
            novo("caixaBusca", "Esconder a busca da barra", "Hide search on the taskbar", "A tecla Windows continua abrindo a busca.", "The Windows key still opens search.",
                () => Mudancas.Fazer("caixaBusca", true), () => Mudancas.Fazer("caixaBusca", false), () => Reg.E(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Search", "SearchboxTaskbarMode", 0));
            novo("finalizarTarefa", "Finalizar tarefa pela barra", "End task from the taskbar", "Mostra essa opção ao clicar com o botão direito em um app aberto.", "Shows this option when you right-click an open app.",
                () => Reg.Gravar(Adv + @"\TaskbarDeveloperSettings", "TaskbarEndTask", 1), () => Reg.Gravar(Adv + @"\TaskbarDeveloperSettings", "TaskbarEndTask", 0),
                () => Reg.E(Adv + @"\TaskbarDeveloperSettings", "TaskbarEndTask", 1)).Recomendado = true;
            novo("iconesBandeja", "Mostrar todos os ícones da bandeja", "Show all tray icons", "Nenhum ícone fica escondido ao lado do relógio.", "No icon stays hidden next to the clock.",
                () => Mudancas.Fazer("iconesBandeja", true), () => Mudancas.Fazer("iconesBandeja", false), () => Reg.E(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer", "EnableAutoTray", 0)).Explorador = true;

            grupo(Aba.Windows11, "Explorador de Arquivos", "File Explorer");
            novo("menuClassico", "Menu clássico do botão direito", "Classic right-click menu", "Mostra todas as opções de uma vez, sem \"Mostrar mais opções\".", "Shows every option at once, without \"Show more options\".",
                () => Mudancas.Fazer("menuClassico", true), () => Mudancas.Fazer("menuClassico", false), () => Reg.Existe(@"HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32")).Explorador = true;
            novo("compacto", "Modo compacto", "Compact mode", "Menos espaço entre os arquivos.", "Less space between files.",
                () => Mudancas.Fazer("compacto", true), () => Mudancas.Fazer("compacto", false), () => Reg.E(Adv, "UseCompactMode", 1)).Explorador = true;
            novo("historico", "Não mostrar arquivos recentes", "Do not show recent files", "O Explorador abre em Este Computador, sem histórico.", "Explorer opens in This PC, with no history.",
                () => Mudancas.Fazer("historico", true), () => Mudancas.Fazer("historico", false), () => Reg.E(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer", "ShowRecent", 0));
            novo("transmitir", "Tirar \"Transmitir para dispositivo\"", "Remove \"Cast to device\"", "Remove essa opção do menu do botão direito.", "Removes this option from the right-click menu.",
                () => Mudancas.Fazer("transmitir", true), () => Mudancas.Fazer("transmitir", false), () => Reg.Ler(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{7AD84985-87B4-4a16-BE58-8B72A5B390F7}") != null).Explorador = true;
            novo("caminhosLongos", "Permitir caminhos longos", "Allow long paths", "Aceita pastas e arquivos com mais de 260 caracteres no caminho.", "Accepts folder and file paths longer than 260 characters.",
                () => Mudancas.Fazer("caminhosLongos", true), () => Mudancas.Fazer("caminhosLongos", false), () => Reg.E(@"HKLM\SYSTEM\CurrentControlSet\Control\FileSystem", "LongPathsEnabled", 1)).Recomendado = true;
            novo("fotosClassico", "Visualizador de Fotos clássico", "Classic Photo Viewer", "Traz de volta o visualizador do Windows 7.", "Brings back the Windows 7 viewer.",
                () => Mudancas.Fazer("fotosClassico", true), () => Mudancas.Fazer("fotosClassico", false), () => Reg.E(@"HKLM\SOFTWARE\Microsoft\Windows Photo Viewer\Capabilities\FileAssociations", ".jpg", "PhotoViewer.FileAssoc.Tiff"));

            grupo(Aba.Windows11, "Janelas, teclado e toque", "Windows, keyboard and touch");
            novo("encaixe", "Desligar os layouts de encaixe", "Turn off snap layouts", "O menu de layouts não aparece ao passar o mouse em maximizar.", "The layouts menu no longer appears over the maximize button.",
                () => Mudancas.Fazer("encaixe", true), () => Mudancas.Fazer("encaixe", false), () => Reg.E(Adv, "EnableSnapAssistFlyout", 0));
            novo("teclasAderencia", "Desligar as teclas de aderência", "Turn off sticky keys", "Apertar Shift cinco vezes não interrompe mais o jogo.", "Pressing Shift five times no longer interrupts a game.",
                () => Mudancas.Fazer("teclasAderencia", true), () => Mudancas.Fazer("teclasAderencia", false), () => Reg.E(@"HKCU\Control Panel\Accessibility\StickyKeys", "Flags", "506")).Recomendado = true;
            novo("tinta", "Desligar o Windows Ink", "Turn off Windows Ink", "Só para quem não usa caneta.", "Only if you do not use a pen.",
                () => Mudancas.Fazer("tinta", true), () => Mudancas.Fazer("tinta", false), () => Reg.E(@"HKLM\SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", "AllowWindowsInkWorkspace", 0));
            novo("ortografia", "Desligar correção e previsão de texto", "Turn off spelling and text prediction", "Vale para o teclado virtual e apps da Store.", "Applies to the touch keyboard and Store apps.",
                () => Mudancas.Fazer("ortografia", true), () => Mudancas.Fazer("ortografia", false), () => Reg.E(@"HKCU\SOFTWARE\Microsoft\TabletTip\1.7", "EnableSpellchecking", 0));
            novo("adesivos", "Desligar adesivos da área de trabalho", "Turn off desktop stickers", "Recurso escolar que enfeita o papel de parede.", "School feature that decorates the wallpaper.",
                () => Mudancas.Fazer("adesivos", true), () => Mudancas.Fazer("adesivos", false), () => Reg.Ler(@"HKLM\SOFTWARE\Microsoft\PolicyManager\current\device\Stickers", "EnableStickers") == null);
            novo("volumeClassico", "Controle de volume clássico", "Classic volume control", "Usa o controle de volume do Windows 7, se disponível.", "Uses the Windows 7 volume control, when available.",
                () => Mudancas.Fazer("volumeClassico", true), () => Mudancas.Fazer("volumeClassico", false), () => Reg.E(@"HKLM\Software\Microsoft\Windows NT\CurrentVersion\MTCUVC", "EnableMtcUvc", 0));

            grupo(Aba.Windows11, "Store, OneDrive e Insider", "Store, OneDrive and Insider");
            novo("onedrive", "Desligar o OneDrive", "Turn off OneDrive", "Impede a sincronização. Seus arquivos não são apagados.", "Stops syncing. Your files are not deleted.",
                () => Mudancas.Fazer("onedrive", true), () => Mudancas.Fazer("onedrive", false), () => Reg.E(PolWin + "OneDrive", "DisableFileSyncNGSC", 1)).Recomendado = true;
            novo("storeAtualizacoes", "Não atualizar apps da Store sozinhos", "Do not auto-update Store apps", "Você atualiza pela própria Store quando quiser.", "You update from the Store whenever you want.",
                () => Mudancas.Fazer("storeAtualizacoes", true), () => Mudancas.Fazer("storeAtualizacoes", false), () => Reg.E(@"HKLM\SOFTWARE\Policies\Microsoft\WindowsStore", "AutoDownload", 2));
            novo("insider", "Desligar o programa Insider", "Turn off the Insider program", "Para o serviço de versões de teste do Windows.", "Stops the Windows preview builds service.",
                () => Mudancas.Fazer("insider", true), () => Mudancas.Fazer("insider", false), () => Servico.Desativado("wisvc"));

            // ---------------------------------------------------------------- Recursos (chave ligada = recurso ligado)
            grupo(Aba.Recursos, "Recursos do Windows", "Windows features");
            novo("recImpressora", "Impressora e PDF", "Printer and PDF", "Necessário para imprimir e para o \"Microsoft Print to PDF\".", "Needed to print and for \"Microsoft Print to PDF\".",
                () => Servico.Inicio("Spooler", 2, true), () => Servico.Inicio("Spooler", 4), () => !Servico.Desativado("Spooler"));
            novo("recSd", "Leitor de cartão SD", "SD card reader", "Vale para leitores internos. Leitores USB funcionam sempre.", "Applies to built-in readers. USB readers always work.",
                () => Servico.Inicio("sdbus", 3), Novidades.DesligarSd, () => !Servico.Desativado("sdbus")).Reinicia = true;
            novo("recDvd", "DVD e abrir arquivos ISO", "DVD and opening ISO files", "Também permite abrir uma ISO com dois cliques.", "Also lets you open an ISO with a double-click.",
                () => Servico.Inicio("cdrom", 1), () => Servico.Inicio("cdrom", 4), () => !Servico.Desativado("cdrom")).Reinicia = true;
            novo("recHello", "PIN e Windows Hello", "PIN and Windows Hello", "Permite entrar com PIN, digital ou rosto.", "Lets you sign in with a PIN, fingerprint or face.",
                Novidades.HelloLigar, Novidades.HelloDesligar, () => !Reg.E(@"HKLM\SOFTWARE\Policies\Microsoft\PassportForWork", "Enabled", 0)).Reinicia = true;
            novo("recBitlocker", "BitLocker", "BitLocker", "Permite criptografar discos. Ligar aqui não criptografa nada sozinho.", "Lets you encrypt drives. Turning this on does not encrypt anything by itself.",
                () => Servico.Inicio("BDESVC", 3), () => Servico.Inicio("BDESVC", 4), () => !Servico.Desativado("BDESVC"));
            novo("recVpn", "VPN nativa do Windows", "Built-in Windows VPN", "Tailscale, WireGuard e similares não precisam disto.", "Tailscale, WireGuard and similar tools do not need this.",
                () => { Servico.Inicio("RasMan", 3); Servico.Inicio("SstpSvc", 3); }, () => { Servico.Inicio("SstpSvc", 4); Servico.Inicio("RasMan", 4); }, () => !Servico.Desativado("RasMan")).Reinicia = true;
            novo("recBloqueio", "Escolher a imagem da tela de bloqueio", "Choose the lock screen picture", "Desligado, fica a imagem da Altitude e as Configurações não deixam trocar.", "When off, the Altitude picture stays and Settings will not let you change it.",
                Novidades.BloqueioLivre, Novidades.BloqueioAltitude, () => !Reg.E(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\PersonalizationCSP", "LockScreenImageStatus", 1));
            // O Windows 11 não traz mais o serviço: só aparece em PC que o recebeu de outra versão.
            if (Servico.Existe("Fax")) novo("recFax", "Fax", "Fax", "Serviço de fax do Windows.", "Windows fax service.",
                () => Mudancas.Fazer("recFax", true), () => Mudancas.Fazer("recFax", false), () => Servico.Existe("Fax") && !Servico.Desativado("Fax"));

            // ---------------------------------------------------------------- Avançado
            grupo(Aba.Avancado, "Use só se souber o que faz", "Use only if you know what it does");
            novo("smartscreen", "Desligar o SmartScreen", "Turn off SmartScreen", "O Windows deixa de avisar sobre programas desconhecidos.", "Windows stops warning about unknown programs.",
                () => Mudancas.Fazer("smartscreen", true), () => Mudancas.Fazer("smartscreen", false), () => Reg.E(PolWin + "System", "EnableSmartScreen", 0))
                .Com(a => { a.RiscoPt = "Arquivos perigosos baixados da internet vão abrir sem nenhum aviso."; a.RiscoEn = "Dangerous files from the internet will open with no warning."; });
            novo("smb1", "Desligar o SMBv1", "Turn off SMBv1", "Protocolo antigo e inseguro. Já vem desligado no Windows 11.", "Old, insecure protocol. Already off in Windows 11.",
                Novidades.Smb1Desligar, Novidades.Smb1Ligar, Novidades.Smb1Desligado).Reinicia = true;
            novo("smb2", "Desligar o SMBv2", "Turn off SMBv2", "Desliga o compartilhamento de arquivos na rede.", "Turns off file sharing on the network.",
                () => Mudancas.Fazer("smb2", true), () => Mudancas.Fazer("smb2", false), () => Servico.Desativado("mrxsmb20"))
                .Com(a => { a.Reinicia = true; a.RiscoPt = "Pastas compartilhadas, NAS e impressoras de rede deixam de funcionar."; a.RiscoEn = "Shared folders, NAS and network printers will stop working."; });
            novo("tpm", "Ignorar a exigência de TPM", "Skip the TPM requirement", "Permite atualizar o Windows em PC sem os requisitos.", "Lets you upgrade Windows on an unsupported PC.",
                () => Mudancas.Fazer("tpm", true), () => Mudancas.Fazer("tpm", false), () => Reg.E(@"HKLM\SYSTEM\Setup\MoSetup", "AllowUpgradesWithUnsupportedTPMOrCPU", 1));
            novo("hpet", "Desligar o HPET", "Turn off HPET", "Muda o relógio usado pelo Windows. O resultado varia de um PC para outro.", "Changes the clock Windows uses. Results vary between PCs.",
                Novidades.HpetDesligar, Novidades.HpetPadrao, Novidades.HpetDesligado)
                .Com(a => { a.Reinicia = true; a.RiscoPt = "Em alguns PCs isso piora o desempenho. Se notar travadas, desfaça."; a.RiscoEn = "On some PCs this lowers performance. If you notice stutter, undo it."; });
            novo("nucleos", "Manter todos os núcleos acordados", "Keep all cores awake", "Impede o Windows de estacionar núcleos do processador.", "Keeps Windows from parking processor cores.",
                Novidades.NucleosAcordados, Novidades.NucleosPadrao, Novidades.NucleosEstao).Reinicia = true;
            novo("svchost", "Juntar processos do Windows", "Group Windows processes", "Menos processos svchost e um pouco menos de memória.", "Fewer svchost processes and slightly less memory.",
                Novidades.SvchostJuntar, Novidades.SvchostSeparar, Novidades.SvchostJunto)
                .Com(a => { a.Reinicia = true; a.RiscoPt = "Se um serviço travar, outros do mesmo grupo param junto."; a.RiscoEn = "If one service crashes, others in its group stop too."; });
            novo("backupRegistro", "Cópia automática do registro", "Automatic registry backup", "O Windows volta a guardar uma cópia em System32\\config\\RegBack.", "Windows again keeps a copy in System32\\config\\RegBack.",
                () => Mudancas.Fazer("backupRegistro", true), () => Mudancas.Fazer("backupRegistro", false), () => Reg.E(@"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Configuration Manager", "EnablePeriodicBackup", 1));
            novo("loginDetalhado", "Mostrar detalhes ao ligar e desligar", "Show details at startup and shutdown", "Mostra o que o Windows está fazendo nessas telas.", "Shows what Windows is doing on those screens.",
                () => Mudancas.Fazer("loginDetalhado", true), () => Mudancas.Fazer("loginDetalhado", false), () => Reg.E(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "verbosestatus", 1));
            novo("utc", "Usar hora UTC na placa-mãe", "Use UTC time on the motherboard", "Corrige a hora em PC com Windows e Linux.", "Fixes the clock on PCs with Windows and Linux.",
                () => Mudancas.Fazer("utc", true), () => Mudancas.Fazer("utc", false), () => Reg.E(@"HKLM\SYSTEM\CurrentControlSet\Control\TimeZoneInformation", "RealTimeIsUniversal", 1)).Reinicia = true;
            return l;
        }

        static Ajuste Com(this Ajuste a, Action<Ajuste> f) { f(a); return a; }
    }
}
