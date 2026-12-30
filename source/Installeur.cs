// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// Installeur d'Etiq_Colis. Le même code sert deux fois (voir fabriquer_installeur.cmd) :
//   Installer_Etiq_Colis.exe : contient l'application, la notice, la licence, le code source, le désinstalleur et deux étiquettes d'exemple ; le pilote est téléchargé chez VEVOR ou choisi sur le PC
//   Installer_Etiq_Colis_complet.exe : le même avec le pilote et le manuel de VEVOR, à ne pas diffuser
//   Desinstaller.exe : sans contenu, il retire l'application
// Options : /silencieux ; /miseajour=NUMERO (lancé par l'application : attend sa fermeture, la remplace et la rouvre) ; /toutsupprimer (désinstallation avec les données) ; /essai=DOSSIER (rien n'est touché hors de ce dossier, sauf une clé « _essai » ; son version.txt remplace celui d'Internet) ; /sanspilote (essai seulement : fait comme si le pilote manquait)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

[assembly: AssemblyTitle("Installation d'Etiq_Colis")]

static class Installeur
{
    const string Exe = "Etiq_Colis.exe", Retrait = "Desinstaller.exe", Raccourci = "Etiq_Colis.lnk", Copies = "sauvegardes", Source = "source\\";
    const string AncienExe = "Etiquettes.exe", AncienRaccourci = "Etiquettes Vevor.lnk"; // noms utilisés jusqu'à la 1.6.0
    static readonly string[] Donnees = { "etiquettes.xlsx", "formats.txt", "apparence.txt", "langue.txt", "expediteur.txt", "retrouver.log", "maj.txt" };

    const string Pilote = "pilote_vevor.exe", NomPilote = "VEVOR Y428BT", Fabricant = "厦门印向未来科技有限公司", ExempleTest = "exemples\\colis_test_100x150.pdf";
    static readonly string[] Exemples = { "exemples\\colis_test_A4.pdf", ExempleTest };

    // Tout ce que contient l'installeur, sauf le logo de ses propres fenêtres et le pilote ; « source\ » et « exemples\ » sont des sous-dossiers
    static string[] Programme() { return Assembly.GetExecutingAssembly().GetManifestResourceNames().Where(n => n != "logo.png" && n != Pilote).ToArray(); }

    static readonly bool Fr = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr";
    static string essai, dossier, bureau, menu, cle;
    static bool silencieux, sansPilote, essaiCable = false, essaiAjoutee;
    static string[] essaiPorts = { }; // essaiAjoutee : dans un essai, fait comme si l'imprimante venait d'être ajoutée

    static string T(string fr, string en) { return Fr ? fr : en; }
    const string Nom = "Etiq_Colis";
    static Stream Contenu(string nom) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(nom); }

    [STAThread]
    static int Main(string[] args)
    {
        essai = args.Where(a => a.StartsWith("/essai=")).Select(a => Path.GetFullPath(a.Substring(7))).FirstOrDefault();
        silencieux = args.Contains("/silencieux");
        sansPilote = args.Contains("/sanspilote");
        dossier = essai != null ? Path.Combine(essai, "app") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Etiquettes_Vevor");
        bureau = essai != null ? Path.Combine(essai, "Bureau") : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        menu = essai != null ? Path.Combine(essai, "Menu") : Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        cle = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\EtiquettesVevor" + (essai != null ? "_essai" : "");
        bool installe = Contenu(Exe) != null;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (essai != null && File.Exists(Path.Combine(essai, "version.txt"))) { Reseau.Essai = true; Reseau.Adresse = new Uri(Path.Combine(essai, "version.txt")).AbsoluteUri; }
        string maj = args.Where(a => a.StartsWith("/miseajour=")).Select(a => a.Substring(11)).FirstOrDefault();
        if (maj != null && installe) return MettreAJour(int.Parse(maj));
        try
        {
            if (!silencieux) { Application.Run(installe ? FenetreInstaller() : FenetreRetirer()); return 0; }
            if (installe) Installer(true, true); else Retirer(args.Contains("/toutsupprimer"));
            return 0;
        }
        catch (Exception ex)
        {
            if (silencieux) Console.Error.WriteLine(ex.Message); else Alerte(ex.Message);
            return 1;
        }
    }

    // Remplace l'application qui vient de lancer cet installeur, puis la rouvre, même si le remplacement a échoué
    static int MettreAJour(int numero)
    {
        int code = 0;
        try
        {
            try { using (Process p = Process.GetProcessById(numero)) p.WaitForExit(30000); }
            catch (ArgumentException) { } // déjà fermée
            Installer(false, false);
        }
        catch (Exception ex)
        {
            code = 1;
            Alerte(T("La mise à jour n'a pas pu être installée.\n\n", "The update could not be installed.\n\n") + ex.Message);
        }
        string exe = Path.Combine(dossier, Exe);
        if (File.Exists(exe)) Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = dossier });
        return code;
    }

    // ---------- installation ----------
    static void Installer(bool surBureau, bool reprendre)
    {
        VerifierFermee();
        Directory.CreateDirectory(dossier);
        string autre = AutreCopie();
        // tout est écrit à côté avant de remplacer : une installation coupée laisse l'ancienne version entière
        Directory.CreateDirectory(Path.Combine(dossier, Source));
        Directory.CreateDirectory(Path.Combine(dossier, "exemples"));
        foreach (string f in Programme())
            using (Stream s = Contenu(f))
            using (FileStream d = File.Create(Path.Combine(dossier, f + ".tmp"))) s.CopyTo(d);
        foreach (string f in Programme())
        {
            string cible = Path.Combine(dossier, f);
            File.Delete(cible);
            File.Move(cible + ".tmp", cible);
        }
        // jamais par-dessus des données déjà là
        if (reprendre && autre != null && !Donnees.Any(f => File.Exists(Path.Combine(dossier, f))))
            foreach (string f in Donnees.Where(f => File.Exists(Path.Combine(autre, f)))) File.Copy(Path.Combine(autre, f), Path.Combine(dossier, f));
        // l'ancien nom laisse la place au nouveau, ici et dans les raccourcis
        File.Delete(Path.Combine(dossier, AncienExe));
        Directory.CreateDirectory(menu);
        File.Delete(Path.Combine(menu, AncienRaccourci));
        string vieux = Path.Combine(bureau, AncienRaccourci), cible1 = Cible(vieux);
        if (cible1 != null && (surBureau || Path.GetDirectoryName(cible1).Equals(dossier, StringComparison.OrdinalIgnoreCase)) && cible1.EndsWith("\\" + AncienExe, StringComparison.OrdinalIgnoreCase)) File.Delete(vieux);

        Lier(Path.Combine(menu, Raccourci));
        if (surBureau) Lier(Path.Combine(bureau, Raccourci));
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(cle))
        {
            string retirer = "\"" + Path.Combine(dossier, Retrait) + "\"" + (essai != null ? " \"/essai=" + essai + "\"" : "");
            k.SetValue("DisplayName", Nom);
            k.SetValue("DisplayVersion", VersionContenue());
            k.SetValue("DisplayIcon", Path.Combine(dossier, Exe));
            k.SetValue("InstallLocation", dossier);
            k.SetValue("UninstallString", retirer);
            k.SetValue("QuietUninstallString", retirer + " /silencieux");
            k.SetValue("EstimatedSize", (int)(Programme().Sum(f => new FileInfo(Path.Combine(dossier, f)).Length) / 1024));
            k.SetValue("NoModify", 1);
            k.SetValue("NoRepair", 1);
        }
    }

    // lue une seule fois : Windows refuse de charger deux fois le même programme
    static string version;
    static string VersionContenue()
    {
        if (version != null) return version;
        using (Stream s = Contenu(Exe))
        using (MemoryStream m = new MemoryStream())
        {
            s.CopyTo(m);
            return version = Assembly.ReflectionOnlyLoad(m.ToArray()).GetName().Version.ToString(3);
        }
    }

    static void VerifierFermee()
    {
        try { foreach (string f in new[] { Exe, AncienExe }.Select(n => Path.Combine(dossier, n)).Where(File.Exists)) using (File.Open(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { } }
        catch (IOException) { throw new IOException(T("L'application est ouverte. Ferme-la, puis recommence.", "The app is open. Close it, then try again.")); }
    }

    // Copie utilisée jusque-là, trouvée par son raccourci du Bureau
    static string AutreCopie()
    {
        string cible = Cible(Path.Combine(bureau, Raccourci)) ?? Cible(Path.Combine(bureau, AncienRaccourci));
        if (cible == null || !new[] { Exe, AncienExe }.Contains(Path.GetFileName(cible), StringComparer.OrdinalIgnoreCase)) return null;
        string d = Path.GetDirectoryName(cible);
        return !d.Equals(dossier, StringComparison.OrdinalIgnoreCase) && Donnees.Any(f => File.Exists(Path.Combine(d, f))) ? d : null;
    }

    // ---------- désinstallation ----------
    static void Retirer(bool donnees)
    {
        // seulement là où le désinstalleur a été posé
        if (!Path.GetDirectoryName(Application.ExecutablePath).Equals(dossier, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(T("L'application n'est pas installée ici.", "The app is not installed here."));
        VerifierFermee();
        foreach (string f in new[] { Exe, "manuel_vevor.pdf", "notice_fr.pdf", "notice_en.pdf", "LICENCE.txt" }.Concat(Exemples.Where(f => Directory.Exists(Path.Combine(dossier, "exemples")))).Concat(donnees ? Donnees : new string[0])) File.Delete(Path.Combine(dossier, f));
        string source = Path.Combine(dossier, Source), copies = Path.Combine(dossier, Copies);
        if (Directory.Exists(source)) Directory.Delete(source, true);
        // le dossier des exemples reste si autre chose y a été rangé
        string ex = Path.Combine(dossier, "exemples");
        if (Directory.Exists(ex) && !Directory.EnumerateFileSystemEntries(ex).Any()) Directory.Delete(ex);
        if (donnees && Directory.Exists(copies))
        {
            foreach (string f in Directory.GetFiles(copies, "etiquettes_*.xlsx")) File.Delete(f);
            if (!Directory.EnumerateFileSystemEntries(copies).Any()) Directory.Delete(copies);
        }
        foreach (string r in new[] { Path.Combine(menu, Raccourci), Path.Combine(bureau, Raccourci) })
            if (Path.Combine(dossier, Exe).Equals(Cible(r), StringComparison.OrdinalIgnoreCase)) File.Delete(r);
        Registry.CurrentUser.DeleteSubKey(cle, false);
        // le désinstalleur s'efface après sa fermeture ; rmdir ne retire le dossier que s'il est vide
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del \"" + Path.Combine(dossier, Retrait) + "\" & rmdir \"" + dossier + "\"")
        { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
    }

    // ---------- pilote ----------
    static bool PiloteInstalle()
    {
        if (essai != null) return !sansPilote;
        using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Print\Environments\Windows x64\Drivers"))
            return k != null && k.GetSubKeyNames().Any(v => { using (RegistryKey n = k.OpenSubKey(v + "\\" + NomPilote)) return n != null; });
    }

    static string FichierTemp() { return Path.Combine(Path.GetTempPath(), "pilote_vevor_" + Guid.NewGuid().ToString("N") + ".exe"); }

    static void Effacer(string f) { try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

    // Pilote de l'installeur complet, sinon téléchargé chez VEVOR. Donne une copie dans le dossier temporaire
    static string ChercherPilote(Action<int> avance)
    {
        string f = FichierTemp();
        using (Stream s = Contenu(Pilote))
            if (s != null) { using (FileStream d = File.Create(f)) s.CopyTo(d); return f; }
        Exception erreur = null;
        foreach (string lien in Reseau.Liens("pilote"))
            try { Reseau.Telecharger(lien, f, 200000000, avance, null); return f; }
            catch (Exception ex) { erreur = ex; }
        throw erreur;
    }

    // Sur les clés USB et dans Téléchargements : le premier pilote signé par le fabricant connu, sinon null
    static string PiloteDejaLa()
    {
        List<string> lieux = essai != null ? new List<string> { Path.Combine(essai, "cle_usb") } : DriveInfo.GetDrives().Where(x => x.DriveType == DriveType.Removable && x.IsReady).Select(x => x.RootDirectory.FullName).ToList();
        if (essai == null) lieux.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
        return lieux.SelectMany(l => Programmes(l, 3)).FirstOrDefault(f => Signature.Valide(f) && Signature.Nom(f) == Fabricant);
    }

    static IEnumerable<string> Programmes(string d, int niveaux)
    {
        string[] fichiers = { }, dossiers = { };
        try { fichiers = Directory.GetFiles(d, "*.exe"); if (niveaux > 1) dossiers = Directory.GetDirectories(d); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return fichiers.Where(f => new[] { "driver", "pilote", "vevor", "y428" }.Any(m => Path.GetFileName(f).IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0)).Concat(dossiers.SelectMany(x => Programmes(x, niveaux - 1)));
    }

    // Une version plus récente est acceptée : c'est l'auteur du fichier qui compte, pas son contenu exact
    static bool PiloteAccepte(Form d, string f)
    {
        if (!Signature.Valide(f))
        {
            Alerte(T("Ce fichier n'a pas de signature valide : il est incomplet, modifié, ou ce n'est pas le pilote de VEVOR.\n\nPar sécurité, il n'est pas lancé.", "This file has no valid signature: it is incomplete, modified, or not the VEVOR driver.\n\nFor safety, it is not started."));
            return false;
        }
        string nom = Signature.Nom(f);
        return nom == Fabricant || MessageBox.Show(d, T("Ce fichier est signé par :\n", "This file is signed by:\n") + nom + T("\n\nCe n'est pas l'auteur du pilote connu. Continue seulement si le fichier vient bien de VEVOR.\n\nLe lancer ?", "\n\nThis is not the publisher of the known driver. Go on only if the file really comes from VEVOR.\n\nStart it?"),
            Nom, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    // Lance l'installeur de VEVOR, une copie temporaire déjà contrôlée, et appelle fini quand sa fenêtre est fermée
    static void InstallerPilote(string f, Action fini)
    {
        if (essai != null) { Effacer(f); sansPilote = false; fini(); return; }
        Process p;
        try { p = Process.Start(new ProcessStartInfo(f) { UseShellExecute = true }); }
        catch { Effacer(f); throw; }
        Timer t = new Timer { Interval = 500 };
        t.Tick += (s, e) =>
        {
            if (!p.HasExited) return;
            t.Dispose();
            Effacer(f);
            fini();
        };
        t.Start();
    }

    // ---------- raccourcis ----------
    static object Appeler(object o, string nom, BindingFlags quoi, params object[] a) { return o.GetType().InvokeMember(nom, quoi, null, o, a); }

    static object Lien(string fichier)
    {
        object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        return Appeler(shell, "CreateShortcut", BindingFlags.InvokeMethod, fichier);
    }

    static string Cible(string fichier) { return File.Exists(fichier) ? (string)Appeler(Lien(fichier), "TargetPath", BindingFlags.GetProperty) : null; }

    static void Lier(string fichier)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(fichier));
        File.Delete(fichier);
        object l = Lien(fichier);
        Appeler(l, "TargetPath", BindingFlags.SetProperty, Path.Combine(dossier, Exe));
        Appeler(l, "WorkingDirectory", BindingFlags.SetProperty, dossier);
        Appeler(l, "Save", BindingFlags.InvokeMethod);
    }

    // ---------- fenêtres ----------
    static void Alerte(string t) { MessageBox.Show(t, Nom, MessageBoxButtons.OK, MessageBoxIcon.Warning); }

    static Form Fenetre(string titre, string texte, int haut = 300)
    {
        Form d = new Form
        {
            Text = titre, Font = new Font("Segoe UI", 10f), AutoScaleMode = AutoScaleMode.Dpi, ClientSize = new Size(560, haut), BackColor = Color.White,
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
        };
        d.Controls.Add(new PictureBox { Image = Image.FromStream(Contenu("logo.png")), SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(22, 22), Size = new Size(96, 96) });
        d.Controls.Add(new Label { Name = "titre", Text = titre, Font = new Font("Segoe UI", 15f, FontStyle.Bold), AutoSize = true, Location = new Point(134, 22) });
        d.Controls.Add(new Label { Name = "texte", Text = texte, Location = new Point(137, 60), Size = new Size(405, haut - 216) });
        return d;
    }

    static CheckBox Case(Form d, string texte, int y, bool coche)
    {
        CheckBox c = new CheckBox { Text = texte, Checked = coche, AutoSize = true, Location = new Point(140, y) };
        d.Controls.Add(c);
        return c;
    }

    static Button Bouton(Form d, string texte, int x, bool principal)
    {
        Button b = new Button { Text = texte, Location = new Point(x, d.ClientSize.Height - 54), Size = new Size(130, 36), FlatStyle = FlatStyle.Flat, BackColor = Color.White };
        if (principal) { b.BackColor = Color.FromArgb(200, 71, 10); b.ForeColor = Color.White; }
        b.FlatAppearance.BorderColor = principal ? b.BackColor : Color.FromArgb(205, 210, 216);
        d.Controls.Add(b);
        return b;
    }

    // Exécute l'action, puis montre le message de fin
    static void Faire(Form d, Button faire, Button fermer, Action action, string fin)
    {
        d.Cursor = Cursors.WaitCursor;
        faire.Enabled = fermer.Enabled = false;
        try
        {
            action();
            foreach (CheckBox c in d.Controls.OfType<CheckBox>()) c.Visible = false;
            d.Controls["texte"].Text = fin;
            faire.Visible = false;
            fermer.Text = T("Fermer", "Close");
        }
        catch (Exception ex) { Alerte(ex.Message); faire.Enabled = true; }
        finally { d.Cursor = Cursors.Default; fermer.Enabled = true; }
    }

    // Ce que Windows voit, pour patienter en connaissance de cause. port : celui de l'imprimante, null s'il manque
    static string TextePorts(string[] ports, string port)
    {
        if (ports.Length == 0) return T("Ports COM lus : aucun pour l'instant", "COM ports found: none yet");
        string liste = string.Join(", ", ports.Select(p => p == port ? p + T(" (imprimante)", " (printer)") : p));
        return T("Ports COM lus : ", "COM ports found: ") + liste + (port == null ? T(". Celui de l'imprimante manque.", ". The printer's port is missing.") : "");
    }

    static Form FenetreInstaller()
    {
        bool deja = File.Exists(Path.Combine(dossier, Exe)) || File.Exists(Path.Combine(dossier, AncienExe));
        string autre = AutreCopie();
        if (!deja || !PiloteInstalle()) return FenetreGuidee(deja, autre);
        Form d = Fenetre(Nom + " " + VersionContenue(), T("Met à jour l'application installée. Tes adresses, tes tailles et ton apparence sont gardées.\n\nEtiq_Colis est le nouveau nom d'Étiquettes Vevor.", "Updates the installed app. Your addresses, sizes and appearance are kept.\n\nEtiq_Colis is the new name of Vevor Labels."));
        CheckBox bur = Case(d, autre == null ? T("Raccourci sur le Bureau", "Desktop shortcut") : T("Raccourci sur le Bureau (remplace l'actuel)", "Desktop shortcut (replaces the current one)"), 156, true);
        Button faire = Bouton(d, T("Mettre à jour", "Update"), 270, true), fermer = Bouton(d, T("Annuler", "Cancel"), 410, false);
        faire.Click += (s, e) => Faire(d, faire, fermer, () =>
        {
            Installer(bur.Checked, false);
            Button lancer = Bouton(d, T("Lancer", "Open"), 270, true);
            lancer.Click += (s2, e2) => { Process.Start(new ProcessStartInfo(Path.Combine(dossier, Exe)) { WorkingDirectory = dossier }); d.Close(); };
        }, T("C'est installé.\n\nPour la retirer un jour : Paramètres de Windows, Applications.", "Installed.\n\nTo remove it later: Windows Settings, Apps."));
        fermer.Click += (s, e) => d.Close();
        return d;
    }

    // Première installation : le pilote en USB, l'application, le Bluetooth, puis le test sans le câble
    static Form FenetreGuidee(bool deja, string autre)
    {
        Form d = Fenetre("", "", 400);
        d.Text = Nom + " " + VersionContenue();
        Control titre = d.Controls["titre"], texte = d.Controls["texte"];
        CheckBox bur = Case(d, autre == null ? T("Raccourci sur le Bureau", "Desktop shortcut") : T("Raccourci sur le Bureau (remplace l'actuel)", "Desktop shortcut (replaces the current one)"), 170, true);
        CheckBox rep = autre != null && !deja ? Case(d, T("Reprendre les adresses et réglages de la copie actuelle", "Bring over addresses and settings from the current copy"), 200, true) : null;
        Label choix = new Label { Text = T("Pour imprimer, l'imprimante sera reliée au PC :", "To print, the printer will be connected to the PC:"), AutoSize = true, Location = new Point(137, 238) };
        RadioButton sans = new RadioButton { Text = T("Sans câble, en Bluetooth", "Without a cable, over Bluetooth"), Checked = true, AutoSize = true, Location = new Point(140, 262) };
        RadioButton cable = new RadioButton { Text = T("Avec le câble USB", "With the USB cable"), AutoSize = true, Location = new Point(140, 288) };
        d.Controls.AddRange(new Control[] { choix, sans, cable });
        Button suite = Bouton(d, "", 230, true), second = Bouton(d, "", 410, false);
        suite.Width = 170;
        Button fichier = Bouton(d, T("Choisir un fichier", "Choose a file"), 62, false);
        fichier.Width = 158;
        Label suivi = new Label { Name = "suivi", Location = new Point(137, 296), Size = new Size(405, 40), ForeColor = Color.FromArgb(200, 71, 10), Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
        d.Controls.Add(suivi);
        ProgressBar barre = new ProgressBar { Name = "barre", Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 30, Location = new Point(140, 280), Size = new Size(400, 8), Visible = false };
        Label lus = new Label { Name = "lus", Location = new Point(137, 252), Size = new Size(405, 22), ForeColor = Color.FromArgb(90, 96, 104), Font = new Font("Segoe UI", 9f), Visible = false };
        d.Controls.Add(barre);
        d.Controls.Add(lus);
        Func<string> quelsPorts = null;
        Timer lecture = new Timer { Interval = 1000 }; // séparée de la recherche, qui peut durer 30 secondes
        lecture.Tick += (s, e) => { if (quelsPorts != null) lus.Text = quelsPorts(); };
        d.FormClosed += (s, e) => lecture.Dispose();
        // ports : ce qu'il faut afficher au-dessus de la barre, null pour la barre seule
        Action<Func<string>> patienter = ports =>
        {
            texte.Height = 180;
            quelsPorts = ports;
            lus.Text = ports == null ? "" : ports();
            lus.Visible = lecture.Enabled = ports != null;
            barre.Visible = true;
        };
        Timer guet = new Timer { Interval = 1500 }; // attend le pilote, puis l'imprimante en Bluetooth
        Action quandGuet = null;
        guet.Tick += (s, e) => quandGuet();
        d.FormClosed += (s, e) => guet.Dispose();
        Action quandSuite = null, quandSecond = null, quelTitre = null, choisir = null;
        int tour = 0;
        cable.CheckedChanged += (s, e) => quelTitre();
        Action<int, string, string, string, string> page = (n, t, corps, b1, b2) =>
        {
            tour++; // une recherche commencée sur l'écran précédent ne doit plus rien changer
            guet.Stop();
            guet.Interval = 1500;
            quelsPorts = null;
            lecture.Enabled = barre.Visible = lus.Visible = false;
            suite.Enabled = true;
            quelTitre = () => titre.Text = T("Étape ", "Step ") + n + T(" sur ", " of ") + (cable.Checked ? 3 : 4) + T(" : ", ": ") + t; // sans l'étape Bluetooth avec le câble
            quelTitre();
            choix.Visible = sans.Visible = cable.Visible = n == 2;
            fichier.Visible = n == 1;
            texte.Text = corps.Replace("« ", "«\u00A0").Replace(" »", "\u00A0»");
            suivi.Text = "";
            suivi.Visible = n % 2 == 1;
            bur.Visible = n == 2;
            if (rep != null) rep.Visible = n == 2;
            texte.Height = n == 2 ? 96 : n == 4 ? 270 : 232;
            suite.Text = b1; second.Text = b2;
            second.Visible = b2 != "";
            suite.Left = b2 != "" ? 230 : 370;
            suite.Visible = b1 != "";
        };
        // les ronds d'abord : le choix ne doit pas bouger quand le bouton grisé leur laisse la main
        Action<bool> occupe = o => { sans.Enabled = cable.Enabled = !o; suite.Enabled = second.Enabled = fichier.Enabled = !o; d.UseWaitCursor = o; if (!o) suite.Select(); };

        Action ouvrir = () => Process.Start(new ProcessStartInfo(Path.Combine(dossier, Exe), "\"" + Path.Combine(dossier, ExempleTest) + "\"") { WorkingDirectory = dossier });
        // reglee : l'installeur a déjà mis l'imprimante sur son port Bluetooth
        Action<string> test = reglee =>
        {
            guet.Stop();
            if (reglee != null) page(4, T("le test", "the test"), T("L'imprimante est réglée en Bluetooth (" + reglee + ").\n\n1. Clique sur « Ouvrir et tester » : l'application s'ouvre avec une étiquette d'exemple.\n\n2. Choisis la taille de ton rouleau, puis clique sur Imprimer. Une étiquette doit sortir.",
                "The printer is set to Bluetooth (" + reglee + ").\n\n1. Click \"Open and test\": the app opens with an example label.\n\n2. Choose the size of your roll, then click Print. One label should come out."), T("Ouvrir et tester", "Open and test"), T("Fermer", "Close"));
            else page(4, T("le test", "the test"), T("1. Clique sur « Ouvrir et tester » : l'application s'ouvre avec une étiquette d'exemple.\n\n2. Débranche le câble USB. Laisse l'imprimante allumée.\n\n3. Dans l'application, clique sur « Retrouver l'imprimante », sous son dessin, et réponds Oui pour la passer en Bluetooth.\n\n4. Choisis la taille de ton rouleau, puis clique sur Imprimer. Une étiquette doit sortir.",
                "1. Click \"Open and test\": the app opens with an example label.\n\n2. Unplug the USB cable. Leave the printer on.\n\n3. In the app, click \"Find the printer\", below its picture, and choose Yes to switch it to Bluetooth.\n\n4. Choose the size of your roll, then click Print. One label should come out."), T("Ouvrir et tester", "Open and test"), T("Fermer", "Close"));
            quandSuite = ouvrir;
            quandSecond = d.Close;
        };
        Action filaire = () =>
        {
            page(3, T("le test", "the test"), T("1. Laisse le câble USB branché et l'imprimante allumée.\n\n2. Quand elle est détectée, clique sur « Ouvrir et tester » : l'application s'ouvre avec une étiquette d'exemple.\n\n3. Choisis la taille de ton rouleau, puis clique sur Imprimer. Une étiquette doit sortir.",
                "1. Leave the USB cable connected and the printer on.\n\n2. Once it is detected, click \"Open and test\": the app opens with an example label.\n\n3. Choose the size of your roll, then click Print. One label should come out."), T("Ouvrir et tester", "Open and test"), T("Fermer", "Close"));
            quandSuite = ouvrir;
            second.Text = T("Retour", "Back");
            quandSecond = choisir;
            int ici = tour;
            suite.Enabled = false;
            suivi.Text = T("Branche le câble USB et allume l'imprimante.", "Connect the USB cable and turn the printer on.");
            patienter(null);
            quandGuet = async () =>
            {
                string port = essai != null ? (essaiAjoutee ? "USB001" : null) : PortVevor.Cable() ? PortVevor.PortUsb() : null;
                if (port == null) return;
                guet.Stop();
                // une ancienne installation peut l'avoir laissée sur le Bluetooth
                bool ok = essai != null || PortVevor.PortRegle(NomPilote) == port || await Task.Run(() => PortVevor.Reparer(PortVevor.Commande(NomPilote, NomPilote, port)));
                if (d.IsDisposed || tour != ici) return;
                second.Text = T("Fermer", "Close");
                quandSecond = d.Close;
                barre.Visible = false;
                suivi.Text = ok ? T("Imprimante détectée sur le câble USB (", "Printer detected on the USB cable (") + port + ")."
                    : T("Dans l'application, clique sur « Retrouver l'imprimante ».", "In the app, click \"Find the printer\".");
                suite.Enabled = true;
            };
            guet.Start();
        };
        Action ajouter = () =>
        {
            page(3, T("le Bluetooth", "Bluetooth"), T("1. Si un téléphone est connecté à l'imprimante, déconnecte-le.\n\n2. Clique sur « Réglages Bluetooth », puis ajoute un appareil et choisis celui dont le nom commence par « Y428BT ».\n\n3. C'est tout : cette fenêtre la repère, la règle et passe à la suite.",
                "1. If a phone is connected to the printer, disconnect the phone.\n\n2. Click \"Bluetooth settings\", then add a device and choose the one whose name starts with \"Y428BT\".\n\n3. That is all: this window detects it, sets it up and moves on."), T("Réglages Bluetooth", "Bluetooth settings"), T("Retour", "Back"));
            suivi.Text = T("En attente de l'imprimante...", "Waiting for the printer...");
            patienter(() =>
            {
                bool c;
                return essai != null ? TextePorts(essaiPorts, essaiAjoutee ? "COM7" : null) : TextePorts(PortVevor.Ports(), PortVevor.Trouver(out c));
            });
            quandSecond = choisir; // on ne peut pas passer cet écran : seulement revenir au choix
            int ici = tour;
            quandSuite = () => { if (essai == null) Process.Start("ms-settings:bluetooth"); else essaiAjoutee = true; };
            quandGuet = async () =>
            {
                bool couplee = false;
                string port = essai != null ? (essaiAjoutee ? "COM7" : null) : PortVevor.Trouver(out couplee);
                if (port == null && essai == null && PortVevor.Cable())
                {
                    suivi.Text = T("Débranche le câble USB, éteins l'imprimante, puis rallume-la.", "Unplug the USB cable, turn the printer off, then on again.");
                    return;
                }
                if (port == null && couplee)
                {
                    guet.Stop();
                    suivi.Text = T("Imprimante trouvée, Windows prépare sa connexion...", "Printer found, Windows is preparing the connection...");
                    port = await Task.Run(() => { bool c; return PortVevor.Obtenir(out c); });
                    if (d.IsDisposed || tour != ici) return;
                    if (port == null)
                    {
                        suivi.Text = T("L'imprimante ne donne pas son port. Sans le câble USB, éteins-la, puis rallume-la.", "The printer does not give its port. With the USB cable unplugged, turn it off, then on again.");
                        guet.Interval = 6000;
                        guet.Start();
                        return;
                    }
                }
                if (port == null)
                {
                    suivi.Text = essai == null && !PortVevor.Actif() ? T("Le Bluetooth de Windows est coupé : active-le dans les réglages.", "Bluetooth is turned off in Windows: turn it on in the settings.")
                        : T("En attente de l'imprimante...", "Waiting for the printer...");
                    return;
                }
                guet.Stop();
                occupe(true);
                suivi.Text = T("Imprimante trouvée, réglage en cours...", "Printer found, setting it up...");
                bool ok = essai != null || await Task.Run(() => PortVevor.Reparer(PortVevor.Commande(NomPilote, NomPilote, port)));
                if (d.IsDisposed) return;
                occupe(false);
                test(ok ? port : null);
            };
            guet.Start();
        };
        // Sans redémarrage après le retrait du câble, l'imprimante n'annonce pas son port Bluetooth : on ne propose l'ajout qu'ensuite
        Action redemarrer = () =>
        {
            page(3, T("le Bluetooth", "Bluetooth"), T("Redémarre maintenant l'imprimante :\n\n1. Éteins-la et attends 5 secondes.\n\n2. Rallume-la et attends que son voyant soit vert.\n\nC'est indispensable, même si elle semble prête : sinon, Windows ne pourra pas la connecter.",
                "Now restart the printer:\n\n1. Turn it off and wait 5 seconds.\n\n2. Turn it on again and wait for its light to be green.\n\nThis is required, even if it looks ready: otherwise Windows cannot connect it."), T("Je l'ai redémarrée", "I restarted it"), T("Retour", "Back"));
            quandSecond = choisir;
            suite.Enabled = false;
            DateTime possible = DateTime.Now.AddSeconds(essai != null ? 1 : 8); // le temps de le faire vraiment
            quandSuite = ajouter;
            quandGuet = () =>
            {
                if (essai == null && PortVevor.Cable()) { suite.Enabled = false; suivi.Text = T("Le câble USB est de nouveau branché : débranche-le.", "The USB cable is connected again: unplug it."); return; }
                suivi.Text = "";
                suite.Enabled = DateTime.Now >= possible;
            };
            guet.Start();
        };
        Action sansFil = () =>
        {
            bool c;
            if (essai == null && PortVevor.Trouver(out c) != null) { ajouter(); return; } // déjà ajoutée, avec son port
            if (essai != null ? !essaiCable : !PortVevor.Cable()) { redemarrer(); return; }
            page(3, T("le Bluetooth", "Bluetooth"), T("Débranche le câble USB de l'imprimante.\n\nTant qu'il est branché, elle ne peut pas donner sa connexion Bluetooth à Windows.\n\nCette fenêtre passe à la suite dès qu'il est retiré.",
                "Unplug the USB cable from the printer.\n\nWhile it is connected, the printer cannot give its Bluetooth connection to Windows.\n\nThis window moves on as soon as it is unplugged."), "", T("Retour", "Back"));
            quandSecond = choisir;
            suivi.Text = T("Le câble USB est encore branché.", "The USB cable is still connected.");
            quandGuet = () => { if (essai != null ? !essaiCable : !PortVevor.Cable()) redemarrer(); };
            guet.Start();
        };
        choisir = () =>
        {
            page(2, T("la connexion", "the connection"), T("L'application est installée.\n\nTu peux encore changer la connexion de l'imprimante.", "The app is installed.\n\nYou can still change how the printer is connected."), T("Continuer", "Continue"), T("Fermer", "Close"));
            bur.Visible = false;
            if (rep != null) rep.Visible = false;
            quandSuite = () => { if (cable.Checked) filaire(); else sansFil(); };
            quandSecond = d.Close;
        };
        Action appli = () =>
        {
            page(2, T("l'application", "the app"), (PiloteInstalle() ? T("Le pilote VEVOR est installé.\n\n", "The VEVOR driver is installed.\n\n") : T("Sans le pilote VEVOR, l'application ne pourra pas imprimer.\n\n", "Without the VEVOR driver, the app cannot print.\n\n"))
                + (deja ? T("Met à jour l'application. Tes adresses et réglages sont gardés.", "Updates the app. Your addresses and settings are kept.") : T("Installe l'application pour ton compte Windows.", "Installs the app for your Windows account.")), deja ? T("Mettre à jour", "Update") : T("Installer", "Install"), T("Annuler", "Cancel"));
            quandSuite = () => { occupe(true); try { Installer(bur.Checked, rep != null && rep.Checked); } finally { occupe(false); } if (cable.Checked) filaire(); else sansFil(); };
            quandSecond = d.Close;
        };
        bool complet = Contenu(Pilote) != null;
        string poser = complet ? T("Installer le pilote", "Install the driver") : T("Télécharger et installer", "Download and install");
        // f : copie temporaire, effacée dans tous les cas
        Action<string> lancerPilote = f =>
        {
            if (!PiloteAccepte(d, f)) { Effacer(f); return; }
            occupe(true);
            try
            {
                InstallerPilote(f, () =>
                {
                    // la fenêtre de VEVOR se ferme quelques secondes avant que Windows ait fini
                    DateTime limite = DateTime.Now.AddSeconds(45);
                    second.Enabled = true;
                    suivi.Text = T("Windows termine l'installation du pilote...", "Windows is finishing the driver installation...");
                    patienter(null);
                    quandGuet = () =>
                    {
                        bool pret = PiloteInstalle();
                        if (!pret && DateTime.Now < limite) return;
                        guet.Stop();
                        occupe(false);
                        suivi.Text = "";
                        barre.Visible = false;
                        if (pret) appli();
                        else Alerte(T("Windows ne trouve pas le pilote « VEVOR Y428BT ». Recommence, choisis un autre fichier, ou clique sur Passer.", "Windows cannot find the \"VEVOR Y428BT\" driver. Try again, choose another file, or click Skip."));
                    };
                    guet.Start();
                    quandGuet();
                });
            }
            catch (Exception ex) { occupe(false); Alerte(ex.Message); }
        };
        Action pilote = () =>
        {
            page(1, T("le pilote", "the driver"), T("1. Branche l'imprimante au PC avec le câble USB, puis allume-la.\n\n2. Clique sur « " + poser + " » et suis la fenêtre de VEVOR. Si Windows demande une autorisation, réponds Oui.\n\n3. Laisse le câble branché : cette fenêtre passe à la suite.\n\nLe pilote est déjà sur une clé USB ou sur ce PC ? « Choisir un fichier ».",
                "1. Connect the printer to the PC with the USB cable, then turn it on.\n\n2. Click \"" + poser + "\" and follow the VEVOR window. If Windows asks for permission, choose Yes.\n\n3. Leave the cable connected: this window moves on.\n\nIs the driver already on a USB stick or on this PC? \"Choose a file\"."), poser, T("Passer", "Skip"));
            int ici = tour;
            quandSuite = async () =>
            {
                occupe(true);
                if (!complet) { suivi.Text = T("Téléchargement chez VEVOR...", "Downloading from VEVOR..."); patienter(null); }
                string f = null, erreur = null;
                try { f = await Task.Run(() => ChercherPilote(null)); }
                catch (Exception ex) { erreur = ex.Message; }
                if (d.IsDisposed || tour != ici) { if (f != null) Effacer(f); return; }
                occupe(false);
                suivi.Text = "";
                barre.Visible = false;
                if (erreur == null) lancerPilote(f);
                else Alerte(T("Le pilote n'a pas pu être téléchargé.\n\nPrends-le sur la clé USB livrée avec l'imprimante ou sur le site de VEVOR, puis clique sur « Choisir un fichier ».\n\n", "The driver could not be downloaded.\n\nTake it from the USB stick supplied with the printer or from the VEVOR website, then click \"Choose a file\".\n\n") + erreur);
            };
            quandSecond = () => { guet.Stop(); occupe(false); appli(); };
        };
        fichier.Click += async (s, e) =>
        {
            int ici = tour;
            occupe(true);
            suivi.Text = T("Recherche sur les clés USB...", "Looking on USB sticks...");
            string trouve = null;
            try { trouve = await Task.Run(() => PiloteDejaLa()); }
            catch (Exception) { } // clé retirée pendant la recherche : on choisit à la main
            if (d.IsDisposed || tour != ici) return;
            occupe(false);
            suivi.Text = "";
            if (trouve != null && MessageBox.Show(d, T("Pilote de VEVOR trouvé :\n", "VEVOR driver found:\n") + trouve + T("\n\nL'installer ?", "\n\nInstall it?"), Nom, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) trouve = null;
            if (trouve == null)
                using (OpenFileDialog o = new OpenFileDialog { Title = T("Choisir le pilote de VEVOR", "Choose the VEVOR driver"), Filter = T("Programmes", "Programs") + "|*.exe" })
                {
                    if (o.ShowDialog(d) != DialogResult.OK) return;
                    trouve = o.FileName;
                }
            string f = FichierTemp();
            try { File.Copy(trouve, f); } // la copie contrôlée est celle qui est lancée
            catch (Exception ex) { Alerte(ex.Message); return; }
            lancerPilote(f);
        };
        suite.Click += (s, e) => { try { quandSuite(); } catch (Exception ex) { Alerte(ex.Message); } };
        second.Click += (s, e) => quandSecond();
        if (PiloteInstalle()) appli(); else pilote();
        return d;
    }

    static Form FenetreRetirer()
    {
        Form d = Fenetre(T("Désinstaller ", "Uninstall ") + Nom, T("Retire l'application et ses raccourcis. Tes adresses restent dans le dossier, sauf si tu coches la case.\n\n", "Removes the app and its shortcuts. Your addresses stay in the folder unless you tick the box.\n\n"));
        CheckBox tout = Case(d, T("Supprimer aussi mes adresses et réglages", "Also delete my addresses and settings"), 166, false);
        Button faire = Bouton(d, T("Désinstaller", "Uninstall"), 270, true), fermer = Bouton(d, T("Annuler", "Cancel"), 410, false);
        faire.Click += (s, e) => Faire(d, faire, fermer, () => Retirer(tout.Checked), T("C'est désinstallé.", "Uninstalled."));
        fermer.Click += (s, e) => d.Close();
        return d;
    }
}
