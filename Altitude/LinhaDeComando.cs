// Altitude Optimizer. Uso sem janela, por parâmetros.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Altitude {
    /// <summary>
    /// Uso sem janela. Códigos de saída: 0 certo, 1 algum ajuste falhou, 2 parâmetro inválido.
    /// O resultado vai para C:\ProgramData\Altitude Optimizer\comando.log.
    /// </summary>
    public static class LinhaDeComando {
        static readonly StringBuilder Saida = new StringBuilder();
        static void Linha(string t) { Saida.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + t); }

        /// <summary>Devolve nulo quando deve abrir a janela normalmente.</summary>
        public static int? Rodar(string[] args)
        {
            if (args.Length == 0 || args.Any(a => a.Equals("/bandeja", StringComparison.OrdinalIgnoreCase))) return null;
            int codigo = 0;
            foreach (string bruto in args)
            {
                string[] p = bruto.TrimStart('/', '-').Split(new[] { '=' }, 2); string v = p.Length > 1 ? p[1].Trim('"') : "";
                try { codigo = Math.Max(codigo, Um(p[0].ToLowerInvariant(), v)); }
                catch (Exception ex) { Linha("ERRO " + bruto + ": " + ex.Message); codigo = Math.Max(codigo, 1); }
            }
            try { File.AppendAllText(Path.Combine(Pastas.Dados, "comando.log"), Saida.ToString(), Encoding.UTF8); } catch { }
            return codigo;
        }

        static int Um(string comando, string v)
        {
            switch (comando)
            {
                case "perfil":
                    PerfilDeUso u = v.Length == 0 ? null : Perfis.Um(v); if (v.Length > 0 && u == null) return Invalido(comando + "=" + v);
                    List<Ajuste> quais = u == null ? Catalogo.Perfil.ToList() : u.Ajustes;
                    List<string> f = Perfil.Aplicar(quais, a => Linha("ligando " + a.Nome), null);
                    foreach (string n in f) Linha("FALHOU " + n);
                    foreach (Ajuste a in quais.Where(x => !x.Ativo)) { Linha("NAO CONFIRMADO " + a.Id); if (!f.Contains(a.Nome)) f.Add(a.Nome); }
                    Linha("perfil: " + quais.Count(a => a.Ativo) + " de " + quais.Count);
                    return f.Count == 0 ? 0 : 1;
                case "desfazer": Perfil.Desfazer(n => Linha("desfazendo " + n)); return 0;
                case "atualizacoes":
                    if (v == "ligar" || v == "on") Atualizacoes.Ligar(); else if (v == "desligar" || v == "off") Atualizacoes.Desligar(); else return Invalido(comando);
                    Linha("atualizacoes ligadas: " + Atualizacoes.Ligadas); return 0;
                case "config": return Importar(v);
                case "memoria": Linha(Manutencao.LimparMemoria()); return 0;
                case "limpeza": if (v != "semanal" || Limpeza.HoraDaSemanal) Linha(Limpeza.Rapida()); return 0;
                case "verificar": foreach (Achado a in Diagnostico.Examinar()) Linha(a.Id + ": " + a.Titulo); return 0;
                case "estado": foreach (Ajuste a in Catalogo.Todos) Linha(a.Id + "=" + a.Ativo); return 0;
                case "restart":
                    if (v == "safemode") ReiniciarEm(true); else if (v == "normal") ReiniciarEm(false); else return Invalido(comando);
                    return 0;
                case "disablehpet": Catalogo.Um("hpet").Ligar(); return 0;
                case "enablehpet": Catalogo.Um("hpet").Desligar(); return 0;
                case "svchostsplit": case "disablesvchostsplit": Novidades.SvchostJuntar(); return 0;
                case "resetsvchostsplit": Novidades.SvchostSeparar(); return 0;
                case "repair": File.Delete(Path.Combine(Pastas.Dados, "preferencias.json")); return 0;
                case "dono": { int r = Menus.AssumirDono(v); Linha("dono " + v + ": " + r); return r == 0 ? 0 : 1; }
                case "version": Linha("Altitude Optimizer " + Versao.Atual); return 0;
#if TESTE
                case "testar": return Testar();
                case "funcoes": return Testes.Rodar(v == "tudo", Linha);
#endif
                default: return Invalido(comando);
            }
        }

        static int Invalido(string c) { Linha("parâmetro inválido: " + c); return 2; }

        public static void ReiniciarEm(bool seguro)
        {
            Sistema.Rodar("bcdedit.exe", seguro ? "/set {current} safeboot minimal" : "/deletevalue {current} safeboot");
            Sistema.Rodar("shutdown.exe", "/r /t 0");
        }

        // ---------------------------------------------------------------- Modelo em JSON

        public static string Exportar()
        {
            return new JavaScriptSerializer().Serialize(new Dictionary<string, object> {
                { "programa", "Altitude Optimizer" }, { "versao", 1 },
                { "atualizacoes", Atualizacoes.Ligadas },
                { "ajustes", Catalogo.Todos.ToDictionary(a => a.Id, a => (object)a.Ativo) }
            }).Replace(",\"", ",\r\n\"");
        }

        public static int Importar(string arquivo)
        {
            Dictionary<string, object> m = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(arquivo, Encoding.UTF8));
            int falhas = 0; object o;
            if (m.TryGetValue("ajustes", out o) && o is Dictionary<string, object>)
                foreach (KeyValuePair<string, object> k in (Dictionary<string, object>)o)
                {
                    Ajuste a = Catalogo.Um(k.Key); if (a == null || !(k.Value is bool)) { Linha("ignorado: " + k.Key); continue; }
                    bool quer = (bool)k.Value; if (a.Ativo == quer) continue;
                    try { if (quer) a.Ligar(); else a.Desligar(); Historico.Ajuste(a, !quer, quer); Linha(a.Id + "=" + quer); }
                    catch (Exception ex) { falhas++; Linha("FALHOU " + a.Id + ": " + ex.Message); }
                }
            if (m.TryGetValue("atualizacoes", out o) && o is bool && (bool)o != Atualizacoes.Ligadas) { if ((bool)o) Atualizacoes.Ligar(); else Atualizacoes.Desligar(); }
            return falhas == 0 ? 0 : 1;
        }

#if TESTE
        /// <summary>Liga e desliga cada ajuste, relendo o Windows, e volta ao estado inicial. Só para a máquina virtual.</summary>
        static int Testar()
        {
            int ruins = 0; string[] pular = { "restauracao", "smb2" };
            foreach (Ajuste a in Catalogo.Todos)
            {
                if (pular.Contains(a.Id)) { Linha("PULADO " + a.Id); continue; }
                bool antes = a.Ativo; string r;
                try
                {
                    a.Ligar(); System.Threading.Thread.Sleep(700); bool l = a.Ativo;
                    a.Desligar(); System.Threading.Thread.Sleep(700); bool d = a.Ativo;
                    if (antes) { a.Ligar(); System.Threading.Thread.Sleep(300); }
                    r = l && !d ? "OK" : "RUIM ligar=" + l + " desligar=" + !d;
                }
                catch (Exception ex) { r = "ERRO " + ex.GetType().Name + " " + ex.Message; }
                if (r != "OK") ruins++;
                Linha(r + " " + a.Id);
            }
            Linha("teste: " + ruins + " com problema de " + Catalogo.Todos.Count);
            return ruins == 0 ? 0 : 1;
        }
#endif
    }
}
