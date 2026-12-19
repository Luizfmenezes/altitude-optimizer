// Altitude Optimizer. Programas que abrem junto com o Windows.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace Altitude {
    /// <summary>Um programa da inicialização: um valor na chave Run ou um atalho na pasta Inicializar.</summary>
    public sealed class ItemDeInicio {
        public string Nome, Comando;
        /// <summary>HKLM ou HKCU. Diz também onde o Windows guarda se o item está ligado.</summary>
        public string Raiz;
        /// <summary>Chave do registro, sem a raiz. Nulo quando é um atalho.</summary>
        public string Chave;
        /// <summary>Caminho do atalho. Nulo quando é um valor do registro.</summary>
        public string Atalho;
        internal string Aprovacao;
        public bool Ligado;

        string Aprovado { get { return Raiz + @"\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\" + Aprovacao; } }
        string NomeAprovado { get { return Atalho == null ? Nome : Path.GetFileName(Atalho); } }

        /// <summary>O Windows marca o primeiro byte: par é ligado, ímpar é desligado. Sem marca, está ligado.</summary>
        internal void Ler() { byte[] b = Reg.Ler(Aprovado, NomeAprovado) as byte[]; Ligado = b == null || b.Length == 0 || (b[0] & 1) == 0; }

        public bool Mudar(bool ligar)
        {
            byte[] b = new byte[12]; b[0] = (byte)(ligar ? 2 : 3);
            // Ao desligar, o Windows guarda também quando foi.
            if (!ligar) BitConverter.GetBytes(DateTime.Now.ToFileTimeUtc()).CopyTo(b, 4);
            try { Reg.Gravar(Aprovado, NomeAprovado, b); } catch (Exception ex) { Log.Erro("Inicializacao.Mudar", ex.Message, ex.StackTrace); }
            Ler(); return Ligado == ligar;
        }

        public void Remover()
        {
            if (Atalho != null) File.Delete(Atalho); else Reg.Apagar(Raiz + "\\" + Chave, Nome);
            Reg.Apagar(Aprovado, NomeAprovado);
        }

        public void Mostrar()
        {
            if (Atalho != null) { Explorador.Mostrar(Atalho); return; }
            // O Editor do Registro abre na última chave visitada.
            Reg.Gravar(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Applets\Regedit", "LastKey", (Raiz == "HKLM" ? @"HKEY_LOCAL_MACHINE\" : @"HKEY_CURRENT_USER\") + Chave);
            foreach (Process p in Process.GetProcessesByName("regedit")) using (p) try { p.Kill(); p.WaitForExit(2000); } catch { }
            Sistema.Abrir("regedit.exe");
        }
    }

    public static class Partida {
        const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Run32 = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";

        public static List<ItemDeInicio> Listar()
        {
            List<ItemDeInicio> l = new List<ItemDeInicio>();
            DoRegistro(l, "HKCU", Run, "Run"); DoRegistro(l, "HKLM", Run, "Run"); DoRegistro(l, "HKLM", Run32, "Run32");
            DaPasta(l, "HKCU", Environment.GetFolderPath(Environment.SpecialFolder.Startup)); DaPasta(l, "HKLM", Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup));
            foreach (ItemDeInicio i in l) i.Ler();
            return l;
        }

        static void DoRegistro(List<ItemDeInicio> l, string raiz, string chave, string aprovacao)
        {
            using (RegistryKey b = Reg.Base(raiz)) using (RegistryKey k = b.OpenSubKey(chave))
                if (k != null) foreach (string n in k.GetValueNames().Where(x => x.Length > 0)) { string v = k.GetValue(n) as string; if (!string.IsNullOrWhiteSpace(v)) l.Add(new ItemDeInicio { Nome = n, Comando = v, Raiz = raiz, Chave = chave, Aprovacao = aprovacao }); }
        }

        static void DaPasta(List<ItemDeInicio> l, string raiz, string pasta)
        {
            if (!Directory.Exists(pasta)) return;
            foreach (string f in Directory.GetFiles(pasta).Where(f => !f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase))) l.Add(new ItemDeInicio { Nome = Path.GetFileNameWithoutExtension(f), Comando = Destino(f), Raiz = raiz, Atalho = f, Aprovacao = "StartupFolder" });
        }

        static string Destino(string atalho)
        {
            if (!atalho.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return atalho;
            try { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); string d = s.CreateShortcut(atalho).TargetPath; return string.IsNullOrEmpty(d) ? atalho : d; } catch { return atalho; }
        }
    }
}
