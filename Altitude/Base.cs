// Altitude Optimizer. Base do motor: registro de erros, tarefas agendadas e barra de tarefas.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Altitude {
    /// <summary>Anota erros em um arquivo que o usuário abre pela tela Opções.</summary>
    public static class Log {
        static readonly object Trava = new object();
        public static string Arquivo { get { return Path.Combine(Pastas.Dados, "erros.log"); } }

        public static void Erro(string onde, string mensagem, string pilha)
        {
            try
            {
                lock (Trava)
                {
                    // Passando de 1 MB, guarda só a metade mais nova.
                    FileInfo f = new FileInfo(Arquivo);
                    if (f.Exists && f.Length > 1 << 20) { string[] l = File.ReadAllLines(Arquivo, Encoding.UTF8); File.WriteAllLines(Arquivo, l.Skip(l.Length / 2), Encoding.UTF8); }
                    bool novo = !File.Exists(Arquivo); StringBuilder t = new StringBuilder();
                    if (novo) t.AppendLine("Altitude Optimizer " + Versao.Atual + " em " + Sistema.VersaoWindows).AppendLine();
                    t.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + onde + ": " + mensagem); if (!string.IsNullOrWhiteSpace(pilha)) t.AppendLine(pilha);
                    File.AppendAllText(Arquivo, t.ToString(), Encoding.UTF8);
                }
            }
            catch { } // Falhar ao anotar um erro não pode derrubar o programa.
        }
    }

    /// <summary>Tarefas agendadas do Windows, pelo próprio Agendador.</summary>
    public static class Tarefas {
        static dynamic Achar(string caminho)
        {
            try
            {
                dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")); s.Connect();
                int i = caminho.LastIndexOf('\\'); return s.GetFolder("\\" + caminho.Substring(0, i)).GetTask(caminho.Substring(i + 1));
            }
            catch { return null; } // A tarefa não existe nesta versão do Windows.
        }

        /// <summary>Verdadeiro também quando a tarefa não existe.</summary>
        public static bool Desligada(string caminho) { dynamic t = Achar(caminho); return t == null || !(bool)t.Enabled; }

        public static void Ligar(string caminho, bool sim)
        {
            dynamic t = Achar(caminho); if (t == null) return;
            try { t.Enabled = sim; } catch (Exception ex) { Log.Erro("Tarefas", caminho + ": " + ex.Message, null); }
        }
    }

    public static class Explorador {
        /// <summary>Fecha e abre de novo a barra de tarefas. As pastas abertas são fechadas.</summary>
        public static void Reiniciar()
        {
            int sessao = Process.GetCurrentProcess().SessionId;
            foreach (Process p in Process.GetProcessesByName("explorer")) using (p) if (p.SessionId == sessao) try { p.Kill(); p.WaitForExit(5000); } catch { }
            // O Windows costuma abrir sozinho. Se não abrir em três segundos, abre por aqui.
            for (int i = 0; i < 12; i++) { Thread.Sleep(250); if (Process.GetProcessesByName("explorer").Any(p => p.SessionId == sessao)) return; }
            Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
        }

        /// <summary>Abre a pasta do arquivo com ele selecionado.</summary>
        public static void Mostrar(string arquivo)
        {
            if (File.Exists(arquivo) || Directory.Exists(arquivo)) Process.Start("explorer.exe", "/select,\"" + arquivo + "\"");
            else Avisos.Mostrar(Idioma.T("O arquivo não existe mais: ", "The file no longer exists: ") + arquivo, true);
        }
    }
}
