// Altitude Optimizer. Conjuntos prontos de ajustes, um para cada tipo de uso.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Altitude {
    public sealed class PerfilDeUso {
        public string Id, Icone, Pt, En, SobrePt, SobreEn;
        internal Func<IEnumerable<string>> Quais;
        public string Nome { get { return Idioma.T(Pt, En); } }
        public string Sobre { get { return Idioma.T(SobrePt, SobreEn); } }
        public List<Ajuste> Ajustes { get { return Quais().Distinct().Select(Catalogo.Um).Where(a => a != null).ToList(); } }
    }

    public static class Perfis {
        static readonly string[] Leves =
        {
            "desempenho", "menus", "inicioRapido", "errosWindows", "prioridadeJanela", "ntfs", "telemetriaServicos", "telemetriaTarefas",
            "anuncios", "ia", "buscaWeb", "chat", "finalizarTarefa", "caminhosLongos", "teclasAderencia"
        };

        static IEnumerable<string> Recomendados { get { return Catalogo.Perfil.Select(a => a.Id); } }

        public static readonly PerfilDeUso[] Todos =
        {
            new PerfilDeUso { Id = "altitude", Icone = "\uE945", Pt = "Altitude", En = "Altitude", SobrePt = "O equilíbrio que indicamos para a maioria dos PCs de mesa.", SobreEn = "The balance we suggest for most desktop PCs.", Quais = () => Recomendados },
            new PerfilDeUso { Id = "jogos", Icone = "\uE7FC", Pt = "Jogos", En = "Gaming", SobrePt = "Tudo do perfil Altitude, mais mira sem aceleração e rede sem limite.", SobreEn = "Everything in Altitude, plus no mouse acceleration and no network limit.", Quais = () => Recomendados.Concat(new[] { "mouse", "redeJogos" }) },
            new PerfilDeUso { Id = "leve", Icone = "\uE8FB", Pt = "Trabalho e estudo", En = "Work and study", SobrePt = "Só mudanças discretas. A aparência e os recursos do Windows continuam iguais.", SobreEn = "Only discreet changes. Windows keeps its look and features.", Quais = () => Leves },
            new PerfilDeUso { Id = "notebook", Icone = "\uE83F", Pt = "Notebook", En = "Laptop", SobrePt = "Menos programas em segundo plano, sem gastar mais bateria.", SobreEn = "Fewer background programs, without using more battery.", Quais = () => Leves.Concat(new[] { "segundoPlano", "efeitos", "widgets", "gravacao" }) },
            new PerfilDeUso { Id = "antigo", Icone = "\uE950", Pt = "PC mais antigo", En = "Older PC", SobrePt = "Corta tudo o que pesa na memória e no disco.", SobreEn = "Cuts everything that weighs on memory and disk.", Quais = () => Recomendados.Concat(PecasDoPc.WindowsEmSsd ? new[] { "indexacao", "storeAtualizacoes" } : new[] { "indexacao", "superfetch", "storeAtualizacoes" }) },
            new PerfilDeUso { Id = "privacidade", Icone = "\uEA18", Pt = "Privacidade", En = "Privacy", SobrePt = "Desliga o envio de dados do Windows e dos programas mais comuns.", SobreEn = "Turns off data collection in Windows and common programs.", Quais = () => new[] { "telemetriaServicos", "telemetriaTarefas", "ia", "anuncios", "buscaWeb", "errosWindows", "widgets", "midia", "chrome", "firefox", "edge", "edgeBarra", "office", "visualStudio", "nvidia" } },
        };

        public static PerfilDeUso Um(string id) { return Todos.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)); }

        /// <summary>Escolhe o perfil que combina com o PC e explica o motivo.</summary>
        public static PerfilDeUso Indicado(out string motivo)
        {
            double gb = ModoJogo.MemoriaTotalGB;
            if (Sistema.TemBateria) { motivo = Idioma.T("Este PC tem bateria.", "This PC has a battery."); return Um("notebook"); }
            if (gb < 8.5) { motivo = Idioma.T("Este PC tem ", "This PC has ") + Math.Round(gb) + Idioma.T(" GB de memória.", " GB of memory."); return Um("antigo"); }
            if (TemJogos) { motivo = Idioma.T("Há lojas de jogos instaladas neste PC.", "There are game stores installed on this PC."); return Um("jogos"); }
            motivo = Idioma.T("É o que indicamos para PCs de mesa.", "It is what we suggest for desktop PCs."); return Um("altitude");
        }

        static bool TemJogos
        {
            get
            {
                string x86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), x64 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                return Reg.Existe(@"HKCU\Software\Valve\Steam") || Directory.Exists(Path.Combine(x86, @"Epic Games\Launcher")) || Directory.Exists(Path.Combine(x64, @"Epic Games\Launcher")) || Directory.Exists(@"C:\Riot Games");
            }
        }
    }

    /// <summary>Aplica e desfaz um conjunto de ajustes.</summary>
    public static class Perfil {
        public static int Total { get { return Catalogo.Perfil.Count(); } }
        public static int Ativos { get { return Catalogo.Perfil.Count(a => a.Ativo); } }

        public static List<string> Aplicar(Action<string> andamento) { return Aplicar(Catalogo.Perfil, a => { if (andamento != null) andamento(a.Nome); }, null); }

        /// <summary>Liga os ajustes que faltam. Devolve o nome dos que falharam.</summary>
        public static List<string> Aplicar(IEnumerable<Ajuste> quais, Action<Ajuste> antes, Action<Ajuste, bool> depois)
        {
            List<string> falhas = new List<string>(), ligados = new List<string>();
            foreach (Ajuste a in quais.ToList())
            {
                if (a.Ativo) { if (depois != null) depois(a, true); continue; }
                if (antes != null) antes(a);
                bool certo = false;
                try { a.Ligar(); certo = true; ligados.Add(a.Id); Historico.Ajuste(a, false, true); }
                catch (Exception ex) { falhas.Add(a.Nome); Log.Erro("Perfil." + a.Id, ex.Message, ex.StackTrace); }
                if (depois != null) depois(a, certo);
            }
            if (ligados.Count > 0)
            {
                Preferencias.Atual.ultimoPerfil = ligados;
                Preferencias.Atual.ultimoPerfilData = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                Preferencias.Salvar();
            }
            return falhas;
        }

        public static void Desfazer(Action<string> andamento)
        {
            foreach (string id in Preferencias.Atual.ultimoPerfil.ToList())
            {
                Ajuste a = Catalogo.Um(id); if (a == null) continue;
                if (andamento != null) andamento(a.Nome);
                try { bool antes = a.Ativo; a.Desligar(); if (antes) Historico.Ajuste(a, true, false); } catch (Exception ex) { Log.Erro("Perfil.Desfazer." + id, ex.Message, ex.StackTrace); }
            }
            Preferencias.Atual.ultimoPerfil.Clear(); Preferencias.Salvar();
        }
    }
}
