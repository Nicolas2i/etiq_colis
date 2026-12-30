// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// « Toutes prêtes » : étiquettes avec dessin. « Mon adresse » : adresse de l'expéditeur
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

public class Modele
{
    public string Dessin, Nom, Texte;
    public List<string> Lignes { get { return Langue.T(Texte).Split('\n').ToList(); } }

    public static readonly Modele[] Tous =
    {
        new Modele { Dessin = "verre", Nom = "Fragile", Texte = "FRAGILE" },
        new Modele { Dessin = "haut", Nom = "Haut", Texte = "HAUT" },
        new Modele { Dessin = "coeur", Nom = "Merci", Texte = "MERCI\npour votre\nachat" },
        new Modele { Dessin = "pluie", Nom = "Craint l'humidité", Texte = "CRAINT\nL'HUMIDITÉ" },
        new Modele { Dessin = "plier", Nom = "Ne pas plier", Texte = "NE PAS\nPLIER" },
        new Modele { Dessin = "cadeau", Nom = "Cadeau", Texte = "CADEAU" },
        new Modele { Dessin = "retour", Nom = "Retour", Texte = "RETOUR" },
        new Modele { Dessin = "livre", Nom = "Livres", Texte = "LIVRES" },
    };

    // Retrouve le dessin d'une ancienne étiquette par son texte, dans l'une ou l'autre langue
    public static string Reconnaitre(List<string> lignes)
    {
        string cle = Langue.Cle(string.Join("\n", lignes));
        return Tous.Where(m => m.Texte == cle).Select(m => m.Dessin).FirstOrDefault();
    }

    // Les dessins sont tracés dans un carré de 170 unités
    public static void Dessiner(Graphics g, string dessin, RectangleF r)
    {
        GraphicsState etat = g.Save();
        g.TranslateTransform(r.X, r.Y);
        g.ScaleTransform(r.Width / 170, r.Height / 170);
        g.TranslateTransform(5, -10);
        Brush noir = Brushes.Black;
        using (Pen trait = new Pen(Color.Black, 9))
            switch (dessin)
            {
                case "verre":
                    g.FillPolygon(noir, Points(35, 22, 125, 22, 112, 95, 88, 108, 88, 154, 112, 166, 112, 176, 48, 176, 48, 166, 72, 154, 72, 108, 48, 95));
                    g.FillPolygon(Brushes.White, Points(84, 22, 74, 48, 88, 60, 78, 82, 100, 56, 88, 46, 97, 22));
                    break;
                case "haut":
                    foreach (int x in new[] { 45, 115 }) g.FillPolygon(noir, Points(x, 20, x + 30, 70, x + 11, 70, x + 11, 148, x - 11, 148, x - 11, 70, x - 30, 70));
                    g.FillRectangle(noir, 12, 160, 136, 12);
                    break;
                case "coeur":
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddBezier(80, 172, -25, 95, 15, 5, 80, 58);
                        p.AddBezier(80, 58, 145, 5, 185, 95, 80, 172);
                        g.FillPath(noir, p);
                    }
                    break;
                case "pluie":
                    foreach (int x in new[] { 40, 80, 120 }) g.FillEllipse(noir, x - 5, 16, 10, 22);
                    g.FillPie(noir, 8, 48, 144, 124, 180, 180);
                    g.DrawLine(trait, 80, 108, 80, 158);
                    g.DrawArc(trait, 80, 146, 28, 28, 0, 180);
                    break;
                case "plier": // une plaque qui cède sous deux flèches, et une croix
                    foreach (int x in new[] { 24, 136 }) g.FillPolygon(noir, Points(x - 7, 40, x + 7, 40, x + 7, 72, x + 19, 72, x, 98, x - 19, 72, x - 7, 72));
                    g.FillPolygon(noir, Points(4, 138, 80, 92, 156, 138, 156, 166, 80, 120, 4, 166));
                    using (Pen gros = new Pen(Color.Black, 15)) { g.DrawLine(gros, 57, 22, 103, 68); g.DrawLine(gros, 103, 22, 57, 68); }
                    break;
                case "cadeau":
                    g.DrawRectangle(trait, 26, 92, 108, 78);
                    g.FillRectangle(noir, 15, 68, 130, 28);
                    g.FillRectangle(noir, 72, 68, 16, 102);
                    g.DrawEllipse(trait, 38, 30, 40, 36);
                    g.DrawEllipse(trait, 82, 30, 40, 36);
                    break;
                case "retour":
                    using (Pen gros = new Pen(Color.Black, 17)) g.DrawArc(gros, 32, 62, 108, 100, -90, 210);
                    g.FillPolygon(noir, Points(88, 22, 88, 102, 28, 62));
                    break;
                case "livre":
                    g.DrawPolygon(trait, Points(80, 52, 14, 34, 14, 148, 80, 166, 146, 148, 146, 34));
                    g.DrawLine(trait, 80, 52, 80, 166);
                    break;
            }
        g.Restore(etat);
    }

    static PointF[] Points(params int[] v) { return Enumerable.Range(0, v.Length / 2).Select(i => new PointF(v[2 * i], v[2 * i + 1])).ToArray(); }
}

// Un modèle dans la fenêtre « Étiquettes toutes prêtes »
public class VignetteModele : Button
{
    readonly Modele modele;
    public VignetteModele(Modele m) { modele = m; Text = m.Nom; DoubleBuffered = true; Size = new Size(210, 138); Margin = new Padding(4); Cursor = Cursors.Hand; }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent.BackColor);
        g.FillRectangle(Brushes.White, 4, 4, 200, 100);
        g.DrawRectangle(Pens.Gray, 4, 4, 200, 100);
        GraphicsState etat = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(4, 4);
        g.ScaleTransform(2, 2);
        Dessin.Tracer(g, 100, 50, false, modele.Lignes, modele.Dessin);
        g.Restore(etat);
        if (Focused && ShowFocusCues) using (Pen p = new Pen(Style.Skin.Accent, 3)) g.DrawRectangle(p, 2, 2, 204, 104);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 108, Width, 24), Style.Skin.Texte, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

public partial class Fenetre
{
    void ToutesPretes()
    {
        using (Form d = Dialogue("Étiquettes toutes prêtes", 892, 356))
        {
            FlowLayoutPanel grille = new FlowLayoutPanel { Location = new Point(10, 10), Size = new Size(874, 296) };
            foreach (Modele modele in Modele.Tous)
            {
                Modele m = modele;
                VignetteModele v = new VignetteModele(m);
                v.Click += (s, e) =>
                {
                    Remplir(m.Lignes, m.Dessin);
                    quantite.Value = 1;
                    etat.Text = Langue.T("Étiquette en place. Vérifie l'aperçu avant d'imprimer.");
                    d.DialogResult = DialogResult.OK;
                };
                grille.Controls.Add(v);
            }
            BoutonRond fermer = new BoutonRond { Text = "Fermer", DialogResult = DialogResult.Cancel, Location = new Point(776, 310), Size = new Size(100, 34) };
            d.Controls.Add(grille);
            d.Controls.Add(new Label { Text = "Un clic la met dans l'aperçu, à la taille choisie. Le texte reste modifiable.", AutoSize = true, Location = new Point(16, 317) });
            d.Controls.Add(fermer);
            d.CancelButton = fermer;
            Style.Appliquer(d, false);
            Langue.Appliquer(d);
            d.ShowDialog(this);
        }
    }

    // Premier clic : la demande. Ensuite : la met en place ; un clic de plus permet de la modifier
    void MonAdresse()
    {
        string fichier = Path.Combine(dossier, "expediteur.txt");
        try
        {
            List<string> l = File.Exists(fichier) ? File.ReadAllLines(fichier).Select(t => t.Trim()).Where(t => t != "").ToList() : new List<string>();
            if (l.Count == 0 || l.SequenceEqual(Saisie))
            {
                l = DemanderAdresse(l);
                if (l == null) return;
                File.WriteAllLines(fichier, l);
            }
            Remplir(l);
            quantite.Value = 1;
            etat.Text = Langue.T("Ton adresse est en place. Reclique sur « Mon adresse » pour la modifier.");
        }
        catch (Exception ex) { Message(Langue.T("Adresse non enregistrée : ") + ex.Message); }
    }

    List<string> DemanderAdresse(List<string> actuelle)
    {
        using (Form d = Dialogue("Mon adresse", 440, 270))
        {
            TextBox t = new TextBox { Multiline = true, AcceptsReturn = true, Location = new Point(16, 44), Size = new Size(408, 160), Font = new Font(Style.Skin.Police, 11f), Text = string.Join("\r\n", actuelle) };
            BoutonRond ok = new BoutonRond { Genre = Genre.Principal, Text = "Enregistrer", DialogResult = DialogResult.OK, Location = new Point(204, 220), Size = new Size(115, 34) };
            BoutonRond non = new BoutonRond { Text = "Annuler", DialogResult = DialogResult.Cancel, Location = new Point(329, 220), Size = new Size(95, 34) };
            d.Controls.Add(new Label { Text = "Ton adresse d'expéditeur, une ligne par ligne d'étiquette :", AutoSize = true, Location = new Point(14, 16) });
            d.Controls.AddRange(new Control[] { t, ok, non });
            d.CancelButton = non;
            Style.Appliquer(d, false);
            Langue.Appliquer(d);
            if (d.ShowDialog(this) != DialogResult.OK) return null;
            List<string> l = t.Lines.Select(x => x.Trim()).Where(x => x != "").Take(Classeur.MaxLignes).ToList();
            return l.Count == 0 ? null : l;
        }
    }
}
