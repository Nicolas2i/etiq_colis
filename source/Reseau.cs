// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// Fichier des versions et téléchargements, pour l'application et l'installeur. Rien n'est envoyé : ce sont de simples lectures
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;

public static class Reseau
{
    public static string Adresse = "https://raw.githubusercontent.com/Nicolas2i/etiq_colis/main/version.txt";
    public static bool Essai; // accepte les adresses « file: » des scripts d'essai

    // Liens de VEVOR connus à la fabrication ; ceux du fichier des versions passent avant
    static readonly Dictionary<string, string> Connus = new Dictionary<string, string>
    {
        { "pilote", "https://document.vevor.online/software/20221128/VEVOR-Windows-Driver-Latest-v1.0.4.exe" },
        { "manuel", "https://mdm-goods.vevor.net/mdm-goods-service-prod/ThermallabelPrinterY428-Y428BT_1795331302013.pdf" },
        { "manuel_anglais", "https://document.vevor.online/document/20221128/Vevor%20Y428-Y428BT%20User%20Guide.pdf" },
    };

    static bool Permise(Uri u) { return u.Scheme == "https" || (Essai && u.IsFile); }

    // Une ligne « clé=valeur » par renseignement
    public static Dictionary<string, string> Analyser(string texte)
    {
        Dictionary<string, string> d = new Dictionary<string, string>();
        foreach (string ligne in texte.Split('\n'))
        {
            int i = ligne.IndexOf('=');
            if (i > 0 && !ligne.StartsWith("#")) d[ligne.Substring(0, i).Trim()] = ligne.Substring(i + 1).Trim();
        }
        return d;
    }

    public static string LireVersions()
    {
        using (MemoryStream m = new MemoryStream())
        {
            Copier(Adresse, m, 100000, null, null);
            return Encoding.UTF8.GetString(m.ToArray());
        }
    }

    // Adresses à essayer, la plus récente d'abord
    public static List<string> Liens(string nom)
    {
        List<string> l = new List<string>();
        string lien;
        Uri u;
        try { if (Analyser(LireVersions()).TryGetValue(nom, out lien) && Uri.TryCreate(lien, UriKind.Absolute, out u) && Permise(u)) l.Add(lien); }
        catch (WebException) { } // fichier des versions injoignable : il reste le lien connu
        catch (IOException) { }
        if (!l.Contains(Connus[nom])) l.Add(Connus[nom]);
        return l;
    }

    // Écrit à côté puis renomme : un téléchargement coupé ne laisse jamais un fichier incomplet
    public static void Telecharger(string url, string fichier, long maximum, Action<int> avance, Func<bool> arret)
    {
        string tmp = fichier + ".tmp";
        try
        {
            using (FileStream f = File.Create(tmp)) Copier(url, f, maximum, avance, arret);
            File.Delete(fichier);
            File.Move(tmp, fichier);
        }
        finally { File.Delete(tmp); }
    }

    static void Copier(string url, Stream vers, long maximum, Action<int> avance, Func<bool> arret)
    {
        Uri u = new Uri(url);
        if (!Permise(u)) throw new WebException("https ?");
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2, pas toujours actif d'origine
        WebRequest q = WebRequest.Create(u);
        q.Timeout = 20000;
        HttpWebRequest h = q as HttpWebRequest;
        if (h != null) { h.UserAgent = "Etiq_Colis"; h.ReadWriteTimeout = 30000; }
        using (WebResponse r = q.GetResponse())
        using (Stream s = r.GetResponseStream())
        {
            if (!Permise(r.ResponseUri)) throw new WebException("https ?");
            long total = r.ContentLength, lu = 0;
            int dernier = -1, n;
            byte[] b = new byte[65536];
            while ((n = s.Read(b, 0, b.Length)) > 0)
            {
                if (arret != null && arret()) throw new OperationCanceledException();
                lu += n;
                if (lu > maximum) throw new IOException("> " + maximum);
                vers.Write(b, 0, n);
                int p = total > 0 ? (int)Math.Min(100, lu * 100 / total) : 0;
                if (avance != null && p != dernier) avance(dernier = p);
            }
            if (total > 0 && lu != total) throw new IOException(lu + " / " + total);
        }
    }

    public static string Empreinte(string fichier)
    {
        using (SHA256 h = SHA256.Create())
        using (FileStream f = File.OpenRead(fichier)) return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
    }
}
