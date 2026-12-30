// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// Apparence : skins, boutons arrondis, barre de menu
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Un skin = une liste de couleurs et quelques réglages
public class Skin
{
    public string Nom, Police = "Segoe UI", Prefixe = "";
    public float Taille = 10f;
    public bool Gras, Relief;
    public int Rayon = 8, Trait = 1;
    public Color Menu, MenuTexte, Accent, AccentTexte, Page, Carte, Texte, Gris, Bord, Vue, Fiche, FicheTexte; // Fiche : cadre de l'imprimante
    public Color Contour, Champ;                      // texte des boutons colorés, fond des zones de saisie
    public Color Filet = Color.Empty, Rayure = Color.Empty; // décor de la barre de menu

    static Color C(int rvb) { return Color.FromArgb(255, Color.FromArgb(rvb)); }

    Skin(string nom, int menu, int menuTexte, int accent, int accentTexte, int page, int carte, int texte, int gris, int bord, int vue, int fiche, int ficheTexte)
    {
        Nom = nom; Menu = C(menu); MenuTexte = C(menuTexte); Accent = Contour = C(accent); AccentTexte = C(accentTexte); Page = C(page);
        Carte = Champ = C(carte); Texte = C(texte); Gris = C(gris); Bord = C(bord); Vue = C(vue); Fiche = C(fiche); FicheTexte = C(ficheTexte);
    }

    public static readonly Skin[] Tous =
    {
        new Skin("Vevor", 0x1D2024, 0xFFFFFF, 0xC8470A, 0xFFFFFF, 0xF5F6F8, 0xFFFFFF, 0x22262B, 0x555C65, 0xCDD2D8, 0xE9ECF0, 0xF0F1F3, 0x22262B) { Contour = C(0xB03D07) },
        new Skin("Classique", 0xE4E4E4, 0x111111, 0x0063B1, 0xFFFFFF, 0xF0F0F0, 0xFFFFFF, 0x1A1A1A, 0x444444, 0x8C8C8C, 0xD9DCE0, 0xFFFFFF, 0x1A1A1A) { Rayon = 0 },
        new Skin("Clair", 0xFFFFFF, 0x22262B, 0xC8470A, 0xFFFFFF, 0xF5F6F8, 0xFFFFFF, 0x22262B, 0x555C65, 0xCDD2D8, 0xE9ECF0, 0xF0F2F5, 0x22262B) { Contour = C(0xB03D07), Filet = C(0xDFE3E8) },
        new Skin("Nuit", 0x111316, 0xFFFFFF, 0xC8470A, 0xFFFFFF, 0x1D2024, 0x2A2E34, 0xF1F3F5, 0xB6BDC6, 0x4B525B, 0x15171A, 0xD9DDE2, 0x22262B) { Contour = C(0xFF9A5C) },
        new Skin("Coloré", 0x5B2A86, 0xFFFFFF, 0xD81B72, 0xFFFFFF, 0xFFF7E8, 0xFFFFFF, 0x2B2233, 0x5F5468, 0xE3CFA6, 0xC9F0EC, 0xFFD84D, 0x2B2233) { Rayon = 15 },
        new Skin("Océan", 0x0B4F6C, 0xFFFFFF, 0x00757F, 0xFFFFFF, 0xEEF7F9, 0xFFFFFF, 0x1C2B33, 0x47606B, 0xB5D3DA, 0xD3E8EE, 0xE3F3F6, 0x1C2B33),
        new Skin("Rétro", 0xC0C0C0, 0x000000, 0x000080, 0xFFFFFF, 0xC0C0C0, 0xC0C0C0, 0x000000, 0x303030, 0x808080, 0x008080, 0xC0C0C0, 0x000000) { Rayon = 0, Relief = true, Police = "Tahoma", Contour = C(0x000080), Champ = Color.White, Filet = C(0x808080) },
        new Skin("Terminal", 0x000000, 0x4DFF88, 0x4DFF88, 0x000000, 0x050805, 0x0A120C, 0x4DFF88, 0x38C468, 0x1F7A41, 0x0A120C, 0x0A120C, 0x4DFF88) { Rayon = 0, Police = "Consolas", Prefixe = "> ", Filet = C(0x1F7A41) },
        new Skin("Carton", 0x7A4E2A, 0xFFFFFF, 0xA8321A, 0xFFFFFF, 0xECD9BA, 0xFBF4E6, 0x3B2614, 0x5F4227, 0xC9AB7C, 0xD6B888, 0xFBF4E6, 0x3B2614) { Rayon = 4, Rayure = C(0x6E451F) },
        new Skin("Pastel", 0xE8DCF7, 0x443057, 0x8E4BB5, 0xFFFFFF, 0xFFF9FC, 0xFFFFFF, 0x443057, 0x6B567D, 0xE2CFE9, 0xDFF3EA, 0xFFFFFF, 0x443057) { Rayon = 17 },
        new Skin("Forêt", 0x1F4030, 0xFFFFFF, 0x37753F, 0xFFFFFF, 0xF3F5EC, 0xFFFFFF, 0x22301F, 0x4F6049, 0xC3CFB4, 0xDCE6CD, 0xE7EFDB, 0x22301F),
        new Skin("Grand contraste", 0x000000, 0xFFFFFF, 0xFFE100, 0x000000, 0x000000, 0x000000, 0xFFFFFF, 0xFFFFFF, 0xFFFFFF, 0x000000, 0xFFFFFF, 0x000000) { Rayon = 4, Trait = 2, Taille = 11.5f, Gras = true, Filet = Color.White },
    };
}

public enum Relief { Aucun, Haut, Creux }

public static class Style
{
    public static Skin Skin = Skin.Tous[0];

    public static bool Sombre { get { return Skin.Page.GetBrightness() < 0.4f; } }
    public static Color Alerte { get { return Sombre ? Color.FromArgb(255, 150, 130) : Color.Firebrick; } }
    public static Color TexteVue { get { return Skin.Vue.GetBrightness() < 0.4f ? Color.White : Skin.Gris; } }
    // Le cadre du colis se pose sur une page blanche : jamais de couleur trop pâle
    public static Color Cadre { get { return Skin.AccentTexte.GetBrightness() < 0.5f ? Color.FromArgb(200, 71, 10) : Skin.Accent; } }

    public static Font Police(float plus = 0, bool gras = false)
    {
        return new Font(Skin.Police, Skin.Taille + plus, gras || Skin.Gras ? FontStyle.Bold : FontStyle.Regular);
    }

    public static Color Melange(Color a, Color b, float part)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * part), (int)(a.G + (b.G - a.G) * part), (int)(a.B + (b.B - a.B) * part));
    }

    // Fichiers rangés dans l'exe par compiler.cmd
    public static Stream Ressource(string nom) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(nom); }

    public static GraphicsPath Rond(RectangleF r, float rayon)
    {
        GraphicsPath p = new GraphicsPath();
        float d = Math.Min(rayon * 2, Math.Min(r.Width, r.Height));
        if (d < 1) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // Ce qui se voit derrière les coins arrondis
    static void Dessous(Control c, Graphics g, Color defaut)
    {
        BarreMenu barre = c.Parent as BarreMenu;
        if (barre != null) barre.Decor(g, c.Left); else g.Clear(c.Parent == null ? defaut : c.Parent.BackColor);
    }

    public static void Fond(Control c, Graphics g, Color fond, Color bord, Relief relief)
    {
        Dessous(c, g, fond);
        if (Skin.Relief && relief != Relief.Aucun)
        {
            using (Brush b = new SolidBrush(fond)) g.FillRectangle(b, c.ClientRectangle);
            ControlPaint.DrawBorder3D(g, c.ClientRectangle, relief == Relief.Haut ? Border3DStyle.Raised : Border3DStyle.Sunken);
            return;
        }
        float t = Skin.Trait;
        bool droit = Skin.Rayon == 0;
        RectangleF r = droit ? new RectangleF(0, 0, c.Width - 1, c.Height - 1) : new RectangleF(t / 2, t / 2, c.Width - t - 0.5f, c.Height - t - 0.5f);
        g.SmoothingMode = droit ? SmoothingMode.None : SmoothingMode.AntiAlias;
        using (GraphicsPath p = Rond(r, Skin.Rayon))
        using (Brush b = new SolidBrush(fond))
        using (Pen s = new Pen(bord, t))
        {
            g.FillPath(b, p);
            g.DrawPath(s, p);
        }
        g.SmoothingMode = SmoothingMode.Default;
    }

    public static void Ombre(Graphics g, RectangleF r)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (Brush b = new SolidBrush(Color.FromArgb(12, 0, 0, 0)))
            for (int i = 1; i <= 5; i++)
                using (GraphicsPath p = Rond(new RectangleF(r.X - i, r.Y - i + 2, r.Width + 2 * i, r.Height + 2 * i), 3 + i)) g.FillPath(b, p);
    }

    public static void Focus(Control c, Graphics g, Color couleur)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath p = Rond(new RectangleF(3, 3, c.Width - 7, c.Height - 7), Math.Max(0, Skin.Rayon - 3)))
        using (Pen s = new Pen(couleur, 1.5f)) g.DrawPath(s, p);
    }

    public static void Menu(Control c, Graphics g, bool actif, bool survol, bool focus)
    {
        Color texte = actif ? Skin.AccentTexte : Skin.MenuTexte;
        if (actif) Fond(c, g, Skin.Accent, Skin.Accent, Relief.Aucun);
        else if (survol) { Color f = Melange(Skin.Menu, Skin.MenuTexte, 0.15f); Fond(c, g, f, f, Relief.Aucun); }
        else Dessous(c, g, Skin.Menu);
        TextRenderer.DrawText(g, Skin.Prefixe + c.Text, c.Font, new Rectangle(14, 0, c.Width - 18, c.Height), texte,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        if (focus) Focus(c, g, texte);
    }

    // Repeint une fenêtre avec le skin choisi. polices : seulement la fenêtre principale, dont la mise en page suit le texte
    public static void Appliquer(Control c, bool polices)
    {
        Form f = c as Form;
        if (f != null)
        {
            f.BackColor = Skin.Page; f.ForeColor = Skin.Texte;
            if (polices) f.Font = Police();
            if (f.IsHandleCreated) BarreTitre(f);
        }
        else if (c is BarreMenu) c.BackColor = Skin.Menu;
        else if (c is Carte) c.BackColor = Skin.Carte;
        else if (c is PanneauVue) c.BackColor = Skin.Vue;
        else if (c is CadreChamp) ((CadreChamp)c).Habiller();
        else if (c is NumericUpDown || c is ListView || c is ListBox || (c is TextBoxBase && !(c.Parent is CadreChamp)))
        {
            c.BackColor = Skin.Champ; c.ForeColor = Skin.Champ.GetBrightness() < 0.4f ? Skin.Texte : Color.Black;
        }
        else if (c is ComboBox)
        {
            ((ComboBox)c).FlatStyle = Sombre ? FlatStyle.Flat : FlatStyle.Standard; // le style de Windows ignore les couleurs
            c.BackColor = Skin.Champ; c.ForeColor = Skin.Champ.GetBrightness() < 0.4f ? Skin.Texte : Color.Black;
        }
        if (polices)
        {
            BoutonRond b = c as BoutonRond;
            if (b != null && b.Genre == Genre.Principal) b.Font = Police(3, true);
            if (b != null && b.Genre == Genre.Plat) b.Font = Police(3);
            if (c is LabelGras) c.Font = Police(0, true);
            if (c is Enseigne) c.Font = new Font(Skin.Police, 14f, FontStyle.Bold);
        }
        if (!(c is NumericUpDown)) foreach (Control e in c.Controls) Appliquer(e, polices);
        c.Invalidate();
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h, int attribut, ref int valeur, int taille);
    public static void BarreTitre(Form f)
    {
        int v = Sombre ? 1 : 0;
        try { DwmSetWindowAttribute(f.Handle, 20, ref v, 4); } catch (Exception) { } // simple décor, absent des vieux Windows
    }
}

public enum Genre { Normal, Accent, Principal, Menu, Plat }

public class LabelGras : Label { }

public class BoutonRond : Button
{
    public Genre Genre;
    bool survol, appui;
    public BoutonRond() { FlatStyle = FlatStyle.Flat; DoubleBuffered = true; }

    protected override void OnMouseEnter(EventArgs e) { survol = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { survol = appui = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { appui = true; base.OnMouseDown(e); Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { appui = false; base.OnMouseUp(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Skin s = Style.Skin;
        bool focus = Focused && ShowFocusCues;
        if (Genre == Genre.Menu) { Style.Menu(this, e.Graphics, false, survol, focus); return; }
        Color dessous = Parent == null ? s.Carte : Parent.BackColor;
        Color fond = Genre == Genre.Plat ? dessous : s.Carte, bord = s.Bord, texte = s.Texte;
        if (Genre == Genre.Plat) texte = s.Gris;
        if (Genre == Genre.Accent) bord = texte = s.Contour;
        if (Genre == Genre.Principal && !s.Relief) { fond = bord = s.Accent; texte = s.AccentTexte; }
        if (appui || survol) fond = Style.Melange(fond, texte, appui ? 0.2f : 0.09f);
        if (Genre == Genre.Principal || Genre == Genre.Plat) bord = fond;
        if (!Enabled) { texte = Style.Melange(texte, fond, 0.55f); bord = Style.Melange(bord, fond, 0.5f); }
        Style.Fond(this, e.Graphics, fond, bord, Genre == Genre.Plat ? Relief.Aucun : appui ? Relief.Creux : Relief.Haut);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, texte, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (focus) Style.Focus(this, e.Graphics, texte);
    }
}

public class Onglet : RadioButton
{
    bool survol;
    public Onglet() { Appearance = Appearance.Button; FlatStyle = FlatStyle.Flat; DoubleBuffered = true; }
    protected override void OnMouseEnter(EventArgs e) { survol = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { survol = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e) { Style.Menu(this, e.Graphics, Checked, survol, Focused && ShowFocusCues); }
}

public class BarreMenu : TableLayoutPanel
{
    public BarreMenu() { DoubleBuffered = true; ResizeRedraw = true; }
    protected override void OnPaintBackground(PaintEventArgs e) { Decor(e.Graphics, 0); }

    // gauche : position du contrôle qui se peint, pour que les rayures se suivent
    public void Decor(Graphics g, int gauche)
    {
        g.Clear(Style.Skin.Menu);
        if (!Style.Skin.Rayure.IsEmpty)
            using (Brush b = new SolidBrush(Style.Skin.Rayure))
                for (int x = 0; x < Width; x += 9) g.FillRectangle(b, x - gauche, 0, 2, Height);
        if (!Style.Skin.Filet.IsEmpty)
            using (Brush b = new SolidBrush(Style.Skin.Filet)) g.FillRectangle(b, Width - Style.Skin.Trait - gauche, 0, Style.Skin.Trait, Height);
    }
}

public class Carte : TableLayoutPanel
{
    public Carte() { DoubleBuffered = true; ResizeRedraw = true; }
    protected override void OnPaintBackground(PaintEventArgs e) { Style.Fond(this, e.Graphics, BackColor, Style.Melange(Style.Skin.Bord, BackColor, Style.Skin.Trait > 1 ? 0 : 0.4f), Relief.Haut); }
}

// Panneau arrondi des aperçus
public class PanneauVue : Panel
{
    public PanneauVue() { DoubleBuffered = true; ResizeRedraw = true; Dock = DockStyle.Fill; Margin = new Padding(3, 4, 3, 8); }
    protected override void OnPaintBackground(PaintEventArgs e) { Style.Fond(this, e.Graphics, BackColor, Style.Sombre ? Style.Skin.Bord : BackColor, Relief.Creux); }
}

// Bordure autour d'une zone de texte
public class CadreChamp : Panel
{
    public readonly TextBox Champ;
    public CadreChamp(TextBox champ)
    {
        Champ = champ;
        DoubleBuffered = true; ResizeRedraw = true;
        Anchor = AnchorStyles.Left | AnchorStyles.Right;
        Margin = new Padding(3, 2, 3, 3);
        Padding = new Padding(11, 8, 11, 4);
        champ.BorderStyle = BorderStyle.None;
        champ.Dock = DockStyle.Fill;
        Controls.Add(champ);
        champ.Enter += (s, e) => Invalidate();
        champ.Leave += (s, e) => Invalidate();
        Click += (s, e) => champ.Focus();
        Cursor = Cursors.IBeam;
        Habiller();
    }

    public void Habiller()
    {
        BackColor = Champ.BackColor = Style.Skin.Champ;
        Champ.ForeColor = Style.Skin.Champ.GetBrightness() < 0.4f ? Style.Skin.Texte : Color.Black;
        Champ.Font = Style.Police();
        Height = Champ.PreferredHeight + 14;
    }

    protected override void OnPaintBackground(PaintEventArgs e) { Style.Fond(this, e.Graphics, BackColor, Champ.Focused ? Style.Skin.Accent : Style.Skin.Bord, Relief.Creux); }
}

// Haut de la barre : logo, nom et version
public class Enseigne : Control
{
    readonly Image logo = Image.FromStream(Style.Ressource("logo.png"));
    public string Version = "";
    public Enseigne() { DoubleBuffered = true; Text = Fenetre.NomAppli; TabStop = false; }
    protected override void OnPaintBackground(PaintEventArgs e) { } // tout est peint dans OnPaint
    protected override void OnPaint(PaintEventArgs e)
    {
        BarreMenu barre = Parent as BarreMenu;
        if (barre != null) barre.Decor(e.Graphics, Left);
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.DrawImage(logo, 0, 4, 72, 72);
        const TextFormatFlags aGauche = TextFormatFlags.Left | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(e.Graphics, Text, Font, new Point(80, 2), Style.Skin.MenuTexte, aGauche);
        using (Font petit = new Font(Font.FontFamily, 9f))
        {
            TextRenderer.DrawText(e.Graphics, "version " + Version, petit, new Point(81, 29), Style.Skin.MenuTexte, aGauche);
            TextRenderer.DrawText(e.Graphics, Langue.T("compatible\nVEVOR Y428BT"), petit, new Point(81, 48), Style.Skin.MenuTexte, aGauche);
        }
    }
}

// Bas de la barre : l'imprimante et son voyant ; un clic revérifie
public class CarteImprimante : Control
{
    readonly Image image = Image.FromStream(Style.Ressource("imprimante.png"));
    EtatImprimante etat = EtatImprimante.EnCours;
    public CarteImprimante() { DoubleBuffered = true; TabStop = false; Cursor = Cursors.Hand; }
    public EtatImprimante Etat { get { return etat; } set { etat = value; AccessibleName = Text + " : " + Langue.T(value.Texte) + ", " + Connexion; Invalidate(); } }
    public string Port = "";
    public bool SansFil;
    string Connexion { get { return Port == "" ? "" : Port.StartsWith("USB") ? Langue.T("Câble USB ({0})", Port) : SansFil ? "Bluetooth (" + Port + ")" : "Port " + Port; } }

    // Symbole Bluetooth ou USB, blanc dans une pastille de 20 x 20
    static void Logo(Graphics g, int x, int y, bool usb)
    {
        GraphicsState avant = g.Save();
        g.TranslateTransform(x, y);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath p = Style.Rond(new RectangleF(0, 0, 20, 20), 5))
        using (Brush b = new SolidBrush(usb ? Color.FromArgb(84, 94, 105) : Color.FromArgb(0, 104, 214))) g.FillPath(b, p);
        using (Pen trait = new Pen(Color.White, 1.5f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            if (usb)
            {
                g.DrawLine(trait, 10, 16, 10, 5);
                g.DrawLines(trait, new[] { new PointF(10, 14), new PointF(5.5f, 11.2f), new PointF(5.5f, 9) });
                g.DrawLines(trait, new[] { new PointF(10, 12), new PointF(14.5f, 9.4f), new PointF(14.5f, 7.5f) });
                g.FillPolygon(Brushes.White, new[] { new PointF(10, 1.8f), new PointF(7.4f, 5.8f), new PointF(12.6f, 5.8f) });
                g.FillEllipse(Brushes.White, 7.9f, 14.2f, 4.2f, 4.2f);
                g.FillEllipse(Brushes.White, 3.7f, 6.4f, 3.6f, 3.6f);
                g.FillRectangle(Brushes.White, 12.9f, 5, 3.2f, 3.2f);
            }
            else g.DrawLines(trait, new[] { new PointF(6, 6.5f), new PointF(13.6f, 13.4f), new PointF(10, 16.8f), new PointF(10, 3.2f), new PointF(13.6f, 6.6f), new PointF(6, 13.5f) });
        }
        g.Restore(avant);
    }

    protected override void OnPaintBackground(PaintEventArgs e) { Style.Fond(this, e.Graphics, Style.Skin.Fiche, Style.Sombre ? Style.Skin.Bord : Style.Skin.Fiche, Relief.Haut); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        int bas = Height - 70;
        int w = Math.Min(172, (bas - 10) * 4 / 3);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(image, (Width - w) / 2, 8, w, w * 3 / 4);
        using (Font gras = new Font(Font, FontStyle.Bold))
            TextRenderer.DrawText(g, Text, gras, new Rectangle(0, bas, Width, 22), Style.Skin.FicheTexte, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        string texte = Langue.T(etat.Texte);
        int t = TextRenderer.MeasureText(texte, Font).Width, x = Math.Max(4, (Width - t - 13) / 2);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (Brush b = new SolidBrush(etat.Voyant)) g.FillEllipse(b, x, bas + 28, 11, 11);
        TextRenderer.DrawText(g, texte, Font, new Rectangle(x + 13, bas + 22, Width - x - 15, 23), Style.Skin.FicheTexte, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        string lien = Connexion;
        if (lien == "") return;
        bool usb = Port.StartsWith("USB");
        int l = TextRenderer.MeasureText(lien, Font).Width, d = SansFil || usb ? 23 : 0;
        x = Math.Max(4, (Width - l - d) / 2);
        if (d > 0) Logo(g, x, bas + 44, usb);
        TextRenderer.DrawText(g, lien, Font, new Rectangle(x + d, bas + 43, Width - x - d - 2, 22), Style.Skin.FicheTexte, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

// Miniature d'un skin dans la fenêtre Apparence
public class Vignette : Button
{
    readonly Skin skin;
    public Vignette(Skin s) { skin = s; Text = s.Nom; DoubleBuffered = true; Size = new Size(150, 112); Margin = new Padding(6); Cursor = Cursors.Hand; }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        bool choisi = Style.Skin == skin;
        g.Clear(Parent.BackColor);
        Rectangle r = new Rectangle(7, 7, Width - 15, Height - 38);
        using (Brush page = new SolidBrush(skin.Page), menu = new SolidBrush(skin.Menu), vue = new SolidBrush(skin.Vue), accent = new SolidBrush(skin.Accent))
        using (Pen bord = new Pen(skin.Bord))
        {
            g.FillRectangle(page, r);
            g.FillRectangle(menu, r.X, r.Y, 40, r.Height);
            g.FillRectangle(accent, r.X + 5, r.Y + 9, 30, 8);
            g.FillRectangle(vue, r.X + 47, r.Y + 7, r.Width - 54, r.Height - 28);
            g.DrawRectangle(bord, r.X + 47, r.Y + 7, r.Width - 54, r.Height - 28);
            g.FillRectangle(Brushes.White, r.X + 62, r.Y + 13, r.Width - 84, r.Height - 40);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Style.Rond(new RectangleF(r.Right - 45, r.Bottom - 16, 38, 11), Math.Min(5, skin.Rayon))) g.FillPath(accent, p);
            g.SmoothingMode = SmoothingMode.Default;
            g.DrawRectangle(Pens.Gray, r);
        }
        if (choisi || (Focused && ShowFocusCues))
            using (Pen p = new Pen(choisi ? Style.Skin.Accent : Style.Skin.Texte, 3)) g.DrawRectangle(p, 2, 2, Width - 5, Height - 5);
        using (Font f = new Font("Segoe UI", 10f, choisi ? FontStyle.Bold : FontStyle.Regular))
            TextRenderer.DrawText(g, Text, f, new Rectangle(0, Height - 29, Width, 23), Style.Skin.Texte, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
