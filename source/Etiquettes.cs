// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// Etiq_Colis 1.11.0 - saisie, aperçu, impression et historique Excel
// Compiler avec compiler.cmd (.NET Framework, rien à installer)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Management;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Linq;

[assembly: AssemblyTitle("Etiq_Colis")]
[assembly: AssemblyCopyright("© 2026 Nicolas2i, licence GPL v3")]
[assembly: AssemblyVersion("1.11.0.0")]

public class Format
{
    public int L, H;        // mm : largeur dans l'imprimante, hauteur d'avance
    public bool Tourne;     // texte tourné d'un quart de tour
    public override string ToString() { return L + " x " + H + " mm"; }
    public Format Copie() { return (Format)MemberwiseClone(); }

    // « 100 x 50 mm » ; null si la taille est illisible ou impossible
    public static Format Lire(string texte)
    {
        string[] t = texte.Replace("mm", "").Split('x');
        int l, h;
        return t.Length == 2 && int.TryParse(t[0], out l) && int.TryParse(t[1], out h) && l >= 20 && l <= 108 && h >= 15 && h <= 300
            ? new Format { L = l, H = h, Tourne = h > l } : null;
    }
}

public class Entree
{
    public string Date = "", Taille = "";
    public int Quantite = 1, Rang; // Rang : numéro de ligne dans le fichier Excel
    public List<string> Lignes = new List<string>();
}

// Une étiquette à envoyer. Preparer reçoit la quantité, ce qui permet d'en réimprimer une seule
public class Travail
{
    public Func<int, PrintDocument> Preparer;
    public Entree Entree;
    public Action Fait;
}

// ---------- Dessin : le même code sert à l'aperçu et à l'impression ----------
public static class Dessin
{
    const float EtirementMax = 1.3f;

    // g doit être en millimètres, origine en haut à gauche de l'étiquette. motif : dessin d'un modèle, ou null
    public static void Tracer(Graphics g, float w, float h, bool tourne, IEnumerable<string> texte, string motif)
    {
        List<string> lignes = texte.Select(t => t.Trim()).Where(t => t != "").ToList();
        if (!string.IsNullOrEmpty(motif))
        {
            GraphicsState avant = g.Save();
            if (tourne)
            {
                g.TranslateTransform(w, 0);
                g.RotateTransform(90);
                float x = w; w = h; h = x;
            }
            // dessin à gauche d'une étiquette couchée, en haut d'une étiquette debout
            bool couche = w >= h;
            float bord = Math.Min(4f, Math.Min(w, h) * 0.08f);
            float taille = lignes.Count == 0 ? Math.Min(w, h) - 2 * bord : couche ? Math.Min(h - 2 * bord, w * 0.36f) : Math.Min(w - 2 * bord, h * 0.42f);
            bool seul = lignes.Count == 0;
            Modele.Dessiner(g, motif, new RectangleF(couche && !seul ? bord : (w - taille) / 2, couche || seul ? (h - taille) / 2 : bord, taille, taille));
            if (couche) { g.TranslateTransform(taille + bord, 0); w -= taille + bord; }
            else { g.TranslateTransform(0, taille + bord); h -= taille + bord; }
            Tracer(g, w, h, false, lignes, null);
            g.Restore(avant);
            return;
        }
        if (lignes.Count == 0) return;
        GraphicsState etat = g.Save();
        if (tourne)
        {
            g.TranslateTransform(w, 0);
            g.RotateTransform(90);
            float x = w; w = h; h = x;
        }
        float cote = Math.Min(w, h), marge = Math.Min(3.5f, cote * 0.07f), ecart = Math.Min(3f, cote * 0.06f);
        ecart = Math.Min(ecart, h * 0.25f / lignes.Count);
        float largeur = w - 2 * marge;
        float dispo = h - 2 * marge - (lignes.Count - 1) * ecart;

        List<GraphicsPath> chemins = new List<GraphicsPath>();
        List<RectangleF> cadres = new List<RectangleF>();
        List<float> voulu = new List<float>();
        using (FontFamily police = new FontFamily("Arial"))
        {
            RectangleF capitale;
            using (GraphicsPath r = Chemin("H", police)) capitale = r.GetBounds();
            foreach (string l in lignes)
            {
                GraphicsPath p = Chemin(l, police);
                RectangleF b = p.GetBounds();
                // au moins la hauteur d'une majuscule, sinon un tiret deviendrait énorme
                float haut = Math.Min(b.Top, capitale.Top), bas = Math.Max(b.Bottom, capitale.Bottom);
                b = new RectangleF(b.X, haut, Math.Max(b.Width, 1f), bas - haut);
                chemins.Add(p); cadres.Add(b);
                voulu.Add(b.Height * largeur / b.Width * EtirementMax);
            }
        }

        // Hauteur commune la plus grande possible ; les lignes longues prennent moins et laissent la place
        float plafond = dispo;
        if (voulu.Sum(v => Math.Min(v, plafond)) > dispo)
        {
            float bas = 0, haut = dispo;
            for (int i = 0; i < 40; i++)
            {
                plafond = (bas + haut) / 2;
                if (voulu.Sum(v => Math.Min(v, plafond)) > dispo) haut = plafond; else bas = plafond;
            }
            plafond = bas;
        }
        float reste = (dispo - voulu.Sum(v => Math.Min(v, plafond))) / lignes.Count;
        float y = marge + reste / 2;
        for (int i = 0; i < lignes.Count; i++)
        {
            RectangleF b = cadres[i];
            float hl = Math.Min(voulu[i], plafond);
            float sy = hl / b.Height, sx = Math.Min(largeur / b.Width, sy);
            float x = marge + (largeur - b.Width * sx) / 2;
            using (Matrix m = new Matrix(sx, 0, 0, sy, x - b.X * sx, y - b.Y * sy)) chemins[i].Transform(m);
            g.FillPath(Brushes.Black, chemins[i]);
            chemins[i].Dispose();
            y += hl + ecart + reste;
        }
        g.Restore(etat);
    }

    static GraphicsPath Chemin(string t, FontFamily police)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddString(t, police, (int)FontStyle.Bold, 100, new PointF(0, 0), StringFormat.GenericTypographic);
        return p;
    }
}

// ---------- Fichier Excel (.xlsx) : on ajoute une ligne sans toucher au reste ----------
public static class Classeur
{
    public const int MaxLignes = 8;
    static readonly XNamespace N = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    static readonly XNamespace P = "http://schemas.openxmlformats.org/package/2006/relationships";

    static List<string> Entetes()
    {
        List<string> e = new List<string> { "Date", "Format", "Quantité" };
        for (int i = 1; i <= MaxLignes; i++) e.Add("Ligne " + i);
        return e;
    }

    // Travaille sur une copie : une erreur laisse le fichier d'origine intact
    static void Modifier(string fichier, Action<ZipArchive, XDocument> action)
    {
        string temp = fichier + ".tmp";
        File.Delete(temp);
        try
        {
            bool existe = File.Exists(fichier);
            if (existe) File.Copy(fichier, temp); else Creer(temp);
            using (ZipArchive zip = ZipFile.Open(temp, ZipArchiveMode.Update))
            {
                string nom = NomFeuille(zip);
                XDocument doc = Lire(zip, nom);
                action(zip, doc);
                doc.Root.Elements(N + "dimension").Remove();
                Ecrire(zip, nom, doc);
            }
            if (existe) File.Replace(temp, fichier, null); else File.Move(temp, fichier);
        }
        finally { try { File.Delete(temp); } catch (IOException) { } }
    }

    // Retire les lignes choisies et remonte les suivantes
    public static void Supprimer(string fichier, List<Entree> choix)
    {
        Modifier(fichier, (zip, doc) =>
        {
            XElement donnees = doc.Root.Element(N + "sheetData");
            List<string> partages = Partages(zip);
            Dictionary<string, int> cols = Colonnes(donnees, partages);
            foreach (Entree e in choix)
            {
                XElement r = donnees.Elements(N + "row").Skip(1).FirstOrDefault(x => (int)x.Attribute("r") == e.Rang);
                Entree trouve = r == null ? null : Relire(r, cols, partages);
                // le fichier a pu être modifié dans Excel depuis l'affichage de la liste
                if (trouve == null || trouve.Date != e.Date || !trouve.Lignes.SequenceEqual(e.Lignes))
                    throw new InvalidDataException(Langue.T("Le fichier Excel a changé entre-temps. Rien n'a été supprimé : rouvre la liste, puis recommence."));
                r.Remove();
            }
            // formules, tableaux ou cellules fusionnées ajoutés à la main : laisser des lignes vides plutôt que de tout décaler
            string[] fragiles = { "f", "mergeCell", "tablePart", "autoFilter", "hyperlink", "conditionalFormatting", "dataValidation", "legacyDrawing", "drawing" };
            if (doc.Root.Descendants().Any(x => fragiles.Contains(x.Name.LocalName))) return;
            List<int> partis = choix.Select(e => e.Rang).ToList();
            foreach (XElement r in donnees.Elements(N + "row"))
            {
                int num = (int)r.Attribute("r"), neuf = num - partis.Count(p => p < num);
                if (neuf == num) continue;
                r.SetAttributeValue("r", neuf);
                foreach (XElement c in r.Elements(N + "c")) c.SetAttributeValue("r", Lettre(Colonne((string)c.Attribute("r"))) + neuf);
            }
        });
    }

    public static void Ajouter(string fichier, Entree e)
    {
        Modifier(fichier, (zip, doc) =>
        {
                XElement donnees = doc.Root.Element(N + "sheetData");
                List<string> partages = Partages(zip);
                Dictionary<string, int> cols = Colonnes(donnees, partages);
                XElement derniere = donnees.Elements(N + "row").Last(r => r.Elements(N + "c").Any(c => Valeur(c, partages) != ""));
                int num = (int)derniere.Attribute("r") + 1;
                donnees.Elements(N + "row").Where(r => (int)r.Attribute("r") == num).Remove();

                SortedDictionary<int, XElement> cellules = new SortedDictionary<int, XElement>();
                int style = StyleDate(zip);
                XElement date = style > 0
                    ? new XElement(N + "c", new XAttribute("s", style), new XElement(N + "v", DateTime.Now.ToOADate().ToString("R", CultureInfo.InvariantCulture)))
                    : Texte(DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                cellules[cols["Date"]] = date;
                cellules[cols["Format"]] = Texte(e.Taille);
                cellules[cols["Quantité"]] = new XElement(N + "c", new XElement(N + "v", e.Quantite));
                for (int i = 0; i < e.Lignes.Count && i < MaxLignes; i++) cellules[cols["Ligne " + (i + 1)]] = Texte(e.Lignes[i]);
                foreach (KeyValuePair<int, XElement> c in cellules) c.Value.SetAttributeValue("r", Lettre(c.Key) + num);
                derniere.AddAfterSelf(new XElement(N + "row", new XAttribute("r", num), cellules.Values));
        });
    }

    // Copie du fichier à chaque lancement, si elle diffère de la précédente. Garde les dix dernières
    public static void Sauvegarder(string fichier, string dossier)
    {
        if (!File.Exists(fichier)) return;
        byte[] octets;
        using (FileStream f = new FileStream(fichier, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (MemoryStream m = new MemoryStream()) { f.CopyTo(m); octets = m.ToArray(); }
        Directory.CreateDirectory(dossier);
        List<string> copies = Copies(dossier);
        if (copies.Count > 0 && File.ReadAllBytes(copies.Last()).SequenceEqual(octets)) return;
        File.WriteAllBytes(Path.Combine(dossier, "etiquettes_" + DateTime.Now.ToString("yyyy-MM-dd_HH'h'mm'm'ss") + ".xlsx"), octets);
        copies = Copies(dossier);
        foreach (string vieux in copies.Take(copies.Count - 10)) File.Delete(vieux);
    }

    static List<string> Copies(string dossier)
    {
        return Directory.GetFiles(dossier, "etiquettes_*.xlsx").Where(f => Regex.IsMatch(Path.GetFileName(f), @"^etiquettes_\d{4}-\d\d-\d\d_\d\dh\d\dm\d\d\.xlsx$")).OrderBy(f => f, StringComparer.Ordinal).ToList();
    }

    public static List<Entree> Tout(string fichier)
    {
        List<Entree> res = new List<Entree>();
        if (!File.Exists(fichier)) return res;
        // FileShare.ReadWrite : lisible même si Excel a le fichier ouvert
        using (FileStream fs = new FileStream(fichier, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Read))
        {
            XElement donnees = Lire(zip, NomFeuille(zip)).Root.Element(N + "sheetData");
            List<string> partages = Partages(zip);
            Dictionary<string, int> cols = Colonnes(donnees, partages);
            foreach (XElement r in donnees.Elements(N + "row").Skip(1))
            {
                Entree e = Relire(r, cols, partages);
                if (e.Lignes.Count > 0) res.Add(e);
            }
        }
        return res;
    }

    static Entree Relire(XElement r, Dictionary<string, int> cols, List<string> partages)
    {
        Dictionary<int, string> v = new Dictionary<int, string>();
        foreach (XElement c in r.Elements(N + "c")) v[Colonne((string)c.Attribute("r"))] = Valeur(c, partages);
        Func<string, string> lire = n => { string s; return v.TryGetValue(cols[n], out s) ? s : ""; };
        Entree e = new Entree { Date = lire("Date"), Taille = lire("Format"), Rang = (int)r.Attribute("r") };
        int q; e.Quantite = int.TryParse(lire("Quantité"), out q) ? q : 1;
        for (int i = 1; i <= MaxLignes; i++) if (lire("Ligne " + i).Trim() != "") e.Lignes.Add(lire("Ligne " + i));
        double d;
        if (double.TryParse(e.Date, NumberStyles.Float, CultureInfo.InvariantCulture, out d) && d > 1 && d < 2900000)
            e.Date = DateTime.FromOADate(d).ToString("dd/MM/yyyy HH:mm");
        return e;
    }

    static Dictionary<string, int> Colonnes(XElement donnees, List<string> partages)
    {
        Dictionary<string, int> cols = new Dictionary<string, int>();
        XElement tete = donnees.Elements(N + "row").FirstOrDefault();
        if (tete != null)
            foreach (XElement c in tete.Elements(N + "c")) cols[Langue.Cle(Valeur(c, partages).Trim())] = Colonne((string)c.Attribute("r"));
        string manque = Entetes().FirstOrDefault(x => !cols.ContainsKey(x));
        if (manque != null) throw new InvalidDataException(Langue.T("La colonne « {0} » manque sur la première ligne du fichier Excel.", Langue.T(manque)));
        return cols;
    }

    static string Valeur(XElement c, List<string> partages)
    {
        string t = (string)c.Attribute("t");
        if (t == "inlineStr") return string.Concat(c.Descendants(N + "t").Select(x => x.Value));
        string v = (string)c.Element(N + "v") ?? "";
        return t == "s" && v != "" ? partages[int.Parse(v)] : v;
    }

    static List<string> Partages(ZipArchive zip)
    {
        if (zip.GetEntry("xl/sharedStrings.xml") == null) return new List<string>();
        return Lire(zip, "xl/sharedStrings.xml").Root.Elements(N + "si")
            .Select(si => string.Concat(si.Descendants(N + "t").Where(t => t.Parent.Name != N + "rPh").Select(t => t.Value))).ToList();
    }

    static string NomFeuille(ZipArchive zip)
    {
        string id = (string)Lire(zip, "xl/workbook.xml").Root.Element(N + "sheets").Elements(N + "sheet").First().Attribute(R + "id");
        string cible = (string)Lire(zip, "xl/_rels/workbook.xml.rels").Root.Elements(P + "Relationship").First(x => (string)x.Attribute("Id") == id).Attribute("Target");
        return cible.StartsWith("/") ? cible.Substring(1) : "xl/" + cible;
    }

    // 22 = format date et heure intégré à Excel
    static int StyleDate(ZipArchive zip)
    {
        XElement xfs = Lire(zip, "xl/styles.xml").Root.Element(N + "cellXfs");
        return xfs == null ? -1 : xfs.Elements(N + "xf").ToList().FindIndex(x => (string)x.Attribute("numFmtId") == "22");
    }

    static XElement Texte(string s)
    {
        return new XElement(N + "c", new XAttribute("t", "inlineStr"),
            new XElement(N + "is", new XElement(N + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), s)));
    }

    static string Lettre(int n)
    {
        string s = "";
        for (; n > 0; n = (n - 1) / 26) s = (char)('A' + (n - 1) % 26) + s;
        return s;
    }

    static int Colonne(string reference)
    {
        int n = 0;
        foreach (char c in reference) { if (c < 'A' || c > 'Z') break; n = n * 26 + (c - 'A' + 1); }
        return n;
    }

    static XDocument Lire(ZipArchive zip, string nom)
    {
        using (Stream s = zip.GetEntry(nom).Open()) return XDocument.Load(s);
    }

    static void Ecrire(ZipArchive zip, string nom, XDocument doc)
    {
        ZipArchiveEntry ancien = zip.Mode == ZipArchiveMode.Update ? zip.GetEntry(nom) : null;
        if (ancien != null) ancien.Delete();
        using (Stream s = zip.CreateEntry(nom).Open()) doc.Save(s);
    }

    static void Creer(string fichier)
    {
        XNamespace ct = "http://schemas.openxmlformats.org/package/2006/content-types";
        string app = "application/vnd.openxmlformats-officedocument.spreadsheetml.";
        string rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/";
        using (ZipArchive zip = ZipFile.Open(fichier, ZipArchiveMode.Create))
        {
            Ecrire(zip, "[Content_Types].xml", new XDocument(new XElement(ct + "Types",
                new XElement(ct + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(ct + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                new XElement(ct + "Override", new XAttribute("PartName", "/xl/workbook.xml"), new XAttribute("ContentType", app + "sheet.main+xml")),
                new XElement(ct + "Override", new XAttribute("PartName", "/xl/worksheets/sheet1.xml"), new XAttribute("ContentType", app + "worksheet+xml")),
                new XElement(ct + "Override", new XAttribute("PartName", "/xl/styles.xml"), new XAttribute("ContentType", app + "styles+xml")))));
            Ecrire(zip, "_rels/.rels", new XDocument(new XElement(P + "Relationships", Lien("rId1", rel + "officeDocument", "xl/workbook.xml"))));
            Ecrire(zip, "xl/_rels/workbook.xml.rels", new XDocument(new XElement(P + "Relationships",
                Lien("rId1", rel + "worksheet", "worksheets/sheet1.xml"), Lien("rId2", rel + "styles", "styles.xml"))));
            Ecrire(zip, "xl/workbook.xml", new XDocument(new XElement(N + "workbook", new XAttribute(XNamespace.Xmlns + "r", R),
                new XElement(N + "sheets", new XElement(N + "sheet", new XAttribute("name", "Etiquettes"), new XAttribute("sheetId", 1), new XAttribute(R + "id", "rId1"))))));
            Ecrire(zip, "xl/styles.xml", new XDocument(new XElement(N + "styleSheet",
                new XElement(N + "fonts", new XAttribute("count", 2), Police(false), Police(true)),
                new XElement(N + "fills", new XAttribute("count", 2),
                    new XElement(N + "fill", new XElement(N + "patternFill", new XAttribute("patternType", "none"))),
                    new XElement(N + "fill", new XElement(N + "patternFill", new XAttribute("patternType", "gray125")))),
                new XElement(N + "borders", new XAttribute("count", 1), new XElement(N + "border")),
                new XElement(N + "cellStyleXfs", new XAttribute("count", 1), Xf(0, 0)),
                new XElement(N + "cellXfs", new XAttribute("count", 3), Xf(0, 0), Xf(22, 0), Xf(0, 1)))));
            int[] tailles = { 18, 16, 10 };
            Ecrire(zip, "xl/worksheets/sheet1.xml", new XDocument(new XElement(N + "worksheet",
                new XElement(N + "sheetViews", new XElement(N + "sheetView", new XAttribute("workbookViewId", 0),
                    new XElement(N + "pane", new XAttribute("ySplit", 1), new XAttribute("topLeftCell", "A2"), new XAttribute("activePane", "bottomLeft"), new XAttribute("state", "frozen")))),
                new XElement(N + "cols", Entetes().Select((t, i) => new XElement(N + "col", new XAttribute("min", i + 1), new XAttribute("max", i + 1),
                    new XAttribute("width", i < 3 ? tailles[i] : 26), new XAttribute("customWidth", 1)))),
                new XElement(N + "sheetData", new XElement(N + "row", new XAttribute("r", 1), Entetes().Select((t, i) =>
                {
                    XElement c = Texte(Langue.T(t)); // titres français ou anglais, les deux sont relus
                    c.SetAttributeValue("r", Lettre(i + 1) + "1");
                    c.SetAttributeValue("s", 2);
                    return c;
                }))))));
        }
    }

    static XElement Lien(string id, string type, string cible)
    {
        return new XElement(P + "Relationship", new XAttribute("Id", id), new XAttribute("Type", type), new XAttribute("Target", cible));
    }
    static XElement Police(bool gras)
    {
        return new XElement(N + "font", gras ? new XElement(N + "b") : null,
            new XElement(N + "sz", new XAttribute("val", 11)), new XElement(N + "name", new XAttribute("val", "Calibri")));
    }
    static XElement Xf(int format, int police)
    {
        return new XElement(N + "xf", new XAttribute("numFmtId", format), new XAttribute("fontId", police), new XAttribute("fillId", 0),
            new XAttribute("borderId", 0), new XAttribute("applyNumberFormat", format > 0 ? 1 : 0), new XAttribute("applyFont", police));
    }
}

// ---------- Adresse copiée depuis eBay ----------
public static class Adresse
{
    // eBay écrit « 30650 Occitanie Rochefort-du-gard » : la région est à retirer
    static readonly string[] Regions = new[] {
        "Auvergne-Rhône-Alpes", "Bourgogne-Franche-Comté", "Bretagne", "Centre-Val de Loire", "Corse", "Grand Est", "Hauts-de-France",
        "Île-de-France", "Normandie", "Nouvelle-Aquitaine", "Occitanie", "Pays de la Loire", "Provence-Alpes-Côte d'Azur",
        "Guadeloupe", "Martinique", "Guyane", "Guyane française", "La Réunion", "Mayotte",
        "Alsace", "Aquitaine", "Auvergne", "Basse-Normandie", "Bourgogne", "Centre", "Champagne-Ardenne", "Franche-Comté", "Haute-Normandie",
        "Languedoc-Roussillon", "Limousin", "Lorraine", "Midi-Pyrénées", "Nord-Pas-de-Calais", "Picardie", "Poitou-Charentes", "Rhône-Alpes"
    }.Select(Simple).OrderByDescending(r => r.Length).ToArray();

    // Retire téléphone, « France » et région ; met la ville en majuscules
    public static List<string> Nettoyer(string brut)
    {
        List<string> res = new List<string>();
        foreach (string l in (brut ?? "").Split('\r', '\n', '\v'))
        {
            string t = Regex.Replace(l, @"[\s\u200B-\u200F\u202A-\u202E\uFEFF]+", " ").Trim();
            if (t == "" || Telephone(t) || Simple(t) == "france") continue;
            Match m = Regex.Match(t, @"^(\d{5}) (.+)$");
            res.Add(m.Success ? m.Groups[1].Value + " " + SansRegion(m.Groups[2].Value).ToUpper(CultureInfo.GetCultureInfo("fr-FR")) : t);
        }
        return res;
    }

    static bool Telephone(string t)
    {
        t = Regex.Replace(t, @"^(t[ée]l([ée]phone)?|mobile|portable)[ .:]*", "", RegexOptions.IgnoreCase);
        return Regex.IsMatch(t, @"^[+\d .()/-]+$") && t.Count(char.IsDigit) >= 9;
    }

    static string SansRegion(string ville)
    {
        string s = Simple(ville);
        string r = Regions.FirstOrDefault(x => s.StartsWith(x + " ") && ville[x.Length] == ' '); // « Bretagne-de-Marsan » reste entier
        return r == null ? ville : ville.Substring(r.Length + 1);
    }

    // Minuscules, sans accent ni tiret ; garde la même longueur que l'original
    static string Simple(string t)
    {
        return new string(t.Select(c => c == '-' || c == '\'' || c == '\u2019' ? ' ' : char.ToLowerInvariant(c.ToString().Normalize(NormalizationForm.FormD)[0])).ToArray());
    }
}

// Zone de texte : coller plusieurs lignes remplit toute l'étiquette
public class Champ : TextBox
{
    public Action CollerPlusieurs;
    protected override void WndProc(ref Message m)
    {
        const int WM_PASTE = 0x302;
        if (m.Msg == WM_PASTE && CollerPlusieurs != null)
        {
            string t = "";
            try { t = Clipboard.GetText(); } catch (System.Runtime.InteropServices.ExternalException) { }
            if (t.Trim().IndexOf('\n') >= 0) { BeginInvoke(CollerPlusieurs); return; }
        }
        base.WndProc(ref m);
    }
}

// ---------- Imprimante ----------
public static class Imprimante
{
    public const string Nom = "VEVOR Y428BT";

    public static bool Installee() { return new PrinterSettings { PrinterName = Nom }.IsValid; }

    public static bool HorsConnexion()
    {
        using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT WorkOffline FROM Win32_Printer WHERE Name='" + Nom + "'"))
            return s.Get().Cast<ManagementBaseObject>().Any(o => (bool)(o["WorkOffline"] ?? false));
    }

    public static int EnAttente()
    {
        using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name FROM Win32_PrintJob"))
            return s.Get().Cast<ManagementBaseObject>().Count(o => ((string)o["Name"] ?? "").StartsWith(Nom + ","));
    }

    public static void RemettreEnLigne()
    {
        using (Process p = Process.Start("rundll32.exe", "printui.dll,PrintUIEntry /Xs /q /n \"" + Nom + "\" attributes -WorkOffline"))
            p.WaitForExit(10000);
    }

    public static PrintDocument Preparer(Format f, List<string> lignes, string motif, int quantite)
    {
        return Document(f, quantite, g =>
        {
            g.PageUnit = GraphicsUnit.Millimeter;
            Dessin.Tracer(g, f.L, f.H, f.Tourne, lignes, motif);
        });
    }

    // Un point de l'image = un point de l'imprimante, pour des barres nettes
    public static PrintDocument PreparerImage(Format f, Bitmap image, int quantite)
    {
        return Document(f, quantite, g =>
        {
            g.PageUnit = GraphicsUnit.Pixel;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(image, new Rectangle(0, 0, image.Width, image.Height), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel);
        });
    }

    static PrintDocument Document(Format f, int quantite, Action<Graphics> dessiner)
    {
        PrintDocument d = new PrintDocument();
        d.PrinterSettings.PrinterName = Nom;
        d.DocumentName = Langue.T("Etiquette {0}", f);
        d.PrintController = new StandardPrintController();
        d.DefaultPageSettings.PaperSize = new PaperSize(f.ToString(), Centiemes(f.L), Centiemes(f.H));
        d.DefaultPageSettings.Landscape = false;
        int restant = quantite;
        d.PrintPage += (s, e) =>
        {
            dessiner(e.Graphics);
            e.HasMorePages = --restant > 0;
        };
        return d;
    }

    static int Centiemes(int mm) { return (int)Math.Round(mm / 0.254); }
}

public class Apercu : PanneauVue
{
    public Format Format;
    public string Motif;
    public List<string> Lignes = new List<string>();

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Format == null) return;
        const int bord = 22;
        float k = Math.Min((Width - 2f * bord) / Format.L, (Height - 2f * bord) / Format.H);
        if (k <= 0) return;
        float w = Format.L * k, h = Format.H * k, x = (Width - w) / 2, y = (Height - h) / 2;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Style.Ombre(e.Graphics, new RectangleF(x, y, w, h));
        e.Graphics.FillRectangle(Brushes.White, x, y, w, h);
        e.Graphics.TranslateTransform(x, y);
        e.Graphics.ScaleTransform(k, k);
        Dessin.Tracer(e.Graphics, Format.L, Format.H, Format.Tourne, Lignes, Motif);
    }
}

// ---------- Fenêtre principale ----------
public partial class Fenetre : Form
{
    readonly string dossier, classeur, reglages;
    readonly ComboBox formats = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, Margin = new Padding(3, 9, 8, 3) };
    readonly CheckBox tourne = new CheckBox { Text = "Tourner le texte", AutoSize = true, Margin = new Padding(14, 11, 3, 3) };
    readonly Apercu apercu = new Apercu();
    readonly TableLayoutPanel zone = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
    readonly NumericUpDown quantite = new NumericUpDown { Minimum = 1, Maximum = 100, Width = 60, Margin = new Padding(3, 13, 12, 3) };
    readonly Button plus, imprimer;
    readonly CheckBox enregistrer = new CheckBox { Text = "Enregistrer dans Excel", Checked = true, AutoSize = true, Margin = new Padding(10, 14, 6, 3) }; // recochée à chaque lancement
    readonly Label etat = new Label { Dock = DockStyle.Fill, AutoSize = false, Height = 24, Margin = new Padding(3, 2, 3, 0), TextAlign = ContentAlignment.MiddleLeft };
    readonly BoutonRond retrouver, reimprimer;
    Travail derniere;
    string motif;
    readonly CarteImprimante carteImprimante = new CarteImprimante { Text = Imprimante.Nom };
    readonly List<TextBox> champs = new List<TextBox>();
    readonly Onglet ongletAdresse = new Onglet { Text = "Publipostage" }, ongletColis = new Onglet { Text = "Colis et images" };
    readonly TableLayoutPanel page;
    readonly Control[] vuesAdresse, vuesColis;
    readonly Control vueColis;
    Format pourAdresse, pourColis;
    bool charge;

    public Fenetre(string dossier)
    {
        LireSkin(dossier);
        Langue.Lire(dossier);
        this.dossier = dossier;
        classeur = Path.Combine(dossier, "etiquettes.xlsx");
        reglages = Path.Combine(dossier, "formats.txt");
        Text = NomAppli + " " + Version;
        Font = Style.Police();
        AutoScaleMode = AutoScaleMode.Dpi;
        Rectangle ecran = Screen.PrimaryScreen.WorkingArea;
        ClientSize = new Size(Math.Min(1140, ecran.Width - 30), Math.Min(780, ecran.Height - 50));
        MinimumSize = new Size(1070, 700);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = new Icon(Style.Ressource("etiquette.ico"));

        page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(18, 14, 18, 12) };
        page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 5; i++) page.RowStyles.Add(i == 1 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
        Controls.Add(page);
        retrouver = Bouton("Retrouver l'imprimante", RetrouverImprimante);
        reimprimer = Bouton("Réimprimer la dernière", Reimprimer);
        Controls.Add(BarreNoire());

        FlowLayoutPanel haut = Barre();
        haut.Controls.Add(new LabelGras { Text = "Taille", AutoSize = true, Margin = new Padding(3, 12, 6, 3) });
        haut.Controls.Add(formats);
        haut.Controls.Add(Bouton("Ajouter", AjouterTaille));
        haut.Controls.Add(Bouton("Retirer", RetirerTaille));
        haut.Controls.Add(Bouton("Effacer l'aperçu", Effacer));
        haut.Controls.Add(tourne);
        page.Controls.Add(haut, 0, 0);
        page.Controls.Add(apercu, 0, 1);

        FlowLayoutPanel actions = Barre();
        actions.WrapContents = false;
        BoutonRond coller = Bouton("Coller une adresse", CollerAdresse);
        coller.Genre = Genre.Accent;
        plus = Bouton("+ Ligne", () => { AjouterLigne(""); champs.Last().Focus(); });
        actions.Controls.Add(coller);
        actions.Controls.Add(plus);
        actions.Controls.Add(Bouton("Mon adresse", MonAdresse));
        actions.Controls.Add(Bouton("Toutes prêtes", ToutesPretes));
        Carte carte = new Carte { ColumnCount = 1, RowCount = 2, AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(12, 10, 10, 8), Margin = new Padding(3, 4, 3, 6) };
        carte.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        carte.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        carte.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        carte.Controls.Add(zone, 0, 0);
        carte.Controls.Add(actions, 0, 1);
        page.Controls.Add(carte, 0, 2);

        vueColis = CreerColis();
        page.Controls.Add(vueColis, 0, 3);

        imprimer = Principal("Imprimer", Imprimer);
        TableLayoutPanel pied = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
        reimprimer.Margin = new Padding(3, 9, 3, 3);
        pied.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pied.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        FlowLayoutPanel droite = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        droite.Controls.Add(enregistrer);
        droite.Controls.Add(new Label { Text = "Quantité", AutoSize = true, Margin = new Padding(6, 15, 3, 3) });
        droite.Controls.AddRange(new Control[] { quantite, quantiteColis, imprimer, imprimerColis });
        pied.Controls.Add(reimprimer, 0, 0);
        pied.Controls.Add(droite, 1, 0);
        pied.Controls.Add(etat, 0, 1); pied.SetColumnSpan(etat, 2);
        page.Controls.Add(pied, 0, 4);
        vuesAdresse = new Control[] { apercu, carte, tourne, quantite, imprimer };
        vuesColis = new Control[] { vueColis, quantiteColis, imprimerColis };
        foreach (Control c in vuesColis) c.Visible = false;
        ongletAdresse.Checked = true;
        ongletColis.CheckedChanged += (s, e) => ChangerMode(ongletColis.Checked);

        AllowDrop = true;
        DragEnter += (s, e) => e.Effect = PdfDepose(e) != null ? DragDropEffects.Copy : DragDropEffects.None;
        DragDrop += (s, e) => { string[] f = PdfDepose(e); if (f != null) BeginInvoke((Action)(() => OuvrirPdfs(f))); };

        formats.SelectedIndexChanged += (s, e) =>
        {
            Format f = Choisi;
            if (f == null) return;
            bool autre = ongletColis.Checked && f != pourColis;
            if (ongletColis.Checked) pourColis = f; else pourAdresse = f;
            tourne.Checked = f.Tourne;
            Rafraichir();
            if (autre) TailleColisChangee();
            Enregistrer();
        };
        tourne.CheckedChanged += (s, e) => { if (Choisi != null) { Choisi.Tourne = tourne.Checked; Rafraichir(); Enregistrer(); } };

        ChargerFormats();
        Remplir(new string[0]);
        Habiller();
        Langue.Appliquer(this);
        PreparerMaj();
        PreparerVoyant();
        try { Classeur.Sauvegarder(classeur, Path.Combine(dossier, "sauvegardes")); }
        catch (Exception ex) { etat.Text = Langue.T("Copie de sauvegarde impossible : ") + ex.Message; } // l'application reste utilisable
        HandleCreated += (s, e) => Style.BarreTitre(this);
        KeyPreview = true;
        KeyDown += (s, e) => { if (e.KeyCode == Keys.F1) { e.Handled = true; Aide(); } };
    }

    Control BarreNoire()
    {
        BarreMenu b = new BarreMenu { Dock = DockStyle.Left, Width = 236, ColumnCount = 1, RowCount = 13, Padding = new Padding(13, 12, 13, 13) };
        b.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        BoutonRond[] menu = { Bouton("Anciennes étiquettes", Anciennes), Bouton("Fichier Excel", OuvrirExcel), Bouton("Apparence", Apparence), Bouton("Aide", Aide), Bouton("À propos", APropos), Bouton("English", ChangerLangue) };
        foreach (BoutonRond m in menu) m.Genre = Genre.Menu;
        boutonMaj = Bouton("Mise à jour", () => MettreAJour(this));
        boutonMaj.Genre = Genre.Accent;
        Control[] c = new Control[] { new Enseigne { Version = Version }, ongletAdresse, ongletColis }.Concat(menu).Concat(new Control[] { boutonMaj, null, carteImprimante, retrouver }).ToArray();
        for (int i = 0; i < c.Length; i++)
        {
            b.RowStyles.Add(c[i] == null ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, i == 0 ? 92 : c[i] == carteImprimante ? 196 : 38));
            if (c[i] == null) continue;
            c[i].AutoSize = false;
            c[i].Dock = DockStyle.Fill;
            c[i].Margin = new Padding(3, 2, 3, 2);
            b.Controls.Add(c[i], 0, i);
        }
        return b;
    }

    static string[] PdfDepose(DragEventArgs e)
    {
        string[] f = e.Data.GetData(DataFormats.FileDrop) as string[];
        f = f == null ? new string[0] : f.Where(x => PdfColis.EstImage(x) || x.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)).ToArray();
        return f.Length == 0 ? null : f;
    }

    // Chaque onglet garde sa propre taille d'étiquette
    void ChangerMode(bool colis)
    {
        if (ongletColis.Checked != colis) { (colis ? ongletColis : ongletAdresse).Checked = true; return; }
        page.SuspendLayout();
        foreach (Control c in vuesAdresse) c.Visible = !colis;
        foreach (Control c in vuesColis) c.Visible = colis;
        page.RowStyles[1] = colis ? new RowStyle(SizeType.AutoSize) : new RowStyle(SizeType.Percent, 100);
        page.RowStyles[3] = colis ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize);
        page.ResumeLayout();
        Format f = colis ? pourColis : pourAdresse;
        if (formats.Items.Contains(f)) formats.SelectedItem = f; else formats.SelectedIndex = 0;
    }

    Button Principal(string texte, Action action)
    {
        BoutonRond b = Bouton(texte, action);
        b.Genre = Genre.Principal;
        b.AutoSize = false;
        b.Size = new Size(190, 48);
        return b;
    }

    Format Choisi { get { return (Format)formats.SelectedItem; } }
    List<string> Saisie { get { return champs.Select(c => c.Text.Trim()).Where(t => t != "").ToList(); } }

    static FlowLayoutPanel Barre() { return new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Margin = new Padding(0) }; }

    static BoutonRond Bouton(string texte, Action action)
    {
        BoutonRond b = new BoutonRond { Text = texte, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(74, 36), Padding = new Padding(6, 3, 6, 3), Margin = new Padding(3, 4, 3, 4) };
        b.Click += (s, e) => action();
        return b;
    }

    // --- lignes de texte ---
    public void Remplir(IEnumerable<string> lignes, string dessin = null)
    {
        motif = dessin;
        List<string> l = lignes.Take(Classeur.MaxLignes).ToList();
        while (l.Count < 3) l.Add("");
        champs.Clear();
        foreach (string t in l) champs.Add(NouveauChamp(t));
        Disposer();
    }

    public void AjouterLigne(string t)
    {
        if (champs.Count >= Classeur.MaxLignes) return;
        champs.Add(NouveauChamp(t));
        Disposer();
    }

    TextBox NouveauChamp(string t)
    {
        Champ c = new Champ { Text = t, MaxLength = 100 };
        new CadreChamp(c);
        c.CollerPlusieurs = CollerAdresse;
        c.TextChanged += (s, e) => Rafraichir();
        // Entrée passe à la ligne suivante, elle ne lance jamais l'impression
        c.KeyDown += (s, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            int i = champs.IndexOf(c);
            if (i + 1 < champs.Count) champs[i + 1].Focus(); else imprimer.Focus();
        };
        return c;
    }

    // Vide l'onglet affiché ; aucun fichier n'est supprimé
    void Effacer()
    {
        etat.Text = "";
        if (ongletColis.Checked) { ViderColis(); return; }
        Remplir(new string[0]);
        quantite.Value = 1;
        champs[0].Focus();
    }

    // Remplace toute la saisie par l'adresse copiée (eBay, mail...) ; n'imprime rien
    void CollerAdresse()
    {
        string brut;
        try { brut = Clipboard.GetText(); }
        catch (System.Runtime.InteropServices.ExternalException) { Message(Langue.T("Le presse-papiers est occupé, réessaie.")); return; }
        List<string> l = Adresse.Nettoyer(brut);
        if (l.Count == 0) { Message(Langue.T("Copie d'abord une adresse, puis clique sur « Coller une adresse ».")); return; }
        Remplir(l);
        quantite.Value = 1;
        etat.Text = l.Count > Classeur.MaxLignes
            ? Langue.T("Texte trop long : seules les {0} premières lignes sont gardées.", Classeur.MaxLignes)
            : Langue.T("Adresse collée. Vérifie l'aperçu avant d'imprimer.");
    }

    void Disposer()
    {
        zone.SuspendLayout();
        List<Control> anciens = zone.Controls.Cast<Control>().ToList();
        zone.Controls.Clear();
        foreach (Control a in anciens) if (!(a is CadreChamp) || !champs.Contains(((CadreChamp)a).Champ)) a.Dispose();
        // Au-delà de 4 lignes, deux colonnes : l'aperçu garde sa place
        int parColonne = champs.Count > 4 ? (champs.Count + 1) / 2 : champs.Count;
        zone.RowCount = parColonne;
        zone.ColumnStyles.Clear();
        zone.ColumnCount = champs.Count > 4 ? 4 : 2;
        for (int i = 0; i < zone.ColumnCount; i++) zone.ColumnStyles.Add(i % 2 == 0 ? new ColumnStyle(SizeType.Percent, 50) : new ColumnStyle(SizeType.AutoSize));
        for (int i = 0; i < champs.Count; i++)
        {
            TextBox c = champs[i];
            c.AccessibleName = Langue.T("Ligne {0}", i + 1);
            zone.Controls.Add(c.Parent, i / parColonne * 2, i % parColonne);
            BoutonRond x = new BoutonRond { Genre = Genre.Plat, Text = "×", Font = Style.Police(3), Width = 34, Height = 30, Margin = new Padding(3, 3, 3, 2), Enabled = champs.Count > 1, TabStop = false, AccessibleName = Langue.T("Retirer la ligne {0}", i + 1) };
            x.Click += (s, e) => { champs.Remove(c); Disposer(); };
            zone.Controls.Add(x, i / parColonne * 2 + 1, i % parColonne);
        }
        zone.ResumeLayout();
        plus.Enabled = champs.Count < Classeur.MaxLignes;
        Rafraichir();
    }

    void Rafraichir()
    {
        apercu.Format = Choisi;
        apercu.Lignes = Saisie;
        apercu.Motif = motif;
        apercu.Invalidate();
    }

    // --- tailles : formats.txt, la dernière utilisée en premier ---
    void ChargerFormats()
    {
        List<Format> l = new List<Format>();
        if (File.Exists(reglages))
            foreach (string s in File.ReadAllLines(reglages))
            {
                string[] p = s.Split(';');
                int a, b;
                if (p.Length >= 3 && int.TryParse(p[0], out a) && int.TryParse(p[1], out b) && a > 0 && b > 0)
                {
                    l.Add(new Format { L = a, H = b, Tourne = p[2] == "1" });
                    if (p.Length > 3 && p[3] == "colis") pourColis = l.Last();
                }
            }
        if (l.Count == 0)
            l.AddRange(new[] { new Format { L = 100, H = 50 }, new Format { L = 100, H = 150, Tourne = true }, new Format { L = 76, H = 130, Tourne = true }, new Format { L = 57, H = 32 } });
        if (pourColis == null) pourColis = l.FirstOrDefault(f => f.L == 100 && f.H == 150);
        if (pourColis == null) { pourColis = new Format { L = 100, H = 150, Tourne = true }; l.Add(pourColis); }
        charge = true;
        formats.Items.AddRange(l.ToArray());
        formats.SelectedIndex = 0;
        charge = false;
    }

    void Enregistrer()
    {
        if (charge || Choisi == null) return;
        IEnumerable<Format> ordre = formats.Items.Cast<Format>().OrderBy(f => f == pourAdresse ? 0 : 1);
        try { File.WriteAllLines(reglages, ordre.Select(f => f.L + ";" + f.H + ";" + (f.Tourne ? 1 : 0) + (f == pourColis ? ";colis" : ""))); }
        catch (Exception ex) { etat.Text = Langue.T("Tailles non enregistrées : ") + ex.Message; }
    }

    public void ChoisirTaille(int l, int h)
    {
        Format f = formats.Items.Cast<Format>().FirstOrDefault(x => x.L == l && x.H == h);
        if (f == null) { f = new Format { L = l, H = h, Tourne = h > l }; formats.Items.Add(f); }
        formats.SelectedItem = f;
    }

    void AjouterTaille()
    {
        using (Form d = Dialogue("Ajouter une taille", 380, 200))
        {
            NumericUpDown l = new NumericUpDown { Minimum = 20, Maximum = 108, Value = 100, Location = new Point(260, 16), Width = 90 };
            NumericUpDown h = new NumericUpDown { Minimum = 15, Maximum = 300, Value = 50, Location = new Point(260, 56), Width = 90 };
            d.Controls.Add(new Label { Text = "Largeur dans l'imprimante (mm)", AutoSize = true, Location = new Point(16, 18) });
            d.Controls.Add(new Label { Text = "Hauteur, sens d'avance (mm)", AutoSize = true, Location = new Point(16, 58) });
            Button ok = new BoutonRond { Genre = Genre.Principal, Text = "Ajouter", DialogResult = DialogResult.OK, Location = new Point(150, 140), Size = new Size(95, 34) };
            Button non = new BoutonRond { Text = "Annuler", DialogResult = DialogResult.Cancel, Location = new Point(255, 140), Size = new Size(95, 34) };
            d.Controls.AddRange(new Control[] { l, h, ok, non });
            d.AcceptButton = ok; d.CancelButton = non;
            Style.Appliquer(d, false);
            Langue.Appliquer(d);
            if (d.ShowDialog(this) == DialogResult.OK) ChoisirTaille((int)l.Value, (int)h.Value);
        }
    }

    void RetirerTaille()
    {
        if (formats.Items.Count < 2) { Message(Langue.T("Garde au moins une taille.")); return; }
        if (MessageBox.Show(this, Langue.T("Retirer la taille {0} de la liste ?", Choisi), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        formats.Items.Remove(Choisi);
        formats.SelectedIndex = 0;
    }

    Form Dialogue(string titre, int w, int h)
    {
        // taille fixe : ces fenêtres ont une mise en page fixe
        Form d = new Form { Text = titre, Font = new Font(Style.Skin.Police, 10f), AutoScaleMode = AutoScaleMode.Dpi, ClientSize = new Size(w, h), StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false };
        d.HandleCreated += (s, e) => Style.BarreTitre(d);
        return d;
    }

    void Message(string t) { MessageBox.Show(this, t, Text, MessageBoxButtons.OK, MessageBoxIcon.Information); }

    // --- impression puis sauvegarde ---
    void Imprimer()
    {
        List<string> lignes = Saisie;
        if (lignes.Count == 0) { Message(Langue.T("Écris au moins une ligne avant d'imprimer.")); return; }
        Lancer(new List<Travail> { Texte(Choisi.Copie(), lignes, motif, (int)quantite.Value) }, imprimer, enregistrer.Checked);
    }

    static Travail Texte(Format f, List<string> lignes, string dessin, int n)
    {
        return new Travail { Preparer = q => Imprimante.Preparer(f, lignes, dessin, q), Entree = new Entree { Taille = f.ToString(), Quantite = n, Lignes = lignes } };
    }

    // Une seule étiquette, sans nouvelle ligne dans Excel. Après un redémarrage, on repart de la dernière adresse du fichier
    void Reimprimer()
    {
        Travail t = derniere;
        if (t == null)
        {
            Entree e;
            try { e = Classeur.Tout(classeur).LastOrDefault(); }
            catch (Exception ex) { Message(Langue.T("Lecture du fichier Excel impossible :\n") + ex.Message); return; }
            if (e == null) { Message(Langue.T("Aucune étiquette à réimprimer pour l'instant.")); return; }
            if (EstColis(e)) { Message(Langue.T("La dernière étiquette est un colis imprimé avant la fermeture de l'application. Rouvre son PDF pour l'imprimer :\n\n") + e.Lignes[0]); return; }
            Format f = Format.Lire(e.Taille);
            if (f == null) { Message(Langue.T("La taille de la dernière étiquette est illisible dans le fichier Excel.")); return; }
            t = Texte(formats.Items.Cast<Format>().FirstOrDefault(x => x.L == f.L && x.H == f.H) ?? f, e.Lignes, Modele.Reconnaitre(e.Lignes), 1);
        }
        if (MessageBox.Show(this, Langue.T("Réimprimer une seule fois cette étiquette ({0}) ?\n\n{1}", t.Entree.Taille, string.Join("\n", t.Entree.Lignes)), Text,
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Lancer(new List<Travail> { new Travail { Preparer = q => t.Preparer(1), Entree = t.Entree } }, reimprimer, false);
    }

    static bool EstColis(Entree e) { return MarquesColis.Any(m => e.Lignes[0].StartsWith(m)); }

    void Lancer(List<Travail> travaux, Button bouton, bool noter)
    {
        List<Travail> partis = new List<Travail>();
        bouton.Enabled = false;
        Cursor = Cursors.WaitCursor;
        try
        {
            if (!Imprimante.Installee()) { VerifierEtat(); Message(Langue.T("L'imprimante « {0} » est introuvable dans Windows.", Imprimante.Nom)); return; }
            if (Imprimante.HorsConnexion())
            {
                // réglée sur un câble débranché : la remettre en ligne ne servirait à rien
                if (EtatImprimante.Port().StartsWith("USB")) { RetrouverImprimante(); return; }
                if (MessageBox.Show(this, Langue.T("L'imprimante est hors connexion.\n\nAllume-la, puis clique sur Oui pour la remettre en ligne et imprimer."), Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                Imprimante.RemettreEnLigne();
                if (Imprimante.HorsConnexion()) { Message(Langue.T("L'imprimante est toujours hors connexion. Rien n'a été imprimé.")); return; }
            }
            // attend la fin d'une vérification en cours, puis laisse le Bluetooth libre le temps d'imprimer
            lock (EtatImprimante.Verrou)
                foreach (Travail t in travaux)
                    using (PrintDocument d = t.Preparer(t.Entree.Quantite))
                    {
                        EtatImprimante.Pause = DateTime.Now.AddSeconds(30);
                        d.Print();
                        partis.Add(t);
                        if (t.Fait != null) t.Fait();
                    }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, Langue.T("L'impression a échoué :\n") + ex.Message + (partis.Count > 0 ? "\n\n" + Langue.T("Déjà envoyées : {0} sur {1}.", partis.Count, travaux.Count) : ""),
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            // ce qui est parti est noté, même si la suite a échoué
            if (partis.Count > 0)
            {
                derniere = partis.Last();
                carteImprimante.Etat = EtatImprimante.Attente;
                etat.Text = Langue.T("Envoyé à l'imprimante...");
                if (noter) foreach (Travail t in partis) if (!Sauver(t.Entree)) break;
                Suivre();
            }
            bouton.Enabled = true;
            Cursor = Cursors.Default;
        }
    }

    bool Sauver(Entree e)
    {
        while (true)
        {
            try { Classeur.Ajouter(classeur, e); return true; }
            catch (Exception ex)
            {
                string aide = ex is IOException && !(ex is InvalidDataException) ? Langue.T("Ferme le fichier dans Excel, puis clique sur Réessayer.\n\n") : "";
                if (MessageBox.Show(this, Langue.T("L'étiquette est envoyée, mais pas encore enregistrée dans le fichier Excel.\n\n") + aide + ex.Message, Text,
                    MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) != DialogResult.Retry) return false;
            }
        }
    }

    // Vérifie en arrière-plan que l'étiquette quitte bien la file de Windows
    void Suivre()
    {
        ThreadPool.QueueUserWorkItem(_ =>
        {
            string t = Langue.T("Une étiquette attend toujours : vérifie que l'imprimante est allumée et que le téléphone n'y est pas connecté.");
            try
            {
                for (int i = 0; i < 10; i++)
                {
                    Thread.Sleep(2000);
                    if (Imprimante.EnAttente() == 0) { t = Langue.T("Étiquette envoyée à l'imprimante à {0}.", DateTime.Now.ToString("HH:mm")); break; }
                }
                if (IsHandleCreated) BeginInvoke((Action)(() => { etat.Text = t; VerifierEtat(); }));
            }
            catch (Exception) { } // simple information : fenêtre fermée ou état illisible
        });
    }

    void OuvrirExcel()
    {
        if (!File.Exists(classeur)) { Message(Langue.T("Le fichier Excel sera créé à la première impression.")); return; }
        try { Process.Start(classeur); } catch (Exception ex) { Message(ex.Message); }
    }

    // --- anciennes étiquettes ---
    void Anciennes()
    {
        Func<List<Entree>> charger = () => Classeur.Tout(classeur).Where(x => !EstColis(x)).Reverse().ToList();
        List<Entree> tout;
        try { tout = charger(); }
        catch (Exception ex) { Message(Langue.T("Lecture du fichier Excel impossible :\n") + ex.Message); return; }
        if (tout.Count == 0) { Message(Langue.T("Aucune adresse enregistrée pour l'instant.")); return; }
        using (Form d = Dialogue("Anciennes étiquettes", 720, 460))
        {
            TextBox cherche = new TextBox { Location = new Point(110, 14), Width = 594 };
            ListView liste = new ListView { Location = new Point(16, 50), Size = new Size(688, 350), View = View.Details, FullRowSelect = true, MultiSelect = true, HideSelection = false };
            liste.Columns.Add("Date", 135); liste.Columns.Add(Langue.T("Taille"), 110); liste.Columns.Add(Langue.T("Texte"), 415);
            Button ok = new BoutonRond { Genre = Genre.Principal, Text = "Reprendre", Location = new Point(490, 412), Size = new Size(105, 34) };
            Button non = new BoutonRond { Text = "Fermer", DialogResult = DialogResult.Cancel, Location = new Point(604, 412), Size = new Size(100, 34) };
            Button oter = new BoutonRond { Text = "Supprimer", Location = new Point(16, 412), Size = new Size(110, 34) };
            Action filtrer = () =>
            {
                liste.BeginUpdate();
                liste.Items.Clear();
                foreach (Entree e in tout)
                {
                    string texte = string.Join(" / ", e.Lignes);
                    if (CultureInfo.CurrentCulture.CompareInfo.IndexOf(texte, cherche.Text.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) < 0) continue;
                    liste.Items.Add(new ListViewItem(new[] { e.Date, e.Taille, texte }) { Tag = e });
                }
                if (liste.Items.Count > 0) liste.Items[0].Selected = true;
                liste.EndUpdate();
            };
            Action prendre = () =>
            {
                if (liste.SelectedItems.Count == 0) return;
                Entree e = (Entree)liste.SelectedItems[0].Tag;
                ChangerMode(false);
                Format f = Format.Lire(e.Taille);
                if (f != null) ChoisirTaille(f.L, f.H);
                Remplir(e.Lignes, Modele.Reconnaitre(e.Lignes));
                quantite.Value = 1;
                d.DialogResult = DialogResult.OK;
            };
            Action supprimer = () =>
            {
                List<Entree> choix = liste.SelectedItems.Cast<ListViewItem>().Select(i => (Entree)i.Tag).ToList();
                if (choix.Count == 0) return;
                string noms = string.Join("\n", choix.Take(6).Select(x => x.Lignes[0])) + (choix.Count > 6 ? "\n..." : "");
                if (MessageBox.Show(d, Langue.T("Supprimer du fichier Excel ? ({0})\n\n{1}\n\nLa ligne est retirée pour de bon.", choix.Count, noms), d.Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                try { Classeur.Supprimer(classeur, choix); tout = charger(); }
                catch (Exception ex)
                {
                    bool ouvert = ex is IOException && !(ex is InvalidDataException);
                    MessageBox.Show(d, (ouvert ? Langue.T("Rien n'a été supprimé. Ferme le fichier dans Excel, puis recommence.\n\n") : "") + ex.Message, d.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                filtrer();
                if (tout.Count == 0) d.Close();
            };
            oter.Click += (s, e) => supprimer();
            liste.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) supprimer(); };
            liste.SelectedIndexChanged += (s, e) => { ok.Enabled = liste.SelectedItems.Count == 1; oter.Enabled = liste.SelectedItems.Count > 0; };
            cherche.TextChanged += (s, e) => filtrer();
            liste.DoubleClick += (s, e) => prendre();
            ok.Click += (s, e) => prendre();
            d.Controls.Add(new Label { Text = "Rechercher", AutoSize = true, Location = new Point(16, 17) });
            d.Controls.Add(new Label { Text = "Ctrl + clic : en choisir plusieurs", AutoSize = true, Location = new Point(138, 419) });
            d.Controls.AddRange(new Control[] { cherche, liste, oter, ok, non });
            d.AcceptButton = ok; d.CancelButton = non;
            filtrer();
            Style.Appliquer(d, false);
            Langue.Appliquer(d);
            d.ShowDialog(this);
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Fenetre f = new Fenetre(AppDomain.CurrentDomain.BaseDirectory);
        string[] pdfs = args.Where(File.Exists).ToArray();
        if (pdfs.Length > 0) f.Shown += (s, e) => f.OuvrirPdfs(pdfs);
        Application.Run(f);
    }
}
