// Altitude Optimizer. Lê as peças do PC pelo WMI.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Altitude {
    public sealed class Peca { public string Nome; public List<string> Detalhes = new List<string>(); }
    public sealed class GrupoDePecas { public string Nome; public List<Peca> Pecas = new List<Peca>(); }

    public static class PecasDoPc {
        static readonly Dictionary<int, string> Ddr = new Dictionary<int, string> { { 20, "DDR" }, { 21, "DDR2" }, { 24, "DDR3" }, { 26, "DDR4" }, { 30, "LPDDR4" }, { 34, "DDR5" }, { 35, "LPDDR5" } };

        static List<ManagementObject> Wmi(string consulta, string escopo = @"root\cimv2") { using (ManagementObjectSearcher b = new ManagementObjectSearcher(escopo, consulta)) return b.Get().Cast<ManagementObject>().ToList(); }
        static string T(ManagementBaseObject o, string p) { object v = o == null ? null : o[p]; return v == null ? "" : v.ToString().Trim(); }
        static long N(ManagementBaseObject o, string p) { object v = o[p]; return v == null ? 0 : Convert.ToInt64(v); }

        public static string Tamanho(long b) { double g = b / 1073741824.0; return g >= 1 ? g.ToString("0.#", Idioma.Cultura) + " GB" : (b / 1048576.0).ToString("0.#", Idioma.Cultura) + " MB"; }
        static Peca P(string nome, params string[] d) { return new Peca { Nome = string.IsNullOrWhiteSpace(nome) ? "?" : nome.Trim(), Detalhes = d.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToList() }; }
        static string Se(string antes, string valor) { return string.IsNullOrWhiteSpace(valor) ? "" : antes + valor; }

        public static List<GrupoDePecas> Ler()
        {
            List<GrupoDePecas> r = new List<GrupoDePecas>();
            Action<string, string, Func<IEnumerable<Peca>>> g = (pt, en, f) => { try { GrupoDePecas x = new GrupoDePecas { Nome = Idioma.T(pt, en), Pecas = f().ToList() }; if (x.Pecas.Count > 0) r.Add(x); } catch (Exception ex) { Log.Erro("PecasDoPc." + en, ex.Message, ex.StackTrace); } };
            g("Processador", "Processor", () => Wmi("SELECT * FROM Win32_Processor").Select(c => P(T(c, "Name"), N(c, "NumberOfCores") + Idioma.T(" núcleos, ", " cores, ") + N(c, "NumberOfLogicalProcessors") + " threads", "Cache L2 " + N(c, "L2CacheSize") / 1024 + " MB, L3 " + N(c, "L3CacheSize") / 1024 + " MB")));
            g("Memória", "Memory", Memoria);
            g("Placa de vídeo", "Graphics", () => Wmi("SELECT * FROM Win32_VideoController").Select(v => { long m = MemoriaDeVideo(T(v, "Name")); return P(T(v, "Name"), m > 0 ? Idioma.T("Memória ", "Memory ") + Tamanho(m) : "", Se("Driver ", T(v, "DriverVersion")), N(v, "CurrentHorizontalResolution") > 0 ? N(v, "CurrentHorizontalResolution") + " × " + N(v, "CurrentVerticalResolution") + ", " + N(v, "CurrentRefreshRate") + " Hz" : ""); }));
            g("Placa-mãe e BIOS", "Motherboard and BIOS", () => { ManagementObject b = Wmi("SELECT * FROM Win32_BIOS").FirstOrDefault(); return Wmi("SELECT * FROM Win32_BaseBoard").Select(m => P(T(m, "Manufacturer") + " " + T(m, "Product"), "BIOS " + T(b, "SMBIOSBIOSVersion") + Data(b, "ReleaseDate"))); });
            g("Discos", "Drives", () => Wmi("SELECT * FROM MSFT_PhysicalDisk", @"root\Microsoft\Windows\Storage").Select(d => P(T(d, "FriendlyName"), Tamanho(N(d, "Size")) + ", " + Tipo(d), Idioma.T("Saúde: ", "Health: ") + Saude(N(d, "HealthStatus")))));
            g("Partições", "Volumes", () => DriveInfo.GetDrives().Where(d => d.IsReady).Select(d => P((d.Name.TrimEnd('\\') + " " + d.VolumeLabel).Trim(), Tamanho(d.AvailableFreeSpace) + Idioma.T(" livres de ", " free of ") + Tamanho(d.TotalSize) + ", " + d.DriveFormat)));
            g("Rede", "Network", () => Wmi("SELECT * FROM Win32_NetworkAdapter WHERE PhysicalAdapter=TRUE").Where(n => !T(n, "PNPDeviceID").StartsWith("ROOT\\", StringComparison.OrdinalIgnoreCase)).Select(n => P(T(n, "Name"), T(n, "NetConnectionID"), Se("MAC ", T(n, "MACAddress")))));
            g("Áudio", "Audio", () => Wmi("SELECT * FROM Win32_SoundDevice").Select(a => P(T(a, "Name"), T(a, "Manufacturer"))));
            g("Teclado e mouse", "Keyboard and mouse", () => Wmi("SELECT Name, Manufacturer FROM Win32_PointingDevice").Concat(Wmi("SELECT Name, Description FROM Win32_Keyboard")).Select(x => P(T(x, "Name"))).GroupBy(p => p.Nome).Select(p => p.First()));
            return r;
        }

        static bool? _ssd;
        /// <summary>O disco do Windows é SSD. Na dúvida, falso.</summary>
        public static bool WindowsEmSsd
        {
            get
            {
                if (_ssd.HasValue) return _ssd.Value; const string e = @"root\Microsoft\Windows\Storage";
                try
                {
                    int letra = char.ToUpperInvariant(Environment.SystemDirectory[0]); ManagementObject p = Wmi("SELECT DiskNumber, DriveLetter FROM MSFT_Partition", e).FirstOrDefault(x => x["DriveLetter"] != null && Convert.ToInt32(x["DriveLetter"]) == letra);
                    ManagementObject d = p == null ? null : Wmi("SELECT DeviceId, MediaType, BusType FROM MSFT_PhysicalDisk", e).FirstOrDefault(x => T(x, "DeviceId") == T(p, "DiskNumber")); _ssd = d != null && (N(d, "MediaType") == 4 || N(d, "BusType") == 17);
                }
                catch (Exception ex) { Log.Erro("PecasDoPc.WindowsEmSsd", ex.Message, null); _ssd = false; }
                return _ssd.Value;
            }
        }

        static IEnumerable<Peca> Memoria()
        {
            foreach (ManagementObject m in Wmi("SELECT * FROM Win32_PhysicalMemory"))
            {
                string t; Ddr.TryGetValue((int)N(m, "SMBIOSMemoryType"), out t); long v = N(m, "ConfiguredClockSpeed"); if (v == 0) v = N(m, "Speed"); string fab = T(m, "Manufacturer");
                yield return P(Tamanho(N(m, "Capacity")) + " " + t + (v > 0 ? " " + v + " MT/s" : ""), ((fab == "Unknown" ? "" : fab) + " " + T(m, "PartNumber")).Trim(), T(m, "DeviceLocator"));
            }
            foreach (ManagementObject o in Wmi("SELECT TotalVirtualMemorySize, FreeVirtualMemory FROM Win32_OperatingSystem"))
                yield return P(Idioma.T("Memória virtual", "Virtual memory"), Idioma.T("Total ", "Total ") + Tamanho(N(o, "TotalVirtualMemorySize") << 10) + Idioma.T(", em uso ", ", in use ") + Tamanho(N(o, "TotalVirtualMemorySize") - N(o, "FreeVirtualMemory") << 10));
        }

        static string Data(ManagementBaseObject o, string p) { try { string v = T(o, p); return v.Length == 0 ? "" : Idioma.T(", de ", ", from ") + ManagementDateTimeConverter.ToDateTime(v).ToString("d", Idioma.Cultura); } catch { return ""; } }
        static string Tipo(ManagementBaseObject d) { long b = N(d, "BusType"), m = N(d, "MediaType"); return b == 17 ? "SSD NVMe" : m == 4 ? "SSD" : m == 3 ? "HDD" : b == 7 ? "USB" : Idioma.T("tipo não informado", "type not reported"); }
        static string Saude(long s) { return s == 0 ? Idioma.T("boa", "good") : s == 1 ? Idioma.T("atenção, faça backup", "warning, back up now") : s == 2 ? Idioma.T("ruim, faça backup", "bad, back up now") : Idioma.T("não informada", "not reported"); }

        /// <summary>O WMI para em 4 GB; o valor certo está no registro do driver.</summary>
        static long MemoriaDeVideo(string nome)
        {
            using (RegistryKey b = Reg.Base("HKLM")) using (RegistryKey k = b.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                if (k != null) foreach (string n in k.GetSubKeyNames().Where(x => Regex.IsMatch(x, @"^\d{4}$")))
                    using (RegistryKey s = k.OpenSubKey(n)) if (s != null && nome.Equals(s.GetValue("DriverDesc") as string, StringComparison.OrdinalIgnoreCase)) { object v = s.GetValue("HardwareInformation.qwMemorySize"); if (v is long) return (long)v; }
            return 0;
        }
    }
}
