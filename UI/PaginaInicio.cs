// Altitude Optimizer. Tela inicial: verifica o PC, diz o que fazer e mostra o uso agora.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Altitude {
    public sealed class PaginaInicio : Pagina {
        TextBlock _titulo, _sobre, _icone, _memoria, _memoriaSobre, _cpu, _disco, _discoSobre; Button _resolver, _verificar, _limpar; ProgressBar _bMemoria, _bCpu, _bDisco;
        readonly StackPanel _achados = Pecas.Pilha(), _pesados = Pecas.Pilha(); Border _cartaoAchados, _faixa; List<Achado> _lista = new List<Achado>(); DateTime _ultima; bool _verificando, _tudo1; double _memoriaAntes;
        readonly DispatcherTimer _t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; int _voltas;

        public PaginaInicio() : base(Idioma.T("Início", "Home"), Sistema.VersaoWindows) { IsVisibleChanged += (s, e) => { if (IsVisible) _t.Start(); else _t.Stop(); }; _t.Tick += (s, e) => Numeros(); }

        protected override void Montar()
        {
            // Verificação do PC
            _icone = Pecas.Icone("\uE721", 26, "Branco"); _icone.Margin = new Thickness(0, 0, 18, 0);
            _titulo = Pecas.Texto("", "Secao"); _titulo.FontSize = 21; _titulo.Foreground = Pecas.Cor("Branco"); _sobre = Pecas.Texto("", "Texto", new Thickness(0, 4, 0, 0)); _sobre.Foreground = Pecas.Cor("Branco");
            _resolver = Pecas.BotaoTarefa("", ResolverTudo, "SobreVermelho"); _resolver.Visibility = Visibility.Collapsed;
            _verificar = Pecas.BotaoTarefa(Idioma.T("Verificar de novo", "Check again"), Verificar, "Discreto"); _verificar.Foreground = Pecas.Cor("Branco"); _verificar.Margin = new Thickness(0, 0, 8, 0);
            StackPanel botoes = Pecas.Lado(_verificar, _resolver); botoes.VerticalAlignment = VerticalAlignment.Center; botoes.Margin = new Thickness(20, 0, 0, 0);
            DockPanel d = new DockPanel(); DockPanel.SetDock(botoes, Dock.Right); d.Children.Add(botoes); d.Children.Add(_icone); d.Children.Add(Pecas.Pilha(_titulo, _sobre));
            Por(_faixa = new Border { Background = Pecas.Cor("Vermelho"), CornerRadius = new CornerRadius(12), Padding = new Thickness(24, 20, 20, 20), Child = d, Margin = new Thickness(0, 0, 0, 16) });
            _cartaoAchados = Pecas.Cartao(_achados, new Thickness(20, 4, 12, 4)); _cartaoAchados.Margin = new Thickness(0, 0, 0, 24); _cartaoAchados.Visibility = Visibility.Collapsed; Por(_cartaoAchados);

            // Uso agora
            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 24) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.55, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition());
            _memoria = Numero(); _memoriaSobre = Pecas.Texto("", "Fraco"); _bMemoria = new ProgressBar { Maximum = 100, Height = 10, Margin = new Thickness(0, 14, 0, 16) };
            Button limpar = _limpar = Pecas.BotaoIcone("\uE945", Idioma.T("Limpar memória", "Clear memory"), LimparMemoria, "Principal"); limpar.VerticalAlignment = VerticalAlignment.Center; limpar.ToolTip = Idioma.T("Recupera o que os programas reservaram e não estão usando. Nada é fechado: cada um pega de novo o que precisar.", "Recovers what programs reserved and are not using. Nothing is closed: each one takes back what it needs.");
            DockPanel topo = new DockPanel(); DockPanel.SetDock(limpar, Dock.Right); topo.Children.Add(limpar); topo.Children.Add(Pecas.Pilha(Pecas.Texto(Idioma.T("Memória", "Memory"), "Fraco"), _memoria, _memoriaSobre));
            Border m = Pecas.Cartao(Pecas.Pilha(topo, _bMemoria, Pecas.Texto(Idioma.T("Quem mais usa", "Top programs"), "Fraco", new Thickness(0, 0, 0, 2)), _pesados), new Thickness(20, 16, 20, 12)); g.Children.Add(m);

            _cpu = Numero(); _bCpu = new ProgressBar { Maximum = 100, Margin = new Thickness(0, 12, 0, 0) }; _disco = Numero(); _bDisco = new ProgressBar { Maximum = 100, Margin = new Thickness(0, 12, 0, 14) }; _discoSobre = Pecas.Texto("", "Fraco");
            Border c = Pecas.Cartao(Pecas.Pilha(Pecas.Texto(Idioma.T("Processador", "Processor"), "Fraco"), _cpu, _bCpu)); c.Margin = new Thickness(0, 0, 0, 16);
            Border h = Pecas.Cartao(Pecas.Pilha(Pecas.Texto(Idioma.T("Espaço livre no disco do Windows", "Free space on the Windows drive"), "Fraco"), _disco, _discoSobre, _bDisco, Pecas.Botao(Idioma.T("Liberar espaço", "Free up space"), () => Janela.Ir("limpeza"))));
            DockPanel lado = new DockPanel { Margin = new Thickness(16, 0, 0, 0) }; DockPanel.SetDock(c, Dock.Top); lado.Children.Add(c); lado.Children.Add(h); Grid.SetColumn(lado, 1); g.Children.Add(lado);
            Por(Pecas.Secao(Idioma.T("Seu PC agora", "Your PC now"), g));
            ((FrameworkElement)Corpo.Children[Corpo.Children.Count - 1]).Margin = new Thickness(0);

            // Dia a dia
            Por(Pecas.Secao(Idioma.T("Dia a dia", "Everyday"), Pecas.Cartao(Pecas.Pilha(
                Pecas.LinhaChave(Idioma.T("Modo jogo automático", "Automatic game mode"), Idioma.T("Dá prioridade ao jogo quando ele abre e desfaz tudo quando fecha.", "Gives priority to a game when it opens and undoes it all when it closes."), () => Preferencias.Atual.modoJogoAuto, () => PaginaJogo.Automatico(true), () => PaginaJogo.Automatico(false), null, null, true, new[] { "modo jogo automático", "automatic game mode" }),
                Pecas.LinhaChave(Idioma.T("Atualizações automáticas do Windows", "Automatic Windows updates"), Idioma.T("Desligadas, o Windows não recebe correções de segurança. A Store continua funcionando.", "When off, Windows gets no security fixes. The Store keeps working."), () => Atualizacoes.Ligadas, Atualizacoes.Ligar, Atualizacoes.Desligar, null, null, false, new[] { "atualizações automáticas do Windows", "automatic Windows updates" }),
                Pecas.Linha(Idioma.T("Ponto de restauração", "Restore point"), Idioma.T("Guarda o estado do Windows para você voltar se algo der errado.", "Saves the state of Windows so you can go back if something goes wrong."), Pecas.BotaoTarefa(Idioma.T("Criar agora", "Create now"), CriarPonto))), new Thickness(20, 4, 20, 4))));
            Numeros(); Seguro(Verificar);
        }

        static TextBlock Numero() { TextBlock t = Pecas.Texto("…", "Titulo"); t.FontSize = 25; return t; }
        static async void Seguro(Func<Task> f) { try { await f(); } catch (Exception ex) { Pecas.Erro(ex); } }

        protected override void Atualizar()
        {
            base.Atualizar(); Numeros();
            if ((DateTime.Now - _ultima).TotalSeconds > 20) Seguro(Verificar);
        }

        // ---------------------------------------------------------------- Verificação

        async Task Verificar()
        {
            if (_verificando) return; _verificando = true;
            _titulo.Text = Idioma.T("Verificando seu PC…", "Checking your PC…"); _sobre.Text = Idioma.T("Discos, memória, tela, inicialização e ajustes.", "Drives, memory, display, startup and settings.");
            _icone.Text = "\uE895"; Animar.Girar(_icone, Animar.Ligadas); _resolver.Visibility = Visibility.Collapsed; _verificar.Visibility = Visibility.Collapsed;
            try { _lista = await Task.Run(() => Diagnostico.Examinar()); }
            finally { _verificando = false; _ultima = DateTime.Now; Animar.Girar(_icone, false); }
            Mostrar();
        }

        void Mostrar()
        {
            int n = _lista.Count, f = _lista.Count(a => a.Resolver != null); _achados.Children.Clear(); _verificar.Visibility = Visibility.Visible;
            _titulo.Text = n == 0 ? Idioma.T("Tudo certo com o seu PC", "Your PC is in good shape") : n == 1 ? Idioma.T("1 ponto para melhorar", "1 thing to improve") : n + Idioma.T(" pontos para melhorar", " things to improve");
            _sobre.Text = n == 0 ? Idioma.T("Não encontrei nada que precise da sua atenção.", "Nothing needs your attention.") : f > 1 ? Idioma.T("Posso resolver ", "I can fix ") + f + Idioma.T(" agora, sem risco. O resto é você quem decide.", " now, with no risk. The rest is up to you.") : Idioma.T("Veja abaixo o que encontrei e o que fazer.", "See below what I found and what to do.");
            _icone.Text = n == 0 ? "\uE73E" : "\uE9D9"; Animar.Confirmar(_icone);
            _resolver.Content = Idioma.T("Resolver os ", "Fix those ") + f; _resolver.Visibility = f > 1 ? Visibility.Visible : Visibility.Collapsed;
            foreach (Achado x in _tudo1 ? _lista : _lista.Take(3))
            {
                Achado a = x; Button b = Pecas.BotaoTarefa(a.Botao, () => Resolver(a)); Button nao = Pecas.SoIcone("\uE711", Idioma.T("Não avisar mais sobre isto", "Stop telling me about this"), () => { Preferencias.Atual.ignorados.Add(a.Id); Preferencias.Salvar(); _lista.Remove(a); Mostrar(); }); nao.FontSize = 11;
                Border l = Pecas.Linha(a.Titulo, a.Texto, Pecas.Lado(b, nao), _achados.Children.Count == 0);
                if (a.Grave) { TextBlock i = Pecas.Icone("\uE7BA", 20, "Ambar"); i.Margin = new Thickness(0, 0, 14, 0); ((DockPanel)l.Child).Children.Insert(1, i); }
                _achados.Children.Add(l);
            }
            if (!_tudo1 && n > 3) { Button ver = Pecas.Botao(Idioma.T("Ver mais ", "Show ") + (n - 3) + Idioma.T("", " more"), () => { _tudo1 = true; Mostrar(); }, "Discreto"); ver.Margin = new Thickness(-10, 4, 0, 8); _achados.Children.Add(ver); }
            _faixa.Margin = new Thickness(0, 0, 0, n == 0 ? 28 : 16); _cartaoAchados.Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible; Animar.Lista(_achados);
        }

        async Task Resolver(Achado a)
        {
            if (a.Pagina != null) { Janela.Ir(a.Pagina); return; }
            if (a.Abrir == "reiniciar") { Janela.Reiniciar(); return; }
            if (a.Abrir != null) { Sistema.Abrir(a.Abrir); return; }
            string r = await Task.Run(a.Resolver); Avisos.Mostrar(r); _lista.Remove(a); Mostrar(); Numeros();
        }

        async Task ResolverTudo()
        {
            foreach (Achado a in _lista.Where(x => x.Resolver != null).ToList())
            {
                _titulo.Text = a.Titulo + "…";
                try { string r = await Task.Run(a.Resolver); Avisos.Mostrar(r); _lista.Remove(a); } catch (Exception ex) { Pecas.Erro(ex); }
            }
            Mostrar(); Numeros();
        }

        // ---------------------------------------------------------------- Uso agora

        async void Numeros()
        {
            if (_memoria == null) return;
            try
            {
                double uso = ModoJogo.MemoriaEmUsoGB, total = ModoJogo.MemoriaTotalGB, p = uso / total * 100; if (_memoriaAntes == 0) _memoriaAntes = uso;
                Animar.Numero(_memoria, _memoriaAntes, uso, v => v.ToString("0.0", Idioma.Cultura) + " GB"); _memoriaAntes = uso; _memoriaSobre.Text = Idioma.T("de ", "of ") + Math.Round(total) + Idioma.T(" GB, ", " GB, ") + Math.Round(p) + Idioma.T("% em uso", "% in use"); Animar.Barra(_bMemoria, p);
                double c = Processador(); _cpu.Text = Math.Round(c) + "%"; Animar.Barra(_bCpu, c);
                if (_voltas++ % 5 != 0) return;
                DriveInfo d = Diagnostico.DiscoDoWindows; _disco.Text = Limpeza.Tamanho(d.AvailableFreeSpace); _discoSobre.Text = Idioma.T("de ", "of ") + Limpeza.Tamanho(d.TotalSize); Animar.Barra(_bDisco, 100 - d.AvailableFreeSpace * 100.0 / d.TotalSize);
                List<ProgramaAberto> l = await Task.Run(() => Manutencao.Abertos().Take(3).ToList()); _pesados.Children.Clear();
                foreach (ProgramaAberto x in l)
                {
                    ProgramaAberto a = x; DockPanel q = new DockPanel { Margin = new Thickness(0, 2, 0, 2) }; Button f = Pecas.Botao(Idioma.T("Fechar", "Close"), () => Seguro(async () => { if (await PaginaAbertos.Fechar(a)) { _voltas = 0; Numeros(); } }), "Discreto"); System.Windows.Automation.AutomationProperties.SetName(f, Idioma.T("Fechar ", "Close ") + a.Nome);
                    TextBlock b = Pecas.Texto(Limpeza.Tamanho(a.Bytes), "Fraco", new Thickness(12, 0, 6, 0)); b.VerticalAlignment = VerticalAlignment.Center; TextBlock n = Pecas.Texto(a.Nome); n.VerticalAlignment = VerticalAlignment.Center; n.TextWrapping = TextWrapping.NoWrap; n.TextTrimming = TextTrimming.CharacterEllipsis;
                    DockPanel.SetDock(f, Dock.Right); DockPanel.SetDock(b, Dock.Right); q.Children.Add(f); q.Children.Add(b); q.Children.Add(n); _pesados.Children.Add(q);
                }
            }
            catch (Exception ex) { Log.Erro("Inicio.Numeros", ex.Message, ex.StackTrace); }
        }

        async Task LimparMemoria()
        {
            Pecas.Rotular(_limpar, "\uE945", Idioma.T("Limpando…", "Clearing…")); int mb;
            try { mb = await Task.Run(() => Manutencao.LiberarMemoria()); } finally { Pecas.Rotular(_limpar, "\uE945", Idioma.T("Limpar memória", "Clear memory")); }
            Numeros(); Animar.Confirmar(_memoria); Avisos.Mostrar(Manutencao.Frase(mb));
            if (_lista.RemoveAll(a => a.Id == "memoria") > 0) Mostrar();
        }

        long _ocioso, _tudo;
        double Processador()
        {
            long o, k, u; if (!GetSystemTimes(out o, out k, out u)) return 0; long t = k + u; double p = _tudo == 0 || t == _tudo ? 0 : 100 - (o - _ocioso) * 100.0 / (t - _tudo); _ocioso = o; _tudo = t; return Math.Max(0, Math.Min(100, p));
        }
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long ocioso, out long nucleo, out long usuario);

        public static async Task CriarPonto() { await CriarPontoOk(); }

        public static async Task<bool> CriarPontoOk()
        {
            Avisos.Mostrar(Idioma.T("Criando o ponto de restauração. Pode levar um minuto.", "Creating the restore point. This can take a minute."));
            bool ok = await Task.Run(() => PontoRestauracao.Criar("Altitude Optimizer")); if (ok) Historico.Acao("Ponto de restauração criado", "Restore point created");
            Avisos.Mostrar(ok ? Idioma.T("Ponto de restauração criado.", "Restore point created.") : Idioma.T("O Windows não criou o ponto. Veja em Ajustes, Desempenho, se a Restauração do Sistema está desligada.", "Windows did not create the point. Under Settings, Performance, check whether System Restore is off."), !ok); return ok;
        }
    }
}
