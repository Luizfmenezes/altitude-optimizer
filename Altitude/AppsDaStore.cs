// Altitude Optimizer. Lista, remove e traz de volta os apps da Microsoft Store.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Xml;

namespace Altitude {
    public sealed class AppDaStore {
        /// <summary>Nome do pacote, como Microsoft.WindowsCalculator.</summary>
        public string Id;
        public string NomeCompleto, Pasta, Titulo;
        public bool Removivel;
        /// <summary>Imagem do app, ou nulo.</summary>
        public byte[] Figura;
    }

    public static class AppsDaStore {
        /// <summary>Sem estes, não dá para instalar mais nada nem ver a proteção do PC.</summary>
        static readonly string[] Necessarios = { "Microsoft.DesktopAppInstaller", "Microsoft.WindowsStore", "Microsoft.StorePurchaseApp", "Microsoft.SecHealthUI" };

        static int PowerShell(string script, out string saida, int segundos = 300)
        {
            string s = "$ProgressPreference='SilentlyContinue';[Console]::OutputEncoding=[Text.Encoding]::UTF8;" + script;
            return Sistema.Rodar("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(s)), out saida, segundos, Encoding.UTF8);
        }

        public static List<AppDaStore> Listar()
        {
            string s; PowerShell("ConvertTo-Json -Compress -InputObject @(Get-AppxPackage | Where-Object { -not $_.IsFramework -and -not $_.IsResourcePackage } | ForEach-Object { @{ n=$_.Name; c=$_.PackageFullName; p=$_.InstallLocation; r=-not $_.NonRemovable } })", out s);
            int i = s.IndexOf('['); if (i < 0) throw new InvalidOperationException(Idioma.T("O Windows não listou os apps.", "Windows did not list the apps."));
            List<AppDaStore> l = new List<AppDaStore>();
            foreach (Dictionary<string, object> x in new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<List<Dictionary<string, object>>>(s.Substring(i, s.LastIndexOf(']') - i + 1)))
            {
                AppDaStore a = new AppDaStore { Id = x["n"] as string, NomeCompleto = x["c"] as string, Pasta = x["p"] as string, Removivel = x["r"] is bool && (bool)x["r"] };
                a.Removivel &= !Necessarios.Contains(a.Id, StringComparer.OrdinalIgnoreCase); Detalhes(a); l.Add(a);
            }
            return l;
        }

        /// <summary>Nome e imagem ficam no manifesto do pacote.</summary>
        static void Detalhes(AppDaStore a)
        {
            a.Titulo = a.Id; string f = string.IsNullOrEmpty(a.Pasta) ? null : Path.Combine(a.Pasta, "AppxManifest.xml");
            try
            {
                if (f == null || !File.Exists(f)) return;
                XmlDocument d = new XmlDocument { XmlResolver = null }; d.Load(f);
                XmlNode nome = d.SelectSingleNode("/*[local-name()='Package']/*[local-name()='Properties']/*[local-name()='DisplayName']"), logo = d.SelectSingleNode("/*[local-name()='Package']/*[local-name()='Properties']/*[local-name()='Logo']");
                string t = nome == null ? null : Traduzir(a, nome.InnerText.Trim()); if (!string.IsNullOrWhiteSpace(t)) a.Titulo = t;
                // O logotipo do pacote pode não existir no disco; aí vale o ícone do menu Iniciar.
                XmlNode icone = d.SelectSingleNode("//*[local-name()='VisualElements']/@Square44x44Logo"); string i = logo == null ? null : Imagem(Path.Combine(a.Pasta, logo.InnerText.Trim()));
                if (i == null && icone != null) i = Imagem(Path.Combine(a.Pasta, icone.Value.Trim())); if (i != null) a.Figura = File.ReadAllBytes(i);
            }
            catch (Exception ex) { Log.Erro("AppsDaStore." + a.Id, ex.Message, null); }
        }

        /// <summary>"ms-resource:Nome" aponta para o texto no idioma do Windows, dentro do pacote.</summary>
        static string Traduzir(AppDaStore a, string t)
        {
            const string p = "ms-resource:"; if (!t.StartsWith(p, StringComparison.OrdinalIgnoreCase)) return t;
            string r = t.Substring(p.Length); string[] formas = r.StartsWith("//") ? new[] { p + r } : new[] { p + "//" + a.Id + "/Resources/" + r.TrimStart('/'), p + "//" + a.Id + "/" + r.TrimStart('/') };
            foreach (string u in formas) { StringBuilder b = new StringBuilder(512); if (SHLoadIndirectString("@{" + a.NomeCompleto + "?" + u + "}", b, b.Capacity, IntPtr.Zero) == 0 && b.Length > 0) return b.ToString(); }
            return null;
        }

        /// <summary>Logo.png pode existir só como Logo.scale-100.png e outras variações.</summary>
        static string Imagem(string f)
        {
            if (File.Exists(f)) return f; string pasta = Path.GetDirectoryName(f); if (!Directory.Exists(pasta)) return null;
            return Directory.GetFiles(pasta, Path.GetFileNameWithoutExtension(f) + ".*" + Path.GetExtension(f)).Where(x => x.IndexOf("contrast", StringComparison.OrdinalIgnoreCase) < 0)
                .OrderBy(x => { Match m = Regex.Match(x, @"(scale|targetsize)-(\d+)"); return !m.Success ? 1000 : Math.Abs(int.Parse(m.Groups[2].Value) - (m.Groups[1].Value == "scale" ? 150 : 48)); }).FirstOrDefault();
        }

        public static bool Remover(AppDaStore a)
        {
            string s, n = a.NomeCompleto.Replace("'", "''"); int r = PowerShell("try { Remove-AppxPackage -Package '" + n + "' -ErrorAction Stop; exit 0 } catch { Write-Output $_.Exception.Message; exit 1 }", out s);
            if (r != 0) Log.Erro("AppsDaStore.Remover", a.Id + ": " + s.Trim(), null); return r == 0;
        }

        /// <summary>Registra de novo os apps que ainda estão no disco. Falso se algum que deveria voltar não voltou.</summary>
        public static bool Restaurar()
        {
            // Pacotes com versão mais nova ou em uso recusam o registro, e isso é normal: só conta o que continua faltando.
            string s; PowerShell("$antes=@(Get-AppxPackage | ForEach-Object Name); $f=0; Get-AppxPackage -AllUsers | Where-Object { -not $_.IsFramework -and $_.InstallLocation -and $antes -notcontains $_.Name } | ForEach-Object { try { Add-AppxPackage -DisableDevelopmentMode -Register (Join-Path $_.InstallLocation 'AppXManifest.xml') -ErrorAction Stop } catch { $f++ } }; Write-Output \"falhas=$f\"", out s, 900);
            Match m = Regex.Match(s, @"falhas=(\d+)"); return m.Success && m.Groups[1].Value == "0";
        }

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int SHLoadIndirectString(string origem, StringBuilder saida, int tamanho, IntPtr reservado);
    }
}
