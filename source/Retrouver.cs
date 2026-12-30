// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// « Retrouver l'imprimante » : cherche ce qui manque, propose une seule réparation à la fois, et ne change rien sans un Oui
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

public static class Retrouver
{
    const string Modele = PortVevor.Modele;

    public class Fiche { public string Nom, Pilote, Port; }

    // Texte : ce qui a été trouvé. Commande : la réparation proposée, null s'il n'y a rien à réparer. Bluetooth : ouvrir les réglages de Windows
    public class Resultat { public string Texte, Commande; public bool Bluetooth; }

    static List<Fiche> Imprimantes()
    {
        using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, DriverName, PortName FROM Win32_Printer"))
            return s.Get().Cast<ManagementBaseObject>().Select(o => new Fiche { Nom = (string)o["Name"] ?? "", Pilote = (string)o["DriverName"] ?? "", Port = ((string)o["PortName"] ?? "").TrimEnd(':') }).ToList();
    }

    static string PiloteInstalle()
    {
        using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name FROM Win32_PrinterDriver"))
            return s.Get().Cast<ManagementBaseObject>().Select(o => ((string)o["Name"] ?? "").Split(',')[0]).FirstOrDefault(n => n.Contains(Modele));
    }

    // Peut durer plusieurs secondes, à appeler hors de la fenêtre
    public static Resultat Chercher(string nom)
    {
        bool couplee;
        string port = PortVevor.Obtenir(out couplee);
        Resultat r = Decider(nom, port, couplee);
        Noter(PortVevor.Trace + (couplee ? ", couplee" : ", pas couplee") + " -> " + r.Texte.Split('\n')[0]);
        return r;
    }

    // Petit journal pour comprendre une panne. Aucune adresse, ni postale ni Bluetooth
    static void Noter(string ligne)
    {
        try
        {
            string f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "retrouver.log");
            List<string> l = File.Exists(f) ? File.ReadAllLines(f).ToList() : new List<string>();
            l.Add(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ligne);
            File.WriteAllLines(f, l.Skip(Math.Max(0, l.Count - 50)));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    static Resultat Decider(string nom, string port, bool couplee)
    {
        string n = PortVevor.Quote(nom);
        List<Fiche> toutes = Imprimantes();
        Fiche ici = toutes.FirstOrDefault(p => p.Nom.Equals(nom, StringComparison.OrdinalIgnoreCase));
        if (ici == null)
        {
            Fiche autre = toutes.FirstOrDefault(p => p.Pilote.Contains(Modele));
            if (autre != null)
                return new Resultat { Texte = Langue.T("L'imprimante est dans Windows sous un autre nom : « {0} ».\n\nLa renommer « {1} » ?", autre.Nom, nom), Commande = "Rename-Printer -Name " + PortVevor.Quote(autre.Nom) + " -NewName " + n };
            string pilote = PiloteInstalle();
            if (pilote == null) return new Resultat { Texte = Langue.T("Le pilote de l'imprimante n'est plus installé.\n\nInstalle celui de Vevor, puis recommence.") };
            if (port == null) return SansPort(couplee);
            return new Resultat
            {
                Texte = Langue.T("L'imprimante n'est plus dans Windows, mais son pilote et sa connexion Bluetooth ({0}) sont là.\n\nLa recréer ?", port),
                Commande = PortVevor.Commande(nom, pilote, port)
            };
        }
        if (port != null && !ici.Port.Equals(port, StringComparison.OrdinalIgnoreCase))
            return new Resultat
            {
                Texte = ici.Port.StartsWith("USB") ? Langue.T("L'imprimante est réglée sur le câble USB ({0}).\n\nLa passer en Bluetooth ({1}) ? Réponds Non si tu utilises le câble.", ici.Port, port)
                    : Langue.T("L'imprimante est réglée sur le port {0}, mais sa connexion Bluetooth est sur {1}.\n\nCorriger le port ?", ici.Port, port),
                Commande = PortVevor.Commande(nom, ici.Pilote, port)
            };
        if (port == null && !ici.Port.StartsWith("USB")) return SansPort(couplee);
        if (port == null && !couplee) // réglée sur le câble : « remettre en ligne » ne servirait à rien s'il est débranché
            return new Resultat { Bluetooth = true, Texte = Langue.T("L'imprimante est réglée sur le câble USB ({0}).\n\nPour l'utiliser avec le câble, branche-le. Pour imprimer sans câble, ajoute l'appareil « Y428BT » dans Windows, puis recommence.\n\nOuvrir les réglages Bluetooth ?", ici.Port) };
        if (port == null) return SansPort(true);
        EtatImprimante e = EtatImprimante.Lire();
        if (e == EtatImprimante.HorsConnexion)
            return new Resultat { Texte = Langue.T("Windows a mis l'imprimante hors connexion.\n\nLa remettre en ligne ?"), Commande = "rundll32.exe printui.dll,PrintUIEntry /Xs /q /n '\"" + nom.Replace("'", "''") + "\"' attributes -WorkOffline | Out-Null" };
        if (e == EtatImprimante.Injoignable)
            return new Resultat { Texte = Langue.T("Tout est bien réglé dans Windows, mais l'imprimante ne répond pas.\n\nAllume-la, rapproche-la du PC et déconnecte le téléphone, puis recommence.") };
        if (e == EtatImprimante.Attente)
            return new Resultat { Texte = Langue.T("Tout est bien réglé. Une étiquette attend dans la file de Windows : vérifie le papier, le capot et que l'imprimante est allumée.") };
        return new Resultat { Texte = e == EtatImprimante.Prete ? Langue.T("Tout va bien : l'imprimante est installée et elle répond.") : Langue.T("L'imprimante est bien réglée dans Windows ({0}).", ici.Port) };
    }

    static Resultat SansPort(bool couplee)
    {
        if (!PortVevor.Actif()) return new Resultat { Bluetooth = true, Texte = Langue.T("Le Bluetooth de Windows est coupé.\n\nActive-le, puis recommence.\n\nOuvrir les réglages Bluetooth ?") };
        return new Resultat
        {
            Bluetooth = true,
            Texte = couplee ? Langue.T("Windows connaît l'imprimante, mais elle n'a pas donné son port Bluetooth.\n\n1. Débranche le câble USB.\n2. Éteins l'imprimante, puis rallume-la.\n3. Attends 10 secondes et recommence.\n\nSi cela ne suffit pas, supprime « Y428BT » des appareils Bluetooth et ajoute-la de nouveau.\n\nOuvrir les réglages Bluetooth ?")
                : Langue.T("L'imprimante n'est plus couplée en Bluetooth.\n\nAllume-la, ajoute l'appareil « Y428BT » dans Windows, puis recommence.\n\nOuvrir les réglages Bluetooth ?")
        };
    }
}

public partial class Fenetre
{
    async void RetrouverImprimante()
    {
        retrouver.Enabled = false;
        etat.Text = Langue.T("Recherche de l'imprimante...");
        try
        {
            Retrouver.Resultat r = await Task.Run(() => Retrouver.Chercher(Imprimante.Nom));
            if (IsDisposed) return;
            etat.Text = "";
            string titre = Langue.T("Retrouver l'imprimante");
            if (r.Commande == null && !r.Bluetooth) { MessageBox.Show(this, r.Texte, titre, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (MessageBox.Show(this, r.Texte, titre, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (r.Bluetooth) { Process.Start("ms-settings:bluetooth"); return; }
            etat.Text = Langue.T("Réparation en cours...");
            bool ok = await Task.Run(() => PortVevor.Reparer(r.Commande));
            if (IsDisposed) return;
            etat.Text = "";
            MessageBox.Show(this, ok ? Langue.T("C'est réparé. Imprime une seule étiquette pour vérifier.") : Langue.T("La réparation n'a pas abouti : Windows a refusé, ou l'autorisation n'a pas été donnée."), titre,
                MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        catch (Exception ex) { if (!IsDisposed) Message(Langue.T("La recherche a échoué :\n") + ex.Message); }
        finally { if (!IsDisposed) { retrouver.Enabled = true; VerifierEtat(); } }
    }
}
