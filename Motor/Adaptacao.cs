// Liga o motor original do Optimizer (GPL-3.0) à interface nova.
// Substitui as classes do projeto original que dependiam de Windows Forms.
using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Optimizer {
    internal static class Program {
        internal static readonly float Major = 1;
        internal static readonly float Minor = 0;
        internal static bool EXPERIMENTAL_BUILD = false;
        internal static bool UNSAFE_MODE = false;
        internal static bool SILENT_MODE = false;
        internal static Mutex MUTEX;

        internal static string GetCurrentVersionTostring() { return "1.0"; }
    }

    internal static class OptionsHelper {
        internal sealed class Opcoes {
            public string InternalDNS { get; set; }
        }

        internal static readonly Opcoes CurrentOptions = new Opcoes { InternalDNS = Constants.INTERNAL_DNS };

        internal static void SaveSettings() { }

        internal static object TranslationList(string chave)
        {
            return Altitude.Idioma.T("O arquivo hosts está em uso ou protegido. Tente de novo em alguns segundos.",
                "The hosts file is in use or locked. Try again in a few seconds.");
        }
    }

    internal static class FluentMessageBox {
        internal static DialogResult Show(string texto, string titulo, MessageBoxButtons botoes, MessageBoxIcon icone)
        {
            Altitude.Avisos.Mostrar(texto, true);
            return DialogResult.OK;
        }
    }
}

namespace Optimizer.Properties {
    /// <summary>Scripts e arquivos de registro embutidos no executável.</summary>
    internal static class Resources {
        static byte[] Bytes(string nome)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("script." + nome))
            {
                if (s == null) throw new FileNotFoundException("Recurso ausente: " + nome);
                using (MemoryStream m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
            }
        }

        static string Texto(string nome)
        {
            using (StreamReader r = new StreamReader(new MemoryStream(Bytes(nome)), Encoding.UTF8, true)) return r.ReadToEnd();
        }

        internal static byte[] hosts { get { return Bytes("hosts"); } }
        internal static string DesktopShortcuts { get { return Texto("DesktopShortcuts.reg"); } }
        internal static string SystemShortcuts { get { return Texto("SystemShortcuts.reg"); } }
        internal static string PowerMenu { get { return Texto("PowerMenu.reg"); } }
        internal static string SystemTools { get { return Texto("SystemTools.reg"); } }
        internal static string WindowsApps { get { return Texto("WindowsApps.reg"); } }
        internal static string InstallTakeOwnership { get { return Texto("InstallTakeOwnership.reg"); } }
        internal static string RemoveTakeOwnership { get { return Texto("RemoveTakeOwnership.reg"); } }
        internal static string DisableOfficeTelemetryTasks { get { return Texto("DisableOfficeTelemetryTasks.bat"); } }
        internal static string DisableOfficeTelemetry { get { return Texto("DisableOfficeTelemetry.reg"); } }
        internal static string EnableOfficeTelemetryTasks { get { return Texto("EnableOfficeTelemetryTasks.bat"); } }
        internal static string EnableOfficeTelemetry { get { return Texto("EnableOfficeTelemetry.reg"); } }
        internal static string DisableTelemetryTasks { get { return Texto("DisableTelemetryTasks.bat"); } }
        internal static string EnableTelemetryTasks { get { return Texto("EnableTelemetryTasks.bat"); } }
        internal static string DisableXboxTasks { get { return Texto("DisableXboxTasks.bat"); } }
        internal static string EnableXboxTasks { get { return Texto("EnableXboxTasks.bat"); } }
        internal static byte[] OneDrive_Uninstaller { get { return Bytes("OneDrive_Uninstaller.bin"); } }
        internal static string GPEditEnablerInHome { get { return Texto("GPEditEnablerInHome.bat"); } }
        internal static string AddOpenWithCMD { get { return Texto("AddOpenWithCMD.reg"); } }
        internal static string RestoreClassicPhotoViewer { get { return Texto("RestoreClassicPhotoViewer.reg"); } }
        internal static string DisableClassicPhotoViewer { get { return Texto("DisableClassicPhotoViewer.reg"); } }
    }
}
