// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// Recherche et installation des mises à jour, téléchargement du manuel de VEVOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

public partial class Fenetre
{
    // maj.txt : « oui » ou « non » (vérifier chaque jour), date de la dernière vérification, puis le fichier des versions reçu ce jour-là
    string FichierMaj { get { return Path.Combine(dossier, "maj.txt"); } }
    static string TempMaj { get { return Path.Combine(Path.GetTempPath(), "Etiq_Colis_maj"); } }
    static string optionsInstalleur = ""; // pour les essais
    BoutonRond boutonMaj;
    bool majChaqueJour = true;
    string majDate = "", majTexte = "";

    void PreparerMaj()
    {
        try
        {
            string[] l = File.ReadAllText(FichierMaj).Split(new[] { '\n' }, 3);
            majChaqueJour = l[0].Trim() != "non";
            if (l.Length == 3) { majDate = l[1].Trim(); majTexte = l[2]; }
        }
        catch (IOException) { } // pas encore de vérification
        catch (UnauthorizedAccessException) { }
        MontrerMaj();
        Shown += async (s, e) =>
        {
            try { if (Directory.Exists(TempMaj)) Directory.Delete(TempMaj, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } // l'installeur se ferme encore
            if (!majChaqueJour || majDate == DateTime.Now.ToString("yyyy-MM-dd")) return;
            try { await ChercherMaj(); } catch (Exception) { } // sans Internet : on réessaiera au prochain lancement
        };
    }

    async Task ChercherMaj()
    {
        string t = await Task.Run(() => Reseau.LireVersions());
        if (VersionDe(t) == null) throw new InvalidDataException(Langue.T("Le fichier des versions est illisible."));
        majTexte = t;
        majDate = DateTime.Now.ToString("yyyy-MM-dd");
        EcrireMaj();
        if (!IsDisposed) MontrerMaj();
    }

    void EcrireMaj()
    {
        try { File.WriteAllText(FichierMaj, (majChaqueJour ? "oui" : "non") + "\n" + majDate + "\n" + majTexte); }
        catch (IOException) { } // on revérifiera la prochaine fois
        catch (UnauthorizedAccessException) { }
    }

    static Version VersionDe(string texte)
    {
        string v;
        Version r;
        return Reseau.Analyser(texte).TryGetValue("version", out v) && System.Version.TryParse(v, out r) ? r : null;
    }

    // null si l'application est à jour
    string Nouvelle()
    {
        Version v = VersionDe(majTexte);
        return v != null && v > new Version(Version) ? v.ToString() : null;
    }

    void MontrerMaj()
    {
        string v = Nouvelle();
        TableLayoutPanel b = (TableLayoutPanel)boutonMaj.Parent;
        boutonMaj.Text = Langue.T("Mise à jour {0}", v);
        boutonMaj.Visible = v != null;
        // une ligne de plus : les autres se serrent un peu, pour que tout tienne sur un petit écran
        int ligne = b.GetRow(boutonMaj);
        for (int i = 1; i < b.RowStyles.Count; i++)
            if (b.RowStyles[i].SizeType == SizeType.Absolute && b.RowStyles[i].Height < 100) b.RowStyles[i].Height = i == ligne && v == null ? 0 : v == null ? 38 : 36;
        if (v != null) MinimumSize = new Size(1070, 716);
    }

    static string Raison(Exception ex)
    {
        AggregateException a = ex as AggregateException;
        return (a != null ? a.GetBaseException() : ex).Message;
    }

    void MettreAJour(Form parent)
    {
        string v = Nouvelle();
        if (v == null) return;
        Dictionary<string, string> infos = Reseau.Analyser(majTexte);
        string notes;
        if (!infos.TryGetValue(Langue.Anglais ? "nouveautes_en" : "nouveautes_fr", out notes)) notes = "";
        using (Form d = Dialogue("Mise à jour", 520, 420))
        using (Font grand = new Font(d.Font.FontFamily, 14f, FontStyle.Bold))
        {
            bool arret = false, enCours = false;
            d.Controls.Add(new Label { Text = Langue.T("Etiq_Colis {0} est disponible", v), Font = grand, AutoSize = true, Location = new Point(20, 18) });
            d.Controls.Add(new Label { Text = Langue.T("Version installée : {0}", Version), AutoSize = true, Location = new Point(22, 54) });
            RichTextBox texte = new RichTextBox { Location = new Point(22, 88), Size = new Size(478, 150), BorderStyle = BorderStyle.None, ReadOnly = true, TabStop = false };
            texte.Text = string.Join("\n", notes.Split('|').Select(n => "•  " + n.Trim()));
            Label suite = new Label { Text = "Tes adresses et tes réglages sont gardés.\nL'application se ferme, s'installe, puis se rouvre.", AutoSize = true, Location = new Point(20, 250) };
            ProgressBar barre = new ProgressBar { Location = new Point(22, 304), Size = new Size(478, 10), Visible = false };
            Label suivi = new Label { Location = new Point(20, 322), Size = new Size(480, 40) };
            BoutonRond installer = new BoutonRond { Text = "Installer", Genre = Genre.Principal, Location = new Point(270, 370), Size = new Size(120, 34) };
            BoutonRond tard = new BoutonRond { Text = "Plus tard", DialogResult = DialogResult.Cancel, Location = new Point(400, 370), Size = new Size(100, 34) };
            installer.Click += async (s, e) =>
            {
                installer.Enabled = false;
                enCours = barre.Visible = true;
                suivi.Text = Langue.T("Téléchargement...");
                string f = Path.Combine(TempMaj, "Installer_Etiq_Colis.exe");
                IProgress<int> avance = new Progress<int>(p => barre.Value = p);
                try
                {
                    await Task.Run(() =>
                    {
                        string lien, attendue;
                        if (!infos.TryGetValue("installeur", out lien) || !infos.TryGetValue("sha256", out attendue)) throw new InvalidDataException(Langue.T("Le fichier des versions est illisible."));
                        Directory.CreateDirectory(TempMaj);
                        Reseau.Telecharger(lien, f, 100000000, avance.Report, () => arret);
                        if (Reseau.Empreinte(f) == attendue.ToLowerInvariant()) return;
                        File.Delete(f);
                        throw new InvalidDataException(Langue.T("Le fichier reçu n'est pas celui attendu. Il a été effacé."));
                    });
                    if (arret) return;
                    LancerInstalleur(f);
                    d.Close();
                    foreach (Form autre in Application.OpenForms.Cast<Form>().Where(x => x != this).ToArray()) autre.Close();
                    BeginInvoke((Action)Close);
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    if (d.IsDisposed) return;
                    enCours = barre.Visible = false;
                    suivi.Text = Langue.T("La mise à jour n'a pas été installée. ") + Raison(ex);
                    installer.Enabled = true;
                }
            };
            d.FormClosing += (s, e) => { if (enCours) arret = true; };
            d.Controls.AddRange(new Control[] { texte, suite, barre, suivi, installer, tard });
            d.CancelButton = tard;
            Style.Appliquer(d, false);
            Langue.Appliquer(d);
            texte.BackColor = Style.Skin.Page;
            texte.ForeColor = Style.Skin.Texte;
            d.ShowDialog(parent);
        }
    }

    // La copie installée est remplacée sans question ; une copie rangée ailleurs passe par la fenêtre de l'installeur
    void LancerInstalleur(string f)
    {
        bool installee = File.Exists(Path.Combine(dossier, "Desinstaller.exe"));
        Process.Start(new ProcessStartInfo(f, optionsInstalleur + (installee ? " /miseajour=" + Process.GetCurrentProcess().Id : "")) { UseShellExecute = false });
    }

    // --- dans À propos ---
    void AjouterMaj(Form d, Control apres, Action<int> suite)
    {
        BoutonRond chercher = new BoutonRond { Text = "Rechercher une mise à jour", Genre = Genre.Accent, Location = new Point(20, 0), Size = new Size(220, 34) };
        Label reponse = new Label { Location = new Point(250, 0), Size = new Size(255, 40), TextAlign = ContentAlignment.MiddleLeft };
        CheckBox chaque = new CheckBox { Text = "Vérifier au lancement, une fois par jour", Checked = majChaqueJour, AutoSize = true, Location = new Point(22, 0) };
        chaque.CheckedChanged += (s, e) => { majChaqueJour = chaque.Checked; EcrireMaj(); };
        chercher.Click += async (s, e) =>
        {
            chercher.Enabled = false;
            reponse.Text = Langue.T("Recherche...");
            string erreur = null;
            try { await ChercherMaj(); }
            catch (Exception ex) { erreur = Raison(ex); }
            if (d.IsDisposed) return;
            chercher.Enabled = true;
            if (erreur != null) { reponse.Text = Langue.T("Recherche impossible."); Message(Langue.T("Recherche impossible. Vérifie la connexion à Internet.\n\n") + erreur); return; }
            reponse.Text = Nouvelle() == null ? Langue.T("Etiq_Colis est à jour.") : Langue.T("Etiq_Colis {0} est disponible", Nouvelle());
            MettreAJour(d);
        };
        d.Controls.AddRange(new Control[] { chercher, reponse, chaque });
        d.Load += (s, e) =>
        {
            chercher.Top = apres.Bottom + 14;
            reponse.Top = chercher.Top - 3;
            chaque.Top = chercher.Bottom + 8;
            suite(chaque.Bottom);
        };
    }

    // --- manuel de VEVOR, qui n'est pas dans l'installeur public ---
    const int PagesManuel = 252;

    // true si le manuel attendu est maintenant dans le dossier de l'application
    bool ObtenirManuel(Form parent)
    {
        bool obtenu = false, arret = false;
        string cible = Path.Combine(dossier, "manuel_vevor.pdf");
        using (Form d = Dialogue("Manuel de l'imprimante", 520, 250))
        {
            Label texte = new Label { Text = "Le manuel appartient à VEVOR : il n'est pas fourni avec l'application.\n\nTu peux le télécharger une fois chez VEVOR (22 Mo), ou choisir le fichier si tu l'as déjà.", Location = new Point(20, 20), Size = new Size(480, 100) };
            ProgressBar barre = new ProgressBar { Location = new Point(22, 134), Size = new Size(478, 10), Visible = false };
            Label suivi = new Label { Location = new Point(20, 152), Size = new Size(480, 36) };
            BoutonRond telecharger = new BoutonRond { Text = "Télécharger", Genre = Genre.Principal, Location = new Point(20, 200), Size = new Size(140, 34) };
            BoutonRond choisir = new BoutonRond { Text = "Choisir un fichier", Location = new Point(170, 200), Size = new Size(170, 34) };
            BoutonRond fermer = new BoutonRond { Text = "Fermer", DialogResult = DialogResult.Cancel, Location = new Point(400, 200), Size = new Size(100, 34) };
            telecharger.Click += async (s, e) =>
            {
                telecharger.Enabled = choisir.Enabled = false;
                barre.Visible = true;
                suivi.Text = Langue.T("Téléchargement...");
                string f = cible + ".recu";
                IProgress<int> avance = new Progress<int>(p => barre.Value = p);
                List<string> anglais = null;
                bool recu = false;
                try
                {
                    await Task.Run(() =>
                    {
                        foreach (string lien in Reseau.Liens("manuel"))
                            try
                            {
                                Reseau.Telecharger(lien, f, 200000000, avance.Report, () => arret);
                                if (Pdf.Ouvrir(f).PageCount == PagesManuel) { File.Delete(cible); File.Move(f, cible); recu = true; return; }
                            }
                            catch (OperationCanceledException) { throw; }
                            catch (Exception) { } // lien suivant, puis le manuel anglais
                            finally { File.Delete(f); }
                        anglais = Reseau.Liens("manuel_anglais");
                    });
                }
                catch (OperationCanceledException) { return; }
                catch (Exception ex) { suivi.Text = Raison(ex); }
                if (d.IsDisposed) return;
                barre.Visible = false;
                telecharger.Enabled = choisir.Enabled = true;
                if (recu) { obtenu = true; d.Close(); return; }
                if (anglais == null) return;
                suivi.Text = Langue.T("Le manuel complet n'a pas pu être téléchargé.");
                if (MessageBox.Show(d, Langue.T("Le manuel complet n'a pas pu être téléchargé.\n\nOuvrir à la place le manuel court de VEVOR, en anglais, dans le navigateur ?"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try { Process.Start(anglais[0]); } catch (Exception ex) { Message(ex.Message); }
            };
            choisir.Click += (s, e) =>
            {
                using (OpenFileDialog o = new OpenFileDialog { Filter = "PDF|*.pdf" })
                {
                    if (o.ShowDialog(d) != DialogResult.OK) return;
                    try
                    {
                        if (Pdf.Ouvrir(o.FileName).PageCount == PagesManuel) { File.Copy(o.FileName, cible, true); obtenu = true; }
                        else Process.Start(o.FileName); // un autre manuel : ses chapitres ne tomberaient pas aux bonnes pages
                        d.Close();
                    }
                    catch (Exception ex) { Message(Langue.T("Le fichier « {0} » ne peut pas être ouvert.\n\n", Path.GetFileName(o.FileName)) + Raison(ex)); }
                }
            };
            d.FormClosing += (s, e) => arret = true;
            d.Controls.AddRange(new Control[] { texte, barre, suivi, telecharger, choisir, fermer });
            d.CancelButton = fermer;
            Style.Appliquer(d, false);
            Langue.Appliquer(d);
            d.ShowDialog(parent);
        }
        return obtenu;
    }
}
