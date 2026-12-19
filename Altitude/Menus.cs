// Altitude Optimizer. Menu do botão direito, comandos do Executar e PATH.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Altitude {
    /// <summary>Um submenu pronto para a área de trabalho.</summary>
    public sealed class MenuPronto {
        public string Id, Pt, En, SobrePt, SobreEn, Icone;
        /// <summary>Cada item: nome em português | nome em inglês | ícone | comando.</summary>
        internal string[] Itens;
        public string Nome { get { return Idioma.T(Pt, En); } }
        public string Sobre { get { return Idioma.T(SobrePt, SobreEn); } }
        string Chave { get { return Menus.Mesa + "Altitude." + Id; } }
        public bool Ligado { get { return Reg.Existe(Chave); } }

        public void Ligar()
        {
            Desligar(); Reg.Gravar(Chave, "MUIVerb", Nome); Reg.Gravar(Chave, "Icon", Icone); Reg.Gravar(Chave, "SubCommands", ""); int n = 0;
            foreach (string i in Itens) { string[] p = i.Split('|'); string k = Chave + @"\shell\" + (++n).ToString("00"); Reg.Gravar(k, "MUIVerb", Idioma.T(p[0], p[1])); if (p[2].Length > 0) Reg.Gravar(k, "Icon", p[2]); Reg.Gravar(k + @"\command", "", p[3]); }
        }

        public void Desligar() { Reg.ApagarChave(Chave); }
    }

    public enum TipoDeItem { Programa, Pasta, Site, Arquivo, Comando }

    public static class Menus {
        internal const string Mesa = @"HKLM\SOFTWARE\Classes\DesktopBackground\Shell\";
        const string Meu = "Altitude.Item.";

        public static readonly MenuPronto[] Prontos =
        {
            new MenuPronto { Id = "Energia", Pt = "Energia", En = "Power", SobrePt = "Desligar, reiniciar, suspender e bloquear.", SobreEn = "Shut down, restart, sleep and lock.", Icone = "powercpl.dll,-513", Itens = new[]
            {
                "Bloquear|Lock||rundll32.exe user32.dll,LockWorkStation", "Suspender|Sleep||rundll32.exe powrprof.dll,SetSuspendState 0,1,0", "Sair da conta|Sign out||shutdown.exe /l",
                "Reiniciar|Restart||shutdown.exe /r /t 0", "Reiniciar na BIOS|Restart to BIOS||shutdown.exe /r /fw /t 0", "Desligar|Shut down||shutdown.exe /s /t 0"
            } },
            new MenuPronto { Id = "Sistema", Pt = "Ferramentas do sistema", En = "System tools", SobrePt = "Gerenciador de Tarefas, Serviços, Registro e outras.", SobreEn = "Task Manager, Services, Registry and more.", Icone = "mmc.exe", Itens = new[]
            {
                "Gerenciador de Tarefas|Task Manager|taskmgr.exe|taskmgr.exe", "Gerenciador de Dispositivos|Device Manager|devmgr.dll,-201|mmc.exe devmgmt.msc", "Gerenciamento de Disco|Disk Management|mmc.exe|mmc.exe diskmgmt.msc",
                "Serviços|Services|filemgmt.dll,-236|mmc.exe services.msc", "Agendador de Tarefas|Task Scheduler|miguiresource.dll,-202|mmc.exe taskschd.msc", "Visualizador de Eventos|Event Viewer|eventvwr.exe|eventvwr.exe", "Editor do Registro|Registry Editor|regedit.exe|regedit.exe"
            } },
            new MenuPronto { Id = "Apps", Pt = "Apps do Windows", En = "Windows apps", SobrePt = "Calculadora, Bloco de Notas, Paint e outros.", SobreEn = "Calculator, Notepad, Paint and more.", Icone = "imageres.dll,-87", Itens = new[]
            {
                "Calculadora|Calculator|calc.exe|calc.exe", "Bloco de Notas|Notepad|notepad.exe|notepad.exe", "Paint|Paint||mspaint.exe", "Captura de tela|Snipping Tool||explorer.exe ms-screenclip:", "Mapa de Caracteres|Character Map|charmap.exe|charmap.exe", "Terminal|Terminal||wt.exe"
            } },
            new MenuPronto { Id = "Configuracoes", Pt = "Configurações rápidas", En = "Quick settings", SobrePt = "Tela, som, rede, energia e programas.", SobreEn = "Display, sound, network, power and programs.", Icone = "control.exe", Itens = new[]
            {
                "Tela|Display||explorer.exe ms-settings:display", "Som|Sound||explorer.exe ms-settings:sound", "Rede|Network||explorer.exe ms-settings:network", "Conexões de rede|Network connections||control.exe ncpa.cpl", "Energia|Power||control.exe powercfg.cpl", "Programas instalados|Installed programs||explorer.exe ms-settings:appsfeatures", "Painel de Controle|Control Panel|control.exe|control.exe"
            } },
            new MenuPronto { Id = "Pastas", Pt = "Minhas pastas", En = "My folders", SobrePt = "Downloads, Documentos, Imagens e outras.", SobreEn = "Downloads, Documents, Pictures and more.", Icone = "imageres.dll,-3", Itens = new[]
            {
                "Este Computador|This PC||explorer.exe shell:MyComputerFolder", "Downloads|Downloads||explorer.exe shell:Downloads", "Documentos|Documents||explorer.exe shell:Personal", "Imagens|Pictures||explorer.exe shell:My Pictures", "Vídeos|Videos||explorer.exe shell:My Video", "Músicas|Music||explorer.exe shell:My Music", "Lixeira|Recycle Bin||explorer.exe shell:RecycleBinFolder"
            } },
        };

        // ---------------------------------------------------------------- Itens do usuário

        public static List<string> MeusItens
        {
            get { using (RegistryKey b = Reg.Base("HKLM")) using (RegistryKey k = b.OpenSubKey(Mesa.Substring(5).TrimEnd('\\'))) return k == null ? new List<string>() : k.GetSubKeyNames().Where(n => n.StartsWith(Meu)).Select(n => n.Substring(Meu.Length)).ToList(); }
        }

        static string Aspas(string s) { return "\"" + s.Trim('"') + "\""; }

        public static void Salvar(string nome, TipoDeItem tipo, string alvo, string posicao, bool soComShift)
        {
            string comando, icone;
            switch (tipo)
            {
                case TipoDeItem.Programa: comando = Aspas(alvo); icone = alvo.Trim('"'); break;
                case TipoDeItem.Pasta: comando = "explorer.exe " + Aspas(alvo); icone = "imageres.dll,-3"; break;
                case TipoDeItem.Site: if (!Regex.IsMatch(alvo, "^https?://", RegexOptions.IgnoreCase)) alvo = "https://" + alvo; comando = "explorer.exe " + Aspas(alvo); icone = "imageres.dll,-1010"; break;
                case TipoDeItem.Arquivo: comando = "explorer.exe " + Aspas(alvo); icone = "imageres.dll,-102"; break;
                default: comando = "cmd.exe /c " + alvo; icone = "cmd.exe"; break;
            }
            string c = Mesa + Meu + nome; Reg.ApagarChave(c); Reg.Gravar(c, "MUIVerb", nome); Reg.Gravar(c, "Icon", icone); if (posicao.Length > 0) Reg.Gravar(c, "Position", posicao); if (soComShift) Reg.Gravar(c, "Extended", ""); Reg.Gravar(c + @"\command", "", comando);
        }

        public static void Excluir(string nome) { Reg.ApagarChave(Mesa + Meu + nome); }

        // ---------------------------------------------------------------- Arquivos e pastas

        const string Classes = @"HKLM\SOFTWARE\Classes\";
        static readonly string[] DonoEm = { Classes + @"*\shell\AltitudeDono", Classes + @"Directory\shell\AltitudeDono" }, PromptEm = { Classes + @"Directory\shell\AltitudePrompt", Classes + @"Directory\Background\shell\AltitudePrompt", Classes + @"Drive\shell\AltitudePrompt" };

        public static bool DonoLigado { get { return Reg.Existe(DonoEm[0]); } }
        public static void Dono(bool sim)
        {
            foreach (string c in DonoEm) { Reg.ApagarChave(c); if (!sim) continue; Reg.Gravar(c, "MUIVerb", Idioma.T("Assumir propriedade", "Take ownership")); Reg.Gravar(c, "HasLUAShield", ""); Reg.Gravar(c + @"\command", "", "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\" \"/dono=%1\""); }
        }

        /// <summary>Passa o arquivo ou a pasta para o grupo Administradores, com acesso total.</summary>
        public static int AssumirDono(string alvo)
        {
            bool pasta = Directory.Exists(alvo); if (!pasta && !File.Exists(alvo)) throw new FileNotFoundException(alvo);
            string c = Path.GetFullPath(alvo).TrimEnd('\\'), win = Environment.GetFolderPath(Environment.SpecialFolder.Windows); if (c.Length < 4 || string.Equals(c, win, StringComparison.OrdinalIgnoreCase) || string.Equals(c, Environment.SystemDirectory, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("pasta protegida: " + c);
            foreach (string p in new[] { "SeTakeOwnershipPrivilege", "SeRestorePrivilege", "SeBackupPrivilege" }) ModoJogo.Privilegio(p);
            int falhas = 0; Stack<string> fila = new Stack<string>(); fila.Push(c);
            while (fila.Count > 0)
            {
                string x = fila.Pop();
                try
                {
                    FileAttributes a = File.GetAttributes(x); bool atalho = (a & FileAttributes.ReparsePoint) != 0, dir = (a & FileAttributes.Directory) != 0; if (atalho) continue;
                    Liberar(x, dir); if (dir) foreach (string f in Directory.GetFileSystemEntries(x)) fila.Push(f);
                }
                catch (Exception ex) { falhas++; Log.Erro("Menus.AssumirDono", x + ": " + ex.Message, null); }
            }
            return falhas;
        }

        static void Liberar(string x, bool dir)
        {
            SecurityIdentifier admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            // Primeiro o dono, em uma gravação só dele: antes disso, nem ler as permissões o Windows deixa.
            FileSystemSecurity s = dir ? (FileSystemSecurity)new DirectorySecurity() : new FileSecurity(); s.SetOwner(admins); Gravar(x, dir, s);
            s = dir ? (FileSystemSecurity)Directory.GetAccessControl(x, AccessControlSections.Access) : File.GetAccessControl(x, AccessControlSections.Access);
            s.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl, dir ? InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit : InheritanceFlags.None, PropagationFlags.None, AccessControlType.Allow)); Gravar(x, dir, s);
        }

        static void Gravar(string x, bool dir, FileSystemSecurity s) { if (dir) Directory.SetAccessControl(x, (DirectorySecurity)s); else File.SetAccessControl(x, (FileSecurity)s); }

        public static bool PromptLigado { get { return Reg.Existe(PromptEm[0]); } }
        public static void Prompt(bool sim) { foreach (string c in PromptEm) { Reg.ApagarChave(c); if (!sim) continue; Reg.Gravar(c, "MUIVerb", Idioma.T("Abrir o Prompt aqui", "Open Command Prompt here")); Reg.Gravar(c, "Icon", "cmd.exe"); Reg.Gravar(c + @"\command", "", "cmd.exe /s /k pushd \"%V\""); } }
    }

    /// <summary>Palavras que abrem programas pelo Executar (Win+R).</summary>
    public static class ComandosDoExecutar {
        const string Chave = @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\", Marca = "AltitudeOptimizer";

        public static Dictionary<string, string> Lista
        {
            get
            {
                Dictionary<string, string> d = new Dictionary<string, string>(); using (RegistryKey b = Reg.Base("HKLM")) using (RegistryKey k = b.OpenSubKey(Chave.Substring(5).TrimEnd('\\')))
                    foreach (string n in k.GetSubKeyNames()) using (RegistryKey s = k.OpenSubKey(n)) if (s != null && s.GetValue(Marca) != null) d[Path.GetFileNameWithoutExtension(n)] = s.GetValue("") as string;
                return d;
            }
        }

        /// <summary>Verdadeiro se a palavra já é de um programa instalado, que não pode ser trocada.</summary>
        public static bool DeOutro(string palavra) { return Reg.Existe(Chave + palavra + ".exe") && Reg.Ler(Chave + palavra + ".exe", Marca) == null; }
        public static void Criar(string palavra, string programa) { string c = Chave + palavra + ".exe"; Reg.Gravar(c, "", programa); Reg.Gravar(c, "Path", Path.GetDirectoryName(programa)); Reg.Gravar(c, Marca, 1); }
        public static void Excluir(string palavra) { if (!DeOutro(palavra)) Reg.ApagarChave(Chave + palavra + ".exe"); }
    }

    /// <summary>PATH do PC inteiro.</summary>
    public static class CaminhoDoSistema {
        const string Chave = @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment";

        public static List<string> Pastas
        {
            // Sem expandir: %SystemRoot% precisa continuar escrito assim.
            get { using (RegistryKey b = Reg.Base("HKLM")) using (RegistryKey k = b.OpenSubKey(Chave)) return ((k.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames) as string) ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList(); }
            set
            {
                if (value.Count == 0) throw new InvalidOperationException(Idioma.T("O PATH não pode ficar vazio.", "PATH cannot be empty."));
                using (RegistryKey b = Reg.Base("HKLM")) using (RegistryKey k = b.OpenSubKey(Chave, true)) k.SetValue("Path", string.Join(";", value), RegistryValueKind.ExpandString);
                IntPtr r; SendMessageTimeout(new IntPtr(0xFFFF), 0x1A, IntPtr.Zero, "Environment", 2, 3000, out r);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, string l, uint f, uint ms, out IntPtr r);
    }
}
