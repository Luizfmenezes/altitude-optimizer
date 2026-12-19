// Altitude Optimizer. Anota tudo o que o programa muda, para o usuário ver e desfazer.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Altitude {
    public sealed class Registro {
        public string quando = "", id = "", pt = "", en = "";
        /// <summary>Só nos ajustes: como a chave estava e como ficou.</summary>
        public bool antes, depois;
        public bool desfeito;

        [ScriptIgnore] public bool EhAjuste { get { return id.Length > 0; } }
        [ScriptIgnore] public DateTime Data { get { DateTime d; return DateTime.TryParse(quando, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : DateTime.MinValue; } }
        [ScriptIgnore] public string Nome { get { if (!EhAjuste) return Idioma.T(pt, en); Ajuste a = Catalogo.Um(id); return a == null ? id : a.Nome; } }
    }

    public static class Historico {
        const int Maximo = 400;
        static readonly object Trava = new object();
        static List<Registro> _l;
        static string Arquivo { get { return Path.Combine(Pastas.Dados, "historico.json"); } }

        static List<Registro> Lista
        {
            get
            {
                if (_l != null) return _l;
                try { if (File.Exists(Arquivo)) _l = new JavaScriptSerializer().Deserialize<List<Registro>>(File.ReadAllText(Arquivo, Encoding.UTF8)); }
                catch (Exception ex) { Log.Erro("Historico.Ler", ex.Message, ex.StackTrace); }
                return _l ?? (_l = new List<Registro>());
            }
        }

        /// <summary>Do mais novo para o mais antigo.</summary>
        public static List<Registro> Todos { get { lock (Trava) return Enumerable.Reverse(Lista).ToList(); } }

        static void Salvar()
        {
            try { File.WriteAllText(Arquivo, new JavaScriptSerializer().Serialize(Lista), new UTF8Encoding(false)); }
            catch (Exception ex) { Log.Erro("Historico.Salvar", ex.Message, ex.StackTrace); }
        }

        static void Juntar(Registro r)
        {
            lock (Trava)
            {
                r.quando = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); Lista.Add(r);
                if (Lista.Count > Maximo) Lista.RemoveRange(0, Lista.Count - Maximo);
                Salvar();
            }
        }

        public static void Ajuste(Ajuste a, bool antes, bool depois) { if (antes != depois) Juntar(new Registro { id = a.Id, antes = antes, depois = depois }); }
        public static void Acao(string pt, string en) { Juntar(new Registro { pt = pt, en = en }); }

        /// <summary>Há algo a desfazer: o ajuste continua como o programa o deixou.</summary>
        public static bool PodeDesfazer(Registro r)
        {
            if (!r.EhAjuste || r.desfeito) return false;
            Ajuste a = Catalogo.Um(r.id); return a != null && a.Ativo == r.depois;
        }

        public static void Desfazer(Registro r)
        {
            Ajuste a = Catalogo.Um(r.id); if (a == null) return;
            if (r.antes) a.Ligar(); else a.Desligar();
            lock (Trava) { r.desfeito = true; Salvar(); }
        }

        /// <summary>Volta cada ajuste ao estado de antes da primeira mudança anotada.</summary>
        public static List<string> DesfazerTudo(Action<string> andamento)
        {
            List<string> falhas = new List<string>(); List<Registro> l; lock (Trava) l = Lista.Where(r => r.EhAjuste && !r.desfeito).ToList();
            foreach (IGrouping<string, Registro> g in l.GroupBy(r => r.id))
            {
                Ajuste a = Catalogo.Um(g.Key); if (a == null) continue;
                bool inicial = g.First().antes;
                try { if (a.Ativo != inicial) { if (andamento != null) andamento(a.Nome); if (inicial) a.Ligar(); else a.Desligar(); } foreach (Registro r in g) r.desfeito = true; }
                catch (Exception ex) { falhas.Add(a.Nome); Log.Erro("Historico." + a.Id, ex.Message, ex.StackTrace); }
            }
            lock (Trava) Salvar();
            return falhas;
        }
    }
}
