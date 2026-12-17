// Altitude Optimizer. Páginas principais. Port do Optimizer (hellzerg), GPL-3.0.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Optimizer;

namespace Altitude {
    public sealed class Definicao {
        public string Id, Icone, Pt, En; public Func<Pagina> Criar;
        public string Nome { get { return Idioma.T(Pt, En); } }

        static Definicao D(string id, string icone, string pt, string en, Func<Pagina> criar) { return new Definicao { Id = id, Icone = icone, Pt = pt, En = en, Criar = criar }; }

        public static readonly Definicao[] Todas =
        {
            D("inicio", "", "Início", "Home", () => new PaginaInicio()),
            D("desempenho", "", "Desempenho", "Performance", () => new PaginaAjustes("Desempenho", "Performance", "Cada chave mostra como o Windows está agora.", "Each switch shows how Windows is right now.", Aba.Desempenho)),
            D("jogo", "", "Modo jogo", "Game mode", () => new PaginaJogo()),
            D("privacidade", "", "Privacidade", "Privacy", () => new PaginaAjustes("Privacidade", "Privacy", "Menos dados enviados e menos propaganda.", "Less data sent and fewer ads.", Aba.Privacidade)),
            D("windows", "", "Windows 11", "Windows 11", () => new PaginaAjustes("Windows 11", "Windows 11", "Aparência, Explorador e recursos do sistema.", "Appearance, Explorer and system features.", Aba.Windows11, Aba.Recursos)),
            D("atualizacoes", "", "Atualizações", "Updates", () => new PaginaAtualizacoes()),
            D("aplicativos", "", "Aplicativos", "Apps", () => new PaginaAplicativos()),
            D("inicializacao", "", "Inicialização", "Startup", () => new PaginaInicializacao()),
            D("limpeza", "", "Limpeza", "Cleaner", () => new PaginaLimpeza()),
            D("rede", "", "Rede e DNS", "Network and DNS", () => new PaginaRede()),
            D("hosts", "", "Hosts", "Hosts", () => new PaginaHosts()),
            D("registro", "", "Registro", "Registry", () => new PaginaRegistro()),
            D("hardware", "", "Hardware", "Hardware", () => new PaginaHardware()),
            D("integracao", "", "Integração", "Integrator", () => new PaginaIntegracao()),
            D("ferramentas", "", "Ferramentas", "Tools", () => new PaginaFerramentas()),
            D("opcoes", "", "Opções", "Options", () => new PaginaOpcoes()),
        };
    }

    public sealed class PaginaAjustes : Pagina {
        readonly Aba[] _abas;
        public PaginaAjustes(string pt, string en, string spt, string sen, params Aba[] abas) : base(Idioma.T(pt, en), Idioma.T(spt, sen)) { _abas = abas; }
        protected override void Montar() { foreach (Aba a in _abas) foreach (UIElement u in Pecas.Grupos(Catalogo.Todos.Where(x => x.Aba == a))) Por(u); }
    }

    public sealed class PaginaBusca : Pagina {
        readonly string _t;
        public PaginaBusca(string t) : base(Idioma.T("Resultados", "Results"), null) { _t = t; AoAbrir(); }

        static string Simples(string s)
        {
            return new string(s.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).ToLowerInvariant();
        }

        protected override void Montar()
        {
            string[] p = Simples(_t).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            Func<string, bool> bate = s => { string x = Simples(s); return p.All(x.Contains); };
            List<Definicao> pag = Definicao.Todas.Where(d => bate(d.Nome)).ToList();
            List<Ajuste> aj = Catalogo.Todos.Where(a => bate(a.Nome + " " + a.Sobre + " " + a.Grupo + " " + a.En)).ToList();
            if (pag.Count > 0) Por(Pecas.Secao(Idioma.T("Páginas", "Pages"), Pecas.Fila(pag.Select(d => (UIElement)Pecas.Botao(d.Nome, () => Janela.Ir(d.Id))).ToArray())));
            foreach (UIElement u in Pecas.Grupos(aj)) Por(u);
            if (pag.Count + aj.Count == 0) Por(Pecas.Texto(Idioma.T("Nada encontrado para \"" + _t + "\". Tente outra palavra, como \"impressora\" ou \"busca\".", "Nothing found for \"" + _t + "\". Try another word, such as \"printer\" or \"search\"."), "Fraco"));
        }
    }

    public sealed class PaginaInicio : Pagina {
        TextBlock _titulo, _sobre, _memoria, _processos, _limpar; Button _aplicar, _desfazer; Border _desfazerLinha; ContentControl _chaves = new ContentControl { Focusable = false };
        readonly DispatcherTimer _t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };

        public PaginaInicio() : base(Idioma.T("Início", "Home"), Sistema.VersaoWindows) { IsVisibleChanged += (s, e) => { if (IsVisible) _t.Start(); else _t.Stop(); }; _t.Tick += (s, e) => Numeros(); }

        protected override void Montar()
        {
            _titulo = Pecas.Texto("", "Secao"); _titulo.FontSize = 21; _titulo.Foreground = Pecas.Cor("Branco");
            _sobre = Pecas.Texto("", "Texto", new Thickness(0, 4, 0, 0)); _sobre.Foreground = Pecas.Cor("Branco");
            _aplicar = Pecas.BotaoTarefa("", Aplicar, "SobreVermelho"); _aplicar.VerticalAlignment = VerticalAlignment.Center;
            DockPanel d = new DockPanel(); DockPanel.SetDock(_aplicar, Dock.Right); _aplicar.Margin = new Thickness(20, 0, 0, 0); d.Children.Add(_aplicar); d.Children.Add(Pecas.Pilha(_titulo, _sobre));
            Por(new Border { Background = Pecas.Cor("Vermelho"), CornerRadius = new CornerRadius(12), Padding = new Thickness(24, 20, 24, 20), Child = d, Margin = new Thickness(0, 0, 0, 16) });

            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 24) };
            _memoria = Numero(g, 0, Idioma.T("Memória em uso", "Memory in use")); _processos = Numero(g, 1, Idioma.T("Processos", "Processes")); _limpar = Numero(g, 2, Idioma.T("Arquivos temporários", "Temporary files"));
            Por(g);

            StackPanel s = Pecas.Pilha(
                Pecas.LinhaChave(Idioma.T("Atualizações automáticas do Windows", "Automatic Windows updates"), Idioma.T("Desligadas, o Windows não recebe correções de segurança. A Store continua funcionando.", "When off, Windows gets no security fixes. The Store keeps working."), () => Atualizacoes.Ligadas, Atualizacoes.Ligar, Atualizacoes.Desligar, null, null, true),
                Pecas.LinhaChave(Idioma.T("Modo jogo automático", "Automatic game mode"), Idioma.T("Percebe quando um jogo abre e desfaz tudo ao fechar.", "Notices when a game opens and undoes everything when it closes."), () => Preferencias.Atual.modoJogoAuto, () => PaginaJogo.Automatico(true), () => PaginaJogo.Automatico(false)),
                Pecas.LinhaAjuste(Catalogo.Um("gpuHardware")));
            Por(Pecas.Secao(Idioma.T("Atalhos", "Shortcuts"), Pecas.Cartao(s, new Thickness(20, 4, 20, 4))));

            _desfazer = Pecas.BotaoTarefa(Idioma.T("Desfazer", "Undo"), async () =>
            {
                if (!Pecas.Perguntar(Idioma.T("Desfazer o último perfil?", "Undo the last profile?"), Idioma.T("Volta ao padrão só os ajustes que o perfil ligou.", "Only the settings the profile turned on go back to default."), Idioma.T("Desfazer", "Undo"))) return;
                await Task.Run(() => Perfil.Desfazer(n => Avisos.Mostrar(Idioma.T("Desfazendo: ", "Undoing: ") + n)));
                Avisos.Mostrar(Idioma.T("Perfil desfeito.", "Profile undone.")); Avisos.Reinicio(); Atualizar();
            });
            _desfazerLinha = Pecas.Linha("", "", _desfazer, true); _chaves.Content = _desfazerLinha;
            Por(Pecas.Secao(Idioma.T("Segurança", "Safety"), Pecas.Cartao(Pecas.Pilha(
                Pecas.Linha(Idioma.T("Ponto de restauração", "Restore point"), Idioma.T("Guarda o estado do Windows para você voltar se algo der errado.", "Saves the state of Windows so you can go back if something goes wrong."), Pecas.BotaoTarefa(Idioma.T("Criar agora", "Create now"), CriarPonto), true),
                _chaves), new Thickness(20, 4, 20, 4))));
            Resumo(); Numeros(); TamanhoTemp();
        }

        static TextBlock Numero(Grid g, int coluna, string nome)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition());
            TextBlock v = Pecas.Texto("…", "Titulo"); v.FontSize = 24;
            Border b = Pecas.Cartao(Pecas.Pilha(Pecas.Texto(nome, "Fraco"), v)); b.Margin = new Thickness(coluna == 0 ? 0 : 8, 0, coluna == 2 ? 0 : 8, 0);
            Grid.SetColumn(b, coluna); g.Children.Add(b); return v;
        }

        protected override void Atualizar() { base.Atualizar(); Resumo(); Numeros(); }

        async void Resumo()
        {
            int total = 0, ativos = 0; await Task.Run(() => { total = Perfil.Total; ativos = Perfil.Ativos; });
            bool tudo = ativos == total;
            _titulo.Text = tudo ? Idioma.T("Perfil Altitude ativo", "Altitude profile active") : Idioma.T("Perfil Altitude", "Altitude profile");
            _sobre.Text = Idioma.T(ativos + " de " + total + " ajustes recomendados ligados", ativos + " of " + total + " recommended settings on");
            _aplicar.Content = ativos == 0 ? Idioma.T("Aplicar perfil", "Apply profile") : Idioma.T("Aplicar o que falta", "Apply the rest"); _aplicar.Visibility = tudo ? Visibility.Collapsed : Visibility.Visible;
            bool tem = Preferencias.Atual.ultimoPerfil.Count > 0; _chaves.Visibility = tem ? Visibility.Visible : Visibility.Collapsed;
            if (tem)
            {
                DateTime quando; string q = DateTime.TryParse(Preferencias.Atual.ultimoPerfilData, CultureInfo.InvariantCulture, DateTimeStyles.None, out quando) ? quando.ToString("g", Idioma.Cultura) : "";
                StackPanel t = ((DockPanel)_desfazerLinha.Child).Children.OfType<StackPanel>().First();
                ((TextBlock)t.Children[0]).Text = Idioma.T("Desfazer o último perfil", "Undo the last profile");
                if (t.Children.Count > 1) t.Children.RemoveAt(1);
                t.Children.Add(Pecas.Texto(Idioma.T("Aplicado em ", "Applied on ") + q + Idioma.T(", com " + Preferencias.Atual.ultimoPerfil.Count + " ajustes.", ", with " + Preferencias.Atual.ultimoPerfil.Count + " settings."), "Fraco", new Thickness(0, 2, 0, 0)));
                _desfazerLinha.BorderThickness = new Thickness(0, 1, 0, 0);
            }
        }

        void Numeros()
        {
            if (_memoria == null) return;
            _memoria.Text = ModoJogo.MemoriaEmUsoGB.ToString("0.0", Idioma.Cultura) + " GB";
            _processos.Text = System.Diagnostics.Process.GetProcesses().Length.ToString(Idioma.Cultura);
        }

        async void TamanhoTemp() { string t = await Task.Run(() => { try { return PaginaLimpeza.Tamanho(CleanHelper.CalculateSize(CleanHelper.TempFolder)); } catch { return "–"; } }); _limpar.Text = t; }

        async Task CriarPonto()
        {
            Avisos.Mostrar(Idioma.T("Criando o ponto de restauração. Pode levar um minuto.", "Creating the restore point. This can take a minute."));
            bool ok = await Task.Run(() => PontoRestauracao.Criar("Altitude Optimizer"));
            Avisos.Mostrar(ok ? Idioma.T("Ponto de restauração criado.", "Restore point created.") : Idioma.T("O Windows não criou o ponto. Veja se a Restauração do Sistema está ligada em Desempenho.", "Windows did not create the point. Check that System Restore is on under Performance."), !ok);
        }

        async Task Aplicar()
        {
            List<string> falta = await Task.Run(() => Catalogo.Perfil.Where(a => !a.Ativo).Select(a => a.Nome).ToList());
            if (!Pecas.Perguntar(Idioma.T("Aplicar " + falta.Count + " ajustes?", "Apply " + falta.Count + " settings?"), string.Join("\n", falta.Take(12).Select(f => "•  " + f)) + (falta.Count > 12 ? Idioma.T("\ne mais " + (falta.Count - 12), "\nand " + (falta.Count - 12) + " more") : "") + Idioma.T("\n\nAntes, crio um ponto de restauração.", "\n\nA restore point is created first."), Idioma.T("Aplicar", "Apply"))) return;
            await CriarPonto();
            List<string> f2 = await Task.Run(() => Perfil.Aplicar(n => Avisos.Mostrar(Idioma.T("Aplicando: ", "Applying: ") + n)));
            Avisos.Mostrar(f2.Count == 0 ? Idioma.T("Perfil aplicado.", "Profile applied.") : Idioma.T("Não aplicou: ", "Not applied: ") + string.Join(", ", f2), f2.Count > 0);
            Avisos.Reinicio(); Atualizar();
        }
    }

    public sealed class PaginaJogo : Pagina {
        TextBlock _estado; Button _acao; ComboBox _janelas; List<KeyValuePair<int, string>> _lista; StackPanel _jogos; Border _escolha;
        public PaginaJogo() : base(Idioma.T("Modo jogo", "Game mode"), Idioma.T("Com o jogo aberto, ele recebe prioridade e o resto do PC fica em segundo plano.", "While a game is open, it gets priority and everything else steps back.")) { }

        public static void Automatico(bool sim)
        {
            Preferencias.Atual.modoJogoAuto = sim; Preferencias.Salvar(); ModoJogo.Vigiar(sim);
            string exe = System.Reflection.Assembly.GetExecutingAssembly().Location, s;
            // Tarefa agendada: abre com o Windows, elevada, sem perguntar ao usuário a cada vez.
            int r = sim ? Sistema.Rodar("schtasks.exe", "/create /f /rl highest /sc onlogon /ru \"" + Environment.UserDomainName + "\\" + Environment.UserName + "\" /it /tn \"Altitude Optimizer\" /tr \"\\\"" + exe + "\\\" /bandeja\"", out s)
                : Sistema.Rodar("schtasks.exe", "/delete /f /tn \"Altitude Optimizer\"", out s);
            if (sim && r != 0) throw new InvalidOperationException(s.Trim());
        }

        protected override void Montar()
        {
            _estado = Pecas.Texto("", "Secao"); _acao = Pecas.BotaoTarefa("", Acao, "Principal"); _acao.Margin = new Thickness(0, 14, 0, 0);
            _janelas = Pecas.Lista(Idioma.T("Jogo aberto", "Open game"), new string[0], 0, 460); _escolha = new Border { Child = _janelas, Margin = new Thickness(0, 12, 0, 0) };
            _janelas.DropDownOpened += (s, e) => Recarregar();
            Por(Pecas.Secao(Idioma.T("Agora", "Now"), Pecas.Cartao(Pecas.Pilha(_estado, _escolha, _acao))));

            Por(Pecas.Secao(Idioma.T("Como funciona", "How it works"), Pecas.Cartao(Pecas.Pilha(
                Pecas.LinhaChave(Idioma.T("Ativar sozinho quando um jogo abrir", "Turn on by itself when a game opens"), Idioma.T("Reconhece Steam, Epic, Riot, EA, Xbox, GOG e Ubisoft. O programa passa a abrir com o Windows, ao lado do relógio.", "Recognizes Steam, Epic, Riot, EA, Xbox, GOG and Ubisoft. The program then starts with Windows, next to the clock."), () => Preferencias.Atual.modoJogoAuto, () => Automatico(true), () => Automatico(false), null, null, true),
                Pecas.LinhaChave(Idioma.T("Pausar a indexação da busca", "Pause search indexing"), Idioma.T("Evita uso de disco durante o jogo.", "Avoids disk use while you play."), () => Preferencias.Atual.modoJogoPausarBusca, () => { Preferencias.Atual.modoJogoPausarBusca = true; Preferencias.Salvar(); }, () => { Preferencias.Atual.modoJogoPausarBusca = false; Preferencias.Salvar(); }),
                Pecas.LinhaChave(Idioma.T("Limpar a memória quando ela acabar", "Clear memory when it runs low"), Idioma.T("Com menos de 2 GB livres, esvazia o cache do Windows. Não fecha nada.", "With less than 2 GB free, empties the Windows cache. Closes nothing."), () => Preferencias.Atual.modoJogoLimparMemoria, () => { Preferencias.Atual.modoJogoLimparMemoria = true; Preferencias.Salvar(); }, () => { Preferencias.Atual.modoJogoLimparMemoria = false; Preferencias.Salvar(); }),
                Pecas.Linha(Idioma.T("Limpar a memória agora", "Clear memory now"), null, Pecas.BotaoTarefa(Idioma.T("Limpar", "Clear"), async () =>
                {
                    int a = ModoJogo.MemoriaLivreMB; bool ok = await Task.Run(() => ModoJogo.LimparMemoria()); int b = ModoJogo.MemoriaLivreMB;
                    Avisos.Mostrar(ok ? Idioma.T("Memória livre: ", "Free memory: ") + a.ToString("N0", Idioma.Cultura) + " → " + b.ToString("N0", Idioma.Cultura) + " MB" : Idioma.T("O Windows não deixou limpar a memória.", "Windows did not allow clearing memory."), !ok);
                }))), new Thickness(20, 4, 20, 4))));

            _jogos = Pecas.Pilha(); TextBox t = Pecas.Campo(Idioma.T("Nome do executável, como jogo.exe", "Executable name, such as game.exe"), 320);
            Button add = Pecas.Botao(Idioma.T("Adicionar", "Add"), () =>
            {
                string n = Path.GetFileNameWithoutExtension(t.Text.Trim()); if (n.Length == 0) { Avisos.Mostrar(Idioma.T("Digite o nome do executável.", "Enter the executable name."), true); return; }
                if (!Preferencias.Atual.jogos.Contains(n, StringComparer.OrdinalIgnoreCase)) { Preferencias.Atual.jogos.Add(n); Preferencias.Salvar(); }
                t.Text = ""; Jogos();
            });
            Por(Pecas.Secao(Idioma.T("Outros jogos", "Other games"), Pecas.Cartao(Pecas.Pilha(Pecas.Texto(Idioma.T("Para jogos fora das lojas reconhecidas.", "For games outside the recognized stores."), "Fraco", new Thickness(0, 0, 0, 10)), Pecas.Fila(t, add), _jogos))));
            foreach (UIElement u in Pecas.Grupos(Catalogo.Todos.Where(a => a.Aba == Aba.ModoJogo))) Por(u);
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
                Pecas.LinhaChave(Idioma.T("Atualizações automáticas", "Automatic updates"), Idioma.T("Ligadas, instalam sozinhas e nunca reiniciam com alguém usando o PC. Desligadas, o Windows deixa de receber correções de segurança.", "When on, they install by themselves and never restart while someone is using the PC. When off, Windows stops getting security fixes."), () => Atualizacoes.Ligadas, Atualizacoes.Ligar, Atualizacoes.Desligar, null, null, true),
                trava,
                Pecas.LinhaChave(Idioma.T("Não receber drivers pelo Windows Update", "Do not get drivers from Windows Update"), Idioma.T("Evita que o Windows troque o driver da placa de vídeo.", "Keeps Windows from replacing your graphics driver."), () => Reg.E(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 1), OptimizeHelper.ExcludeDrivers, OptimizeHelper.IncludeDrivers)), new Thickness(20, 4, 20, 4))));

            _achadas = Pecas.Pilha();
            Por(Pecas.Secao(Idioma.T("Instalar à mão", "Install by hand"), Pecas.Cartao(Pecas.Pilha(
                Pecas.Texto(Idioma.T("Funciona mesmo com as automáticas desligadas. Em um PC novo, comece pelos drivers.", "Works even with automatic updates off. On a new PC, start with drivers."), "Fraco", new Thickness(0, 0, 0, 12)),
                Pecas.Fila(Pecas.BotaoTarefa(Idioma.T("Procurar drivers", "Look for drivers"), () => Procurar(true), "Principal"), Pecas.BotaoTarefa(Idioma.T("Procurar correções", "Look for fixes"), () => Procurar(false))), _achadas))));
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
                Avisos.Mostrar(Idioma.T("Instalação concluída.", "Installation finished.")); if (r) Avisos.Reinicio(); await Procurar(drivers);
            }, "Principal"); ok.Margin = new Thickness(0, 10, 0, 0); _achadas.Children.Add(ok);
        }
    }

    public sealed class PaginaOpcoes : Pagina {
        public PaginaOpcoes() : base(Idioma.T("Opções", "Options"), "Altitude Optimizer 1.0") { }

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
                Pecas.Linha(Idioma.T("Registro de erros", "Error log"), Idioma.T("Útil se algo não funcionar.", "Useful if something does not work."), Pecas.Botao(Idioma.T("Abrir", "Open"), () => { if (File.Exists(Logger.ErrorLogFile)) Sistema.Abrir("notepad.exe", "\"" + Logger.ErrorLogFile + "\""); else Avisos.Mostrar(Idioma.T("Nenhum erro registrado.", "No errors logged.")); })),
                Pecas.Linha(Idioma.T("Pasta de configurações", "Settings folder"), null, Pecas.Botao(Idioma.T("Abrir", "Open"), () => Sistema.Abrir(Pastas.Dados)))), new Thickness(20, 4, 20, 4))));

            Por(Pecas.Secao(Idioma.T("Levar para outro PC", "Take to another PC"), Pecas.Cartao(Pecas.Pilha(
                Pecas.Linha(Idioma.T("Salvar meus ajustes", "Save my settings"), Idioma.T("Cria um arquivo com o estado de todas as chaves.", "Creates a file with the state of every switch."), Pecas.BotaoTarefa(Idioma.T("Salvar", "Save"), Salvar), true),
                Pecas.Linha(Idioma.T("Aplicar um arquivo", "Apply a file"), Idioma.T("Também funciona com AltitudeOptimizer.exe /config=arquivo.json", "Also works with AltitudeOptimizer.exe /config=file.json"), Pecas.BotaoTarefa(Idioma.T("Escolher", "Choose"), Carregar))), new Thickness(20, 4, 20, 4))));

            Por(Pecas.Secao(Idioma.T("Sobre", "About"), Pecas.Cartao(Pecas.Pilha(
                Pecas.Texto(Idioma.T("Port do Optimizer, de hellzerg (deadmoon), feito pela Altitude Dev. Software livre, licença GNU GPL 3.0.", "A port of Optimizer, by hellzerg (deadmoon), made by Altitude Dev. Free software, GNU GPL 3.0 license."), "Texto", new Thickness(0, 0, 0, 14)),
                Pecas.Fila(Pecas.Botao(Idioma.T("Projeto original", "Original project"), () => Sistema.Abrir("https://github.com/hellzerg/optimizer")), Pecas.Botao(Idioma.T("Ler a licença", "Read the license"), () =>
                {
                    string f = Path.Combine(Pastas.Dados, "LICENSE.txt"); File.WriteAllText(f, Sistema.LerRecurso("LICENSE")); Sistema.Abrir("notepad.exe", "\"" + f + "\"");
                }))))));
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
