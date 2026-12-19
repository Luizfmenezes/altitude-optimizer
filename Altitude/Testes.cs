#if TESTE
// Altitude Optimizer. Testes das funções. Só entram na compilação de teste.
// "leve" não muda o Windows; "tudo" muda e desfaz, então só deve rodar em máquina virtual.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;

namespace Altitude {
    public static class Testes {
        public static int Rodar(bool tudo, Action<string> linha)
        {
            int ruins = 0;
            Action<string, Func<string>> t = (nome, f) => { string r; try { r = f(); } catch (Exception ex) { r = ex.GetType().Name + " " + ex.Message; } if (r != null) ruins++; linha((r == null ? "OK " : "RUIM ") + nome + (r == null ? "" : ": " + r)); };
            Func<bool, string, string> se = (certo, falha) => certo ? null : falha;

            t("todo ajuste tem explicação nos dois idiomas", () => { string f = string.Join(",", Catalogo.Todos.Where(a => { Explicacao e = Ajuda.De(a.Id); return e == null || string.IsNullOrEmpty(e.BomPt) || string.IsNullOrEmpty(e.BomEn) || (e.EvitePt.Length == 0) != (e.EviteEn.Length == 0); }).Select(a => a.Id)); return se(f == "", f); });
            t("toda explicação é de um ajuste que existe", () => { string f = string.Join(",", Ajuda.Ids.Where(i => Catalogo.Um(i) == null && i != "recFax")); return se(f == "", f); });
            t("ids dos perfis existem", () => { string f = string.Join(",", Perfis.Todos.SelectMany(p => p.Quais()).Where(i => Catalogo.Um(i) == null)); return se(f == "", f); });
            t("perfis não levam ajuste com risco", () => { string f = string.Join(",", Perfis.Todos.SelectMany(p => p.Ajustes).Where(a => a.RiscoPt != null).Select(a => a.Id).Distinct()); return se(f == "", f); });
            t("perfil indicado", () => { string m; PerfilDeUso p = Perfis.Indicado(out m); linha("   " + p.Id + ": " + m + " SSD=" + PecasDoPc.WindowsEmSsd); return se(p != null && m.Length > 0, "nulo"); });
            t("ids dos kits existem", () => { string f = string.Join(",", Catalogo2.Kits.SelectMany(k => k.Ids).Where(i => Catalogo2.Um(i) == null)); return se(f == "", f); });
            t("76 programas com ícone e descrição", () => { var a = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceNames(); string f = string.Join(",", Catalogo2.Todos.Where(p => p.Pt.Length == 0 || p.En.Length == 0 || !a.Contains("icone." + p.Id + ".png")).Select(p => p.Id)); return se(f == "" && Catalogo2.Todos.Count == 76, f + " " + Catalogo2.Todos.Count); });

            t("leitura do winget upgrade", () =>
            {
                string s = "\r   - \r   \\ \rNome                      ID              Versão  Disponível\r\n------------------------------------------\r\n7-Zip 26.02 (x64)         7zip.7zip       26.02   26.06\r\nFoo C++ v14 (x64) - 14.5 Microsoft.VCRedist.2015+.x64 < 14.5 14.6\r\nNome cortado              Empresa.Progr…  1.0     2.0\r\n3 atualizações disponíveis.\r\n";
                List<Novidade> l = Winget.Ler(s); return se(l.Count == 2 && l[0].Nome == "7-Zip 26.02 (x64)" && l[0].Id == "7zip.7zip" && l[0].De == "26.02" && l[0].Para == "26.06" && l[1].Id == "Microsoft.VCRedist.2015+.x64", string.Join("|", l.Select(x => x.Nome + ";" + x.Id + ";" + x.De + ";" + x.Para)));
            });
            t("programa reconhecido pelo nome", () => { string[] l = { "Google Chrome", "Git LFS", "VLC media player", "Opera GX Stable 100", "Steam", "Notepad++ (64-bit x64)", "Firefox 140.0" }; return se(Winget.TemPeloNome("Google Chrome", l) && Winget.TemPeloNome("Steam", l) && Winget.TemPeloNome("Notepad++", l) && Winget.TemPeloNome("Firefox", l) && !Winget.TemPeloNome("Git", l) && !Winget.TemPeloNome("Opera", l), "nome"); });
            t("conselho da inicialização", () => se(ConselhoInicio.De("Discord", "\"C:\\x\\Update.exe\" --processStart Discord.exe") == Conselho.PodeDesligar && ConselhoInicio.De("Riot Vanguard", "\"C:\\Program Files\\Riot Vanguard\\vgtray.exe\"") == Conselho.DeixeLigado && ConselhoInicio.De("SecurityHealth", "C:\\Windows\\system32\\SecurityHealthSystray.exe") == Conselho.DeixeLigado && ConselhoInicio.De("Meu Programa", "C:\\a\\b.exe") == Conselho.NaoSei, "conselho"));

            t("limpeza respeita a idade e não segue atalhos", () =>
            {
                string raiz = Path.Combine(Path.GetTempPath(), "altitude-teste-" + Guid.NewGuid().ToString("N")), fora = raiz + "-fora"; Directory.CreateDirectory(Path.Combine(raiz, "velha", "vazia")); Directory.CreateDirectory(fora);
                try
                {
                    string velho = Path.Combine(raiz, "velha", "a.tmp"), novo = Path.Combine(raiz, "b.tmp"), doUsuario = Path.Combine(fora, "foto.jpg"), preso = Path.Combine(raiz, "c.tmp"); foreach (string f in new[] { velho, novo, doUsuario, preso }) File.WriteAllBytes(f, new byte[1000]);
                    DateTime d = DateTime.Now.AddDays(-5); foreach (string f in new[] { velho, doUsuario, preso }) { File.SetCreationTime(f, d); File.SetLastWriteTime(f, d); } File.SetAttributes(velho, FileAttributes.ReadOnly);
                    Sistema.Rodar("cmd.exe", "/c mklink /j \"" + Path.Combine(raiz, "atalho") + "\" \"" + fora + "\""); if (!Directory.Exists(Path.Combine(raiz, "atalho"))) return "a junção não foi criada";
                    Categoria c = new Categoria { Pastas = new[] { raiz, raiz + "-nao-existe" }, Dias = 1 }; long m = c.Medir(), a; using (File.Open(preso, FileMode.Open, FileAccess.Read, FileShare.None)) a = c.Apagar();
                    return se(m == 2000 && a == 1000 && !File.Exists(velho) && File.Exists(novo) && File.Exists(doUsuario) && File.Exists(preso) && Directory.Exists(raiz), "mediu " + m + ", apagou " + a + ", usuário " + File.Exists(doUsuario));
                }
                finally { try { Directory.Delete(Path.Combine(raiz, "atalho")); } catch { } try { Directory.Delete(raiz, true); Directory.Delete(fora, true); } catch { } }
            });
            t("medir as categorias reais", () => { foreach (Categoria c in Limpeza.Todas) linha("   " + c.Id + " " + Limpeza.Tamanho(c.Medir())); return null; });
            t("verificação do PC", () => { List<Achado> l = Diagnostico.Examinar(); foreach (Achado a in l) linha("   " + a.Id + ": " + a.Titulo); return se(l.All(a => a.Botao.Length > 0 && (a.Resolver != null || a.Pagina != null || a.Abrir != null)), "sem ação"); });
            t("páginas citadas existem", () => { string f = string.Join(",", new[] { "hardware", "limpeza", "aplicativos", "perfis", "jogo", "rede" }.Where(i => Definicao.Todas.All(d => d.Id != i))); return se(f == "", f); });
            t("programas abertos", () => { List<ProgramaAberto> l = Manutencao.Abertos(); foreach (ProgramaAberto a in l.Take(3)) linha("   " + a.Nome + " " + Limpeza.Tamanho(a.Bytes)); return se(l.All(a => !a.Caminho.StartsWith(@"C:\Windows\", StringComparison.OrdinalIgnoreCase)), "há programa do Windows"); });
            t("limpar memória", () => { int a = ModoJogo.MemoriaLivreMB, n = Manutencao.LiberarMemoria(); linha("   livre " + a + " → " + ModoJogo.MemoriaLivreMB + " MB (" + n + ")"); return null; });
            t("medir DNS", () => { string s = ""; int certos = 0; foreach (ServidorDns d in Dns.Servidores) { int? m = Dns.Medir(d.V4[0]); if (m != null) certos++; s += d.Nome + "=" + m + " "; } linha("   " + s); return se(certos >= 3, "só " + certos + " responderam"); });
            t("consulta de versão", () => { linha("   nova: " + (Versao.Nova() ?? "não há")); return null; });
            t("arquivo em uso acha quem segura", () =>
            {
                string f = Path.GetTempFileName(); try { if (ArquivoEmUso.Quem(f).Count != 0) return "acusou arquivo livre"; using (File.Open(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { var q = ArquivoEmUso.Quem(f); return se(q.Count == 1 && q[0].Id == System.Diagnostics.Process.GetCurrentProcess().Id, "achou " + q.Count); } } finally { File.Delete(f); }
            });
            t("vigia conta as mudanças", () =>
            {
                string d = Path.Combine(Path.GetTempPath(), "altitude-vigia-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d);
                try { using (Vigia v = new Vigia()) { v.Iniciar(d); string f = Path.Combine(d, "a.txt"); File.WriteAllText(f, "1"); System.Threading.Thread.Sleep(300); File.AppendAllText(f, "2"); System.Threading.Thread.Sleep(300); File.Delete(f); System.Threading.Thread.Sleep(500); ArquivoMudado a = v.Lista(10).FirstOrDefault(); v.Parar(); return se(a != null && a.Caminho == f && a.Vezes >= 3 && a.Tipo == TipoDeMudanca.Apagado && !v.Rodando, a == null ? "nada" : a.Tipo + " " + a.Vezes); } } finally { Directory.Delete(d, true); }
            });
            t("navegador apaga só o que foi marcado", () =>
            {
                string d = Path.Combine(Path.GetTempPath(), "altitude-nav-" + Guid.NewGuid().ToString("N")); string[] f = { @"Default\Cache\x", @"Profile 2\Network\Cookies", @"Default\Login Data", @"Default\Bookmarks", @"Default\History", @"ShaderCache\y", @"System Profile\Cache\z" };
                try { foreach (string x in f) { Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(d, x))); File.WriteAllBytes(Path.Combine(d, x), new byte[100]); } Navegador n = new Navegador { Nome = "T", Processo = "nao-existe", Dados = d }; long b = n.Limpar(new[] { DadoDoNavegador.Cache, DadoDoNavegador.Cookies }); string ficou = string.Join(",", f.Where(x => File.Exists(Path.Combine(d, x)))); return se(b == 300 && ficou == @"Default\Login Data,Default\Bookmarks,Default\History,System Profile\Cache\z", b + " " + ficou); } finally { Directory.Delete(d, true); }
            });
            t("peças do PC", () => { List<GrupoDePecas> l = PecasDoPc.Ler(); foreach (GrupoDePecas g in l) linha("   " + g.Nome + ": " + string.Join("; ", g.Pecas.Select(p => p.Nome + (p.Detalhes.Count > 0 ? " (" + p.Detalhes[0] + ")" : "")))); return se(l.Count >= 6, "só " + l.Count); });
            t("apps da Store", () => { List<AppDaStore> l = AppsDaStore.Listar(); linha("   " + l.Count + " apps, " + l.Count(a => a.Figura != null) + " com imagem, " + l.Count(a => a.Titulo != a.Id) + " com nome: " + string.Join(", ", l.Where(a => a.Removivel).Take(6).Select(a => a.Titulo))); return se(l.Count > 10 && l.All(a => a.Titulo.IndexOf("ms-resource") < 0) && !l.Any(a => a.Removivel && a.Id == "Microsoft.WindowsStore"), "lista"); });
            t("programas da inicialização", () => { List<ItemDeInicio> l = Partida.Listar(); linha("   " + l.Count + " itens, " + l.Count(i => i.Ligado) + " ligados"); return se(l.All(i => !string.IsNullOrEmpty(i.Comando)), "sem comando"); });
            t("leitura do hosts e do PATH", () => { linha("   hosts " + Hosts.Entradas.Count + ", PATH " + CaminhoDoSistema.Pastas.Count); return se(CaminhoDoSistema.Pastas.Any(p => p.IndexOf("%SystemRoot%", StringComparison.OrdinalIgnoreCase) >= 0), "PATH expandido"); });
            if (!tudo) { linha("funções: " + ruins + " com problema"); return ruins == 0 ? 0 : 1; }

            // ---- Daqui em diante muda o Windows e volta atrás.
            t("hosts bloqueia, protege e volta", () =>
            {
                byte[] antes = File.ReadAllBytes(Hosts.Arquivo);
                try
                {
                    Hosts.Protegido = true; Hosts.Juntar("0.0.0.0", "teste-altitude.com", "www.teste-altitude.com"); Hosts.Juntar("0.0.0.0", "teste-altitude.com"); int n = Hosts.Entradas.Count(e => e.Contains("teste-altitude")); bool p = Hosts.Protegido; Hosts.Protegido = false;
                    string ip = ""; try { ip = System.Net.Dns.GetHostAddresses("teste-altitude.com")[0].ToString(); } catch (System.Net.Sockets.SocketException) { ip = "não resolve"; }
                    Hosts.Tirar(new[] { "0.0.0.0 teste-altitude.com", "0.0.0.0 www.teste-altitude.com" }); int d = Hosts.Entradas.Count(e => e.Contains("teste-altitude")); Hosts.VoltarAoPadrao(); return se(n == 2 && p && d == 0 && ip != "" && Hosts.Entradas.Count == 0, n + " " + p + " " + d + " " + ip);
                }
                finally { Hosts.Protegido = false; File.WriteAllBytes(Hosts.Arquivo, antes); }
            });
            t("inicialização liga, desliga e remove", () =>
            {
                Reg.Gravar(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", "AltitudeTeste", "notepad.exe"); Func<ItemDeInicio> eu = () => Partida.Listar().FirstOrDefault(i => i.Nome == "AltitudeTeste"); ItemDeInicio x = eu(); if (x == null || !x.Ligado) return "não listou";
                bool d = x.Mudar(false) && !eu().Ligado, l = x.Mudar(true) && eu().Ligado; x.Remover(); return se(d && l && eu() == null, d + " " + l);
            });
            t("menus prontos, atalhos e comandos", () =>
            {
                string f = ""; foreach (MenuPronto m in Menus.Prontos) { m.Ligar(); if (!m.Ligado) f += m.Id + " "; m.Desligar(); if (m.Ligado) f += m.Id + "! "; }
                Menus.Salvar("Teste X", TipoDeItem.Site, "exemplo.com", "Top", true); if (!Menus.MeusItens.Contains("Teste X")) f += "atalho "; Menus.Excluir("Teste X"); if (Menus.MeusItens.Contains("Teste X")) f += "atalho! ";
                ComandosDoExecutar.Criar("altnota", @"C:\Windows\notepad.exe"); if (!ComandosDoExecutar.Lista.ContainsKey("altnota") || ComandosDoExecutar.DeOutro("altnota")) f += "comando "; ComandosDoExecutar.Excluir("altnota"); if (ComandosDoExecutar.Lista.ContainsKey("altnota")) f += "comando! ";
                Menus.Dono(true); Menus.Prompt(true); if (!Menus.DonoLigado || !Menus.PromptLigado) f += "dono/prompt "; Menus.Dono(false); Menus.Prompt(false); if (Menus.DonoLigado || Menus.PromptLigado) f += "dono/prompt! "; return se(f == "", f);
            });
            t("PATH junta e tira", () => { List<string> a = CaminhoDoSistema.Pastas, b = a.ToList(); b.Add(@"C:\AltitudeTeste"); CaminhoDoSistema.Pastas = b; bool j = CaminhoDoSistema.Pastas.Contains(@"C:\AltitudeTeste"); CaminhoDoSistema.Pastas = a; return se(j && CaminhoDoSistema.Pastas.SequenceEqual(a), "PATH"); });
            t("assumir propriedade", () =>
            {
                string d = @"C:\AltitudeDono" + Guid.NewGuid().ToString("N").Substring(0, 6), f = d + @"\a.txt"; Directory.CreateDirectory(d + @"\sub"); File.WriteAllText(f, "x"); Sistema.Rodar("icacls.exe", d + " /setowner *S-1-5-18 /t /c /q"); Sistema.Rodar("icacls.exe", d + " /inheritance:r /grant *S-1-5-18:F /t /c /q");
                bool preso = false; try { File.ReadAllText(f); } catch (UnauthorizedAccessException) { preso = true; } int r = Menus.AssumirDono(d); string v = ""; try { v = File.ReadAllText(f); Directory.Delete(d, true); } catch (Exception ex) { v = ex.Message; } bool win = false; try { Menus.AssumirDono(@"C:\Windows\"); } catch (InvalidOperationException) { win = true; } return se(preso && r == 0 && v == "x" && win, preso + " " + r + " " + v + " " + win);
            });
            t("bloquear e liberar programa", () =>
            {
                Func<bool> abre = () => { System.Diagnostics.Process p = System.Diagnostics.Process.Start("charmap.exe"); System.Threading.Thread.Sleep(2000); bool a = System.Diagnostics.Process.GetProcessesByName("charmap").Length > 0; foreach (var q in System.Diagnostics.Process.GetProcessesByName("charmap")) q.Kill(); return a; };
                Bloqueio.Bloquear("charmap.exe"); bool b = Bloqueio.Lista.Contains("charmap.exe"), a1 = abre(); Bloqueio.Liberar("charmap.exe"); bool a2 = abre(); return se(b && !a1 && a2 && !Bloqueio.Lista.Contains("charmap.exe"), b + " " + a1 + " " + a2);
            });
            t("recuperar partes bloqueadas", () => { const string k = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Policies\System"; Reg.Gravar(k, "DisableTaskMgr", 1); foreach (ParteDoWindows p in ParteDoWindows.Todas) p.Recuperar(); string s; Sistema.Rodar("netsh.exe", "advfirewall show allprofiles state", out s); return se(Reg.Ler(k, "DisableTaskMgr") == null && System.Text.RegularExpressions.Regex.Matches(s, @"\b(ON|ATIVADO|LIGADO|ATIVO)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Count >= 3, s); });
            t("remover app da Store", () => { AppDaStore a = AppsDaStore.Listar().FirstOrDefault(x => x.Removivel && (x.Id == "Microsoft.WindowsCalculator" || x.Id == "Microsoft.Paint")); if (a == null) return "nenhum app para testar"; bool r = AppsDaStore.Remover(a), saiu = AppsDaStore.Listar().All(x => x.Id != a.Id); linha("   " + a.Titulo); return se(r && saiu, r + " " + saiu); });
            t("restauração do sistema liga", () => { Mudancas.Restauracao(true); return null; });
            t("barra de tarefas reinicia", () => { Explorador.Reiniciar(); return se(System.Diagnostics.Process.GetProcessesByName("explorer").Length > 0, "não abriu"); });
            t("DNS troca e volta", () =>
            {
                List<NetworkInterface> p = Dns.Placas(); if (p.Count == 0) return "sem placa"; string antes = Dns.Atual(); ServidorDns q = Dns.Servidores.First(s => s.Id == "quad9");
                Dns.Aplicar(p, q.V4, q.V6); System.Threading.Thread.Sleep(2500); string no = Dns.Atual(), v = string.Join(" ", Dns.EmUso(Dns.Placas()[0])); Dns.Aplicar(Dns.Placas(), null, null); System.Threading.Thread.Sleep(2500); linha("   " + antes + " → " + no + " (" + v + ") → " + Dns.Atual()); return se(no == "quad9" && Dns.Atual() == "auto", "estado errado");
            });
            t("DNS em placa com espaço no nome", () =>
            {
                string nome = Dns.Placas()[0].Name; Sistema.Rodar("netsh.exe", "interface set interface name=\"" + nome + "\" newname=\"Rede de teste 2\""); System.Threading.Thread.Sleep(2500);
                try { Dns.Aplicar(Dns.Placas(), new[] { "1.1.1.1", "1.0.0.1" }, null); System.Threading.Thread.Sleep(2500); string r = Dns.Atual(); Dns.Aplicar(Dns.Placas(), null, null); return se(r == "cloudflare", r); }
                finally { Sistema.Rodar("netsh.exe", "interface set interface name=\"Rede de teste 2\" newname=\"" + nome + "\""); System.Threading.Thread.Sleep(2500); }
            });
            t("tarefa da limpeza semanal", () => { string s; Limpeza.DefinirSemanal(true); int a = Sistema.Rodar("schtasks.exe", "/query /tn \"Altitude Optimizer Limpeza\" /xml", out s); bool certo = s.Contains("/limpeza=semanal") && s.Contains("PT5M") && s.Contains("HighestAvailable"); Limpeza.DefinirSemanal(false); int b = Sistema.Rodar("schtasks.exe", "/query /tn \"Altitude Optimizer Limpeza\""); return se(a == 0 && certo && b != 0, a + " " + b + " " + s); });
            t("limpeza rápida", () => { linha("   " + Limpeza.Rapida()); return se(!Limpeza.HoraDaSemanal, "não anotou a data"); });
            foreach (PerfilDeUso x in Perfis.Todos)
            {
                PerfilDeUso p = x;
                t("perfil " + p.Id + " aplica e desfaz", () =>
                {
                    Dictionary<string, bool> antes = Catalogo.Todos.ToDictionary(a => a.Id, a => a.Ativo); List<Ajuste> falta = p.Ajustes.Where(a => !antes[a.Id]).ToList(); int avisos = 0; List<string> f = Perfil.Aplicar(p.Ajustes, null, (a, certo) => avisos++);
                    string nao = string.Join(",", p.Ajustes.Where(a => !a.Ativo).Select(a => a.Id)); Perfil.Desfazer(null); string restou = string.Join(",", Catalogo.Todos.Where(a => a.Ativo != antes[a.Id]).Select(a => a.Id));
                    linha("   " + falta.Count + " mudaram"); return se(f.Count == 0 && nao == "" && restou == "" && avisos == p.Ajustes.Count, "falhas " + string.Join(",", f) + " não ligou " + nao + " não voltou " + restou);
                });
            }
            t("histórico desfaz um e desfaz tudo", () =>
            {
                Ajuste a = Catalogo.Um("barraEsquerda"), b = Catalogo.Um("compacto"); bool a0 = a.Ativo, b0 = b.Ativo;
                if (a0) a.Desligar(); else a.Ligar(); Historico.Ajuste(a, a0, !a0); Registro r = Historico.Todos[0]; if (!Historico.PodeDesfazer(r)) return "não deixa desfazer"; Historico.Desfazer(r); if (a.Ativo != a0 || Historico.PodeDesfazer(r)) return "não desfez um";
                foreach (bool q in new[] { !b0, b0, !b0 }) { bool era = b.Ativo; if (q) b.Ligar(); else b.Desligar(); Historico.Ajuste(b, era, q); } List<string> f = Historico.DesfazerTudo(null); return se(f.Count == 0 && b.Ativo == b0 && !Historico.Todos.Any(Historico.PodeDesfazer), "não desfez tudo");
            });
            t("ponto de restauração", () => se(PontoRestauracao.Criar("Teste Altitude"), "não criou"));
            t("reparar a internet", () => { Manutencao.RepararInternet(); return null; });
            linha("funções: " + ruins + " com problema"); return ruins == 0 ? 0 : 1;
        }
    }
}
#endif
