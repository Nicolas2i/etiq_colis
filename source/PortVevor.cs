// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// Trouve le port Bluetooth de l'imprimante et règle Windows dessus. Sert à l'application et à l'installeur
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

public static class PortVevor
{
    public const string Modele = "Y428";
    public static RegistryKey Racine = Registry.LocalMachine; // changée seulement par les essais

    // Ce que la dernière recherche a vu, sans adresse ni nom d'appareil
    public static string Trace = "";

    static IEnumerable<string> Sous(string chemin)
    {
        using (RegistryKey k = Racine.OpenSubKey(chemin)) return k == null ? new string[0] : k.GetSubKeyNames();
    }

    static object Valeur(string chemin, string nom)
    {
        using (RegistryKey k = Racine.OpenSubKey(chemin)) return k == null ? null : k.GetValue(nom);
    }

    static bool EstVevor(object nom)
    {
        byte[] octets = nom as byte[];
        string t = octets != null ? Encoding.UTF8.GetString(octets) : nom as string;
        return t != null && t.TrimStart().StartsWith(Modele, StringComparison.OrdinalIgnoreCase);
    }

    // Tous les ports COM présents dans Windows, dans l'ordre
    public static string[] Ports()
    {
        using (RegistryKey k = Racine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM"))
            return k == null ? new string[0] : k.GetValueNames().Select(n => k.GetValue(n) as string ?? "").Where(p => p != "").OrderBy(p => p.Length).ThenBy(p => p).ToArray();
    }

    // Port sortant de la Vevor, null s'il n'existe pas. couplee : elle est vraiment dans les appareils Bluetooth de Windows
    public static string Trouver(out bool couplee)
    {
        const string enumeration = @"SYSTEM\CurrentControlSet\Enum\BTHENUM", appareils = @"SYSTEM\CurrentControlSet\Services\BTHPORT\Parameters\Devices";
        HashSet<string> presents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (RegistryKey k = Racine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM"))
            if (k != null) foreach (string n in k.GetValueNames()) presents.Add(k.GetValue(n) as string ?? "");

        // Le nom est écrit à deux endroits, pas toujours au même moment. Le premier reste même après un retrait : il ne prouve pas le couplage
        int nomsA = 0, nomsB = 0;
        List<string> vevor = new List<string>();
        couplee = false;
        foreach (string cle in Sous(enumeration).Where(n => n.StartsWith("Dev_", StringComparison.OrdinalIgnoreCase)))
        {
            string mac = cle.Substring(4);
            bool a = EstVevor(Valeur(appareils + "\\" + mac, "Name")) || EstVevor(Valeur(appareils + "\\" + mac, "FriendlyName"));
            bool b = Sous(enumeration + "\\" + cle).Any(i => EstVevor(Valeur(enumeration + "\\" + cle + "\\" + i, "FriendlyName")));
            if (a) nomsA++;
            if (b) nomsB++;
            if (a || b) { couplee = true; vevor.Add(mac); }
        }

        int liens = 0;
        string absent = "", trouve = null;
        foreach (string service in Sous(enumeration).Where(n => n.StartsWith("{00001101-", StringComparison.OrdinalIgnoreCase)))
            foreach (string lien in Sous(enumeration + "\\" + service).Where(l => vevor.Any(m => l.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0)))
            {
                liens++;
                string chemin = enumeration + "\\" + service + "\\" + lien, port = Valeur(chemin + @"\Device Parameters", "PortName") as string;
                if (string.IsNullOrEmpty(port))
                {
                    Match m = Regex.Match(Valeur(chemin, "FriendlyName") as string ?? "", @"\((COM\d+)\)");
                    port = m.Success ? m.Groups[1].Value : "";
                }
                if (port != "" && presents.Contains(port)) trouve = trouve ?? port; else absent += " " + (port == "" ? "?" : port);
            }
        Trace = "noms " + nomsA + "/" + nomsB + ", liens " + liens + ", ports " + string.Join(" ", presents) + (absent == "" ? "" : ", absent" + absent) + ", trouve " + (trouve ?? "aucun");
        return trouve;
    }

    // Juste après l'ajout, Windows met quelques secondes à tout écrire. Hors de la fenêtre
    public static string Attendre(int secondes, out bool couplee)
    {
        DateTime fin = DateTime.Now.AddSeconds(secondes);
        string port;
        while ((port = Trouver(out couplee)) == null && couplee && DateTime.Now < fin) Thread.Sleep(500);
        return port;
    }

    static readonly Guid Serie = new Guid("00001101-0000-1000-8000-00805F9B34FB");

    [StructLayout(LayoutKind.Sequential)]
    struct Recherche { public int Taille, Authentifies, Connus, Inconnus, Connectes, Chercher; public byte Duree; public IntPtr Radio; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Appareil
    {
        public int Taille; public ulong Adresse; public uint Classe; public int Connecte, Connu, Authentifie;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)] public ushort[] Dates;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string Nom;
    }

    [DllImport("bthprops.cpl", SetLastError = true)] static extern IntPtr BluetoothFindFirstDevice(ref Recherche r, ref Appareil a);
    [DllImport("bthprops.cpl", SetLastError = true)] static extern bool BluetoothFindNextDevice(IntPtr h, ref Appareil a);
    [DllImport("bthprops.cpl")] static extern bool BluetoothFindDeviceClose(IntPtr h);
    [DllImport("bthprops.cpl")] static extern int BluetoothSetServiceState(IntPtr radio, ref Appareil a, ref Guid service, int etat);
    [DllImport("bthprops.cpl")] static extern int BluetoothEnumerateInstalledServices(IntPtr radio, ref Appareil a, ref int nombre, [Out] Guid[] services);

    static T SurImprimante<T>(T sinon, Func<IntPtr, Appareil, T> action)
    {
        uint taille = 4;
        IntPtr radio, r = BluetoothFindFirstRadio(ref taille, out radio);
        if (r == IntPtr.Zero) return sinon;
        try
        {
            Recherche q = new Recherche { Taille = Marshal.SizeOf(typeof(Recherche)), Authentifies = 1, Connus = 1, Radio = radio };
            Appareil a = new Appareil { Taille = Marshal.SizeOf(typeof(Appareil)) };
            IntPtr h = BluetoothFindFirstDevice(ref q, ref a);
            if (h == IntPtr.Zero) return sinon;
            try
            {
                do if (EstVevor(a.Nom)) return action(radio, a);
                while (BluetoothFindNextDevice(h, ref a));
                return sinon;
            }
            finally { BluetoothFindDeviceClose(h); }
        }
        finally { CloseHandle(radio); BluetoothFindRadioClose(r); }
    }

    // Lecture seule : le port série de l'imprimante est-il activé dans Windows ?
    public static bool SerieActive()
    {
        return SurImprimante(false, (radio, a) =>
        {
            int n = 64;
            Guid[] g = new Guid[n];
            return BluetoothEnumerateInstalledServices(radio, ref a, ref n, g) == 0 && g.Take(n).Contains(Serie);
        });
    }

    // Windows ajoute parfois l'imprimante sans son port sortant (seul un port entrant, inutile ici, apparaît). On le lui demande,
    // comme la case « Port série » des propriétés de l'appareil. 0 : accepté, -1 : imprimante absente, sinon code d'erreur de Windows
    public static int Activer()
    {
        int code = SurImprimante(-1, (radio, a) => { Guid g = Serie; return BluetoothSetServiceState(radio, ref a, ref g, 1); });
        Trace += ", port demande : " + code;
        return code;
    }

    // Attend le port et, s'il ne vient pas, le demande. Hors de la fenêtre, jusqu'à 40 secondes
    public static string Obtenir(out bool couplee)
    {
        string port = Attendre(6, out couplee), avant = "";
        for (int i = 0; port == null && couplee && i < 2; i++)
        {
            Activer();
            avant = Trace;
            port = Attendre(12, out couplee);
        }
        if (avant != "") Trace = avant + " | " + Trace;
        return port;
    }

    // Branchée en USB, l'imprimante n'annonce pas son port série en Bluetooth : Windows ne peut alors pas le créer
    public static bool Cable()
    {
        const string filtre = @"USB\VID_5958&PID_0428";
        const uint presents = 0x101; // de cette sorte, et branchés en ce moment
        int n;
        if (CM_Get_Device_ID_List_Size(out n, filtre, presents) != 0 || n < 2) return false;
        char[] liste = new char[n];
        return CM_Get_Device_ID_List(filtre, liste, n, presents) == 0 && liste[0] != '\0';
    }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_Device_ID_List_SizeW")] static extern int CM_Get_Device_ID_List_Size(out int n, string filtre, uint options);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_Device_ID_ListW")] static extern int CM_Get_Device_ID_List(string filtre, [Out] char[] liste, int n, uint options);

    // Port de la Vevor quand elle est sur le câble (« USB001 »), null si elle n'y a jamais été branchée
    public static string PortUsb()
    {
        const string classe = @"SYSTEM\CurrentControlSet\Control\DeviceClasses\{28d78fad-5a12-11d1-ae5b-0000f803a8c2}";
        foreach (string a in Sous(classe).Where(n => n.IndexOf("VID_5958&PID_0428", StringComparison.OrdinalIgnoreCase) >= 0))
        {
            object numero = Valeur(classe + "\\" + a + @"\#\Device Parameters", "Port Number");
            if (numero is int) return "USB" + ((int)numero).ToString("000");
        }
        return null;
    }

    // Port sur lequel l'imprimante est réglée dans Windows
    public static string PortRegle(string imprimante)
    {
        return ((Valeur(@"SYSTEM\CurrentControlSet\Control\Print\Printers\" + imprimante, "Port") as string) ?? "").TrimEnd(':');
    }

    // Le Bluetooth de Windows est-il allumé ?
    public static bool Actif()
    {
        uint taille = 4;
        IntPtr radio, r = BluetoothFindFirstRadio(ref taille, out radio);
        if (r == IntPtr.Zero) return false;
        CloseHandle(radio);
        BluetoothFindRadioClose(r);
        return true;
    }

    [DllImport("bthprops.cpl", SetLastError = true)] static extern IntPtr BluetoothFindFirstRadio(ref uint parametres, out IntPtr radio);
    [DllImport("bthprops.cpl")] static extern bool BluetoothFindRadioClose(IntPtr recherche);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

    public static string Quote(string s) { return "'" + s.Replace("'", "''") + "'"; }

    // Crée le port s'il manque, puis règle l'imprimante dessus, ou l'ajoute si elle n'est pas dans Windows
    public static string Commande(string imprimante, string pilote, string port)
    {
        string n = Quote(imprimante), p = Quote(port.StartsWith("COM") ? port + ":" : port);
        return "if(-not (Get-PrinterPort -Name " + p + " -ErrorAction SilentlyContinue)){ Add-PrinterPort -Name " + p + " }; "
            + "if(Get-Printer -Name " + n + " -ErrorAction SilentlyContinue){ Set-Printer -Name " + n + " -PortName " + p + " } else { Add-Printer -Name " + n + " -DriverName " + Quote(pilote) + " -PortName " + p + " }; "
            // restée « hors connexion » si le câble USB était débranché
            + "rundll32.exe printui.dll,PrintUIEntry /Xs /q /n '\"" + imprimante.Replace("'", "''") + "\"' attributes -WorkOffline | Out-Null";
    }

    // Sans droits d'abord ; Windows ne demande l'autorisation que si c'est nécessaire
    public static bool Reparer(string commande) { return Executer(commande, false) || Executer(commande, true); }

    static bool Executer(string commande, bool admin)
    {
        string script = "$ErrorActionPreference='Stop'; try { " + commande + "; exit 0 } catch { exit 1 }";
        ProcessStartInfo i = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
            "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(script)));
        i.WindowStyle = ProcessWindowStyle.Hidden;
        if (admin) i.Verb = "runas"; else { i.UseShellExecute = false; i.CreateNoWindow = true; }
        try
        {
            using (Process p = Process.Start(i)) return p.WaitForExit(60000) && p.ExitCode == 0;
        }
        catch (Win32Exception) { return false; } // autorisation refusée
    }
}
