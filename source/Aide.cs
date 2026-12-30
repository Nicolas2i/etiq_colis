// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// Fenêtres Aide, Notice, Manuel, Nouveautés, À propos et Apparence ; changement de langue ; voyant d'état de l'imprimante
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Windows.Data.Pdf;

public class EtatImprimante
{
    public Color Voyant;
    public string Texte, Conseil;
    static readonly Color Vert = Color.FromArgb(34, 164, 87), Orange = Color.FromArgb(240, 140, 0), Rouge = Color.FromArgb(214, 40, 40);

    public static readonly EtatImprimante
        EnCours = new EtatImprimante { Voyant = Color.Gray, Texte = "Vérification...", Conseil = "" },
        Prete = new EtatImprimante { Voyant = Vert, Texte = "Prête", Conseil = "L'imprimante répond. Le papier et le capot ne peuvent pas être vérifiés d'ici." },
        Installee = new EtatImprimante { Voyant = Vert, Texte = "Installée", Conseil = "L'imprimante est dans Windows. Sa connexion ne peut pas être vérifiée d'ici." },
        Attente = new EtatImprimante { Voyant = Orange, Texte = "Impression en cours", Conseil = "Une étiquette est dans la file de Windows. Si cela dure, vérifie l'imprimante." },
        HorsConnexion = new EtatImprimante { Voyant = Orange, Texte = "Hors connexion", Conseil = "Windows la marque hors connexion. L'application propose de la remettre en ligne quand tu imprimes." },
        Injoignable = new EtatImprimante { Voyant = Rouge, Texte = "Injoignable", Conseil = "Allume l'imprimante, rapproche-la du PC et déconnecte le téléphone." },
        PortAbsent = new EtatImprimante { Voyant = Rouge, Texte = "Port absent", Conseil = "Vérifie que le Bluetooth de Windows est activé, puis clique sur « Retrouver l'imprimante »." },
        Introuvable = new EtatImprimante { Voyant = Rouge, Texte = "Introuvable", Conseil = "L'imprimante n'est plus dans Windows. Clique sur « Retrouver l'imprimante »." };

    // La connexion Bluetooth ne sert qu'à un programme à la fois : ce verrou évite de gêner une impression
    public static readonly object Verrou = new object();
    public static DateTime Pause = DateTime.MinValue;

    // null : une impression vient de partir, on ne touche à rien. À appeler hors de la fenêtre, peut durer plusieurs secondes
    public static EtatImprimante Lire()
    {
        if (!Imprimante.Installee()) return Introuvable;
        if (Imprimante.HorsConnexion()) return HorsConnexion;
        lock (Verrou)
        {
            if (Imprimante.EnAttente() > 0) return Attente;
            if (DateTime.Now < Pause) return null;
            string port = Port(), materiel = Materiel(port);
            if (materiel == null) return port.StartsWith("COM") && !System.IO.Ports.SerialPort.GetPortNames().Contains(port, StringComparer.OrdinalIgnoreCase) ? PortAbsent : Installee;
            using (SafeFileHandle h = CreateFile(@"\\.\GLOBALROOT" + materiel, 0xC0000000, 0, IntPtr.Zero, 3, 0, IntPtr.Zero))
                return h.IsInvalid ? Injoignable : Prete;
        }
    }

    public static string Port()
    {
        using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT PortName FROM Win32_Printer WHERE Name='" + Imprimante.Nom + "'"))
            return s.Get().Cast<ManagementBaseObject>().Select(o => ((string)o["PortName"] ?? "").TrimEnd(':')).FirstOrDefault() ?? "";
    }

    // « COM7 » mène à la file d'impression de Windows ; on cherche le vrai lien Bluetooth derrière. null si ce n'en est pas un
    public static bool SansFil(string port) { return Materiel(port) != null; }

    static string Materiel(string port)
    {
        using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM"))
            return k == null ? null : k.GetValueNames().FirstOrDefault(n => n.StartsWith(@"\Device\BthModem") && port.Equals(k.GetValue(n) as string, StringComparison.OrdinalIgnoreCase));
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string nom, uint acces, uint partage, IntPtr securite, uint mode, uint options, IntPtr modele);
}

public partial class Fenetre
{
    // **gras** ; première ligne = titre dans la liste
    static readonly string[] Sujets =
    {
@"Imprimer une adresse
1.  Clique sur **Publipostage**.
2.  Choisis la **taille** de ton étiquette.
3.  Écris une ligne par case. **+ Ligne** en ajoute, jusqu'à 8. La croix en retire une.
4.  Regarde l'aperçu : c'est ce qui sera imprimé.
5.  Choisis la quantité, puis clique sur **Imprimer**.

Le texte grossit tout seul pour remplir l'étiquette. La touche Entrée passe à la ligne suivante, elle ne lance jamais l'impression.",
@"Coller une adresse eBay
1.  Sur eBay, sélectionne l'adresse et copie-la (**Ctrl+C**).
2.  Dans l'application, clique sur **Coller une adresse**.
3.  Vérifie les lignes et l'aperçu, puis clique sur **Imprimer**.

L'application retire le téléphone, « France » et la région, et met la ville en majuscules. Les autres pays sont gardés. Cela marche aussi avec une adresse copiée dans un mail.",
@"Imprimer un colis (PDF)
1.  Clique sur **Colis et images**, puis sur **Ouvrir PDF ou image**. Tu peux aussi glisser le fichier dans la fenêtre.
2.  Vérifie que le cadre entoure bien l'étiquette.
3.  Choisis la taille, en général **100 x 150 mm**.
4.  Contrôle l'étiquette à droite, puis clique sur **Imprimer**.

Si la taille réelle est sous 80 %, le code-barres risque de ne pas être lu. Resserre le cadre ou prends une étiquette plus grande.",
@"Imprimer une image (PNG)
1.  Clique sur **Colis et images**, puis sur **Ouvrir PDF ou image**. Tu peux aussi glisser l'image dans la fenêtre.
2.  L'image est prise en entier. Pour n'en garder qu'une partie, règle le cadre.
3.  Choisis la taille et regarde l'étiquette à droite : c'est ce qui sera imprimé.
4.  Clique sur **Imprimer**.

L'imprimante ne fait que du noir. **Nuances (photo)** rend les gris par de petits points : à cocher pour une photo, à décocher pour un code-barres, un texte ou un dessin au trait. L'application choisit toute seule au départ.

Les images JPG marchent aussi. Le fond transparent devient blanc.",
@"Plusieurs colis à la suite
1.  Dans **Colis et images**, ouvre ou glisse plusieurs PDF ou images. Ils s'affichent dans une liste.
2.  Clique sur chacun et vérifie son étiquette. Une coche apparaît quand il a été regardé.
3.  Règle si besoin le cadre, la page et la quantité : chaque fichier garde les siens.
4.  Quand tous sont cochés, clique sur **Imprimer les ...**.

**Retirer ce fichier** l'enlève de la liste. **Effacer l'aperçu**, en haut, les enlève tous. Les fichiers eux-mêmes ne sont jamais supprimés. Changer la taille demande de tout regarder de nouveau.",
@"Régler le cadre du colis
**Déplacer** : clique dans le cadre et tire-le.
**Agrandir ou réduire** : tire un bord ou un coin.
**Refaire** : clique à côté du cadre et traces-en un autre.

**Cadrage auto** cherche l'étiquette tout seul.
**Page entière** prend toute la page ou toute l'image.
**Tourner** fait pivoter l'étiquette d'un quart de tour.
**Page** choisit la page, si le PDF en a plusieurs.",
@"Tailles et sens du texte
**Ajouter** : la largeur est celle dans l'imprimante, la hauteur est dans le sens où l'étiquette avance.
**Retirer** : enlève de la liste la taille affichée.
**Tourner le texte** : écrit dans le sens de la longueur. Le choix est retenu pour chaque taille.

Publipostage et Colis gardent chacun leur propre taille.",
@"Mon adresse et toutes prêtes
**Mon adresse** : au premier clic, écris ton adresse d'expéditeur. Ensuite, un clic la met sur l'étiquette. Reclique pour la modifier.

**Toutes prêtes** : choisis une étiquette avec un dessin, comme Fragile ou Merci. Elle se met à la taille choisie et son texte reste modifiable.

**Effacer l'aperçu**, en haut, enlève le texte et le dessin.",
@"Reprendre ou supprimer
1.  Clique sur **Anciennes étiquettes**.
2.  Tape une partie du nom ou de la ville pour chercher.
3.  Choisis la ligne, puis clique sur **Reprendre**. Vérifie l'aperçu avant d'imprimer.

**Supprimer** retire la ligne du fichier Excel, après confirmation. Garde la touche **Ctrl** appuyée pour en choisir plusieurs. Les colis se suppriment directement dans Excel.

**Réimprimer la dernière**, en bas à gauche, ressort une seule étiquette, sans la noter une deuxième fois.",
@"Excel et sauvegardes
Chaque impression est notée dans le **Fichier Excel**. Ferme-le avant d'imprimer. Pour un colis ou une image, seul le nom du fichier est noté.

Décoche **Enregistrer dans Excel** pour ne pas noter une étiquette. La case se recoche au prochain lancement.

**Copies de sauvegarde** : à chaque lancement, le fichier est copié dans le dossier **sauvegardes** s'il a changé. Les dix dernières copies sont gardées.

**Récupérer une copie** :
1.  Clique sur **À propos**, puis sur **Ouvrir le dossier**. Ferme ensuite l'application.
2.  Renomme **etiquettes.xlsx** pour le garder de côté.
3.  Copie le fichier voulu depuis **sauvegardes** et nomme-le **etiquettes.xlsx**.",
@"Changer de rouleau
1.  Mets le nouveau rouleau et ferme bien le capot.
2.  Si la taille des étiquettes a changé, fais-la apprendre à l'imprimante : voir **Apprendre une nouvelle taille**.
3.  Choisis la même taille dans l'application.
4.  Imprime une seule étiquette pour vérifier.

Si le texte est décalé ou si une étiquette vide sort, fais aussi réapprendre la taille.",
@"Apprendre une nouvelle taille
À faire à chaque changement de taille d'étiquette.

1.  Allume l'imprimante et attends environ 5 secondes.
2.  Mets les étiquettes, au moins 3, et règle les guides à leur largeur.
3.  Garde le bouton du dessus appuyé environ **3 secondes**, jusqu'au bip, puis relâche.
4.  L'étiquette avance et recule plusieurs fois : attends la fin.
5.  Choisis la même taille dans l'application.",
@"Voyants de l'imprimante
Il s'agit de la lumière sur l'imprimante, pas du voyant de l'application.

● **Vert** : prête.
● **Bleu** : connectée sans fil, prête à imprimer.
● **Rouge, clignote vite** (chaque seconde) : le capot est mal fermé.
● **Rouge, clignote lentement** (toutes les 2 secondes) : **plus de papier**.
●● **Rouge et vert, clignotent** : la tête est trop chaude. Attends, l'impression reprend toute seule.

Lumière éteinte avec un signal sonore : l'alimentation est trop faible. Utilise l'adaptateur 24 V.",
@"Bouton de l'imprimante
**Un appui** : fait avancer une étiquette vide. Pendant une impression, met en pause, puis reprend.
**3 secondes, un bip** : apprend la taille des étiquettes.
**5 secondes, deux bips** : imprime une page de test.
**15 secondes, trois bips** : remet les réglages d'usine. À garder pour une panne que rien d'autre ne règle.

Si des étiquettes sortent sans arrêt, appuie une fois pour mettre en pause, puis annule l'impression dans Windows.",
@"Rien ne s'imprime
Regarde le voyant en bas à gauche. Un clic dessus revérifie.

**Vert** : l'imprimante répond. Vérifie le papier, le capot et le voyant de l'imprimante elle-même.
**Orange** : une étiquette attend, ou Windows la marque hors connexion. Clique sur Imprimer, l'application propose de la remettre en ligne.
**Rouge** : elle est éteinte, trop loin, ou un téléphone y est connecté. « Port absent » : le Bluetooth de Windows est sans doute coupé.

Le port est écrit sous le voyant. S'il indique **Câble USB** alors que tu imprimes sans câble, clique sur **Retrouver l'imprimante**.

**Retrouver l'imprimante**, sous le dessin, cherche ce qui ne va pas dans Windows.

L'imprimante ne dit pas à l'ordinateur s'il manque du papier. Regarde sa lumière : voir **Voyants de l'imprimante**.",
@"Imprimante introuvable
1.  Allume l'imprimante et déconnecte le téléphone.
2.  Clique sur **Retrouver l'imprimante**, en bas à gauche.
3.  Lis ce qui est proposé et réponds **Oui** pour réparer. Windows peut demander une autorisation.

L'application sait la recréer, la renommer, corriger son port et la remettre en ligne. Elle ne change rien sans te demander.

S'il faut refaire la connexion Bluetooth, débranche d'abord le câble USB, éteins l'imprimante et rallume-la : sans cela, Windows ne peut pas la connecter. L'application ouvre les réglages de Windows : ajoute l'appareil **Y428BT**, puis recommence. Le pilote VEVOR doit être installé.

En dépannage, elle peut aussi être branchée avec le câble USB.",
@"Apparence et langue
1.  Clique sur **Apparence**.
2.  Clique sur un skin : l'application change tout de suite.

**English**, dans le menu à gauche, passe l'application en anglais.

Tes choix sont gardés pour la prochaine fois. Ils ne changent jamais l'étiquette imprimée.",
@"Mettre à jour l'application
1.  Quand une nouvelle version existe, un bouton **Mise à jour** apparaît dans le menu à gauche. Clique dessus.
2.  Lis ce qui change, puis clique sur **Installer**.
3.  L'application se ferme, s'installe, puis se rouvre toute seule.

Tes adresses et tes réglages sont gardés. Imprime d'abord l'étiquette en cours : le texte tapé n'est pas gardé.

Pour chercher toi-même, clique sur **À propos**, puis sur **Rechercher une mise à jour**. La case en dessous coupe la recherche du lancement.

L'application lit seulement un petit fichier sur GitHub, une fois par jour. Elle n'envoie ni adresse ni étiquette.",
    };

    public const string NomAppli = "Etiq_Colis";
    static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }

    void Aide()
    {
        string[] sujets = Langue.Anglais ? Langue.SujetsAnglais : Sujets;
        using (Form d = Dialogue("Aide", 860, 550))
        {
            ListBox liste = Liste(sujets.Select(s => s.Split('\n')[0].Trim()));
            liste.Location = new Point(14, 14);
            liste.Size = new Size(250, 522);
            RichTextBox texte = new RichTextBox { Location = new Point(292, 20), Size = new Size(548, 470), BorderStyle = BorderStyle.None, ReadOnly = true, TabStop = false };
            BoutonRond fermer = new BoutonRond { Text = "Fermer", DialogResult = DialogResult.Cancel, Location = new Point(744, 502), Size = new Size(100, 34) };
            BoutonRond manuel = new BoutonRond { Text = "Manuel de l'imprimante", Genre = Genre.Accent, Location = new Point(462, 502), Size = new Size(210, 34) };
            BoutonRond notice = new BoutonRond { Text = "Notice illustrée", Genre = Genre.Accent, Location = new Point(292, 502), Size = new Size(160, 34) };
            notice.Click += (s, e) => Notice(d);
            manuel.Click += (s, e) => Manuel(d);
            liste.SelectedIndexChanged += (s, e) => { if (liste.SelectedIndex >= 0) Rediger(texte, sujets[liste.SelectedIndex]); };
            d.Controls.AddRange(new Control[] { liste, texte, notice, manuel, fermer });
            d.CancelButton = fermer;
            Style.Appliquer(d, false);
            Langue.Appliquer(d);
            texte.BackColor = Style.Skin.Page;
            texte.ForeColor = Style.Skin.Texte;
            liste.SelectedIndex = 0;
            d.ShowDialog(this);
        }
    }

    static ListBox Liste(IEnumerable<string> titres)
    {
        ListBox l = new ListBox { BorderStyle = BorderStyle.None, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 38, IntegralHeight = false };
        l.Items.AddRange(titres.ToArray<object>());
        l.DrawItem += (s, e) =>
        {
            if (e.Index < 0) return;
            bool choisi = (e.State & DrawItemState.Selected) != 0;
            using (Brush b = new SolidBrush(choisi ? Style.Skin.Accent : l.BackColor)) e.Graphics.FillRectangle(b, e.Bounds);
            TextRenderer.DrawText(e.Graphics, (string)l.Items[e.Index], l.Font, new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height),
                choisi ? Style.Skin.AccentTexte : l.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        return l;
    }

    // PDF de Vevor : anglais pages 1 à 26, français pages 29 à 54, avec les mêmes chapitres
    const int NombrePages = 26, PagesAvantFrancais = 28;
    static readonly string[] Chapitres = { "Présentation", "Branchement au PC", "Mise en place des étiquettes", "Installation du pilote", "Réglages d'impression", "Installation sans fil",
        "Conseils d'utilisation", "Voyants", "Bouton de l'imprimante", "Sécurité et entretien", "Caractéristiques", "Recyclage et avertissements" };
    static readonly int[] Debuts = { 1, 6, 8, 10, 14, 18, 20, 21, 22, 23, 24, 25 };

    void Manuel(Form parent)
    {
        if (!File.Exists(Path.Combine(dossier, "manuel_vevor.pdf")) && !ObtenirManuel(parent)) return;
        Lecteur(parent, "Manuel de l'imprimante", "manuel_vevor.pdf", Langue.Anglais ? 0 : PagesAvantFrancais, NombrePages, PagesAvantFrancais + NombrePages, Chapitres, Debuts, "Ouvrir le PDF complet");
    }

    // Notice de l'application : notice_fr.pdf et notice_en.pdf ont la même pagination (voir notice_source)
    const int PagesNotice = 16;
    static readonly string[] ChapitresNotice = { "Couverture et sommaire", "1. Installer et connecter", "2. L'écran en un coup d'œil", "3. Publipostage", "4. Colis et images", "5. Tailles et rouleau",
        "6. Retrouver et supprimer", "7. Apparence et langue", "8. Voyants et pannes", "9. Mise à jour et copies", "Licence et mentions" };
    static readonly int[] DebutsNotice = { 1, 3, 4, 5, 7, 10, 11, 12, 13, 15, 16 };

    void Notice(Form parent)
    {
        Lecteur(parent, "Notice illustrée", Langue.Anglais ? "notice_en.pdf" : "notice_fr.pdf", 0, PagesNotice, PagesNotice, ChapitresNotice, DebutsNotice, "Ouvrir le PDF");
    }

    // avant : pages du fichier à sauter ; attendues : nombre de pages que le fichier doit avoir au moins
    void Lecteur(Form parent, string titre, string nom, int avant, int nombre, int attendues, string[] chapitres, int[] debuts, string ouvrir)
    {
        string fichier = Path.Combine(dossier, nom);
        PdfDocument doc;
        parent.Cursor = Cursors.WaitCursor;
        try { doc = Pdf.Ouvrir(fichier); }
        catch (Exception ex) { Message(Langue.T("Le fichier « {0} » ne peut pas être ouvert. Il doit être dans le dossier de l'application.\n\n", nom) + ex.Message); return; }
        finally { parent.Cursor = Cursors.Default; }
        if (doc.PageCount < attendues) { Message(Langue.T("Le fichier « {0} » n'est pas celui attendu.", nom)); return; }

        int haut = Math.Min(860, Screen.FromControl(parent).WorkingArea.Height - 60);
        using (Form d = Dialogue(titre, 930, haut))
        {
            d.FormBorderStyle = FormBorderStyle.Sizable;
            d.MaximizeBox = true;
            d.MinimumSize = new Size(900, 560);
            d.ShowIcon = false;
            d.KeyPreview = true;
            TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(12) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 245));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ListBox liste = Liste(chapitres.Select(Langue.T));
            liste.Dock = DockStyle.Fill;
            VueEtiquette vue = new VueEtiquette();
            Label numero = new Label { AutoSize = true, Margin = new Padding(6, 13, 6, 3) };
            int page = 0;
            bool suit = false;
            Action<int> aller = n =>
            {
                n = Math.Max(1, Math.Min(nombre, n));
                if (n == page) return;
                try
                {
                    SizeF taille = Pdf.Taille(doc, avant + n - 1);
                    Bitmap b = Pdf.Rendre(doc, avant + n - 1, new RectangleF(PointF.Empty, taille), 1200, (int)(1200 * taille.Height / taille.Width));
                    if (vue.Image != null) vue.Image.Dispose();
                    vue.Image = b;
                }
                catch (Exception ex) { Message(Langue.T("Cette page ne peut pas être affichée :\n") + ex.Message); return; }
                page = n;
                vue.Invalidate();
                numero.Text = Langue.T("Page {0} sur {1}", n, nombre);
                suit = true;
                liste.SelectedIndex = Array.FindLastIndex(debuts, x => x <= n);
                suit = false;
            };
            liste.SelectedIndexChanged += (s, e) => { if (!suit && liste.SelectedIndex >= 0) aller(debuts[liste.SelectedIndex]); };
            FlowLayoutPanel bas = Barre();
            bas.Controls.Add(Bouton("< Précédent", () => aller(page - 1)));
            bas.Controls.Add(numero);
            bas.Controls.Add(Bouton("Suivant >", () => aller(page + 1)));
            bas.Controls.Add(Bouton(ouvrir, () => { try { Process.Start(fichier); } catch (Exception ex) { Message(ex.Message); } }));
            BoutonRond fermer = Bouton("Fermer", () => { });
            fermer.DialogResult = DialogResult.Cancel;
            bas.Controls.Add(fermer);
            t.Controls.Add(liste, 0, 0);
            t.SetRowSpan(liste, 2);
            t.Controls.Add(vue, 1, 0);
            t.Controls.Add(bas, 1, 1);
            d.Controls.Add(t);
            d.CancelButton = fermer;
            d.KeyDown += (s, e) =>
            {
                int pas = e.KeyCode == Keys.Right || e.KeyCode == Keys.PageDown ? 1 : e.KeyCode == Keys.Left || e.KeyCode == Keys.PageUp ? -1 : 0;
                if (pas == 0) return;
                e.Handled = true;
                aller(page + pas);
            };
            d.MouseWheel += (s, e) => aller(page - Math.Sign(e.Delta));
            Style.Appliquer(d, false);
            Langue.Appliquer(d);
            aller(1);
            d.ShowDialog(parent);
            if (vue.Image != null) vue.Image.Dispose();
        }
    }

    static void Rediger(RichTextBox r, string sujet)
    {
        string[] parts = sujet.Replace("\r", "").Split(new[] { '\n' }, 2);
        r.Clear();
        using (Font titre = new Font(r.Font.FontFamily, 15f, FontStyle.Bold), normal = new Font(r.Font.FontFamily, 10.5f), gras = new Font(r.Font.FontFamily, 10.5f, FontStyle.Bold))
        {
            r.SelectionFont = titre;
            r.AppendText(parts[0] + "\n\n");
            string[] morceaux = parts[1].Split(new[] { "**" }, StringSplitOptions.None);
            for (int i = 0; i < morceaux.Length; i++)
            {
                r.SelectionStart = r.TextLength;
                r.SelectionFont = i % 2 == 1 ? gras : normal;
                r.AppendText(morceaux[i]);
            }
        }
        // pastilles de couleur devant les voyants
        for (int i = r.Text.IndexOf('●'); i >= 0; i = r.Text.IndexOf('●', i + 1))
        {
            string suite = r.Text.Substring(i);
            r.Select(i, 1);
            r.SelectionColor = suite.StartsWith("● Vert") || suite.StartsWith("● Green") || r.Text[i - 1] == '●' ? Color.FromArgb(34, 164, 87) : suite.StartsWith("● Bleu") || suite.StartsWith("● Blue") ? Color.FromArgb(50, 130, 230) : Color.FromArgb(222, 50, 50);
        }
        r.Select(0, 0);
    }

    void APropos()
    {
        using (Form d = Dialogue("À propos", 520, 500))
        using (Image logo = Image.FromStream(Style.Ressource("logo.png")))
        using (Font grand = new Font(d.Font.FontFamily, 15f, FontStyle.Bold))
        {
            string port;
            try { port = EtatImprimante.Port(); } catch (Exception) { port = ""; }
            d.Controls.Add(new PictureBox { Image = logo, SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(20, 18), Size = new Size(84, 84) });
            d.Controls.Add(new Label { Text = NomAppli, Font = grand, AutoSize = true, Location = new Point(116, 18) });
            d.Controls.Add(new Label { Text = Langue.T("compatible\nVEVOR Y428BT").Replace('\n', ' '), AutoSize = true, Location = new Point(119, 52) });
            d.Controls.Add(new Label { Text = "Version " + Version, AutoSize = true, Location = new Point(119, 76) });
            Label texte = new Label
            {
                Location = new Point(20, 118), AutoSize = true, MaximumSize = new Size(480, 0),
                Text = Langue.T("Imprime des adresses et des étiquettes de colis sur la Vevor.") + "\n\n"
                    + Langue.T("Imprimante : ") + Imprimante.Nom + (port == "" ? Langue.T(" (introuvable dans Windows)") : ", port " + port) + "\n"
                    + Langue.T("Étiquettes enregistrées : ") + Path.GetFileName(classeur) + "\n"
                    + Langue.T("Apparence : ") + Langue.T(Style.Skin.Nom) + "\n\n"
                    + Langue.T("© 2026 Nicolas2i, licence GPL v3. Sans garantie.") + "\n"
                    + Langue.T("VEVOR est une marque déposée appartenant à son propriétaire. Application indépendante, ni liée à VEVOR ni approuvée par VEVOR.")
            };
            d.Controls.Add(texte);
            BoutonRond ouvrir = new BoutonRond { Text = "Ouvrir le dossier", Location = new Point(20, 450), Size = new Size(150, 34) };
            BoutonRond licence = new BoutonRond { Text = "Licence", Location = new Point(180, 450), Size = new Size(100, 34) };
            BoutonRond nouveautes = new BoutonRond { Text = "Nouveautés", Location = new Point(290, 450), Size = new Size(110, 34) };
            BoutonRond fermer = new BoutonRond { Text = "Fermer", DialogResult = DialogResult.Cancel, Location = new Point(410, 450), Size = new Size(90, 34) };
            nouveautes.Click += (s, e) => Nouveautes(d);
            licence.Click += (s, e) => { try { Process.Start(Path.Combine(dossier, "LICENCE.txt")); } catch (Exception ex) { Message(ex.Message); } };
            ouvrir.Click += (s, e) => { try { Process.Start(dossier); } catch (Exception ex) { Message(ex.Message); } };
            d.Controls.AddRange(new Control[] { ouvrir, licence, nouveautes, fermer });
            // la fenêtre suit la hauteur du texte, qui dépend du skin et de la langue
            AjouterMaj(d, texte, bas =>
            {
                ouvrir.Top = licence.Top = nouveautes.Top = fermer.Top = bas + 14;
                d.ClientSize = new Size(d.ClientSize.Width, fermer.Bottom + 16);
            });
            d.CancelButton = fermer;
            Style.Appliquer(d, false);
            Langue.Appliquer(d);
            d.ShowDialog(this);
        }
    }

    // Première ligne = titre, comme les sujets de l'aide
    const string Historique = @"Nouveautés
**1.11.1**
Version d'essai de la mise à jour, sans autre changement.

**1.11.0**
Mise à jour depuis l'application : un bouton apparaît dans le menu quand une nouvelle version existe. Le manuel de VEVOR se télécharge depuis l'Aide, et l'installeur sait télécharger le pilote ou prendre celui d'une clé USB.

**1.10.3**
L'installation attend la fin du pilote, propose le Bluetooth ou le câble USB, puis repère l'imprimante et la règle toute seule. « Retrouver l'imprimante » reconnaît mieux une imprimante qui vient d'être ajoutée.

**1.10.2**
Le port de l'imprimante (Bluetooth ou câble USB) est affiché sous son voyant. Le voyant passe au rouge si ce port n'existe plus, par exemple quand le Bluetooth de Windows est coupé.

**1.10.1**
Installation : étape Bluetooth ajoutée. Retrouver l'imprimante aide à passer du câble USB au Bluetooth.

**1.10.0**
Installation guidée : pilote VEVOR proposé, étiquettes d'exemple, test d'impression.

**1.9.0**
Notice illustrée dans l'Aide. Les nouveautés ont leur propre fenêtre.

**1.8.2**
Textes coupés corrigés.

**1.8.1**
Bouton Effacer l'aperçu. L'onglet Adresse devient Publipostage.

**1.8.0**
Impression des images PNG et JPG.

**1.7.0**
Nouveau nom : Etiq_Colis. Plusieurs PDF à la suite, étiquettes toutes prêtes, Mon adresse, Réimprimer la dernière, suppression d'anciennes étiquettes, sauvegardes automatiques, Retrouver l'imprimante.

**1.6.0**
Application en français ou en anglais, installeur.

**1.5.0**
Manuel de l'imprimante dans l'application, aide complétée.

**1.4.0**
Douze skins, aide, voyant de l'imprimante.

**1.3.0**
Nouvelle présentation, nouveau logo.

**1.2.0**
Étiquettes de colis en PDF.

**1.1.0**
Coller une adresse eBay.

**1.0.0**
Première version : adresses, tailles, historique Excel.";

    void Nouveautes(Form parent)
    {
        using (Form d = Dialogue("Nouveautés", 520, 500))
        {
            RichTextBox texte = new RichTextBox { Location = new Point(20, 18), Size = new Size(488, 420), BorderStyle = BorderStyle.None, ReadOnly = true, TabStop = false };
            BoutonRond fermer = new BoutonRond { Text = "Fermer", DialogResult = DialogResult.Cancel, Location = new Point(410, 450), Size = new Size(90, 34) };
            d.Controls.AddRange(new Control[] { texte, fermer });
            d.CancelButton = fermer;
            Style.Appliquer(d, false);
            Langue.Appliquer(d);
            texte.BackColor = Style.Skin.Page;
            texte.ForeColor = Style.Skin.Texte;
            Rediger(texte, Langue.Anglais ? Langue.HistoriqueAnglais : Historique);
            d.ShowDialog(parent);
        }
    }

    void Apparence()
    {
        using (Form d = Dialogue("Apparence", 672, 456))
        {
            FlowLayoutPanel grille = new FlowLayoutPanel { Location = new Point(10, 10), Size = new Size(652, 380) };
            foreach (Skin skin in Skin.Tous)
            {
                Skin k = skin;
                Vignette v = new Vignette(k);
                v.Click += (s, e) => { ChangerSkin(k); Style.Appliquer(d, false); };
                grille.Controls.Add(v);
            }
            BoutonRond fermer = new BoutonRond { Text = "Fermer", DialogResult = DialogResult.Cancel, Location = new Point(556, 408), Size = new Size(100, 34) };
            d.Controls.Add(grille);
            d.Controls.Add(new Label { Text = "Un clic change l'application. Le choix est gardé.", AutoSize = true, Location = new Point(16, 415) });
            d.Controls.Add(fermer);
            d.CancelButton = fermer;
            Style.Appliquer(d, false);
            Langue.Appliquer(d);
            d.ShowDialog(this);
        }
    }

    public void ChangerSkin(Skin s)
    {
        Style.Skin = s;
        Habiller();
        try { File.WriteAllText(Path.Combine(dossier, "apparence.txt"), s.Nom); }
        catch (Exception ex) { etat.Text = Langue.T("Apparence non enregistrée : ") + ex.Message; }
    }

    // Passe de l'une à l'autre sans toucher à la saisie ni au PDF ouvert
    public void ChangerLangue()
    {
        Langue.Anglais = !Langue.Anglais;
        SuspendLayout();
        Langue.Appliquer(this);
        etat.Text = "";
        Disposer();
        if (courant != null) RafraichirColis(); else RafraichirPile();
        carteImprimante.Etat = carteImprimante.Etat;
        MontrerMaj();
        bulle.SetToolTip(carteImprimante, Langue.T(carteImprimante.Etat.Conseil));
        ResumeLayout(true);
        try { File.WriteAllText(Path.Combine(dossier, "langue.txt"), Langue.Anglais ? "en" : "fr"); }
        catch (Exception ex) { etat.Text = Langue.T("Langue non enregistrée : ") + ex.Message; }
    }

    static void LireSkin(string dossier)
    {
        try
        {
            string nom = File.ReadAllText(Path.Combine(dossier, "apparence.txt")).Trim();
            Style.Skin = Skin.Tous.FirstOrDefault(s => s.Nom == nom) ?? Skin.Tous[0];
        }
        catch (IOException) { } // pas encore de choix
        catch (UnauthorizedAccessException) { }
    }

    void Habiller()
    {
        SuspendLayout();
        Style.Appliquer(this, true);
        etat.ForeColor = Style.Skin.Gris;
        infoColis.ForeColor = courant != null && (courant.Reduit || courant.Agrandie) ? Style.Alerte : Style.Skin.Gris;
        ResumeLayout(true);
        Invalidate(true);
    }

    // --- voyant ---
    readonly System.Windows.Forms.Timer rythme = new System.Windows.Forms.Timer { Interval = 60000 };
    readonly ToolTip bulle = new ToolTip { AutoPopDelay = 15000 };
    bool verifie;

    void PreparerVoyant()
    {
        rythme.Tick += (s, e) => { if (WindowState != FormWindowState.Minimized) VerifierEtat(); };
        carteImprimante.Click += (s, e) => { carteImprimante.Etat = EtatImprimante.EnCours; VerifierEtat(); };
        Shown += (s, e) => { VerifierEtat(); rythme.Start(); };
        FormClosed += (s, e) => rythme.Dispose();
    }

    void VerifierEtat()
    {
        if (verifie) return;
        verifie = true;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            EtatImprimante r;
            string port = "";
            bool sansFil = false;
            try { port = EtatImprimante.Port(); sansFil = EtatImprimante.SansFil(port); } catch (Exception) { } // port illisible : rien n'est affiché
            try { r = EtatImprimante.Lire(); } catch (Exception) { r = EtatImprimante.Installee; } // état illisible : ne pas alarmer
            try
            {
                BeginInvoke((Action)(() =>
                {
                    verifie = false;
                    if (r == null) r = EtatImprimante.Installee;
                    carteImprimante.Port = port;
                    carteImprimante.SansFil = sansFil;
                    carteImprimante.Etat = r;
                    bulle.SetToolTip(carteImprimante, Langue.T(r.Conseil));
                }));
            }
            catch (InvalidOperationException) { } // fenêtre fermée entre-temps
        });
    }
}
