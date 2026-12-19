// Altitude Optimizer. Internet: servidor DNS, teste da conexão e conserto da rede.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Altitude {
    public sealed class PaginaRede : Pagina {
        Abas _abas;
        public PaginaRede() : base("Internet", null) { }
        protected override void Atualizar() { }
        protected override void Montar() { _abas = new Abas().Com("DNS", TelaDns).Com(Idioma.T("Testar a conexão", "Test the connection"), Teste).Com(Idioma.T("Consertar", "Repair"), Consertar); Por(_abas); }
        public override void IrPara(string aba) { int i = Array.IndexOf(new[] { "dns", "teste", "consertar" }, aba); if (i >= 0) _abas.Abrir(i); }

        // ==================================================================== DNS

        UIElement TelaDns()
        {
            List<NetworkInterface> placas = Dns.Placas(); string escolhido = Dns.Atual(), usando = escolhido; Dictionary<string, TextBlock> ms = new Dictionary<string, TextBlock>(); Dictionary<string, RadioButton> op = new Dictionary<string, RadioButton>(); Button ok = null;
            TextBox v4a = Pecas.Campo(Idioma.T("IPv4 principal, como 1.1.1.1", "Primary IPv4, such as 1.1.1.1"), 230), v4b = Pecas.Campo(Idioma.T("IPv4 reserva", "Backup IPv4"), 230), v6a = Pecas.Campo(Idioma.T("IPv6 principal (opcional)", "Primary IPv6 (optional)"), 230), v6b = Pecas.Campo(Idioma.T("IPv6 reserva (opcional)", "Backup IPv6 (optional)"), 230);
            StackPanel custom = Pecas.Pilha(Pecas.Fila(v4a, v4b), Pecas.Fila(v6a, v6b)); custom.Visibility = Visibility.Collapsed; custom.Margin = new Thickness(16, 6, 0, 8); StackPanel l = Pecas.Pilha();
            Action<string, string, string> nova = (id, nome, sobre) =>
            {
                TextBlock t = Pecas.Texto(id == usando ? Idioma.T("Em uso", "In use") : "", "Fraco"); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(16, 0, 0, 0); ms[id] = t; DockPanel d = new DockPanel(); DockPanel.SetDock(t, Dock.Right); d.Children.Add(t); d.Children.Add(Pecas.Pilha(Pecas.Texto(nome), Pecas.Texto(sobre, "Fraco", new Thickness(0, 2, 0, 0))));
                RadioButton r = new RadioButton { Style = (Style)FindResource("Escolha"), Content = d, GroupName = "dns", IsChecked = id == escolhido }; System.Windows.Automation.AutomationProperties.SetName(r, nome); r.Checked += (s, e) => { escolhido = id; if (ok != null) ok.IsEnabled = id != usando || id == "outro"; bool c = id == "outro"; if (c != (custom.Visibility == Visibility.Visible)) Animar.Abrir(custom, c); }; op[id] = r; l.Children.Add(r);
            };
            nova("auto", Idioma.T("Automático", "Automatic"), Idioma.T("O servidor do seu provedor de internet. É o padrão.", "Your internet provider's server. This is the default."));
            foreach (ServidorDns s in Dns.Servidores) nova(s.Id, s.Nome, s.Sobre);
            nova("outro", Idioma.T("Outro servidor", "Other server"), Idioma.T("Digite o endereço que você quer usar.", "Type the address you want to use.")); l.Children.Add(custom);

            Action<string> marcar = id => { string velho = usando; usando = id; foreach (KeyValuePair<string, TextBlock> x in ms) { x.Value.Text = x.Key == id ? Idioma.T("Em uso", "In use") : ""; x.Value.Foreground = Pecas.Cor("CinzaMedio"); } };
            Button rapido = Pecas.BotaoIcone("\uE945", Idioma.T("Achar o mais rápido", "Find the fastest"), async () =>
            {
                string melhor = null; int menor = int.MaxValue;
                foreach (ServidorDns s in Dns.Servidores)
                {
                    ms[s.Id].Text = Idioma.T("Medindo…", "Measuring…"); int? t = await Task.Run(() => Dns.Medir(s.V4[0])); ms[s.Id].Text = t == null ? Idioma.T("Não respondeu", "No reply") : t + " ms"; ms[s.Id].Foreground = Pecas.Cor("CinzaMedio");
                    // AdGuard, OpenDNS e CleanBrowsing mudam o que abre na internet: só valem se a pessoa quiser isso.
                    if (t != null && t < menor && (s.Id == "cloudflare" || s.Id == "google" || s.Id == "quad9")) { menor = t.Value; melhor = s.Id; }
                }
                if (melhor == null) { Avisos.Mostrar(Idioma.T("Nenhum servidor respondeu. Sua rede pode estar bloqueando outros DNS.", "No server replied. Your network may be blocking other DNS servers."), true); return; }
                ms[melhor].Text = menor + " ms  ·  " + Idioma.T("indicado", "suggested"); ms[melhor].Foreground = Pecas.Cor("Verde"); op[melhor].IsChecked = true; Avisos.Mostrar(Dns.Servidores.First(s => s.Id == melhor).Nome + Idioma.T(" respondeu mais rápido que os outros de uso geral. Clique em Usar este para aplicar.", " replied faster than the other general servers. Click Use this one to apply."));
            });
            ComboBox placa = Pecas.Lista(Idioma.T("Placa de rede", "Network adapter"), new[] { Idioma.T("Em todas as placas de rede", "On all network adapters") }.Concat(placas.Select(n => n.Name)), 0, 250);
            ok = Pecas.BotaoTarefa(Idioma.T("Usar este", "Use this one"), async () =>
            {
                string id = escolhido; string[] q4 = null, q6 = null; IPAddress ip; ServidorDns s = Dns.Servidores.FirstOrDefault(x => x.Id == id);
                if (id == "outro") { q4 = new[] { v4a.Text.Trim(), v4b.Text.Trim() }; q6 = new[] { v6a.Text.Trim(), v6b.Text.Trim() }; if (q4[0].Length == 0 || q4.Concat(q6).Any(x => x.Length > 0 && !IPAddress.TryParse(x, out ip))) { Avisos.Mostrar(Idioma.T("Preencha o IPv4 principal com um endereço válido, como 1.1.1.1.", "Enter a valid primary IPv4 address, such as 1.1.1.1."), true); return; } }
                else if (s != null) { q4 = s.V4; q6 = s.V6; }
                List<NetworkInterface> p = placa.SelectedIndex <= 0 ? Dns.Placas() : placas.Where(n => n.Name == (string)placa.SelectedItem).ToList(); if (p.Count == 0) { Avisos.Mostrar(Idioma.T("Nenhuma placa de rede conectada.", "No connected network adapter."), true); return; }
                await Task.Run(() => Dns.Aplicar(p, q4, q6)); marcar(id); ok.IsEnabled = id == "outro"; string nome = id == "auto" ? "automático" : id == "outro" ? q4[0] : s.Nome; Historico.Acao("DNS: " + nome, "DNS: " + (id == "auto" ? "automatic" : nome)); Avisos.Mostrar(Idioma.T("DNS trocado. Já está valendo.", "DNS changed. It is already in effect."));
            }, "Principal"); ok.IsEnabled = escolhido == "outro"; if (escolhido == "outro") custom.Visibility = Visibility.Visible;

            return Pecas.Pilha(
                Pecas.Texto(Idioma.T("O DNS traduz o nome do site para o endereço dele. Um servidor mais rápido abre páginas antes, mas não aumenta a velocidade de download nem diminui o ping dos jogos.", "DNS turns a site's name into its address. A faster server opens pages sooner, but does not raise download speed or lower game ping."), "Texto", new Thickness(0, 0, 0, 16)),
                Pecas.Fila(rapido, Pecas.Botao(Idioma.T("Limpar cache de DNS", "Flush DNS cache"), () => { Sistema.Rodar("ipconfig.exe", "/flushdns"); Avisos.Mostrar(Idioma.T("Cache de DNS limpo.", "DNS cache flushed.")); })), new Border { Height = 6 }, l, new Border { Height = 10 }, Pecas.Fila(ok, placa));
        }

        // ==================================================================== Teste

        UIElement Teste()
        {
            TextBox t = Pecas.Campo(Idioma.T("Site ou IP", "Site or IP"), 300, "google.com"); ListBox l = new ListBox { Height = 250, Visibility = Visibility.Collapsed }; TextBlock r = Pecas.Texto("", "Secao"), o = Pecas.Texto("", "Fraco", new Thickness(0, 4, 0, 14)); string ip = null; WrapPanel extra = null;
            Button b = Pecas.BotaoIcone("\uE768", Idioma.T("Testar", "Test"), async () =>
            {
                string h = t.Text.Trim(); if (h.Length == 0) { Avisos.Mostrar(Idioma.T("Digite um site ou IP.", "Enter a site or IP."), true); return; }
                l.Items.Clear(); l.Visibility = Visibility.Visible; r.Text = Idioma.T("Testando…", "Testing…"); o.Text = ""; List<long> ms = new List<long>(); ip = null;
                for (int i = 0; i < 10; i++)
                {
                    PingReply x = await Task.Run(() => { try { using (Ping p = new Ping()) return p.Send(h, 2000); } catch (PingException) { return null; } }); if (x != null && x.Status == IPStatus.Success) { ms.Add(x.RoundtripTime); ip = x.Address.ToString(); l.Items.Add(ip + "   " + x.RoundtripTime + " ms"); } else l.Items.Add(Idioma.T("Sem resposta", "No reply")); await Task.Delay(300);
                }
                extra.Visibility = Visibility.Visible; if (ms.Count == 0) { r.Text = Idioma.T("O endereço não respondeu", "The address did not reply"); o.Text = Idioma.T("Pode ser a sua internet ou o site, que às vezes recusa este teste. Tente com google.com.", "It can be your internet or the site, which sometimes refuses this test. Try google.com."); return; }
                double media = ms.Average(); long varia = ms.Max() - ms.Min(); int perda = (10 - ms.Count) * 10;
                r.Text = perda > 0 ? Idioma.T("Sua conexão está perdendo dados", "Your connection is losing data") : media < 40 && varia < 20 ? Idioma.T("Ótima para jogos e chamadas", "Great for games and calls") : media < 90 ? Idioma.T("Boa para o dia a dia", "Good for everyday use") : Idioma.T("Resposta lenta", "Slow response");
                o.Text = Idioma.T("Ping médio ", "Average ping ") + media.ToString("0", Idioma.Cultura) + " ms, " + Idioma.T("variação ", "jitter ") + varia + " ms, " + Idioma.T("perda ", "loss ") + perda + "%" + (perda > 0 || varia > 40 ? Idioma.T(". Se você usa Wi-Fi, teste com o cabo.", ". If you are on Wi-Fi, test with a cable.") : ".");
            }, "Principal");
            extra = Pecas.Fila(Pecas.Botao(Idioma.T("Copiar IP", "Copy IP"), () => { if (ip != null) Clipboard.SetText(ip); }),
                Pecas.Botao(Idioma.T("Salvar resultado", "Save result"), () => { SaveFileDialog d = new SaveFileDialog { Filter = "TXT|*.txt", FileName = "ping.txt" }; if (d.ShowDialog() == true) File.WriteAllText(d.FileName, string.Join("\r\n", l.Items.Cast<string>()) + "\r\n" + r.Text + "\r\n" + o.Text); }),
                Pecas.Botao(Idioma.T("Consultar no Shodan", "Look up on Shodan"), () => { if (ip != null) Sistema.Abrir("https://www.shodan.io/host/" + ip); })); extra.Visibility = Visibility.Collapsed; extra.Margin = new Thickness(0, 12, 0, 0);
            return Pecas.Pilha(Pecas.Texto(Idioma.T("Mede quanto tempo um site leva para responder. Quanto menor o número, melhor.", "Measures how long a site takes to reply. Lower is better."), "Texto", new Thickness(0, 0, 0, 16)), Pecas.Fila(t, b), new Border { Height = 8 }, r, o, l, extra);
        }

        // ==================================================================== Conserto

        UIElement Consertar()
        {
            return Pecas.Cartao(Pecas.Pilha(
                Pecas.Linha(Idioma.T("Refazer as configurações de rede", "Rebuild the network settings"), Idioma.T("Para internet que cai, sites que não abrem ou \"sem internet\" com o Wi-Fi ligado. Precisa reiniciar o PC.", "For a connection that drops, sites that will not open or \"no internet\" with Wi-Fi on. Needs a restart."), Pecas.BotaoIcone("\uE90F", Idioma.T("Consertar", "Repair"), async () =>
                {
                    if (!Pecas.Perguntar(Idioma.T("Refazer a rede?", "Rebuild the network?"), Idioma.T("IPs fixos e proxies configurados à mão são apagados. Suas senhas de Wi-Fi continuam.", "Manually set IPs and proxies are erased. Your Wi-Fi passwords stay."), Idioma.T("Consertar", "Repair"))) return;
                    await Task.Run(() => Manutencao.RepararInternet()); Avisos.Mostrar(Idioma.T("Rede refeita.", "Network rebuilt.")); Avisos.Reinicio();
                }, "Principal"), true),
                Pecas.Linha(Idioma.T("Solução de problemas do Windows", "Windows troubleshooter"), Idioma.T("O Windows procura a causa e sugere o que fazer.", "Windows looks for the cause and suggests what to do."), Pecas.Botao(Idioma.T("Abrir", "Open"), () => Sistema.Abrir("ms-settings:network-status"))),
                Pecas.Linha(Idioma.T("Placas de rede", "Network adapters"), Idioma.T("Ligar, desligar ou configurar uma placa à mão.", "Turn an adapter on or off, or set it up by hand."), Pecas.Botao(Idioma.T("Abrir", "Open"), () => Sistema.Abrir("ncpa.cpl")))), new Thickness(20, 4, 20, 4));
        }
    }
}
