// Altitude Optimizer. Ferramentas: a tela que reúne todas e cada uma delas.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Altitude {
    /// <summary>Lista as ferramentas pelo que a pessoa quer fazer.</summary>
    public sealed class PaginaFerramentas : Pagina {
        public PaginaFerramentas() : base(Idioma.T("Ferramentas", "Tools"), Idioma.T("Escolha pelo que você quer fazer.", "Choose by what you want to do.")) { }
        protected override void Atualizar() { }

        protected override void Montar()
        {
            Grupo(Idioma.T("Entender o PC", "Understand the PC"), "hardware", "abertos", "disco");
            Grupo(Idioma.T("Consertar", "Repair"), "reparar", "registro", "sistema", "emuso");
            Grupo(Idioma.T("Personalizar e bloquear", "Customize and block"), "integracao", "bloquear", "hosts");
        }

        void Grupo(string nome, params string[] ids)
        {
            StackPanel s = Pecas.Pilha(); foreach (string i in ids) { string id = i; Definicao d = Definicao.Uma(id); s.Children.Add(Pecas.Destino(d.Icone, d.Nome, d.Sobre, () => Janela.Ir(id))); } Por(Pecas.Secao(nome, s));
        }
    }

    // ==================================================================== Programas abertos
    public sealed class PaginaAbertos : Pagina {
        readonly StackPanel _l = Pecas.Pilha();
        public PaginaAbertos() : base(Idioma.T("Programas abertos", "Open programs"), Idioma.T("Do mais pesado para o mais leve. Os programas do próprio Windows não aparecem aqui.", "From heaviest to lightest. Windows' own programs are not listed here.")) { }

        protected override void Montar()
        {
            Por(Pecas.Fila(Pecas.BotaoIcone("\uE945", Idioma.T("Limpar memória", "Clear memory"), async () => { string r = await Task.Run(() => Manutencao.LimparMemoria()); Avisos.Mostrar(r); await Carregar(); }, "Principal"), Pecas.BotaoIcone("\uE72C", Idioma.T("Atualizar lista", "Refresh list"), Carregar)), new Border { Height = 8 }, Pecas.Cartao(_l, new Thickness(20, 4, 20, 4))); Atualizar();
        }

        protected override async void Atualizar() { try { await Carregar(); } catch (Exception ex) { Pecas.Erro(ex); } }

        async Task Carregar()
        {
            List<ProgramaAberto> l = await Task.Run(() => Manutencao.Abertos().Where(a => a.Bytes > 20 << 20).Take(40).ToList()); _l.Children.Clear(); double maior = l.Count == 0 ? 1 : l[0].Bytes;
            foreach (ProgramaAberto x in l)
            {
                ProgramaAberto a = x; Button b = Pecas.BotaoTarefa(Idioma.T("Fechar", "Close"), async () => { if (await Fechar(a)) await Carregar(); }); System.Windows.Automation.AutomationProperties.SetName(b, Idioma.T("Fechar ", "Close ") + a.Nome);
                TextBlock t = Pecas.Texto(Limpeza.Tamanho(a.Bytes)); t.VerticalAlignment = VerticalAlignment.Center; t.Width = 80; t.TextAlignment = TextAlignment.Right; t.Margin = new Thickness(0, 0, 18, 0); ProgressBar p = new ProgressBar { Width = 140, Maximum = 100, Value = a.Bytes / maior * 100, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
                _l.Children.Add(Pecas.Linha(a.Nome, a.Processo + ".exe" + (a.Quantos > 1 ? Idioma.T(", " + a.Quantos + " processos", ", " + a.Quantos + " processes") : ""), Pecas.Lado(p, t, b), _l.Children.Count == 0));
            }
        }

        /// <summary>Fecha com educação. Só encerra à força se a pessoa confirmar.</summary>
        public static async Task<bool> Fechar(ProgramaAberto a)
        {
            if (await Task.Run(() => Manutencao.Fechar(a.Processo))) { Avisos.Mostrar(a.Nome + Idioma.T(" foi fechado.", " was closed.")); return true; }
            if (!Pecas.Perguntar(a.Nome + Idioma.T(" continua aberto", " is still open"), Idioma.T("Ele pode estar em segundo plano ou esperando você salvar algo. Encerrar à força perde o que não foi salvo.", "It may be in the background or waiting for you to save something. Forcing it to end loses unsaved work."), Idioma.T("Encerrar à força", "Force end"))) return false;
            await Task.Run(() => Manutencao.Encerrar(a.Processo)); Avisos.Mostrar(a.Nome + Idioma.T(" foi encerrado.", " was ended.")); return true;
        }
    }

    // ==================================================================== Consertar o Windows
    public sealed class PaginaReparar : Pagina {
        TextBlock _fase, _por; ProgressBar _b;
        public PaginaReparar() : base(Idioma.T("Consertar o Windows", "Repair Windows"), Idioma.T("Para erros estranhos, telas azuis e partes do Windows que pararam de abrir.", "For odd errors, blue screens and parts of Windows that stopped opening.")) { }
        protected override void Atualizar() { }

        protected override void Montar()
        {
            _fase = Pecas.Texto(Idioma.T("O Windows confere os próprios arquivos e troca os danificados.", "Windows checks its own files and replaces damaged ones."), "Secao"); _por = Pecas.Texto(Idioma.T("Leva de 10 a 30 minutos. Você pode continuar usando o PC. Seus arquivos e programas não mudam.", "Takes 10 to 30 minutes. You can keep using the PC. Your files and programs do not change."), "Fraco", new Thickness(0, 6, 0, 0)); _b = new ProgressBar { Maximum = 100, Height = 10, Margin = new Thickness(0, 18, 0, 0), Visibility = Visibility.Collapsed };
            Button b = Pecas.BotaoIcone("\uE90F", Idioma.T("Começar o conserto", "Start the repair"), async () =>
            {
                _b.BeginAnimation(System.Windows.Controls.Primitives.RangeBase.ValueProperty, null); _b.Value = 0; _b.Visibility = Visibility.Visible; _por.Text = "0%";
                try
                {
                    bool ok = await Task.Run(() => Manutencao.RepararWindows((f, p) => Dispatcher.BeginInvoke(new Action(() => { _fase.Text = f; _por.Text = Math.Round(p) + "%"; Animar.Barra(_b, p); }))));
                    _fase.Text = ok ? Idioma.T("Arquivos do Windows em ordem", "Windows files are fine") : Idioma.T("O Windows não consertou tudo", "Windows did not repair everything"); _por.Text = ok ? Idioma.T("Se algo foi trocado, reinicie o PC para valer.", "If something was replaced, restart the PC.") : Idioma.T("Reinicie o PC e rode de novo com internet. Os detalhes estão no registro de erros, em Opções.", "Restart the PC and run it again with internet. Details are in the error log, under Options."); Avisos.Mostrar(_fase.Text, !ok);
                }
                finally { _b.Visibility = Visibility.Collapsed; }
            }, "Principal"); b.Margin = new Thickness(0, 20, 0, 0);
            Por(Pecas.Cartao(Pecas.Pilha(_fase, _por, _b, b), new Thickness(24, 22, 24, 22)));
        }
    }

    // ==================================================================== Reiniciar e modo de segurança
    public sealed class PaginaSistema : Pagina {
        public PaginaSistema() : base(Idioma.T("Reiniciar e modo de segurança", "Restart and Safe Mode"), Idioma.T("Para quando algo travou ou você precisa voltar atrás.", "For when something is stuck or you need to go back.")) { }
        protected override void Atualizar() { }

        protected override void Montar()
        {
            string reiniciar = Idioma.T("Reiniciar", "Restart");
            Por(Pecas.Secao(Idioma.T("Reiniciar", "Restart"), Pecas.Cartao(Pecas.Pilha(
                Pecas.Linha(Idioma.T("Barra de tarefas", "Taskbar"), Idioma.T("Resolve barra ou menu Iniciar travados. As pastas abertas são fechadas.", "Fixes a stuck taskbar or Start menu. Open folders are closed."), Pecas.BotaoTarefa(reiniciar, () => Task.Run(() => Explorador.Reiniciar())), true),
                Pecas.Linha(Idioma.T("PC em modo de segurança", "PC in Safe Mode"), Idioma.T("O PC fica nesse modo até você escolher o modo normal.", "The PC stays in this mode until you choose normal mode."), Pecas.Botao(reiniciar, () => { if (Pecas.Perguntar(Idioma.T("Reiniciar em modo de segurança?", "Restart in Safe Mode?"), Idioma.T("O PC reinicia agora. Para voltar, abra este programa e escolha o modo normal.", "The PC restarts now. To go back, open this program and choose normal mode."), reiniciar)) LinhaDeComando.ReiniciarEm(true); })),
                Pecas.Linha(Idioma.T("PC em modo normal", "PC in normal mode"), Idioma.T("Sai do modo de segurança.", "Leaves Safe Mode."), Pecas.Botao(reiniciar, () => { if (Pecas.Perguntar(Idioma.T("Reiniciar agora?", "Restart now?"), Idioma.T("Salve seu trabalho antes.", "Save your work first."), reiniciar)) LinhaDeComando.ReiniciarEm(false); }))), new Thickness(20, 4, 20, 4))));
            Por(Pecas.Secao(Idioma.T("Voltar atrás", "Go back"), Pecas.Cartao(Pecas.Pilha(
                Pecas.Linha(Idioma.T("Restauração do Sistema", "System Restore"), Idioma.T("Volta o Windows a um ponto salvo.", "Takes Windows back to a saved point."), Pecas.Botao(Idioma.T("Abrir", "Open"), () => Sistema.Abrir("rstrui.exe")), true)), new Thickness(20, 4, 20, 4))));
            Por(Pecas.Secao("OneDrive", Pecas.Cartao(Pecas.Pilha(
                Pecas.Linha(Idioma.T("Desinstalar", "Uninstall"), Idioma.T("Remove o programa. Os arquivos da pasta OneDrive que já estão neste PC ficam.", "Removes the program. Files already in this PC's OneDrive folder stay."), Pecas.BotaoTarefa(Idioma.T("Desinstalar", "Uninstall"), async () =>
                {
                    if (!Pecas.Perguntar(Idioma.T("Desinstalar o OneDrive?", "Uninstall OneDrive?"), Idioma.T("A sincronização para. Arquivos que estão só na nuvem continuam no site do OneDrive.", "Syncing stops. Files that are only in the cloud stay on the OneDrive website."), Idioma.T("Desinstalar", "Uninstall"))) return;
                    await Task.Run(() => OneDrive.Remover()); Historico.Acao("OneDrive desinstalado", "OneDrive uninstalled"); Avisos.Mostrar(Idioma.T("OneDrive removido.", "OneDrive removed."));
                }), true),
                Pecas.Linha(Idioma.T("Instalar de novo", "Install again"), Idioma.T("Baixa a versão atual da Microsoft.", "Downloads the current version from Microsoft."), Pecas.BotaoTarefa(Idioma.T("Instalar", "Install"), async () => { Avisos.Mostrar(Idioma.T("Baixando e instalando o OneDrive…", "Downloading and installing OneDrive…")); await Task.Run(() => OneDrive.Reinstalar()); Historico.Acao("OneDrive instalado", "OneDrive installed"); Avisos.Mostrar(Idioma.T("OneDrive instalado.", "OneDrive installed.")); }))), new Thickness(20, 4, 20, 4))));
        }
    }

    // ==================================================================== Atividade do disco
    public sealed class PaginaDisco : Pagina {
        readonly Vigia _v = new Vigia(); readonly DispatcherTimer _t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        public PaginaDisco() : base(Idioma.T("Atividade do disco", "Disk activity"), Idioma.T("Mostra quais arquivos estão sendo criados, alterados e apagados agora.", "Shows which files are being created, changed and deleted right now.")) { }
        protected override void Atualizar() { }
        public override void AoFechar() { _t.Stop(); _v.Dispose(); }

        protected override void Montar()
        {
            TextBox pasta = Pecas.Campo(Idioma.T("Pasta a observar", "Folder to watch"), 360, Path.GetPathRoot(Environment.SystemDirectory)); ListBox l = new ListBox { Height = 360, FontSize = 12.5 }; TextBlock r = Pecas.Texto(Idioma.T("Clique em Observar para começar.", "Click Watch to start."), "Fraco", new Thickness(0, 0, 0, 10)); Button b = null;
            string[] tipos = { Idioma.T("criado", "created"), Idioma.T("alterado", "changed"), Idioma.T("apagado", "deleted"), Idioma.T("renomeado", "renamed") };
            Func<int, List<string>> linhas = n => _v.Lista(n).Select(a => a.Quando.ToString("HH:mm:ss") + "   " + tipos[(int)a.Tipo] + (a.Vezes > 1 ? " ×" + a.Vezes : "") + "   " + a.Caminho).ToList();
            Action botao = () => Pecas.Rotular(b, _v.Rodando ? "\uE71A" : "\uE768", _v.Rodando ? Idioma.T("Parar", "Stop") : Idioma.T("Observar", "Watch"));
            Action mostrar = () => { l.ItemsSource = linhas(300); r.Text = _v.Total.ToString("N0", Idioma.Cultura) + Idioma.T(" mudanças em ", " changes in ") + _v.Arquivos.ToString("N0", Idioma.Cultura) + Idioma.T(" arquivos", " files"); };
            _t.Tick += (s, e) => { mostrar(); if (!_v.Rodando) { _t.Stop(); botao(); } };
            b = Pecas.Botao("", () =>
            {
                if (_v.Rodando) { _v.Parar(); _t.Stop(); mostrar(); }
                else { string p = pasta.Text.Trim().Trim('"'); if (!Directory.Exists(p)) { Avisos.Mostrar(Idioma.T("Essa pasta não existe.", "That folder does not exist."), true); return; } _v.Iniciar(p); _t.Start(); }
                botao();
            }, "Principal"); botao();
            Por(Pecas.Fila(pasta, b, Pecas.Botao(Idioma.T("Limpar lista", "Clear list"), () => { _v.Limpar(); mostrar(); }), Pecas.Botao(Idioma.T("Salvar em arquivo", "Save to file"), () => { SaveFileDialog d = new SaveFileDialog { Filter = "TXT|*.txt", FileName = "disco.txt" }; if (d.ShowDialog() == true) File.WriteAllLines(d.FileName, linhas(int.MaxValue)); })), r, l);
        }
    }

    // ==================================================================== Arquivo em uso
    public sealed class PaginaEmUso : Pagina {
        readonly StackPanel _l = Pecas.Pilha(); TextBox _f;
        public PaginaEmUso() : base(Idioma.T("Arquivo que não apaga", "File that will not delete"), Idioma.T("Escolha o arquivo e veja qual programa está segurando ele.", "Pick the file and see which program is holding it.")) { }
        protected override void Atualizar() { }

        protected override void Montar()
        {
            _f = Pecas.Campo(Idioma.T("Caminho do arquivo", "File path"), 420);
            Por(Pecas.Fila(_f, Pecas.Botao(Idioma.T("Procurar", "Browse"), () => { OpenFileDialog d = new OpenFileDialog(); if (d.ShowDialog() == true) _f.Text = d.FileName; }), Pecas.BotaoIcone("\uE721", Idioma.T("Verificar", "Check"), Ver, "Principal")), new Border { Height = 8 }, _l);
        }

        async Task Ver()
        {
            _l.Children.Clear(); string f = _f.Text.Trim().Trim('"'); if (!File.Exists(f)) { Avisos.Mostrar(Idioma.T("Escolha um arquivo que exista.", "Pick an existing file."), true); return; }
            List<Process> quem = await Task.Run(() => ArquivoEmUso.Quem(f)); if (quem.Count == 0) { _l.Children.Add(Pecas.Cartao(Pecas.Texto(Idioma.T("Nenhum programa está usando este arquivo.", "No program is using this file.")))); return; }
            StackPanel s = Pecas.Pilha();
            foreach (Process x in quem)
            {
                Process p = x; string nome = p.ProcessName, caminho = ModoJogo.Caminho(p.Id) ?? "";
                s.Children.Add(Pecas.Linha(nome, caminho, Pecas.BotaoTarefa(Idioma.T("Encerrar", "End"), async () =>
                {
                    if (!Pecas.Perguntar(Idioma.T("Encerrar ", "End ") + nome + "?", Idioma.T("O que não foi salvo nesse programa será perdido.", "Unsaved work in that program will be lost."), Idioma.T("Encerrar", "End"))) return;
                    if (!p.HasExited) p.Kill(); await Task.Delay(500); await Ver();
                }), s.Children.Count == 0));
            }
            _l.Children.Add(Pecas.Secao(Idioma.T("Quem está usando", "Who is using it"), Pecas.Cartao(s, new Thickness(20, 4, 20, 4))));
        }
    }

    // ==================================================================== Bloquear programa
    public sealed class PaginaBloquear : Pagina {
        static readonly string[] DoWindows = { "explorer.exe", "winlogon.exe", "csrss.exe", "lsass.exe", "services.exe", "svchost.exe", "smss.exe", "wininit.exe", "userinit.exe", "dwm.exe", "sihost.exe", "logonui.exe", "systray.exe", "cmd.exe", "powershell.exe", "altitudeoptimizer.exe" };
        readonly StackPanel _l = Pecas.Pilha();
        public PaginaBloquear() : base(Idioma.T("Bloquear um programa", "Block a program"), Idioma.T("O programa bloqueado não abre neste PC, para nenhum usuário. Você libera quando quiser.", "A blocked program does not open on this PC, for any user. You can allow it any time.")) { }

        protected override void Montar()
        {
            TextBox t = Pecas.Campo(Idioma.T("Nome do programa, como jogo.exe", "Program name, such as game.exe"), 320);
            Por(Pecas.Fila(t, Pecas.Botao(Idioma.T("Procurar", "Browse"), () => { OpenFileDialog d = new OpenFileDialog { Filter = "EXE|*.exe" }; if (d.ShowDialog() == true) t.Text = Path.GetFileName(d.FileName); }), Pecas.BotaoIcone("\uE8F8", Idioma.T("Bloquear", "Block"), () =>
            {
                string n = Path.GetFileName(t.Text.Trim().Trim('"')); if (!Regex.IsMatch(n, @"^[^\\/:*?""<>|]+\.exe$", RegexOptions.IgnoreCase)) { Avisos.Mostrar(Idioma.T("Digite só o nome, terminando em .exe.", "Enter just the name, ending in .exe."), true); return Task.FromResult(0); }
                if (DoWindows.Contains(n.ToLowerInvariant())) { Avisos.Mostrar(Idioma.T("O Windows precisa deste programa. Ele não pode ser bloqueado.", "Windows needs this program. It cannot be blocked."), true); return Task.FromResult(0); }
                Bloqueio.Bloquear(n); Historico.Acao("Programa bloqueado: " + n, "Program blocked: " + n); t.Text = ""; Atualizar(); return Task.FromResult(0);
            }, "Principal")), new Border { Height = 8 }, _l); Atualizar();
        }

        protected override void Atualizar()
        {
            _l.Children.Clear(); StackPanel s = Pecas.Pilha();
            foreach (string x in Bloqueio.Lista) { string n = x; s.Children.Add(Pecas.Linha(n, null, Pecas.Botao(Idioma.T("Liberar", "Allow"), () => { Bloqueio.Liberar(n); Historico.Acao("Programa liberado: " + n, "Program allowed: " + n); Atualizar(); }), s.Children.Count == 0)); }
            if (s.Children.Count == 0) s.Children.Add(Pecas.Linha(Idioma.T("Nenhum programa bloqueado.", "No blocked programs."), null, null, true));
            _l.Children.Add(Pecas.Secao(Idioma.T("Bloqueados", "Blocked"), Pecas.Cartao(s, new Thickness(20, 4, 20, 4))));
        }
    }

    // ==================================================================== Bloquear sites
    public sealed class PaginaHosts : Pagina {
        readonly ListBox _l = new ListBox { Height = 280, SelectionMode = SelectionMode.Extended };
        public PaginaHosts() : base(Idioma.T("Bloquear sites", "Block sites"), Idioma.T("O bloqueio vale para todos os navegadores deste PC. Os programas também deixam de acessar o site.", "The block applies to every browser on this PC. Programs also stop reaching the site.")) { }
        protected override void Atualizar() { _l.ItemsSource = Hosts.Entradas; }

        protected override void Montar()
        {
            TextBox site = Pecas.Campo(Idioma.T("Site, como exemplo.com", "Site, such as example.com"), 300), ip = Pecas.Campo(Idioma.T("Endereço IP para onde o nome deve apontar", "IP address the name should point to"), 300, "0.0.0.0"); CheckBox bloquear = Pecas.Caixa(Idioma.T("Bloquear este site", "Block this site"), true), www = Pecas.Caixa(Idioma.T("Incluir www", "Include www"), true);
            ip.Visibility = Visibility.Collapsed; ip.Margin = new Thickness(0, 4, 0, 6); bloquear.Click += (s, e) => { bool b = bloquear.IsChecked == true; ip.Text = b ? "0.0.0.0" : ""; Animar.Abrir(ip, !b); };
            Button add = Pecas.BotaoTarefa(Idioma.T("Adicionar", "Add"), async () =>
            {
                System.Net.IPAddress x; string d = Regex.Replace(site.Text.Trim(), "^https?://", "", RegexOptions.IgnoreCase).Split('/')[0].ToLowerInvariant();
                if (!System.Net.IPAddress.TryParse(ip.Text.Trim(), out x) || !Regex.IsMatch(d, @"^[a-z0-9]([a-z0-9.\-]*[a-z0-9])?$") || d.IndexOf('.') < 0) { Avisos.Mostrar(Idioma.T("Digite um site como exemplo.com e, se for o caso, um IP válido.", "Enter a site such as example.com and, if needed, a valid IP."), true); return; }
                string[] nomes = www.IsChecked == true && !d.StartsWith("www.") ? new[] { d, "www." + d } : new[] { d }; await Task.Run(() => Hosts.Juntar(x.ToString(), nomes)); Historico.Acao("Arquivo hosts: " + d, "Hosts file: " + d); site.Text = ""; Atualizar(); Avisos.Mostrar(Idioma.T("Pronto. Se o site ainda abrir, feche o navegador e abra de novo.", "Done. If the site still opens, close the browser and open it again."));
            }, "Principal");
            Por(Pecas.Secao(Idioma.T("Novo bloqueio", "New block"), Pecas.Cartao(Pecas.Pilha(Pecas.Fila(site, add), Pecas.Fila(bloquear, www), ip))));
            Por(Pecas.Secao(Idioma.T("Lista atual", "Current list"), _l, new Border { Height = 12 }, Pecas.Fila(
                Pecas.BotaoTarefa(Idioma.T("Tirar selecionados", "Remove selected"), async () => { List<string> e = _l.SelectedItems.Cast<string>().ToList(); if (e.Count == 0) { Avisos.Mostrar(Idioma.T("Clique em um item da lista primeiro.", "Click an item in the list first."), true); return; } await Task.Run(() => Hosts.Tirar(e)); Atualizar(); }),
                Pecas.Botao(Idioma.T("Editar no Bloco de Notas", "Edit in Notepad"), () => Sistema.Abrir("notepad.exe", "\"" + Hosts.Arquivo + "\"")), Pecas.Botao(Idioma.T("Abrir a pasta", "Open the folder"), () => Explorador.Mostrar(Hosts.Arquivo)),
                Pecas.BotaoTarefa(Idioma.T("Voltar ao padrão", "Restore default"), async () => { if (Pecas.Perguntar(Idioma.T("Voltar ao arquivo padrão?", "Restore the default file?"), Idioma.T("Todos os itens da lista serão apagados.", "Every item in the list will be deleted."), Idioma.T("Voltar ao padrão", "Restore"))) { await Task.Run(() => Hosts.VoltarAoPadrao()); Atualizar(); } }))));
            Por(Pecas.Cartao(Pecas.LinhaChave(Idioma.T("Proteger a lista", "Protect the list"), Idioma.T("Deixa o arquivo somente leitura, para outros programas não mudarem.", "Makes the file read-only, so other programs cannot change it."), () => Hosts.Protegido, () => Hosts.Protegido = true, () => Hosts.Protegido = false, null, null, true), new Thickness(20, 4, 20, 4)));
            Atualizar();
        }
    }

    // ==================================================================== Recuperar partes bloqueadas
    public sealed class PaginaRegistro : Pagina {
        public PaginaRegistro() : base(Idioma.T("Recuperar partes bloqueadas", "Recover blocked parts"), Idioma.T("Vírus e programas de bloqueio podem esconder partes do Windows. Marque o que sumiu ou diz \"desativado pelo administrador\".", "Viruses and lockdown tools can hide parts of Windows. Select what is gone or says \"disabled by your administrator\".")) { }

        protected override void Montar()
        {
            Dictionary<CheckBox, ParteDoWindows> c = ParteDoWindows.Todas.ToDictionary(p => Pecas.Caixa(p.Nome)); WrapPanel w = new WrapPanel(); foreach (CheckBox x in c.Keys) { x.Width = 260; w.Children.Add(x); }
            CheckBox barra = Pecas.Caixa(Idioma.T("Reiniciar a barra de tarefas para valer agora", "Restart the taskbar so it takes effect now"), true); barra.Margin = new Thickness(0, 16, 0, 16);
            Por(Pecas.Cartao(w), barra, Pecas.Fila(Pecas.BotaoIcone("\uE90F", Idioma.T("Recuperar", "Recover"), async () =>
            {
                List<ParteDoWindows> l = c.Where(x => x.Key.IsChecked == true).Select(x => x.Value).ToList(); if (l.Count == 0) { Avisos.Mostrar(Idioma.T("Marque ao menos um item.", "Select at least one item."), true); return; }
                bool r = barra.IsChecked == true; await Task.Run(() => { foreach (ParteDoWindows p in l) p.Recuperar(); if (r) Explorador.Reiniciar(); }); Historico.Acao("Recuperado: " + string.Join(", ", l.Select(p => p.Pt)), "Recovered: " + string.Join(", ", l.Select(p => p.En))); Avisos.Mostrar(Idioma.T("Itens recuperados.", "Items recovered."));
            }, "Principal"), Pecas.Botao(Idioma.T("Marcar todos", "Select all"), () => { foreach (CheckBox x in c.Keys) x.IsChecked = true; })));
        }
    }

    // ==================================================================== Peças do PC
    public sealed class PaginaHardware : Pagina {
        public PaginaHardware() : base(Idioma.T("Peças do PC", "PC parts"), null) { }
        protected override void Atualizar() { }

        protected override async void Montar()
        {
            try
            {
                ProgressBar espera = new ProgressBar { IsIndeterminate = true }; Por(espera); List<GrupoDePecas> l = await Task.Run(() => PecasDoPc.Ler()); Corpo.Children.Remove(espera);
                string texto = string.Join("\r\n", l.Select(g => g.Nome + "\r\n" + string.Join("\r\n", g.Pecas.Select(p => "  " + string.Join(" | ", new[] { p.Nome }.Concat(p.Detalhes))))));
                Por(Pecas.Fila(Pecas.Botao(Idioma.T("Copiar tudo", "Copy all"), () => { Clipboard.SetText(texto); Avisos.Mostrar(Idioma.T("Copiado.", "Copied.")); }), Pecas.Botao(Idioma.T("Salvar em arquivo", "Save to file"), () => { SaveFileDialog d = new SaveFileDialog { Filter = "TXT|*.txt", FileName = "pecas-do-pc.txt" }; if (d.ShowDialog() == true) File.WriteAllText(d.FileName, texto); })), new Border { Height = 10 });
                foreach (GrupoDePecas g in l)
                {
                    StackPanel s = Pecas.Pilha();
                    foreach (Peca x in g.Pecas) { string nome = x.Nome; Button b = Pecas.SoIcone("\uE721", Idioma.T("Pesquisar no Google", "Search Google"), () => Sistema.Abrir("https://www.google.com/search?q=" + Uri.EscapeDataString(nome))); System.Windows.Automation.AutomationProperties.SetName(b, b.ToolTip + ": " + nome); s.Children.Add(Pecas.Linha(nome, string.Join("\n", x.Detalhes), b, s.Children.Count == 0)); }
                    Por(Pecas.Secao(g.Nome, Pecas.Cartao(s, new Thickness(20, 4, 20, 4))));
                }
            }
            catch (Exception ex) { Pecas.Erro(ex); }
        }
    }

    // ==================================================================== Menu do botão direito
    public sealed class PaginaIntegracao : Pagina {
        public PaginaIntegracao() : base(Idioma.T("Menu do botão direito", "Right-click menu"), Idioma.T("Coloque atalhos onde você já clica. Cada chave cria ou tira um item.", "Put shortcuts where you already click. Each switch adds or removes an item.")) { }
        protected override void Atualizar() { }
        protected override void Montar() { Por(new Abas().Com(Idioma.T("Menus prontos", "Ready menus"), Prontos).Com(Idioma.T("Meus atalhos", "My shortcuts"), Itens).Com(Idioma.T("Comandos do Win+R", "Win+R commands"), Comandos).Com("PATH", Caminhos)); }

        static UIElement Prontos()
        {
            StackPanel m = Pecas.Pilha(); foreach (MenuPronto x in Menus.Prontos) { MenuPronto p = x; m.Children.Add(Pecas.LinhaChave(p.Nome, p.Sobre, () => p.Ligado, p.Ligar, p.Desligar, null, null, m.Children.Count == 0, new[] { "menu " + p.Pt, p.En + " menu" })); }
            return Pecas.Pilha(
                Pecas.Texto(Idioma.T("No Windows 11, estes itens ficam em \"Mostrar mais opções\". Para ver direto, ligue o menu clássico em Ajustes, Windows 11.", "In Windows 11, these items are under \"Show more options\". To see them directly, turn on the classic menu in Settings, Windows 11."), "Texto", new Thickness(0, 0, 0, 16)),
                Pecas.Secao(Idioma.T("Na área de trabalho", "On the desktop"), Pecas.Cartao(m, new Thickness(20, 4, 20, 4))),
                Pecas.Secao(Idioma.T("Em arquivos e pastas", "On files and folders"), Pecas.Cartao(Pecas.Pilha(
                    Pecas.LinhaChave(Idioma.T("Assumir propriedade", "Take ownership"), Idioma.T("Libera arquivos que o Windows não deixa alterar. Não use em pastas do próprio Windows.", "Unlocks files Windows will not let you change. Do not use it on Windows' own folders."), () => Menus.DonoLigado, () => Menus.Dono(true), () => Menus.Dono(false), null, null, true),
                    Pecas.LinhaChave(Idioma.T("Abrir o Prompt aqui", "Open Command Prompt here"), Idioma.T("Abre o Prompt de Comando já na pasta clicada.", "Opens Command Prompt in the clicked folder."), () => Menus.PromptLigado, () => Menus.Prompt(true), () => Menus.Prompt(false))), new Thickness(20, 4, 20, 4))));
        }

        static UIElement Itens()
        {
            ListBox l = new ListBox { Height = 180 }; Action ver = () => l.ItemsSource = Menus.MeusItens; ver();
            ComboBox tipo = Pecas.Lista(Idioma.T("Tipo", "Type"), new[] { Idioma.T("Programa", "Program"), Idioma.T("Pasta", "Folder"), Idioma.T("Site", "Website"), Idioma.T("Arquivo", "File"), Idioma.T("Comando", "Command") }, 0, 180), pos = Pecas.Lista(Idioma.T("Posição", "Position"), new[] { Idioma.T("No topo", "Top"), Idioma.T("No meio", "Middle"), Idioma.T("No fim", "Bottom") }, 1, 180);
            TextBox nome = Pecas.Campo(Idioma.T("Nome que aparece no menu", "Name shown in the menu"), 280), alvo = Pecas.Campo(Idioma.T("O que abrir: programa, pasta, site ou comando", "What to open: program, folder, website or command"), 400); CheckBox shift = Pecas.Caixa(Idioma.T("Mostrar só com Shift apertado", "Show only while holding Shift"));
            Button procurar = Pecas.Botao(Idioma.T("Procurar", "Browse"), () =>
            {
                if (tipo.SelectedIndex == 1) { using (Forms.FolderBrowserDialog d = new Forms.FolderBrowserDialog()) if (d.ShowDialog() == Forms.DialogResult.OK) alvo.Text = d.SelectedPath; }
                else { OpenFileDialog d = new OpenFileDialog { Filter = tipo.SelectedIndex == 0 ? "EXE|*.exe" : "*.*|*.*" }; if (d.ShowDialog() == true) alvo.Text = d.FileName; }
            });
            tipo.SelectionChanged += (s, e) => procurar.Visibility = tipo.SelectedIndex == 2 || tipo.SelectedIndex == 4 ? Visibility.Collapsed : Visibility.Visible;
            Button ok = Pecas.Botao(Idioma.T("Criar atalho", "Create shortcut"), () =>
            {
                string n = nome.Text.Trim(), a = alvo.Text.Trim(); if (n.Length == 0 || a.Length == 0 || n.IndexOf('\\') >= 0) { Avisos.Mostrar(Idioma.T("Preencha o nome, sem barras, e o que abrir.", "Fill in the name, without slashes, and what to open."), true); return; }
                Menus.Salvar(n, (TipoDeItem)tipo.SelectedIndex, a, new[] { "Top", "", "Bottom" }[pos.SelectedIndex], shift.IsChecked == true); nome.Text = alvo.Text = ""; ver(); Avisos.Mostrar(Idioma.T("Atalho criado no menu da área de trabalho.", "Shortcut added to the desktop menu."));
            }, "Principal");
            return Pecas.Pilha(Pecas.Secao(Idioma.T("Novo atalho", "New shortcut"), Pecas.Cartao(Pecas.Pilha(Pecas.Fila(tipo, pos), Pecas.Fila(nome), Pecas.Fila(alvo, procurar), shift, new Border { Height = 8 }, ok))),
                Pecas.Secao(Idioma.T("Atalhos criados", "Created shortcuts"), l, new Border { Height = 12 }, Pecas.Botao(Idioma.T("Tirar selecionado", "Remove selected"), () => { string n = l.SelectedItem as string; if (n != null) { Menus.Excluir(n); ver(); } })));
        }

        static UIElement Comandos()
        {
            ListBox l = new ListBox { Height = 220 }; Action ver = () => l.ItemsSource = ComandosDoExecutar.Lista.Select(x => x.Key + "   →   " + x.Value).ToList(); ver(); TextBox palavra = Pecas.Campo(Idioma.T("Palavra, como nota", "Keyword, such as note"), 200), prog = Pecas.Campo(Idioma.T("Programa que ela abre", "Program it opens"), 380);
            return Pecas.Pilha(Pecas.Secao(Idioma.T("Novo comando", "New command"), Pecas.Cartao(Pecas.Pilha(Pecas.Texto(Idioma.T("Aperte Win+R e digite a palavra para abrir o programa.", "Press Win+R and type the keyword to open the program."), "Fraco", new Thickness(0, 0, 0, 12)), Pecas.Fila(palavra, prog, Pecas.Botao(Idioma.T("Procurar", "Browse"), () => { OpenFileDialog d = new OpenFileDialog { Filter = "EXE|*.exe" }; if (d.ShowDialog() == true) prog.Text = d.FileName; })),
                Pecas.Botao(Idioma.T("Criar comando", "Create command"), () =>
                {
                    string p = palavra.Text.Trim(), f = prog.Text.Trim().Trim('"'); if (!Regex.IsMatch(p, @"^[\w\-]+$") || !File.Exists(f)) { Avisos.Mostrar(Idioma.T("Use uma palavra sem espaços e escolha um programa que exista.", "Use a keyword with no spaces and pick an existing program."), true); return; }
                    if (ComandosDoExecutar.DeOutro(p)) { Avisos.Mostrar(Idioma.T("Essa palavra já abre outro programa. Escolha outra.", "That keyword already opens another program. Pick another."), true); return; }
                    ComandosDoExecutar.Criar(p, f); palavra.Text = prog.Text = ""; ver(); Avisos.Mostrar(Idioma.T("Comando criado.", "Command created."));
                }, "Principal")))),
                Pecas.Secao(Idioma.T("Comandos criados", "Created commands"), l, new Border { Height = 12 }, Pecas.Botao(Idioma.T("Tirar selecionado", "Remove selected"), () => { string x = l.SelectedItem as string; if (x != null) { ComandosDoExecutar.Excluir(Regex.Split(x, @"\s+→")[0]); ver(); } })));
        }

        static UIElement Caminhos()
        {
            ListBox l = new ListBox { Height = 300 }; Action ver = () => l.ItemsSource = CaminhoDoSistema.Pastas; ver(); TextBox t = Pecas.Campo(Idioma.T("Nova pasta", "New folder"), 420);
            return Pecas.Pilha(Pecas.Texto(Idioma.T("Para programadores: pastas em que o Windows procura programas digitados no terminal.", "For developers: folders where Windows looks for programs typed in the terminal."), "Texto", new Thickness(0, 0, 0, 14)), l, new Border { Height = 12 }, Pecas.Fila(t, Pecas.Botao(Idioma.T("Adicionar", "Add"), () =>
            {
                string p = t.Text.Trim().Trim('"').TrimEnd('\\'); if (p.IndexOf(';') >= 0 || !Directory.Exists(Environment.ExpandEnvironmentVariables(p))) { Avisos.Mostrar(Idioma.T("Essa pasta não existe.", "That folder does not exist."), true); return; }
                List<string> v = CaminhoDoSistema.Pastas; if (!v.Contains(p, StringComparer.OrdinalIgnoreCase)) { v.Add(p); CaminhoDoSistema.Pastas = v; } t.Text = ""; ver(); Avisos.Mostrar(Idioma.T("PATH atualizado. Abra o terminal de novo para valer.", "PATH updated. Reopen the terminal for it to take effect."));
            }, "Principal"), Pecas.Botao(Idioma.T("Tirar selecionada", "Remove selected"), () =>
            {
                string p = l.SelectedItem as string; if (p == null || !Pecas.Perguntar(Idioma.T("Tirar do PATH?", "Remove from PATH?"), p, Idioma.T("Tirar", "Remove"))) return;
                List<string> v = CaminhoDoSistema.Pastas; v.Remove(p); CaminhoDoSistema.Pastas = v; ver();
            })));
        }
    }
}
