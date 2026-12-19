// Altitude Optimizer. Menu, ajustes, busca, jogos, atualizações, histórico e opções.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Altitude {
    /// <summary>Uma tela do programa. Com "Pai", ela fica dentro de outra e não aparece no menu.</summary>
    public sealed class Definicao {
        public string Id, Icone, Pt, En, SobrePt, SobreEn, Pai; public bool NoFim; public Func<Pagina> Criar;
        public string Nome { get { return Idioma.T(Pt, En); } }
        public string Sobre { get { return Idioma.T(SobrePt, SobreEn); } }
        public static Definicao Uma(string id) { return Todas.First(d => d.Id == id); }

        static Definicao D(string id, string icone, string pt, string en, string spt, string sen, Func<Pagina> criar, string pai = null, bool fim = false) { return new Definicao { Id = id, Icone = icone, Pt = pt, En = en, SobrePt = spt, SobreEn = sen, Criar = criar, Pai = pai, NoFim = fim }; }

        public static readonly Definicao[] Todas =
        {
            D("inicio", "\uE80F", "Início", "Home", "Estado do PC, limpar memória e o que fazer agora", "PC status, clear memory and what to do now", () => new PaginaInicio()),
            D("perfis", "\uE945", "Perfis", "Profiles", "Vários ajustes de uma vez, por tipo de uso", "Many settings at once, by type of use", () => new PaginaPerfis()),
            D("ajustes", "\uE9E9", "Ajustes", "Settings", "Cada mudança, uma por uma, com explicação", "Every change, one by one, explained", () => new PaginaAjustes()),
            D("jogo", "\uE7FC", "Jogos", "Games", "Modo jogo e ajustes para jogar", "Game mode and gaming settings", () => new PaginaJogo()),
            D("limpeza", "\uEA99", "Limpeza", "Cleaner", "Liberar espaço no disco", "Free up disk space", () => new PaginaLimpeza()),
            D("aplicativos", "\uE71D", "Aplicativos", "Apps", "Instalar, atualizar, remover e o que abre com o Windows", "Install, update, remove and what opens with Windows", () => new PaginaAplicativos()),
            D("rede", "\uE774", "Internet", "Internet", "DNS, teste e conserto da conexão", "DNS, connection test and repair", () => new PaginaRede()),
            D("atualizacoes", "\uE895", "Atualizações", "Updates", "Windows Update e drivers", "Windows Update and drivers", () => new PaginaAtualizacoes()),
            D("ferramentas", "\uE90F", "Ferramentas", "Tools", "Consertar, ver o hardware e personalizar", "Repair, see hardware and customize", () => new PaginaFerramentas()),
            D("historico", "\uE81C", "Histórico", "History", "O que foi mudado, e como desfazer", "What was changed, and how to undo it", () => new PaginaHistorico(), null, true),
            D("opcoes", "\uE713", "Opções", "Options", "Idioma, animações e sobre", "Language, animations and about", () => new PaginaOpcoes(), null, true),

            D("hardware", "\uE950", "Peças do PC", "PC parts", "Processador, memória, placa de vídeo, discos e a saúde deles.", "Processor, memory, graphics, drives and their health.", () => new PaginaHardware(), "ferramentas"),
            D("abertos", "\uE9D9", "Programas abertos", "Open programs", "Veja quem está usando mais memória e feche o que não precisa.", "See what uses the most memory and close what you do not need.", () => new PaginaAbertos(), "ferramentas"),
            D("disco", "\uEDA2", "Atividade do disco", "Disk activity", "Mostra quais arquivos estão sendo gravados agora.", "Shows which files are being written right now.", () => new PaginaDisco(), "ferramentas"),
            D("reparar", "\uE95E", "Consertar o Windows", "Repair Windows", "Confere os arquivos do sistema e troca os danificados.", "Checks system files and replaces damaged ones.", () => new PaginaReparar(), "ferramentas"),
            D("registro", "\uE72E", "Recuperar partes bloqueadas", "Recover blocked parts", "Traz de volta o Gerenciador de Tarefas, o Painel de Controle e outros.", "Brings back Task Manager, Control Panel and others.", () => new PaginaRegistro(), "ferramentas"),
            D("sistema", "\uE777", "Reiniciar e modo de segurança", "Restart and Safe Mode", "Barra de tarefas travada, modo de segurança, restauração e OneDrive.", "Stuck taskbar, Safe Mode, restore and OneDrive.", () => new PaginaSistema(), "ferramentas"),
            D("integracao", "\uE8B0", "Menu do botão direito", "Right-click menu", "Atalhos no menu, comandos do Win+R e PATH.", "Menu shortcuts, Win+R commands and PATH.", () => new PaginaIntegracao(), "ferramentas"),
            D("emuso", "\uE8A5", "Arquivo que não apaga", "File that will not delete", "Descobre qual programa está segurando um arquivo.", "Finds which program is holding a file.", () => new PaginaEmUso(), "ferramentas"),
            D("bloquear", "\uE8F8", "Bloquear um programa", "Block a program", "Impede que um programa abra neste PC.", "Keeps a program from opening on this PC.", () => new PaginaBloquear(), "ferramentas"),
            D("hosts", "\uE909", "Bloquear sites", "Block sites", "Edita o arquivo hosts do Windows.", "Edits the Windows hosts file.", () => new PaginaHosts(), "ferramentas"),
        };
    }

    public sealed class PaginaAjustes : Pagina {
        static readonly Aba[] Ordem = { Aba.Desempenho, Aba.Privacidade, Aba.Windows11, Aba.Recursos, Aba.Avancado };
        Abas _abas;
        public PaginaAjustes() : base(Idioma.T("Ajustes", "Settings"), Idioma.T("Clique no nome de um ajuste para saber para quem ele serve e como voltar atrás.", "Click a setting's name to see who it is for and how to go back.")) { }

        protected override void Montar()
        {
            _abas = new Abas().Com(Idioma.T("Desempenho", "Performance"), () => Aba1(Aba.Desempenho, null)).Com(Idioma.T("Privacidade", "Privacy"), () => Aba1(Aba.Privacidade, null)).Com("Windows 11", () => Aba1(Aba.Windows11, null))
                .Com(Idioma.T("Recursos", "Features"), () => Aba1(Aba.Recursos, Idioma.T("Partes do Windows que você pode desligar se não usa. Ligado é o normal.", "Parts of Windows you can turn off if you do not use them. On is the normal state.")))
                .Com(Idioma.T("Avançado", "Advanced"), () => Aba1(Aba.Avancado, Idioma.T("Estes ajustes podem tirar proteções ou fazer algo parar. Leia a explicação antes de mudar.", "These settings can remove protections or break something. Read the explanation before changing them.")));
            Por(_abas);
        }

        static UIElement Aba1(Aba a, string aviso)
        {
            UIElement u = Pecas.Essenciais(Catalogo.Todos.Where(x => x.Aba == a));
            return aviso == null ? u : Pecas.Pilha(Pecas.Texto(aviso, "Texto", new Thickness(0, 0, 0, 18)), u);
        }

        public override void IrPara(string aba) { Aba a; if (Enum.TryParse(aba, true, out a)) _abas.Abrir(Array.IndexOf(Ordem, a)); }
    }

    public sealed class PaginaBusca : Pagina {
        readonly string _t;
        public PaginaBusca(Janela j, string t) : base(Idioma.T("Resultados", "Results"), null) { Janela = j; _t = t; AoAbrir(); }

        public static string Simples(string s)
        {
            return new string(s.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).ToLowerInvariant();
        }

        /// <summary>Todas as palavras procuradas aparecem no texto, sem ligar para acentos.</summary>
        public static Func<string, bool> Filtro(string t)
        {
            string[] p = Simples(t).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); return s => { string x = Simples(s); return p.All(x.Contains); };
        }

        protected override void Montar()
        {
            Func<string, bool> bate = Filtro(_t);
            List<Definicao> pag = Definicao.Todas.Where(d => bate(d.Nome + " " + d.Sobre)).ToList(); List<Ajuste> aj = Catalogo.Todos.Where(a => bate(a.Nome + " " + a.Sobre + " " + a.Grupo + " " + a.En)).ToList();
            List<Programa> pr = Catalogo2.Todos.Where(p => bate(p.Nome + " " + p.Sobre)).Take(6).ToList();
            if (pag.Count > 0) { StackPanel s = Pecas.Pilha(); foreach (Definicao d in pag) { string id = d.Id; s.Children.Add(Pecas.Destino(d.Icone, d.Nome, d.Sobre, () => Janela.Ir(id))); } Por(Pecas.Secao(Idioma.T("Telas", "Screens"), s)); }
            if (aj.Count > 0) Por(Pecas.Grupos(aj));
            if (pr.Count > 0) Por(Pecas.Secao(Idioma.T("Programas para instalar", "Programs to install"), Pecas.Fila(pr.Select(p => { string n = p.Nome; return (UIElement)Pecas.Botao(n, () => Janela.Ir("aplicativos/buscar:" + n)); }).ToArray())));
            if (pag.Count + aj.Count + pr.Count == 0) Por(Pecas.Texto(Idioma.T("Nada encontrado para \"" + _t + "\". Tente outra palavra, como \"impressora\" ou \"memória\".", "Nothing found for \"" + _t + "\". Try another word, such as \"printer\" or \"memory\"."), "Fraco"));
        }
    }

    public sealed class PaginaJogo : Pagina {
        TextBlock _estado; Button _acao; ComboBox _janelas; List<KeyValuePair<int, string>> _lista; StackPanel _jogos; Border _escolha;
        public PaginaJogo() : base(Idioma.T("Jogos", "Games"), Idioma.T("Com o modo jogo, o jogo aberto recebe prioridade e o resto do PC fica em segundo plano. Tudo volta ao normal quando você sai.", "With game mode, the open game gets priority and everything else steps back. It all goes back to normal when you quit.")) { }

        public static void Automatico(bool sim)
        {
            Preferencias.Atual.modoJogoAuto = sim; Preferencias.Salvar(); ModoJogo.Vigiar(sim);
            Sistema.TarefaAoEntrar("Altitude Optimizer", sim ? "/bandeja" : null);
        }

        protected override void Montar()
        {
            _estado = Pecas.Texto("", "Secao"); _acao = Pecas.BotaoTarefa("", Acao, "Principal"); _acao.Margin = new Thickness(0, 14, 0, 0);
            _janelas = Pecas.Lista(Idioma.T("Jogo aberto", "Open game"), new string[0], 0, 460);
            _escolha = new Border { Child = Pecas.Pilha(Pecas.Texto(Idioma.T("Para ligar agora, abra o jogo e escolha-o aqui:", "To turn it on now, open the game and pick it here:"), "Fraco", new Thickness(0, 0, 0, 8)), _janelas), Margin = new Thickness(0, 12, 0, 0) };
            _janelas.DropDownOpened += (s, e) => Recarregar();
            Por(Pecas.Secao(Idioma.T("Modo jogo", "Game mode"), Pecas.Cartao(Pecas.Pilha(
                Pecas.LinhaChave(Idioma.T("Ligar sozinho quando um jogo abrir", "Turn on by itself when a game opens"), Idioma.T("É o jeito mais fácil. Reconhece Steam, Epic, Riot, EA, Xbox, GOG e Ubisoft. O programa passa a abrir com o Windows, ao lado do relógio.", "The easiest way. Recognizes Steam, Epic, Riot, EA, Xbox, GOG and Ubisoft. The program then starts with Windows, next to the clock."), () => Preferencias.Atual.modoJogoAuto, () => Automatico(true), () => Automatico(false), null, Estado, true, new[] { "modo jogo automático", "automatic game mode" }),
                new Border { BorderBrush = Pecas.Cor("Borda"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 16, 0, 12), Child = Pecas.Pilha(_estado, _escolha, _acao) }), new Thickness(20, 4, 20, 4))));

            Por(Pecas.Secao(Idioma.T("Enquanto você joga", "While you play"), Pecas.Cartao(Pecas.Pilha(
                Pecas.LinhaChave(Idioma.T("Pausar a indexação da busca", "Pause search indexing"), Idioma.T("Evita uso de disco durante o jogo.", "Avoids disk use while you play."), () => Preferencias.Atual.modoJogoPausarBusca, () => { Preferencias.Atual.modoJogoPausarBusca = true; Preferencias.Salvar(); }, () => { Preferencias.Atual.modoJogoPausarBusca = false; Preferencias.Salvar(); }, null, null, true),
                Pecas.LinhaChave(Idioma.T("Limpar a memória quando ela acabar", "Clear memory when it runs low"), Idioma.T("Com menos de 2 GB livres, esvazia o cache do Windows. Não fecha nada.", "With less than 2 GB free, empties the Windows cache. Closes nothing."), () => Preferencias.Atual.modoJogoLimparMemoria, () => { Preferencias.Atual.modoJogoLimparMemoria = true; Preferencias.Salvar(); }, () => { Preferencias.Atual.modoJogoLimparMemoria = false; Preferencias.Salvar(); })), new Thickness(20, 4, 20, 4))));

            Por(Pecas.Essenciais(Catalogo.Todos.Where(a => a.Aba == Aba.ModoJogo)), new Border { Height = 24 });

            _jogos = Pecas.Pilha(); TextBox t = Pecas.Campo(Idioma.T("Nome do executável, como jogo.exe", "Executable name, such as game.exe"), 320);
            Button add = Pecas.Botao(Idioma.T("Adicionar", "Add"), () =>
            {
                string n = Path.GetFileNameWithoutExtension(t.Text.Trim()); if (n.Length == 0) { Avisos.Mostrar(Idioma.T("Digite o nome do executável.", "Enter the executable name."), true); return; }
                if (!Preferencias.Atual.jogos.Contains(n, StringComparer.OrdinalIgnoreCase)) { Preferencias.Atual.jogos.Add(n); Preferencias.Salvar(); }
                t.Text = ""; Jogos();
            });
            Por(Pecas.Secao(Idioma.T("Meu jogo não foi reconhecido", "My game was not recognized"), Pecas.Cartao(Pecas.Pilha(Pecas.Texto(Idioma.T("Adicione o nome do programa do jogo e o modo automático passa a reconhecer.", "Add the name of the game's program and automatic mode will recognize it."), "Fraco", new Thickness(0, 0, 0, 10)), Pecas.Fila(t, add), _jogos))));
            Jogos(); Recarregar(); Estado(); ModoJogo.Mudou += DeFora;
        }

        public override void AoFechar() { ModoJogo.Mudou -= DeFora; }
        void DeFora() { Dispatcher.BeginInvoke(new Action(Estado)); }
        protected override void Atualizar() { base.Atualizar(); Estado(); }

        void Jogos()
        {
            _jogos.Children.Clear();
            foreach (string j in Preferencias.Atual.jogos.ToList()) { string n = j; _jogos.Children.Add(Pecas.Linha(n + ".exe", null, Pecas.Botao(Idioma.T("Remover", "Remove"), () => { Preferencias.Atual.jogos.Remove(n); Preferencias.Salvar(); Jogos(); }, "Discreto"))); }
        }

        void Recarregar()
        {
            object antes = _janelas.SelectedItem; _lista = ModoJogo.Janelas(); _janelas.Items.Clear();
            foreach (KeyValuePair<int, string> p in _lista) _janelas.Items.Add(p.Value);
            if (antes != null && _janelas.Items.Contains(antes)) _janelas.SelectedItem = antes; else if (_janelas.Items.Count > 0) _janelas.SelectedIndex = 0;
        }

        void Estado()
        {
            bool a = ModoJogo.Ativo;
            _estado.Text = a ? Idioma.T("Ativo para ", "Active for ") + ModoJogo.Jogo : ModoJogo.Vigiando ? Idioma.T("Esperando um jogo abrir", "Waiting for a game to open") : Idioma.T("Desligado", "Off");
            _acao.Content = a ? Idioma.T("Desativar", "Turn off") : Idioma.T("Ativar para este programa", "Turn on for this program"); _escolha.Visibility = a ? Visibility.Collapsed : Visibility.Visible;
        }

        async Task Acao()
        {
            if (ModoJogo.Ativo) { await Task.Run(() => ModoJogo.Parar()); Estado(); return; }
            if (_janelas.SelectedIndex < 0) { Avisos.Mostrar(Idioma.T("Abra o jogo primeiro e escolha-o na lista.", "Open the game first, then pick it from the list."), true); return; }
            int pid = _lista[_janelas.SelectedIndex].Key; await Task.Run(() => ModoJogo.Iniciar(pid)); Estado();
        }
    }

    public sealed class PaginaAtualizacoes : Pagina {
        StackPanel _achadas; TextBlock _versao;
        public PaginaAtualizacoes() : base(Idioma.T("Atualizações", "Updates"), Sistema.VersaoWindows) { }

        protected override void Montar()
        {
            _versao = Pecas.Texto("", "Fraco");
            Border trava = Pecas.LinhaChave(Idioma.T("Ficar nesta versão do Windows", "Stay on this Windows version"), Idioma.T("Trava na ", "Locks to ") + Atualizacoes.Versao + Idioma.T(". Correções de segurança continuam possíveis.", ". Security fixes are still possible."), () => Atualizacoes.VersaoTravada, () => Atualizacoes.TravarVersao(true), () => Atualizacoes.TravarVersao(false));
            Por(Pecas.Secao(Idioma.T("Windows Update", "Windows Update"), Pecas.Cartao(Pecas.Pilha(
                Pecas.LinhaChave(Idioma.T("Atualizações automáticas", "Automatic updates"), Idioma.T("Ligadas, instalam sozinhas e nunca reiniciam com alguém usando o PC. Desligadas, o Windows deixa de receber correções de segurança.", "When on, they install by themselves and never restart while someone is using the PC. When off, Windows stops getting security fixes."), () => Atualizacoes.Ligadas, Atualizacoes.Ligar, Atualizacoes.Desligar, null, null, true, new[] { "atualizações automáticas do Windows", "automatic Windows updates" }),
                trava,
                Pecas.LinhaChave(Idioma.T("Não receber drivers pelo Windows Update", "Do not get drivers from Windows Update"), Idioma.T("Evita que o Windows troque o driver da placa de vídeo.", "Keeps Windows from replacing your graphics driver."), () => Reg.E(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 1), () => Mudancas.Fazer("drivers", true), () => Mudancas.Fazer("drivers", false))), new Thickness(20, 4, 20, 4))));

            _achadas = Pecas.Pilha();
            Por(Pecas.Secao(Idioma.T("Procurar agora", "Look now"), Pecas.Cartao(Pecas.Pilha(
                Pecas.Texto(Idioma.T("Funciona mesmo com as automáticas desligadas. Em um PC novo, comece pelos drivers.", "Works even with automatic updates off. On a new PC, start with drivers."), "Fraco", new Thickness(0, 0, 0, 12)),
                Pecas.Fila(Pecas.BotaoIcone("\uE950", Idioma.T("Procurar drivers", "Look for drivers"), () => Procurar(true), "Principal"), Pecas.BotaoIcone("\uE895", Idioma.T("Procurar correções", "Look for fixes"), () => Procurar(false))), _achadas))));
        }

        async Task Procurar(bool drivers)
        {
            _achadas.Children.Clear(); _achadas.Children.Add(Pecas.Texto(Idioma.T("Procurando no Windows Update. Pode levar alguns minutos.", "Searching Windows Update. This can take a few minutes."), "Fraco")); _achadas.Children.Add(new ProgressBar { IsIndeterminate = true, Margin = new Thickness(0, 10, 0, 0) });
            List<Atualizacoes.Item> l;
            try { l = await Task.Run(() => Atualizacoes.Procurar(drivers)); } catch (Exception ex) { _achadas.Children.Clear(); _achadas.Children.Add(Pecas.Texto(Idioma.T("A busca falhou. Veja a conexão com a internet e tente de novo.", "The search failed. Check your internet connection and try again."), "Fraco")); Pecas.Erro(ex); return; }
            _achadas.Children.Clear();
            if (l.Count == 0) { _achadas.Children.Add(Pecas.Texto(Idioma.T("Nada para instalar.", "Nothing to install."))); return; }
            List<KeyValuePair<CheckBox, Atualizacoes.Item>> c = new List<KeyValuePair<CheckBox, Atualizacoes.Item>>();
            foreach (Atualizacoes.Item i in l) { CheckBox b = Pecas.Caixa(i.Titulo, drivers); _achadas.Children.Add(b); c.Add(new KeyValuePair<CheckBox, Atualizacoes.Item>(b, i)); }
            Button ok = Pecas.BotaoTarefa(Idioma.T("Instalar selecionadas", "Install selected"), async () =>
            {
                List<Atualizacoes.Item> e = c.Where(x => x.Key.IsChecked == true).Select(x => x.Value).ToList();
                if (e.Count == 0) { Avisos.Mostrar(Idioma.T("Marque ao menos um item.", "Select at least one item."), true); return; }
                bool r = await Task.Run(() => Atualizacoes.Instalar(e, t => Avisos.Mostrar(t)));
                Historico.Acao("Atualizações instaladas: " + e.Count, "Updates installed: " + e.Count); Avisos.Mostrar(Idioma.T("Instalação concluída.", "Installation finished.")); if (r) Avisos.Reinicio(); await Procurar(drivers);
            }, "Principal"); ok.Margin = new Thickness(0, 10, 0, 0); _achadas.Children.Add(ok);
        }
    }

    public sealed class PaginaHistorico : Pagina {
        readonly StackPanel _l = Pecas.Pilha(); Button _tudo;
        public PaginaHistorico() : base(Idioma.T("Histórico", "History"), Idioma.T("Tudo o que este programa mudou no seu Windows, do mais novo para o mais antigo.", "Everything this program changed in your Windows, newest first.")) { }

        protected override void Montar()
        {
            _tudo = Pecas.BotaoIcone("\uE7A7", Idioma.T("Desfazer tudo", "Undo everything"), async () =>
            {
                if (!Pecas.Perguntar(Idioma.T("Desfazer tudo?", "Undo everything?"), Idioma.T("Cada ajuste volta a ser como era antes de você usar este programa. Arquivos apagados e programas instalados não mudam.", "Every setting goes back to how it was before you used this program. Deleted files and installed programs do not change."), Idioma.T("Desfazer tudo", "Undo everything"))) return;
                List<string> f = await Task.Run(() => Historico.DesfazerTudo(n => Avisos.Mostrar(Idioma.T("Desfazendo: ", "Undoing: ") + n)));
                Avisos.Mostrar(f.Count == 0 ? Idioma.T("Tudo desfeito.", "Everything undone.") : Idioma.T("Não desfez: ", "Not undone: ") + string.Join(", ", f), f.Count > 0); Avisos.Reinicio(); await Carregar();
            });
            Por(Pecas.Fila(_tudo, Pecas.BotaoIcone("\uE81C", Idioma.T("Restauração do Sistema", "System Restore"), () => { Sistema.Abrir("rstrui.exe"); return Task.FromResult(0); })), new Border { Height = 8 }, _l); Atualizar();
        }

        protected override async void Atualizar() { try { await Carregar(); } catch (Exception ex) { Pecas.Erro(ex); } }

        async Task Carregar()
        {
            List<KeyValuePair<Registro, bool>> l = await Task.Run(() => Historico.Todos.Take(120).Select(r => new KeyValuePair<Registro, bool>(r, Historico.PodeDesfazer(r))).ToList());
            _l.Children.Clear(); _tudo.IsEnabled = l.Any(x => x.Value);
            if (l.Count == 0) { _l.Children.Add(Pecas.Cartao(Pecas.Pilha(Pecas.Texto(Idioma.T("Nada por aqui ainda", "Nothing here yet"), "Secao"), Pecas.Texto(Idioma.T("Quando você mudar um ajuste, ele aparece nesta lista com um botão para desfazer.", "When you change a setting, it shows up in this list with an undo button."), "Fraco", new Thickness(0, 6, 0, 0))), new Thickness(24))); return; }
            HashSet<string> vistos = new HashSet<string>();
            foreach (IGrouping<DateTime, KeyValuePair<Registro, bool>> dia in l.GroupBy(x => x.Key.Data.Date))
            {
                StackPanel s = Pecas.Pilha(); bool primeira = true;
                foreach (KeyValuePair<Registro, bool> x in dia)
                {
                    Registro r = x.Key; string sobre = r.Data.ToString("t", Idioma.Cultura);
                    if (r.EhAjuste) { Ajuste a = Catalogo.Um(r.id); bool rec = a != null && a.Aba == Aba.Recursos; sobre += "  ·  " + (r.desfeito ? Idioma.T("Desfeito", "Undone") : r.depois ? rec ? Idioma.T("Ligado", "Turned on") : Idioma.T("Aplicado", "Applied") : rec ? Idioma.T("Desligado", "Turned off") : Idioma.T("Voltou ao padrão", "Back to default")); }
                    // Só a mudança mais nova de cada ajuste pode ser desfeita.
                    Button b = !x.Value || !vistos.Add(r.id) ? null : Pecas.BotaoTarefa(Idioma.T("Desfazer", "Undo"), async () => { await Task.Run(() => Historico.Desfazer(r)); Avisos.Mostrar(Idioma.T("Desfeito: ", "Undone: ") + r.Nome); Ajuste a = Catalogo.Um(r.id); if (a != null && a.Reinicia) Avisos.Reinicio(); await Carregar(); });
                    s.Children.Add(Pecas.Linha(r.Nome, sobre, b, primeira)); primeira = false;
                }
                string nome = dia.Key == DateTime.Today ? Idioma.T("Hoje", "Today") : dia.Key == DateTime.Today.AddDays(-1) ? Idioma.T("Ontem", "Yesterday") : dia.Key.ToString("D", Idioma.Cultura);
                _l.Children.Add(Pecas.Secao(nome, Pecas.Cartao(s, new Thickness(20, 4, 20, 4))));
            }
        }
    }

    public sealed class PaginaOpcoes : Pagina {
        public PaginaOpcoes() : base(Idioma.T("Opções", "Options"), null) { }

        protected override void Montar()
        {
            ComboBox l = Pecas.Lista(Idioma.T("Idioma", "Language"), new[] { "Português", "English" }, Idioma.Ingles ? 1 : 0, 180);
            l.SelectionChanged += (s, e) =>
            {
                bool en = l.SelectedIndex == 1; if (en == Idioma.Ingles) return;
                Idioma.Ingles = en; Preferencias.Atual.idioma = en ? "en" : "pt"; Preferencias.Salvar();
                Dispatcher.BeginInvoke(new Action(() => ((App)Application.Current).Recriar("opcoes")));
            };
            Por(Pecas.Secao(Idioma.T("Programa", "Program"), Pecas.Cartao(Pecas.Pilha(
                Pecas.Linha(Idioma.T("Idioma", "Language"), null, l, true),
                Pecas.LinhaChave(Idioma.T("Animações", "Animations"), Idioma.T("Movimento ao trocar de tela e ao abrir explicações.", "Movement when switching screens and opening explanations."), () => Preferencias.Atual.animacoes, () => { Preferencias.Atual.animacoes = true; Preferencias.Salvar(); }, () => { Preferencias.Atual.animacoes = false; Preferencias.Salvar(); }),
                Pecas.LinhaChave(Idioma.T("Ponto de restauração antes de aplicar um perfil", "Restore point before applying a profile"), Idioma.T("Demora cerca de um minuto e permite voltar o Windows inteiro.", "Takes about a minute and lets you roll back all of Windows."), () => Preferencias.Atual.pontoAntesDoPerfil, () => { Preferencias.Atual.pontoAntesDoPerfil = true; Preferencias.Salvar(); }, () => { Preferencias.Atual.pontoAntesDoPerfil = false; Preferencias.Salvar(); }),
                Pecas.Linha(Idioma.T("Avisos que você dispensou", "Notices you dismissed"), Idioma.T("Voltam a aparecer na tela Início.", "They show up on the Home screen again."), Pecas.Botao(Idioma.T("Mostrar de novo", "Show again"), () => { Preferencias.Atual.ignorados.Clear(); Preferencias.Salvar(); Janela.Ir("inicio"); }))), new Thickness(20, 4, 20, 4))));

            Por(Pecas.Secao(Idioma.T("Levar meus ajustes para outro PC", "Take my settings to another PC"), Pecas.Cartao(Pecas.Pilha(
                Pecas.Linha(Idioma.T("Salvar em um arquivo", "Save to a file"), Idioma.T("Guarda como está cada ajuste deste PC.", "Stores how each setting is on this PC."), Pecas.BotaoTarefa(Idioma.T("Salvar", "Save"), Salvar), true),
                Pecas.Linha(Idioma.T("Usar um arquivo salvo", "Use a saved file"), Idioma.T("Deixa este PC igual ao do arquivo.", "Makes this PC match the file."), Pecas.BotaoTarefa(Idioma.T("Escolher", "Choose"), Carregar))), new Thickness(20, 4, 20, 4))));

            TextBlock v = Pecas.Texto(Idioma.T("Versão ", "Version ") + Versao.Atual, "Fraco", new Thickness(0, 2, 0, 0));
            System.Windows.Shapes.Path marca = new System.Windows.Shapes.Path { Data = (System.Windows.Media.Geometry)FindResource("Simbolo"), Fill = Pecas.Cor("Vermelho"), Stretch = System.Windows.Media.Stretch.Uniform, Width = 44, Height = 41, Margin = new Thickness(0, 0, 18, 0), VerticalAlignment = VerticalAlignment.Center };
            Por(Pecas.Secao(Idioma.T("Sobre", "About"), Pecas.Cartao(Pecas.Pilha(
                Pecas.Lado(marca, Pecas.Pilha(Pecas.Texto("Altitude Optimizer", "Secao"), v)),
                Pecas.Texto(Idioma.T("Desempenho, privacidade e limpeza do Windows 11 em um só lugar. Feito pela Altitude Dev.", "Performance, privacy and cleanup for Windows 11 in one place. Made by Altitude Dev."), "Texto", new Thickness(0, 16, 0, 16)),
                Pecas.Fila(
                    Pecas.BotaoIcone("\uE896", Idioma.T("Procurar versão nova", "Check for a new version"), async () =>
                    {
                        string n; try { n = await Task.Run(() => Versao.Nova()); } catch (Exception ex) { Log.Erro("Versao", ex.Message, ex.StackTrace); Avisos.Mostrar(Idioma.T("Não deu para consultar. Veja sua conexão com a internet.", "Could not check. See your internet connection."), true); return; }
                        if (n == null) Avisos.Mostrar(Idioma.T("Você já tem a versão mais nova.", "You already have the latest version."));
                        else if (Pecas.Perguntar(Idioma.T("Saiu a versão ", "Version ") + n + Idioma.T("", " is out"), Idioma.T("O instalador atualiza por cima e mantém suas preferências.", "The installer updates in place and keeps your preferences."), Idioma.T("Abrir a página", "Open the page"))) Sistema.Abrir(Versao.Pagina + "/releases/latest");
                    }),
                    Pecas.Botao(Idioma.T("Página do projeto", "Project page"), () => Sistema.Abrir(Versao.Pagina)),
                    Pecas.Botao(Idioma.T("Registro de erros", "Error log"), () => { if (File.Exists(Log.Arquivo)) Sistema.Abrir("notepad.exe", "\"" + Log.Arquivo + "\""); else Avisos.Mostrar(Idioma.T("Nenhum erro registrado.", "No errors logged.")); }))))));
        }

        async Task Salvar()
        {
            SaveFileDialog d = new SaveFileDialog { Filter = "JSON|*.json", FileName = "altitude-optimizer.json" }; if (d.ShowDialog() != true) return;
            string t = await Task.Run(() => LinhaDeComando.Exportar()); File.WriteAllText(d.FileName, t, new UTF8Encoding(false)); Avisos.Mostrar(Idioma.T("Ajustes salvos em ", "Settings saved to ") + d.FileName);
        }

        async Task Carregar()
        {
            OpenFileDialog d = new OpenFileDialog { Filter = "JSON|*.json" }; if (d.ShowDialog() != true) return;
            if (!Pecas.Perguntar(Idioma.T("Aplicar este arquivo?", "Apply this file?"), Idioma.T("As chaves deste PC vão ficar iguais às do arquivo, inclusive as avançadas. Antes, crio um ponto de restauração.", "This PC's switches will match the file, including advanced ones. A restore point is created first."), Idioma.T("Aplicar", "Apply"))) return;
            int r = await Task.Run(() => { PontoRestauracao.Criar("Altitude Optimizer"); return LinhaDeComando.Importar(d.FileName); });
            Avisos.Mostrar(r == 0 ? Idioma.T("Ajustes aplicados.", "Settings applied.") : Idioma.T("Alguns ajustes não foram aplicados. Veja o registro de erros.", "Some settings were not applied. See the error log."), r != 0); Avisos.Reinicio();
        }
    }
}
