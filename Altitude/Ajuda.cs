// Altitude Optimizer. Explica cada ajuste em linguagem simples: para quem serve e quando evitar.
using System.Collections.Generic;

namespace Altitude {
    public sealed class Explicacao {
        public string BomPt, EvitePt, BomEn, EviteEn;
        public string Bom { get { return Idioma.T(BomPt, BomEn); } }
        /// <summary>Vazio quando não há motivo conhecido para evitar.</summary>
        public string Evite { get { return Idioma.T(EvitePt, EviteEn); } }
        /// <summary>A mesma frase, para juntar a "Evite se".</summary>
        public string EviteSe { get { string e = Evite; return e.Length == 0 ? "" : Idioma.T("Evite se ", "Avoid if ") + char.ToLower(e[0]) + e.Substring(1); } }
    }

    public static class Ajuda {
        static readonly Dictionary<string, Explicacao> T = new Dictionary<string, Explicacao>();
        static void A(string id, string bom, string evite, string bomEn, string eviteEn) { T[id] = new Explicacao { BomPt = bom, EvitePt = evite, BomEn = bomEn, EviteEn = eviteEn }; }

        public static Explicacao De(string id) { Explicacao e; return T.TryGetValue(id, out e) ? e : null; }
        public static IEnumerable<string> Ids { get { return T.Keys; } }

        static Ajuda()
        {
            // Desempenho
            A("desempenho", "Qualquer PC. A diferença aparece ao fechar programas e ao desligar.", "Você costuma desligar o PC sem salvar: programas travados são encerrados mais cedo.", "Any PC. You notice it when closing programs and shutting down.", "You often shut down without saving: hung programs are closed sooner.");
            A("menus", "Qualquer PC. É a mudança mais fácil de sentir no dia a dia.", "Você gosta da abertura suave dos menus.", "Any PC. It is the easiest change to feel every day.", "You like menus opening smoothly.");
            A("efeitos", "PC com pouca memória ou vídeo integrado.", "Você gosta das animações e da transparência do Windows 11.", "PCs with little memory or integrated graphics.", "You like Windows 11 animations and transparency.");
            A("inicioRapido", "Quem tem SSD e quer os programas prontos logo ao ligar.", "Seu Windows está em disco rígido: tudo abrindo junto pode pesar.", "PCs with an SSD, to have programs ready right away.", "Windows is on a hard drive: everything opening at once can be heavy.");
            A("segundoPlano", "PC com 8 GB de memória ou menos.", "Você depende dos avisos de apps da Store, como WhatsApp, Alarmes e Email.", "PCs with 8 GB of memory or less.", "You rely on alerts from Store apps such as WhatsApp, Alarms and Mail.");
            A("compatibilidade", "Quem só usa programas atuais.", "Você usa programas ou jogos antigos.", "People who only use current programs.", "You use old programs or games.");
            A("errosWindows", "Qualquer PC.", "Você precisa enviar relatórios para o suporte de algum programa.", "Any PC.", "You need to send reports to a program's support team.");
            A("planoEnergia", "PC de mesa, principalmente para jogos.", "Você usa notebook na bateria ou quer gastar menos energia.", "Desktop PCs, mainly for gaming.", "You use a laptop on battery or want to save power.");
            A("limitacaoEnergia", "PC de mesa que faz várias tarefas ao mesmo tempo.", "Você usa notebook na bateria.", "Desktop PCs that do many tasks at once.", "You use a laptop on battery.");
            A("prioridadeJanela", "Qualquer PC.", "Você deixa renderizações longas rodando enquanto usa outra coisa.", "Any PC.", "You leave long renders running while using something else.");
            A("vbs", "PC só para jogos, com peças mais antigas.", "Você trabalha com dados sensíveis ou joga algo cujo antitrapaça exige essa proteção. Ela dificulta a vida de vírus avançados.", "Gaming-only PCs with older parts.", "You handle sensitive data or play a game whose anti-cheat requires it. It makes life harder for advanced malware.");
            A("hibernacao", "PC de mesa ou disco quase cheio.", "Você usa notebook e fecha a tampa para continuar depois.", "Desktop PCs or a nearly full drive.", "You use a laptop and close the lid to continue later.");
            A("esperaModerna", "Notebook que esquenta ou descarrega dentro da mochila.", "Seu notebook não tem a suspensão clássica: a opção Suspender pode sumir. Nesse caso, desfaça.", "Laptops that get hot or drain inside a bag.", "Your laptop has no classic sleep: the Sleep option may disappear. If so, undo it.");
            A("ntfs", "Qualquer PC, principalmente com disco rígido.", "Algum programa de backup seu depende da data do último acesso.", "Any PC, mainly with a hard drive.", "A backup program of yours depends on the last access date.");
            A("superfetch", "PC com disco rígido que vive em 100% de uso.", "Você tem SSD: não há ganho.", "PCs with a hard drive stuck at 100% use.", "You have an SSD: there is nothing to gain.");
            A("indexacao", "PC com disco rígido lento.", "Você procura arquivos pela busca do Windows todo dia.", "PCs with a slow hard drive.", "You search for files with Windows search every day.");
            A("restauracao", "Disco muito cheio e você já faz backup por outro meio.", "Você não tem outro backup. Sem isso, não dá para voltar o Windows se algo der errado.", "A very full drive, when you back up some other way.", "You have no other backup. Without it, you cannot roll Windows back if something goes wrong.");

            // Jogos
            A("jogosPrioridade", "Quem joga.", "Você grava ou transmite áudio com programas sensíveis a atraso.", "People who play games.", "You record or stream audio with latency-sensitive programs.");
            A("gpuHardware", "Placa NVIDIA GTX 10 ou AMD RX 5000 em diante.", "Os jogos começaram a travar depois de ligar.", "NVIDIA GTX 10 or AMD RX 5000 cards and newer.", "Games started to stutter after turning it on.");
            A("modoJogoWindows", "Quem joga.", "Você transmite ao vivo e nota quedas no programa de transmissão.", "People who play games.", "You stream live and notice drops in your streaming software.");
            A("timer", "Jogos com quadros irregulares.", "Você usa notebook na bateria: gasta um pouco mais.", "Games with uneven frame pacing.", "You use a laptop on battery: it uses slightly more power.");
            A("gravacao", "Quem não grava jogos com Win+G.", "Você salva clipes pela Game Bar.", "People who do not record games with Win+G.", "You save clips with Game Bar.");
            A("mouse", "Jogos de tiro, em que a mira precisa ser previsível.", "Você usa o touchpad do notebook: o cursor fica mais lento.", "Shooters, where aim has to be predictable.", "You use a laptop touchpad: the pointer feels slower.");
            A("redeJogos", "Quem joga online e ouve música ao mesmo tempo.", "Você nota estalos no som.", "People who play online while listening to music.", "You hear crackling in the sound.");
            A("xbox", "Quem só joga pela Steam, Epic e parecidas.", "Você usa Game Pass, Minecraft ou controle Xbox sem fio.", "People who only play on Steam, Epic and similar.", "You use Game Pass, Minecraft or a wireless Xbox controller.");

            // Privacidade
            A("telemetriaServicos", "Qualquer PC.", "O PC é da empresa: ela pode usar esses dados.", "Any PC.", "The PC belongs to your company: it may use this data.");
            A("telemetriaTarefas", "Qualquer PC.", "O PC é da empresa: ela pode usar esses dados.", "Any PC.", "The PC belongs to your company: it may use this data.");
            A("ia", "Quem não usa o Copilot.", "Você usa o Copilot do Windows.", "People who do not use Copilot.", "You use Copilot in Windows.");
            A("anuncios", "Qualquer PC.", "", "Any PC.", "");
            A("buscaWeb", "Quem usa o menu Iniciar só para abrir programas.", "Você pesquisa na internet pelo menu Iniciar.", "People who use Start only to open programs.", "You search the web from Start.");
            A("privacidade", "PC de mesa de quem quer o máximo de privacidade.", "Você usa digital, rosto, \"Localizar meu dispositivo\" ou apps de mapa e clima.", "Desktop PCs of people who want maximum privacy.", "You use fingerprint, face, Find my device, or map and weather apps.");
            A("sensores", "PC de mesa.", "Você usa tablet ou notebook que vira.", "Desktop PCs.", "You use a tablet or a convertible laptop.");
            A("areaTransferencia", "Quem copia senhas com frequência.", "Você usa o Win+V para colar textos antigos.", "People who copy passwords often.", "You use Win+V to paste older text.");
            A("midia", "Quem não transmite vídeos do PC para a TV.", "Sua TV abre filmes guardados neste PC.", "People who do not stream videos from the PC to a TV.", "Your TV plays movies stored on this PC.");
            A("defenderTelemetria", "Quem não quer enviar nenhum arquivo à Microsoft.", "Você baixa muitos arquivos: a proteção contra vírus novos fica mais lenta.", "People who do not want to send any file to Microsoft.", "You download many files: protection against new viruses gets slower.");
            A("chrome", "Quem usa o Chrome.", "Incomoda você ver \"gerenciado pela sua organização\" no Chrome. É só um aviso.", "Chrome users.", "Seeing \"managed by your organization\" in Chrome bothers you. It is only a notice.");
            A("firefox", "Quem usa o Firefox.", "Incomoda você ver no Firefox que uma organização o gerencia. É só um aviso.", "Firefox users.", "Seeing that an organization manages Firefox bothers you. It is only a notice.");
            A("edge", "Quem usa o Edge.", "Incomoda você ver \"gerenciado pela sua organização\" no Edge. É só um aviso.", "Edge users.", "Seeing \"managed by your organization\" in Edge bothers you. It is only a notice.");
            A("edgeBarra", "Quem usa o Edge só para navegar.", "Você usa o Copilot ou os atalhos da barra lateral.", "People who use Edge just to browse.", "You use Copilot or the sidebar shortcuts.");
            A("office", "Quem tem Office ou Microsoft 365 instalado.", "O PC é da empresa.", "People with Office or Microsoft 365 installed.", "The PC belongs to your company.");
            A("visualStudio", "Programadores que usam o Visual Studio.", "Você não usa o Visual Studio: não muda nada.", "Developers who use Visual Studio.", "You do not use Visual Studio: nothing changes.");
            A("nvidia", "Quem tem placa NVIDIA.", "Sua placa é AMD ou Intel: não muda nada.", "People with an NVIDIA card.", "Your card is AMD or Intel: nothing changes.");

            // Windows 11
            A("barraEsquerda", "Quem veio do Windows 10.", "Você já se acostumou com os ícones no centro.", "People coming from Windows 10.", "You are used to centered icons.");
            A("widgets", "Qualquer PC. Economiza memória.", "Você olha o clima ou as notícias pela barra.", "Any PC. Saves memory.", "You check weather or news on the taskbar.");
            A("chat", "Quem não usa o Teams pessoal.", "Você conversa pelo Teams pessoal.", "People who do not use personal Teams.", "You chat on personal Teams.");
            A("caixaBusca", "Quem quer mais espaço na barra.", "Você clica na busca com o mouse.", "People who want more taskbar space.", "You click search with the mouse.");
            A("finalizarTarefa", "Qualquer PC. Fecha um programa travado em dois cliques.", "", "Any PC. Closes a hung program in two clicks.", "");
            A("iconesBandeja", "Quem quer ver tudo o que está aberto.", "Você tem muitos programas ao lado do relógio.", "People who want to see everything that is open.", "You have many programs next to the clock.");
            A("menuClassico", "Quem usa 7-Zip, WinRAR e outros pelo botão direito.", "Você prefere o menu novo, mais limpo.", "People who use 7-Zip, WinRAR and others from the right-click menu.", "You prefer the new, cleaner menu.");
            A("compacto", "Telas pequenas.", "Você usa tela de toque.", "Small screens.", "You use a touch screen.");
            A("historico", "PC usado por mais de uma pessoa.", "Você abre arquivos recentes pelo Explorador.", "PCs shared by more than one person.", "You open recent files from Explorer.");
            A("transmitir", "Quem quer um menu mais curto.", "Você envia vídeos para a TV pelo botão direito.", "People who want a shorter menu.", "You send videos to the TV from the right-click menu.");
            A("caminhosLongos", "Programadores e quem guarda pastas dentro de pastas.", "", "Developers and people who nest many folders.", "");
            A("fotosClassico", "Quem acha o app Fotos lento.", "Você abre fotos HEIC do iPhone: o visualizador antigo não lê.", "People who find the Photos app slow.", "You open HEIC photos from an iPhone: the old viewer cannot read them.");
            A("encaixe", "Quem se incomoda com o quadro que aparece ao maximizar.", "Você organiza janelas lado a lado com o mouse.", "People bothered by the box that shows over maximize.", "You arrange windows side by side with the mouse.");
            A("teclasAderencia", "Quem joga.", "Você usa essa função de acessibilidade.", "People who play games.", "You use this accessibility feature.");
            A("tinta", "PC sem tela de toque.", "Você escreve ou desenha com caneta.", "PCs with no touch screen.", "You write or draw with a pen.");
            A("ortografia", "PC sem tela de toque.", "Você usa as sugestões de palavras.", "PCs with no touch screen.", "You use word suggestions.");
            A("adesivos", "Qualquer PC. Quase ninguém usa.", "Seu PC é de escola e usa os adesivos.", "Any PC. Almost nobody uses it.", "Your PC is from a school and uses stickers.");
            A("volumeClassico", "Quem prefere o volume antigo.", "Seu Windows é recente: pode não ter efeito.", "People who prefer the old volume control.", "Your Windows is recent: it may have no effect.");
            A("onedrive", "Quem não guarda nada no OneDrive.", "Sua Área de Trabalho ou seus Documentos estão no OneDrive.", "People who keep nothing on OneDrive.", "Your Desktop or Documents are on OneDrive.");
            A("storeAtualizacoes", "Internet lenta ou com limite de dados.", "Você nunca abre a Store: os apps ficariam desatualizados.", "Slow or metered internet.", "You never open the Store: apps would get outdated.");
            A("insider", "Quem usa a versão normal do Windows.", "Você participa do programa de testes.", "People on the regular Windows version.", "You take part in the preview program.");

            // Recursos
            A("recImpressora", "Quem imprime ou salva páginas em PDF.", "Você nunca imprime: desligado, economiza um serviço.", "People who print or save pages as PDF.", "You never print: turning it off saves one service.");
            A("recSd", "Notebook com entrada de cartão.", "Seu PC não tem leitor interno.", "Laptops with a card slot.", "Your PC has no built-in reader.");
            A("recDvd", "Quem abre arquivos ISO ou usa DVD.", "Você nunca usa ISO nem DVD.", "People who open ISO files or use DVDs.", "You never use ISO files or DVDs.");
            A("recHello", "Quem entra com PIN, digital ou rosto.", "O PC entra sozinho, sem senha.", "People who sign in with a PIN, fingerprint or face.", "The PC signs in by itself, with no password.");
            A("recBitlocker", "Notebook com dados importantes.", "Você não vai criptografar discos.", "Laptops with important data.", "You will not encrypt drives.");
            A("recVpn", "VPN de empresa configurada pelo próprio Windows.", "Sua VPN tem programa próprio.", "Company VPNs set up in Windows itself.", "Your VPN has its own program.");
            A("recBloqueio", "Quem quer escolher a própria imagem.", "Você gosta da imagem da Altitude.", "People who want their own picture.", "You like the Altitude picture.");
            A("recFax", "Quem usa fax.", "Você não usa fax.", "People who use fax.", "You do not use fax.");

            // Avançado
            A("smartscreen", "Só em PC de teste, sem dados importantes.", "Você baixa arquivos da internet. Ele avisa antes de abrir os perigosos.", "Test PCs only, with no important data.", "You download files from the internet. It warns you before opening dangerous ones.");
            A("smb1", "Qualquer PC. É uma porta de entrada de vírus.", "Você acessa um NAS ou impressora muito antigos.", "Any PC. It is a known way in for malware.", "You use a very old NAS or printer.");
            A("smb2", "PC isolado, sem pastas compartilhadas.", "Você usa pastas de rede, NAS ou impressora de rede.", "Isolated PCs with no shared folders.", "You use network folders, a NAS or a network printer.");
            A("tpm", "PC antigo que você quer atualizar.", "Seu PC já cumpre os requisitos: não muda nada.", "Older PCs you want to upgrade.", "Your PC already meets the requirements: nothing changes.");
            A("hpet", "Quem compara resultados com um programa de medição.", "Você não vai medir: o efeito pode ser negativo.", "People who compare results with a benchmark.", "You will not measure: the effect can be negative.");
            A("nucleos", "PC de mesa com travadas curtas em jogos.", "Você usa notebook: esquenta e gasta mais.", "Desktop PCs with short stutters in games.", "You use a laptop: it runs hotter and uses more power.");
            A("svchost", "PC com 4 GB a 8 GB de memória.", "Você tem memória de sobra: prefira a estabilidade.", "PCs with 4 GB to 8 GB of memory.", "You have plenty of memory: prefer stability.");
            A("backupRegistro", "Quem mexe bastante no Windows.", "", "People who change Windows a lot.", "");
            A("loginDetalhado", "Quem quer saber por que o PC demora a ligar.", "Você prefere a tela limpa.", "People who want to know why the PC takes long to start.", "You prefer a clean screen.");
            A("utc", "PC com Windows e Linux no mesmo computador.", "Você só usa Windows: a hora vai ficar errada.", "PCs with both Windows and Linux.", "You only use Windows: the clock will be wrong.");
        }
    }
}
