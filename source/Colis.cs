// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// Onglet « Colis et images » : lecture par le lecteur PDF de Windows, cadrage, impression à 300 points par pouce
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Windows.Data.Pdf;
using Windows.Foundation;
using Windows.Storage.Streams;
using Point = System.Drawing.Point;

// Les mesures de page sont en 1/96 de pouce, l'unité du lecteur de Windows
public static class Pdf
{
    public const float ParMm = 96f / 25.4f;
    const float Dpi = 300f;

    static T Attendre<T>(IAsyncOperation<T> op)
    {
        while (op.Status == AsyncStatus.Started) Thread.Sleep(2);
        return op.GetResults();
    }

    public static PdfDocument Ouvrir(string fichier)
    {
        InMemoryRandomAccessStream flux = new InMemoryRandomAccessStream();
        DataWriter w = new DataWriter(flux.GetOutputStreamAt(0));
        w.WriteBytes(File.ReadAllBytes(fichier));
        Attendre(w.StoreAsync());
        return Attendre(PdfDocument.LoadFromStreamAsync(flux));
    }

    public static SizeF Taille(PdfDocument doc, int page)
    {
        using (PdfPage p = doc.GetPage((uint)page)) return new SizeF((float)p.Size.Width, (float)p.Size.Height);
    }

    public static Bitmap Rendre(PdfDocument doc, int page, RectangleF zone, int w, int h)
    {
        using (PdfPage p = doc.GetPage((uint)page))
        using (InMemoryRandomAccessStream flux = new InMemoryRandomAccessStream())
        {
            IAsyncAction rendu = p.RenderToStreamAsync(flux, new PdfPageRenderOptions
            {
                SourceRect = new Rect(zone.X, zone.Y, zone.Width, zone.Height),
                DestinationWidth = (uint)w, DestinationHeight = (uint)h, IsIgnoringHighContrast = true
            });
            while (rendu.Status == AsyncStatus.Started) Thread.Sleep(2);
            rendu.GetResults();
            byte[] octets = new byte[flux.Size];
            using (DataReader r = new DataReader(flux.GetInputStreamAt(0)))
            {
                Attendre(r.LoadAsync((uint)octets.Length));
                r.ReadBytes(octets);
            }
            using (MemoryStream m = new MemoryStream(octets))
            using (Bitmap b = new Bitmap(m)) return new Bitmap(b);
        }
    }

    // L'étiquette complète en noir pur, au point près : c'est elle qu'on montre et qu'on imprime
    public static Bitmap Etiquette(PdfColis p, Format f, out float echelle)
    {
        RectangleF cadre = p.Cadre;
        int W = Points(f.L), H = Points(f.H), quarts = p.Quarts;
        SizeF t = p.Taille();
        bool entiere = p.Image == null && cadre.Width >= t.Width - 1 && cadre.Height >= t.Height - 1;
        int marge = entiere ? 0 : Points(2);
        bool couche = quarts % 2 != 0;
        float cw = couche ? cadre.Height : cadre.Width, ch = couche ? cadre.Width : cadre.Height;
        float k = Math.Min((W - 2 * marge) / cw, (H - 2 * marge) / ch);
        echelle = k * 96f / Dpi;
        using (Bitmap image = p.Rendre(cadre, Math.Max(1, (int)Math.Round(cadre.Width * k)), Math.Max(1, (int)Math.Round(cadre.Height * k))))
        using (Bitmap plein = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        {
            image.RotateFlip(new[] { RotateFlipType.RotateNoneFlipNone, RotateFlipType.Rotate90FlipNone, RotateFlipType.Rotate180FlipNone, RotateFlipType.Rotate270FlipNone }[quarts % 4]);
            using (Graphics g = Graphics.FromImage(plein))
            {
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(image, new Rectangle((W - image.Width) / 2, (H - image.Height) / 2, image.Width, image.Height), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel);
            }
            return NoirPur(plein, p.Nuances);
        }
    }

    static int Points(float mm) { return (int)Math.Round(mm / 25.4f * Dpi); }

    static byte[] Gris(Bitmap b)
    {
        BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] o = new byte[d.Stride * b.Height], g = new byte[b.Width * b.Height];
        Marshal.Copy(d.Scan0, o, 0, o.Length);
        b.UnlockBits(d);
        for (int i = 0; i < g.Length; i++) g[i] = (byte)((o[i * 4] * 11 + o[i * 4 + 1] * 59 + o[i * 4 + 2] * 30) / 100);
        return g;
    }

    // Beaucoup de gris intermédiaires : sans doute une photo
    public static bool Nuancee(Bitmap b)
    {
        byte[] g = Gris(b);
        return g.Count(x => x > 50 && x < 235) > g.Length * 0.12;
    }

    // Nuances rendues par des points plus ou moins serrés (diffusion d'erreur de Floyd-Steinberg)
    static void Tramer(byte[] g, int w, int h)
    {
        float[] ici = new float[w + 2], dessous = new float[w + 2];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float voulu = g[y * w + x] + ici[x + 1];
                byte rendu = (byte)(voulu >= 128 ? 255 : 0);
                float e = (voulu - rendu) / 16;
                g[y * w + x] = rendu;
                ici[x + 2] += e * 7;
                dessous[x] += e * 3; dessous[x + 1] += e * 5; dessous[x + 2] += e;
            }
            float[] z = ici; ici = dessous; dessous = z;
            Array.Clear(dessous, 0, dessous.Length);
        }
    }

    static Bitmap NoirPur(Bitmap b, bool nuances)
    {
        byte[] g = Gris(b);
        if (nuances) Tramer(g, b.Width, b.Height);
        Bitmap n = new Bitmap(b.Width, b.Height, PixelFormat.Format1bppIndexed);
        n.SetResolution(Dpi, Dpi);
        BitmapData d = n.LockBits(new Rectangle(0, 0, n.Width, n.Height), ImageLockMode.WriteOnly, PixelFormat.Format1bppIndexed);
        byte[] o = new byte[d.Stride * n.Height];
        for (int y = 0; y < n.Height; y++)
            for (int x = 0; x < n.Width; x++)
                if (g[y * n.Width + x] >= 140) o[y * d.Stride + x / 8] |= (byte)(0x80 >> (x % 8));
        Marshal.Copy(o, 0, d.Scan0, o.Length);
        n.UnlockBits(d);
        return n;
    }

    // Cherche le bloc qui contient le plus de code-barres, sinon le plus noir.
    // image : la page entière à 2 points par unité (environ 7,5 par mm)
    public static RectangleF Cadrer(Bitmap image, SizeF page)
    {
        RectangleF tout = new RectangleF(PointF.Empty, page);
        float petit = Math.Min(page.Width, page.Height) / ParMm, grand = Math.Max(page.Width, page.Height) / ParMm;
        if (petit <= 115 && grand <= 220) return tout; // le PDF est déjà au format étiquette

        const int C = 8, Saut = 4; // cases d'environ 1 mm ; un blanc de moins de 4 mm ne coupe pas un bloc
        byte[] g = Gris(image);
        int w = image.Width, nx = w / C, ny = image.Height / C;
        bool[] encre = new bool[nx * ny]; // 235 : les bordures gris clair comptent, elles entourent l'étiquette
        for (int y = 0; y < ny * C; y++)
            for (int x = 0; x < nx * C; x++)
                if (g[y * w + x] < 235) encre[y / C * nx + x / C] = true;

        bool[] vu = new bool[nx * ny];
        Rectangle choix = Rectangle.Empty;
        long meilleur = -1;
        for (int depart = 0; depart < encre.Length; depart++)
        {
            if (!encre[depart] || vu[depart]) continue;
            int x0 = nx, y0 = ny, x1 = 0, y1 = 0;
            Queue<int> file = new Queue<int>();
            file.Enqueue(depart); vu[depart] = true;
            while (file.Count > 0)
            {
                int c = file.Dequeue(), cx = c % nx, cy = c / nx;
                x0 = Math.Min(x0, cx); x1 = Math.Max(x1, cx); y0 = Math.Min(y0, cy); y1 = Math.Max(y1, cy);
                for (int y = Math.Max(0, cy - Saut); y <= Math.Min(ny - 1, cy + Saut); y++)
                    for (int x = Math.Max(0, cx - Saut); x <= Math.Min(nx - 1, cx + Saut); x++)
                    {
                        int v = y * nx + x;
                        if (encre[v] && !vu[v]) { vu[v] = true; file.Enqueue(v); }
                    }
            }
            Rectangle r = Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
            long note = Barres(g, w, r, C) * 10000000L + Noirs(g, w, r, C);
            if (note > meilleur) { meilleur = note; choix = r; }
        }
        if (choix.IsEmpty) return tout;
        float u = C * page.Width / w, bord = 1.5f * ParMm;
        RectangleF cadre = new RectangleF(choix.X * u - bord, choix.Y * u - bord, choix.Width * u + 2 * bord, choix.Height * u + 2 * bord);
        cadre.Intersect(tout);
        return cadre;
    }

    static long Noirs(byte[] g, int w, Rectangle r, int c)
    {
        long n = 0;
        for (int y = r.Top * c; y < r.Bottom * c; y++)
            for (int x = r.Left * c; x < r.Right * c; x++) if (g[y * w + x] < 128) n++;
        return n;
    }

    // Une case de code-barres change beaucoup dans un sens et presque pas dans l'autre
    static int Barres(byte[] g, int w, Rectangle r, int c)
    {
        int n = 0, t = 4 * c;
        for (int y0 = r.Top * c; y0 + t < r.Bottom * c; y0 += t)
            for (int x0 = r.Left * c; x0 + t < r.Right * c; x0 += t)
            {
                int dh = 0, dv = 0;
                for (int y = y0; y < y0 + t; y++)
                    for (int x = x0; x < x0 + t; x++)
                    {
                        int i = y * w + x;
                        dh += Math.Abs(g[i] - g[i + 1]);
                        dv += Math.Abs(g[i] - g[i + w]);
                    }
                if (Math.Max(dh, dv) > 20 * t * t && Math.Min(dh, dv) * 8 < Math.Max(dh, dv)) n++;
            }
        return n;
    }
}

// La page du PDF avec un cadre orange à déplacer ou à étirer
public class VuePage : PanneauVue
{
    public Bitmap Image;
    public SizeF Page;
    public RectangleF Cadre;
    public event Action CadreChange;
    const int Prise = 9;
    int bords; // 1 gauche, 2 haut, 4 droite, 8 bas, 15 déplacer
    bool tire;
    PointF avant;
    RectangleF origine;

    RectangleF Zone()
    {
        float k = Math.Min((Width - 24f) / Page.Width, (Height - 24f) / Page.Height);
        return new RectangleF((Width - Page.Width * k) / 2, (Height - Page.Height * k) / 2, Page.Width * k, Page.Height * k);
    }

    RectangleF Ecran()
    {
        RectangleF z = Zone(); float k = z.Width / Page.Width;
        return new RectangleF(z.X + Cadre.X * k, z.Y + Cadre.Y * k, Cadre.Width * k, Cadre.Height * k);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Image == null)
        {
            TextRenderer.DrawText(e.Graphics, Langue.T("Ouvre un PDF ou une image PNG, ou glisse-les ici"), Font, ClientRectangle, Style.TexteVue, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        RectangleF z = Zone(), r = Ecran();
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        Style.Ombre(e.Graphics, z);
        e.Graphics.SmoothingMode = SmoothingMode.Default;
        e.Graphics.DrawImage(Image, z);
        using (Region dehors = new Region(z))
        using (Brush voile = new SolidBrush(Color.FromArgb(70, 90, 100, 110)))
        {
            dehors.Exclude(r);
            e.Graphics.FillRegion(voile, dehors);
        }
        using (Pen p = new Pen(Style.Cadre, 2)) e.Graphics.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
        using (Brush b = new SolidBrush(Style.Cadre))
            foreach (float x in new[] { r.Left, r.Right })
                foreach (float y in new[] { r.Top, r.Bottom }) e.Graphics.FillRectangle(b, x - 4, y - 4, 9, 9);
    }

    int Toucher(Point p)
    {
        RectangleF r = Ecran(), large = r;
        large.Inflate(Prise, Prise);
        if (!large.Contains(p)) return 0;
        int b = 0;
        if (Math.Abs(p.X - r.Left) <= Prise) b |= 1; else if (Math.Abs(p.X - r.Right) <= Prise) b |= 4;
        if (Math.Abs(p.Y - r.Top) <= Prise) b |= 2; else if (Math.Abs(p.Y - r.Bottom) <= Prise) b |= 8;
        return b == 0 ? 15 : b;
    }

    PointF VersPage(Point p)
    {
        RectangleF z = Zone(); float k = z.Width / Page.Width;
        return new PointF(Math.Max(0, Math.Min(Page.Width, (p.X - z.X) / k)), Math.Max(0, Math.Min(Page.Height, (p.Y - z.Y) / k)));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Image == null || e.Button != MouseButtons.Left) return;
        bords = Toucher(e.Location);
        avant = VersPage(e.Location);
        origine = Cadre;
        if (bords == 0) { bords = 12; origine = new RectangleF(avant, SizeF.Empty); } // hors du cadre : en tracer un nouveau
        tire = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Image == null) return;
        if (!tire)
        {
            int b = Toucher(e.Location);
            Cursor = b == 15 ? Cursors.SizeAll : b == 1 || b == 4 ? Cursors.SizeWE : b == 2 || b == 8 ? Cursors.SizeNS
                : b == 3 || b == 12 ? Cursors.SizeNWSE : b == 6 || b == 9 ? Cursors.SizeNESW : Cursors.Cross;
            return;
        }
        PointF p = VersPage(e.Location);
        float dx = p.X - avant.X, dy = p.Y - avant.Y;
        if (bords == 15)
        {
            Cadre.X = Math.Max(0, Math.Min(Page.Width - Cadre.Width, origine.X + dx));
            Cadre.Y = Math.Max(0, Math.Min(Page.Height - Cadre.Height, origine.Y + dy));
        }
        else
        {
            float x0 = origine.Left + ((bords & 1) != 0 ? dx : 0), x1 = origine.Right + ((bords & 4) != 0 ? dx : 0);
            float y0 = origine.Top + ((bords & 2) != 0 ? dy : 0), y1 = origine.Bottom + ((bords & 8) != 0 ? dy : 0);
            RectangleF r = RectangleF.FromLTRB(Math.Min(x0, x1), Math.Min(y0, y1), Math.Max(x0, x1), Math.Max(y0, y1));
            r.Intersect(new RectangleF(PointF.Empty, Page));
            if (r.Width < 20 || r.Height < 20) return;
            Cadre = r;
        }
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!tire) return;
        tire = false;
        if (Cadre != origine && CadreChange != null) CadreChange();
    }
}

public class VueEtiquette : PanneauVue
{
    public Bitmap Image;
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Image == null) return;
        float k = Math.Min((Width - 24f) / Image.Width, (Height - 24f) / Image.Height);
        RectangleF r = new RectangleF((Width - Image.Width * k) / 2, (Height - Image.Height * k) / 2, Image.Width * k, Image.Height * k);
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        Style.Ombre(e.Graphics, r);
        e.Graphics.DrawImage(Image, r);
    }
}

// Un PDF ou une image, avec ses réglages. Pour une image, un point vaut une unité : sa vraie taille n'est pas connue
public class PdfColis
{
    public string Chemin;
    public PdfDocument Doc;
    public Bitmap Image; // null pour un PDF
    public int Page, Quarts, Quantite = 1;
    public RectangleF Cadre;
    public float Echelle;
    public bool Vu, Imprime, Nuances;
    public string Nom { get { return Path.GetFileName(Chemin); } }
    public int Pages { get { return Image != null ? 1 : (int)Doc.PageCount; } }
    public bool Reduit { get { return Image == null && Echelle < 0.8f; } }
    public bool Agrandie { get { return Image != null && Echelle * 300 / 96 > 4; } } // un point de l'image en couvre plus de 4 sur l'étiquette

    public static bool EstImage(string f) { return new[] { ".png", ".jpg", ".jpeg" }.Contains(Path.GetExtension(f).ToLowerInvariant()); }

    public static PdfColis Ouvrir(string f)
    {
        PdfColis p = new PdfColis { Chemin = f };
        if (!EstImage(f)) { p.Doc = Pdf.Ouvrir(f); return p; }
        using (MemoryStream m = new MemoryStream(File.ReadAllBytes(f)))
        using (Image i = System.Drawing.Image.FromStream(m))
        {
            // sens de prise de vue noté par les téléphones
            if (i.PropertyIdList.Contains(0x112))
            {
                int sens = i.GetPropertyItem(0x112).Value[0];
                if (sens == 3) i.RotateFlip(RotateFlipType.Rotate180FlipNone);
                if (sens == 6) i.RotateFlip(RotateFlipType.Rotate90FlipNone);
                if (sens == 8) i.RotateFlip(RotateFlipType.Rotate270FlipNone);
            }
            p.Image = Dessiner(i, new RectangleF(0, 0, i.Width, i.Height), i.Width, i.Height); // le transparent devient blanc
        }
        p.Nuances = Pdf.Nuancee(p.Image);
        return p;
    }

    public SizeF Taille() { return Image != null ? new SizeF(Image.Width, Image.Height) : Pdf.Taille(Doc, Page); }
    public Bitmap Rendre(RectangleF zone, int w, int h) { return Image != null ? Dessiner(Image, zone, w, h) : Pdf.Rendre(Doc, Page, zone, w, h); }

    static Bitmap Dessiner(Image i, RectangleF zone, int w, int h)
    {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b))
        using (ImageAttributes a = new ImageAttributes())
        {
            g.Clear(Color.White);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            a.SetWrapMode(WrapMode.TileFlipXY); // pas de liseré gris sur les bords
            g.DrawImage(i, new Rectangle(0, 0, w, h), zone.X, zone.Y, zone.Width, zone.Height, GraphicsUnit.Pixel, a);
        }
        return b;
    }
}

public partial class Fenetre
{
    static readonly string[] MarquesColis = { "Colis (PDF) : ", "Parcel (PDF): ", "Image : ", "Image: " };
    readonly VuePage vuePage = new VuePage();
    readonly VueEtiquette vueEtiquette = new VueEtiquette();
    readonly NumericUpDown numeroPage = new NumericUpDown { Minimum = 1, Maximum = 1, Width = 55, Margin = new Padding(3, 9, 3, 3) };
    readonly NumericUpDown quantiteColis = new NumericUpDown { Minimum = 1, Maximum = 100, Width = 60, Margin = new Padding(3, 13, 12, 3) };
    readonly Label nomPdf = new Label { AutoSize = true, Margin = new Padding(6, 12, 3, 3) };
    readonly Label infoColis = new Label { AutoSize = true, Margin = new Padding(14, 12, 3, 3) };
    readonly Label motPage = new Label { Text = "Page", AutoSize = true, Margin = new Padding(12, 12, 3, 3) };
    readonly CheckBox nuances = new CheckBox { Text = "Nuances (photo)", AutoSize = true, Margin = new Padding(12, 11, 3, 3) };
    readonly List<PdfColis> pile = new List<PdfColis>();
    PdfColis courant;
    Button imprimerColis, retirerPdf;
    ListBox listePdf;
    TableLayoutPanel vues;
    bool chargePdf;

    Control CreerColis()
    {
        vues = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, Margin = new Padding(0) };
        vues.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0)); // la liste, seulement à partir de deux PDF
        vues.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
        vues.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        for (int i = 0; i < 3; i++) vues.RowStyles.Add(i == 1 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));

        FlowLayoutPanel haut = Barre();
        BoutonRond ouvrir = Bouton("Ouvrir PDF ou image", ChoisirPdf);
        ouvrir.Genre = Genre.Accent;
        retirerPdf = Bouton("Retirer ce fichier", RetirerPdf);
        haut.Controls.Add(ouvrir);
        haut.Controls.Add(nomPdf);
        haut.Controls.Add(retirerPdf);
        vues.Controls.Add(haut, 0, 0); vues.SetColumnSpan(haut, 3);
        listePdf = Liste(new string[0]);
        listePdf.Dock = DockStyle.Fill;
        listePdf.Margin = new Padding(3, 4, 3, 8);
        vues.Controls.Add(listePdf, 0, 1);
        vues.Controls.Add(vuePage, 1, 1);
        vues.Controls.Add(vueEtiquette, 2, 1);

        FlowLayoutPanel bas = Barre();
        bas.Controls.Add(Bouton("Cadrage auto", () => CadrerColis(true)));
        bas.Controls.Add(Bouton("Page entière", () => CadrerColis(false)));
        bas.Controls.Add(Bouton("Tourner", () => { if (courant == null) return; courant.Quarts = (courant.Quarts + 1) % 4; RafraichirColis(); }));
        bas.Controls.Add(motPage);
        bas.Controls.Add(numeroPage);
        bas.Controls.Add(nuances);
        bas.Controls.Add(infoColis);
        imprimerColis = Principal("Imprimer", ImprimerColis);
        vues.Controls.Add(bas, 0, 2); vues.SetColumnSpan(bas, 3);

        vuePage.CadreChange += () => { courant.Cadre = vuePage.Cadre; RafraichirColis(); };
        numeroPage.ValueChanged += (s, e) => { if (chargePdf || courant == null) return; courant.Page = (int)numeroPage.Value - 1; AfficherPage(true); };
        nuances.CheckedChanged += (s, e) => { if (chargePdf || courant == null) return; courant.Nuances = nuances.Checked; RafraichirColis(); };
        quantiteColis.ValueChanged += (s, e) => { if (!chargePdf && courant != null) courant.Quantite = (int)quantiteColis.Value; };
        listePdf.SelectedIndexChanged += (s, e) => { if (!chargePdf && listePdf.SelectedIndex >= 0 && pile[listePdf.SelectedIndex] != courant) Montrer(pile[listePdf.SelectedIndex]); };
        RafraichirPile();
        return vues;
    }

    void ChoisirPdf()
    {
        using (OpenFileDialog d = new OpenFileDialog { Filter = Langue.T("PDF et images|*.pdf;*.png;*.jpg;*.jpeg"), Title = Langue.T("Ouvrir des étiquettes de colis ou des images"), Multiselect = true })
            if (d.ShowDialog(this) == DialogResult.OK) OuvrirPdfs(d.FileNames);
    }

    public void OuvrirPdf(string fichier) { OuvrirPdfs(new[] { fichier }); }

    // S'ajoutent à la liste ; une liste déjà entièrement imprimée est remplacée
    public void OuvrirPdfs(string[] fichiers)
    {
        List<PdfColis> nouveaux = new List<PdfColis>();
        string erreurs = "";
        Cursor = Cursors.WaitCursor;
        foreach (string f in fichiers)
            try
            {
                PdfColis p = PdfColis.Ouvrir(f);
                if (p.Pages == 0) throw new InvalidDataException(Langue.T("Ce PDF ne contient aucune page."));
                nouveaux.Add(p);
            }
            catch (Exception ex) { erreurs += "\n\n" + Path.GetFileName(f) + "\n" + ex.Message.Trim(); }
        Cursor = Cursors.Default;
        if (nouveaux.Count > 0)
        {
            if (pile.All(p => p.Imprime)) pile.Clear();
            pile.RemoveAll(p => nouveaux.Any(n => n.Chemin.Equals(p.Chemin, StringComparison.OrdinalIgnoreCase)));
            pile.AddRange(nouveaux);
            courant = null;
            ChangerMode(true);
            Montrer(nouveaux[0]);
        }
        if (erreurs != "") Message(Langue.T("Impossible d'ouvrir (fichier abîmé ou protégé par un mot de passe) :") + erreurs);
    }

    void RetirerPdf()
    {
        int i = pile.IndexOf(courant);
        if (i < 0 || pile.Count < 2) return;
        pile.RemoveAt(i);
        Montrer(pile[Math.Min(i, pile.Count - 1)]);
    }

    void ViderColis()
    {
        pile.Clear();
        courant = null;
        if (vuePage.Image != null) { vuePage.Image.Dispose(); vuePage.Image = null; }
        if (vueEtiquette.Image != null) { vueEtiquette.Image.Dispose(); vueEtiquette.Image = null; }
        vuePage.Cursor = Cursors.Default;
        vuePage.Invalidate();
        vueEtiquette.Invalidate();
        infoColis.Text = "";
        quantiteColis.Value = 1;
        RafraichirPile();
    }

    void Montrer(PdfColis p)
    {
        courant = p;
        chargePdf = true;
        numeroPage.Maximum = p.Pages;
        numeroPage.Value = p.Page + 1;
        quantiteColis.Value = p.Quantite;
        nuances.Checked = p.Nuances;
        chargePdf = false;
        AfficherPage(p.Cadre.IsEmpty);
        RafraichirPile();
    }

    void AfficherPage(bool cadrer)
    {
        try
        {
            SizeF t = courant.Taille();
            float k = Math.Min(2f, 4000f / Math.Max(t.Width, t.Height));
            Bitmap image = courant.Rendre(new RectangleF(PointF.Empty, t), Math.Max(1, (int)Math.Round(t.Width * k)), Math.Max(1, (int)Math.Round(t.Height * k)));
            if (vuePage.Image != null) vuePage.Image.Dispose();
            vuePage.Image = image;
            vuePage.Page = t;
            vuePage.Cadre = courant.Cadre;
        }
        catch (Exception ex) { courant.Vu = false; Message(Langue.T("Cette page ne peut pas être affichée :\n") + ex.Message); return; }
        if (cadrer) CadrerColis(courant.Image == null); else RafraichirColis(); // une image est prise entière
    }

    void CadrerColis(bool auto)
    {
        if (courant == null || vuePage.Image == null) return;
        courant.Cadre = vuePage.Cadre = auto ? Pdf.Cadrer(vuePage.Image, vuePage.Page) : new RectangleF(PointF.Empty, vuePage.Page);
        Orienter(courant);
        RafraichirColis();
    }

    // Tourne si le cadre est couché et l'étiquette debout, ou l'inverse
    void Orienter(PdfColis p) { p.Quarts = (p.Cadre.Width > p.Cadre.Height) != (pourColis.L > pourColis.H) ? 1 : 0; }

    // Une autre taille change toutes les étiquettes : les autres PDF sont à regarder de nouveau
    void TailleColisChangee()
    {
        foreach (PdfColis p in pile) { Orienter(p); p.Vu = false; }
        RafraichirColis();
    }

    void RafraichirColis()
    {
        vuePage.Invalidate();
        if (courant == null || vuePage.Image == null) return;
        try
        {
            Bitmap b = Pdf.Etiquette(courant, pourColis, out courant.Echelle);
            if (vueEtiquette.Image != null) vueEtiquette.Image.Dispose();
            vueEtiquette.Image = b;
            vueEtiquette.Invalidate();
            courant.Vu = true;
            bool petit = courant.Reduit;
            infoColis.ForeColor = petit || courant.Agrandie ? Style.Alerte : Style.Skin.Gris;
            infoColis.Text = courant.Image != null ? Langue.T("{0} x {1} points", courant.Image.Width, courant.Image.Height) + (courant.Agrandie ? Langue.T(". Petite image : le résultat sera grossier.") : "") : Langue.T("Taille réelle : {0} %", Math.Round(courant.Echelle * 100))
                + (petit ? Langue.T(". Étiquette très réduite : le code-barres risque de ne pas être lu.") : "");
        }
        catch (Exception ex) { courant.Vu = false; Message(Langue.T("L'aperçu a échoué :\n") + ex.Message); }
        RafraichirPile();
    }

    // Après une impression coupée en route, seulement ceux qui restent
    List<PdfColis> AImprimer()
    {
        List<PdfColis> reste = pile.Where(p => !p.Imprime).ToList();
        return reste.Count > 0 ? reste : pile.ToList();
    }

    void RafraichirPile()
    {
        bool liste = pile.Count > 1;
        string[] noms = pile.Select(p => p.Imprime ? Langue.T("imprimé : {0}", p.Nom) : (p.Vu ? "✓  " : "     ") + p.Nom).ToArray();
        chargePdf = true;
        if (!noms.SequenceEqual(listePdf.Items.Cast<string>()))
        {
            listePdf.BeginUpdate();
            listePdf.Items.Clear();
            listePdf.Items.AddRange(noms);
            listePdf.EndUpdate();
        }
        listePdf.SelectedIndex = pile.IndexOf(courant);
        chargePdf = false;
        vues.ColumnStyles[0].Width = liste ? 215 : 0;
        listePdf.Visible = retirerPdf.Visible = liste;
        bool image = courant != null && courant.Image != null;
        nuances.Visible = image;
        motPage.Visible = numeroPage.Visible = !image;
        nomPdf.Text = pile.Count == 0 ? Langue.T("Aucun fichier ouvert")
            : liste ? Langue.T("{0} vérifiés sur {1}", pile.Count(p => p.Vu), pile.Count)
            : pile[0].Nom + (pile[0].Pages > 1 ? "  (" + pile[0].Pages + " pages)" : "");
        int n = AImprimer().Count;
        imprimerColis.Text = n > 1 ? Langue.T("Imprimer les {0}", n) : Langue.T("Imprimer");
        imprimerColis.Enabled = pile.All(p => p.Vu);
    }

    void ImprimerColis()
    {
        if (courant == null) { Message(Langue.T("Ouvre d'abord un PDF ou une image.")); return; }
        List<PdfColis> choix = AImprimer();
        string petits = string.Join("\n", choix.Where(p => p.Reduit).Select(p => p.Nom + " : " + Math.Round(p.Echelle * 100) + " %"));
        if (petits != "" && MessageBox.Show(this, Langue.T("Étiquette très réduite, le code-barres risque de ne pas être lu :\n\n{0}\n\nImprimer quand même ?", petits),
            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        Format f = pourColis.Copie();
        List<Travail> travaux = new List<Travail>();
        // toutes les images sont prêtes avant d'envoyer la première
        try
        {
            foreach (PdfColis p in choix)
            {
                float echelle;
                Bitmap b = Pdf.Etiquette(p, f, out echelle);
                Entree e = new Entree { Taille = f.ToString(), Quantite = p.Quantite };
                e.Lignes.Add(MarquesColis[(p.Image != null ? 2 : 0) + (Langue.Anglais ? 1 : 0)] + p.Nom);
                travaux.Add(new Travail { Preparer = n => Imprimante.PreparerImage(f, b, n), Entree = e, Fait = () => p.Imprime = true });
            }
        }
        catch (Exception ex) { Message(Langue.T("L'aperçu a échoué :\n") + ex.Message); return; }
        Lancer(travaux, imprimerColis, enregistrer.Checked);
        RafraichirPile();
    }
}
