// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// Français ou anglais. Le texte français sert de clé ; un texte sans traduction reste en français
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

public static class Langue
{
    public static bool Anglais;
    static readonly Dictionary<string, string> en = new Dictionary<string, string>(), fr = new Dictionary<string, string>();

    // Sans choix enregistré, on suit la langue de Windows
    public static void Lire(string dossier)
    {
        string choix = "";
        try { choix = File.ReadAllText(Path.Combine(dossier, "langue.txt")).Trim(); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        Anglais = choix == "en" || (choix != "fr" && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "fr");
    }

    public static string T(string texte)
    {
        string t;
        return Anglais && en.TryGetValue(texte, out t) ? t : texte;
    }

    public static string T(string texte, params object[] valeurs) { return string.Format(T(texte), valeurs); }

    // Texte français d'un texte affiché, dans l'une ou l'autre langue
    public static string Cle(string texte)
    {
        string t;
        return !en.ContainsKey(texte) && fr.TryGetValue(texte, out t) ? t : texte;
    }

    // Traduit les libellés d'une fenêtre, jamais ce que l'utilisateur a écrit
    public static void Appliquer(Control c)
    {
        if (c is TextBoxBase || c is NumericUpDown || c is ListControl || c is ListView) return;
        string t = T(Cle(c.Text));
        if (t != c.Text) c.Text = t;
        foreach (Control e in c.Controls) Appliquer(e);
        c.Invalidate();
    }

    static Langue()
    {
        string[] l =
        {
            // fenêtre principale
            "English", "Français",
            "compatible\nVEVOR Y428BT", "compatible with\nVEVOR Y428BT",
            "Retrouver l'imprimante", "Find the printer",
            "Câble USB ({0})", "USB cable ({0})",
            "Mon adresse", "My address",
            "Toutes prêtes", "Ready-made",
            "Enregistrer dans Excel", "Save to Excel",
            "Réimprimer la dernière", "Reprint the last one",
            "Copie de sauvegarde impossible : ", "Backup copy failed: ",
            "Publipostage", "Mailing",
            "Colis et images", "Parcels and images",
            "Anciennes étiquettes", "Past labels",
            "Fichier Excel", "Excel file",
            "Apparence", "Appearance",
            "Aide", "Help",
            "Taille", "Size",
            "Ajouter", "Add",
            "Retirer", "Remove",
            "Tourner le texte", "Rotate text",
            "Coller une adresse", "Paste an address",
            "+ Ligne", "+ Line",
            "Effacer l'aperçu", "Clear the preview",
            "Quantité", "Quantity",
            "Imprimer", "Print",
            "Ligne {0}", "Line {0}",
            "Retirer la ligne {0}", "Remove line {0}",
            "Etiquette {0}", "Label {0}",
            // saisie et tailles
            "Le presse-papiers est occupé, réessaie.", "The clipboard is busy, please try again.",
            "Copie d'abord une adresse, puis clique sur « Coller une adresse ».", "Copy an address first, then click \"Paste an address\".",
            "Texte trop long : seules les {0} premières lignes sont gardées.", "Text too long: only the first {0} lines are kept.",
            "Adresse collée. Vérifie l'aperçu avant d'imprimer.", "Address pasted. Check the preview before printing.",
            "Tailles non enregistrées : ", "Sizes not saved: ",
            "Ajouter une taille", "Add a size",
            "Largeur dans l'imprimante (mm)", "Width in the printer (mm)",
            "Hauteur, sens d'avance (mm)", "Height, feed direction (mm)",
            "Annuler", "Cancel",
            "Garde au moins une taille.", "Keep at least one size.",
            "Retirer la taille {0} de la liste ?", "Remove the size {0} from the list?",
            // impression
            "Écris au moins une ligne avant d'imprimer.", "Type at least one line before printing.",
            "L'imprimante « {0} » est introuvable dans Windows.", "The printer \"{0}\" was not found in Windows.",
            "L'imprimante est hors connexion.\n\nAllume-la, puis clique sur Oui pour la remettre en ligne et imprimer.", "The printer is offline.\n\nTurn it on, then choose Yes to bring it back online and print.",
            "L'imprimante est toujours hors connexion. Rien n'a été imprimé.", "The printer is still offline. Nothing was printed.",
            "Envoyé à l'imprimante...", "Sent to the printer...",
            "L'impression a échoué :\n", "Printing failed:\n",
            "Ferme le fichier dans Excel, puis clique sur Réessayer.\n\n", "Close the file in Excel, then choose Retry.\n\n",
            "L'étiquette est envoyée, mais pas encore enregistrée dans le fichier Excel.\n\n", "The label was sent, but it is not saved in the Excel file yet.\n\n",
            "Une étiquette attend toujours : vérifie que l'imprimante est allumée et que le téléphone n'y est pas connecté.", "A label is still waiting: check that the printer is on and that no phone is connected to it.",
            "Étiquette envoyée à l'imprimante à {0}.", "Label sent to the printer at {0}.",
            // fichier Excel et anciennes étiquettes
            "Le fichier Excel sera créé à la première impression.", "The Excel file will be created when you print for the first time.",
            "La colonne « {0} » manque sur la première ligne du fichier Excel.", "The column \"{0}\" is missing from the first row of the Excel file.",
            "Lecture du fichier Excel impossible :\n", "The Excel file cannot be read:\n",
            "Aucune adresse enregistrée pour l'instant.", "No saved address yet.",
            "Aucune étiquette à réimprimer pour l'instant.", "No label to reprint yet.",
            "La dernière étiquette est un colis imprimé avant la fermeture de l'application. Rouvre son PDF pour l'imprimer :\n\n", "The last label is a parcel printed before the app was closed. Open its PDF again to print it:\n\n",
            "La taille de la dernière étiquette est illisible dans le fichier Excel.", "The size of the last label cannot be read from the Excel file.",
            "Réimprimer une seule fois cette étiquette ({0}) ?\n\n{1}", "Reprint this label once ({0})?\n\n{1}",
            "Déjà envoyées : {0} sur {1}.", "Already sent: {0} of {1}.",
            "Le fichier Excel a changé entre-temps. Rien n'a été supprimé : rouvre la liste, puis recommence.", "The Excel file has changed in the meantime. Nothing was deleted: open the list again and retry.",
            "Supprimer", "Delete",
            "Ctrl + clic : en choisir plusieurs", "Ctrl + click: select several",
            "Supprimer du fichier Excel ? ({0})\n\n{1}\n\nLa ligne est retirée pour de bon.", "Delete from the Excel file? ({0})\n\n{1}\n\nThe line is removed for good.",
            "Rien n'a été supprimé. Ferme le fichier dans Excel, puis recommence.\n\n", "Nothing was deleted. Close the file in Excel, then try again.\n\n",
            // modèles et expéditeur
            "Étiquettes toutes prêtes", "Ready-made labels",
            "Un clic la met dans l'aperçu, à la taille choisie. Le texte reste modifiable.", "One click puts it in the preview, at the chosen size. The text can still be edited.",
            "Étiquette en place. Vérifie l'aperçu avant d'imprimer.", "Label in place. Check the preview before printing.",
            "FRAGILE", "FRAGILE",
            "HAUT", "THIS\nSIDE UP",
            "MERCI\npour votre\nachat", "THANK YOU\nfor your\npurchase",
            "CRAINT\nL'HUMIDITÉ", "KEEP\nDRY",
            "NE PAS\nPLIER", "DO NOT\nBEND",
            "CADEAU", "GIFT",
            "RETOUR", "RETURN",
            "LIVRES", "BOOKS",
            "Fragile", "Fragile",
            "Haut", "This side up",
            "Merci", "Thank you",
            "Craint l'humidité", "Keep dry",
            "Ne pas plier", "Do not bend",
            "Cadeau", "Gift",
            "Retour", "Return",
            "Livres", "Books",
            "Ton adresse d'expéditeur, une ligne par ligne d'étiquette :", "Your sender address, one line per label line:",
            "Enregistrer", "Save",
            "Ton adresse est en place. Reclique sur « Mon adresse » pour la modifier.", "Your address is in place. Click \"My address\" again to change it.",
            "Adresse non enregistrée : ", "Address not saved: ",
            // retrouver l'imprimante
            "Recherche de l'imprimante...", "Looking for the printer...",
            "Réparation en cours...", "Repairing...",
            "C'est réparé. Imprime une seule étiquette pour vérifier.", "Repaired. Print a single label to check.",
            "La réparation n'a pas abouti : Windows a refusé, ou l'autorisation n'a pas été donnée.", "The repair did not work: Windows refused, or permission was not given.",
            "La recherche a échoué :\n", "The search failed:\n",
            "L'imprimante est dans Windows sous un autre nom : « {0} ».\n\nLa renommer « {1} » ?", "The printer is in Windows under another name: \"{0}\".\n\nRename it to \"{1}\"?",
            "Le pilote de l'imprimante n'est plus installé.\n\nInstalle celui de Vevor, puis recommence.", "The printer driver is no longer installed.\n\nInstall the one from Vevor, then try again.",
            "L'imprimante n'est plus dans Windows, mais son pilote et sa connexion Bluetooth ({0}) sont là.\n\nLa recréer ?", "The printer is no longer in Windows, but its driver and Bluetooth connection ({0}) are there.\n\nCreate it again?",
            "L'imprimante est réglée sur le câble USB ({0}).\n\nPour l'utiliser avec le câble, branche-le. Pour imprimer sans câble, ajoute l'appareil « Y428BT » dans Windows, puis recommence.\n\nOuvrir les réglages Bluetooth ?", "The printer is set to the USB cable ({0}).\n\nTo use it with the cable, plug it in. To print without the cable, add the \"Y428BT\" device in Windows, then try again.\n\nOpen the Bluetooth settings?",
            "L'imprimante est réglée sur le câble USB ({0}).\n\nLa passer en Bluetooth ({1}) ? Réponds Non si tu utilises le câble.", "The printer is set to the USB cable ({0}).\n\nSwitch it to Bluetooth ({1})? Choose No if you use the cable.",
            "L'imprimante est réglée sur le port {0}, mais sa connexion Bluetooth est sur {1}.\n\nCorriger le port ?", "The printer is set to port {0}, but its Bluetooth connection is on {1}.\n\nCorrect the port?",
            "Windows a mis l'imprimante hors connexion.\n\nLa remettre en ligne ?", "Windows has set the printer offline.\n\nBring it back online?",
            "Tout est bien réglé dans Windows, mais l'imprimante ne répond pas.\n\nAllume-la, rapproche-la du PC et déconnecte le téléphone, puis recommence.", "Everything is set correctly in Windows, but the printer does not respond.\n\nTurn it on, move it closer to the PC and disconnect the phone, then try again.",
            "Tout est bien réglé. Une étiquette attend dans la file de Windows : vérifie le papier, le capot et que l'imprimante est allumée.", "Everything is set correctly. A label is waiting in the Windows queue: check the paper, the cover and that the printer is on.",
            "Tout va bien : l'imprimante est installée et elle répond.", "All good: the printer is installed and it responds.",
            "L'imprimante est bien réglée dans Windows ({0}).", "The printer is set correctly in Windows ({0}).",
            "Windows connaît l'imprimante, mais elle n'a pas donné son port Bluetooth.\n\n1. Débranche le câble USB.\n2. Éteins l'imprimante, puis rallume-la.\n3. Attends 10 secondes et recommence.\n\nSi cela ne suffit pas, supprime « Y428BT » des appareils Bluetooth et ajoute-la de nouveau.\n\nOuvrir les réglages Bluetooth ?", "Windows knows the printer, but it has not given its Bluetooth port.\n\n1. Unplug the USB cable.\n2. Turn the printer off, then on again.\n3. Wait 10 seconds and try again.\n\nIf that is not enough, remove \"Y428BT\" from the Bluetooth devices and add it again.\n\nOpen the Bluetooth settings?",
            "L'imprimante n'est plus couplée en Bluetooth.\n\nAllume-la, ajoute l'appareil « Y428BT » dans Windows, puis recommence.\n\nOuvrir les réglages Bluetooth ?", "The printer is no longer paired over Bluetooth.\n\nTurn it on, add the \"Y428BT\" device in Windows, then try again.\n\nOpen the Bluetooth settings?",
            "Texte", "Text",
            "Reprendre", "Reuse",
            "Fermer", "Close",
            "Rechercher", "Search",
            // colis
            "Colis (PDF) : ", "Parcel (PDF): ",
            "Ouvre un PDF ou une image PNG, ou glisse-les ici", "Open a PDF or a PNG image, or drop them here",
            "Aucun fichier ouvert", "No file open",
            "Ouvrir PDF ou image", "Open PDF or image",
            "Nuances (photo)", "Shades (photo)",
            "{0} x {1} points", "{0} x {1} pixels",
            ". Petite image : le résultat sera grossier.", ". Small image: the result will be coarse.",
            "Image : ", "Image: ",
            "Retirer ce fichier", "Remove this file",
            "{0} vérifiés sur {1}", "{0} of {1} checked",
            "imprimé : {0}", "printed: {0}",
            "Imprimer les {0}", "Print all {0}",
            "Cadrage auto", "Auto crop",
            "Page entière", "Full page",
            "Tourner", "Rotate",
            "PDF et images|*.pdf;*.png;*.jpg;*.jpeg", "PDF and images|*.pdf;*.png;*.jpg;*.jpeg",
            "Ouvrir des étiquettes de colis ou des images", "Open parcel labels or images",
            "Impossible d'ouvrir (fichier abîmé ou protégé par un mot de passe) :", "Cannot be opened (damaged or password-protected file):",
            "Ce PDF ne contient aucune page.", "This PDF has no pages.",
            "Cette page ne peut pas être affichée :\n", "This page cannot be displayed:\n",
            "Taille réelle : {0} %", "Actual size: {0}%",
            ". Étiquette très réduite : le code-barres risque de ne pas être lu.", ". Label greatly reduced: the barcode may not scan.",
            "L'aperçu a échoué :\n", "The preview failed:\n",
            "Ouvre d'abord un PDF ou une image.", "Open a PDF or an image first.",
            "Étiquette très réduite, le code-barres risque de ne pas être lu :\n\n{0}\n\nImprimer quand même ?", "Label greatly reduced, the barcode may not scan:\n\n{0}\n\nPrint anyway?",
            // état de l'imprimante
            "Vérification...", "Checking...",
            "Prête", "Ready",
            "L'imprimante répond. Le papier et le capot ne peuvent pas être vérifiés d'ici.", "The printer responds. Paper and cover cannot be checked from here.",
            "Installée", "Installed",
            "L'imprimante est dans Windows. Sa connexion ne peut pas être vérifiée d'ici.", "The printer is set up in Windows. Its connection cannot be checked from here.",
            "Impression en cours", "Printing",
            "Une étiquette est dans la file de Windows. Si cela dure, vérifie l'imprimante.", "A label is in the Windows queue. If it stays there, check the printer.",
            "Hors connexion", "Offline",
            "Windows la marque hors connexion. L'application propose de la remettre en ligne quand tu imprimes.", "Windows marks it as offline. The app offers to bring it back online when you print.",
            "Injoignable", "Unreachable",
            "Allume l'imprimante, rapproche-la du PC et déconnecte le téléphone.", "Turn the printer on, move it closer to the PC and disconnect the phone.",
            "Port absent", "Port missing",
            "Le Bluetooth de Windows est coupé.\n\nActive-le, puis recommence.\n\nOuvrir les réglages Bluetooth ?", "Bluetooth is turned off in Windows.\n\nTurn it on, then try again.\n\nOpen the Bluetooth settings?",
            "Vérifie que le Bluetooth de Windows est activé, puis clique sur « Retrouver l'imprimante ».", "Check that Bluetooth is turned on in Windows, then click \"Find the printer\".",
            "Introuvable", "Not found",
            "L'imprimante n'est plus dans Windows. Clique sur « Retrouver l'imprimante ».", "The printer is no longer in Windows. Click \"Find the printer\".",
            // manuel
            "Manuel de l'imprimante", "Printer manual",
            "Le fichier « {0} » ne peut pas être ouvert. Il doit être dans le dossier de l'application.\n\n", "The file \"{0}\" cannot be opened. It must be in the app folder.\n\n",
            "Le fichier « {0} » n'est pas celui attendu.", "The file \"{0}\" is not the expected one.",
            "Notice illustrée", "Illustrated guide",
            "Ouvrir le PDF", "Open the PDF",
            "Couverture et sommaire", "Cover and contents",
            "1. Installer et connecter", "1. Install and connect",
            "2. L'écran en un coup d'œil", "2. The screen at a glance",
            "3. Publipostage", "3. Mailing",
            "4. Colis et images", "4. Parcels and images",
            "5. Tailles et rouleau", "5. Sizes and roll",
            "6. Retrouver et supprimer", "6. Find and delete",
            "7. Apparence et langue", "7. Appearance and language",
            "8. Voyants et pannes", "8. Lights and problems",
            "9. Mise à jour et copies", "9. Updates and copies",
            "Licence et mentions", "License and notices",
            "Page {0} sur {1}", "Page {0} of {1}",
            "< Précédent", "< Previous",
            "Suivant >", "Next >",
            "Ouvrir le PDF complet", "Open the full PDF",
            "Présentation", "Overview",
            "Branchement au PC", "Connecting to the PC",
            "Mise en place des étiquettes", "Loading labels",
            "Installation du pilote", "Driver installation",
            "Réglages d'impression", "Print settings",
            "Installation sans fil", "Wireless setup",
            "Conseils d'utilisation", "User tips",
            "Voyants", "Status light",
            "Bouton de l'imprimante", "Printer button",
            "Sécurité et entretien", "Safety and maintenance",
            "Caractéristiques", "Specifications",
            "Recyclage et avertissements", "Disposal and warnings",
            // à propos
            "À propos", "About",
            "Imprime des adresses et des étiquettes de colis sur la Vevor.", "Prints addresses and parcel labels on the Vevor.",
            "Imprimante : ", "Printer: ",
            " (introuvable dans Windows)", " (not found in Windows)",
            "Étiquettes enregistrées : ", "Saved labels: ",
            "Apparence : ", "Appearance: ",
            "Nouveautés", "What's new",
            "Licence", "License",
            "© 2026 Nicolas2i, licence GPL v3. Sans garantie.", "© 2026 Nicolas2i, GPL v3 license. No warranty.",
            "VEVOR est une marque déposée appartenant à son propriétaire. Application indépendante, ni liée à VEVOR ni approuvée par VEVOR.", "VEVOR is a registered trademark of its owner. Independent app, neither affiliated with nor endorsed by VEVOR.",
            "Ouvrir le dossier", "Open the folder",
            // mise à jour et manuel
            "Mise à jour", "Update",
            "Mise à jour {0}", "Update {0}",
            "Etiq_Colis {0} est disponible", "Etiq_Colis {0} is available",
            "Version installée : {0}", "Installed version: {0}",
            "Tes adresses et tes réglages sont gardés.\nL'application se ferme, s'installe, puis se rouvre.", "Your addresses and settings are kept.\nThe app closes, installs, then opens again.",
            "Installer", "Install",
            "Plus tard", "Later",
            "Téléchargement...", "Downloading...",
            "Le fichier des versions est illisible.", "The version file cannot be read.",
            "Le fichier reçu n'est pas celui attendu. Il a été effacé.", "The file received is not the expected one. It has been deleted.",
            "La mise à jour n'a pas été installée. ", "The update was not installed. ",
            "Rechercher une mise à jour", "Check for updates",
            "Vérifier au lancement, une fois par jour", "Check at startup, once a day",
            "Recherche...", "Searching...",
            "Recherche impossible.", "Could not check.",
            "Recherche impossible. Vérifie la connexion à Internet.\n\n", "Could not check. Check your Internet connection.\n\n",
            "Etiq_Colis est à jour.", "Etiq_Colis is up to date.",
            "Le manuel appartient à VEVOR : il n'est pas fourni avec l'application.\n\nTu peux le télécharger une fois chez VEVOR (22 Mo), ou choisir le fichier si tu l'as déjà.", "The manual belongs to VEVOR: it is not supplied with the app.\n\nYou can download it once from VEVOR (22 MB), or choose the file if you already have it.",
            "Télécharger", "Download",
            "Choisir un fichier", "Choose a file",
            "Le manuel complet n'a pas pu être téléchargé.", "The full manual could not be downloaded.",
            "Le manuel complet n'a pas pu être téléchargé.\n\nOuvrir à la place le manuel court de VEVOR, en anglais, dans le navigateur ?", "The full manual could not be downloaded.\n\nOpen VEVOR's short English manual in the browser instead?",
            "Le fichier « {0} » ne peut pas être ouvert.\n\n", "The file \"{0}\" cannot be opened.\n\n",
            // apparence
            "Un clic change l'application. Le choix est gardé.", "One click changes the app. Your choice is kept.",
            "Apparence non enregistrée : ", "Appearance not saved: ",
            "Langue non enregistrée : ", "Language not saved: ",
            "Classique", "Classic",
            "Clair", "Light",
            "Nuit", "Night",
            "Coloré", "Colourful",
            "Océan", "Ocean",
            "Rétro", "Retro",
            "Carton", "Cardboard",
            "Forêt", "Forest",
            "Grand contraste", "High contrast",
        };
        for (int i = 0; i < l.Length; i += 2) { en.Add(l[i], l[i + 1]); fr.Add(l[i + 1], l[i]); }
        // titres de colonnes du fichier Excel
        for (int i = 1; i <= Classeur.MaxLignes; i++) { en.Add("Ligne " + i, "Line " + i); fr.Add("Line " + i, "Ligne " + i); }
    }

    // Même contenu que Fenetre.Historique
    public const string HistoriqueAnglais = @"What's new
**1.11.1**
Test version for the update, no other change.

**1.11.0**
Update from the app: a button appears in the menu when a new version exists. VEVOR's manual is downloaded from Help, and setup can download the driver or take it from a USB stick.

**1.10.3**
Setup waits for the driver to finish, offers Bluetooth or the USB cable, then detects the printer and sets it up by itself. ""Find the printer"" is better at recognising a printer that has just been added.

**1.10.2**
The printer port (Bluetooth or USB cable) is shown below its light. The light turns red if that port is gone, for example when Bluetooth is turned off in Windows.

**1.10.1**
Setup: Bluetooth step added. Find the printer helps you switch from the USB cable to Bluetooth.

**1.10.0**
Guided setup: VEVOR driver offered, example labels, test print.

**1.9.0**
Illustrated guide in Help. What's new has its own window.

**1.8.2**
Cut-off texts fixed.

**1.8.1**
Clear the preview button. The Address tab becomes Mailing.

**1.8.0**
PNG and JPG image printing.

**1.7.0**
New name: Etiq_Colis. Several PDFs in a row, ready-made labels, My address, Reprint the last one, deleting past labels, automatic backups, Find the printer.

**1.6.0**
App in French or English, installer.

**1.5.0**
Printer manual in the app, more help topics.

**1.4.0**
Twelve skins, help, printer status light.

**1.3.0**
New look, new logo.

**1.2.0**
Parcel labels in PDF.

**1.1.0**
Paste an eBay address.

**1.0.0**
First version: addresses, sizes, Excel history.";

    // Aide en anglais, dans le même ordre que Fenetre.Sujets
    public static readonly string[] SujetsAnglais =
    {
@"Print an address
1.  Click **Mailing**.
2.  Choose the **size** of your label.
3.  Type one line per box. **+ Line** adds one, up to 8. The cross removes one.
4.  Look at the preview: this is what will be printed.
5.  Choose the quantity, then click **Print**.

The text grows by itself to fill the label. The Enter key moves to the next line, it never starts printing.",
@"Paste an eBay address
1.  On eBay, select the address and copy it (**Ctrl+C**).
2.  In the app, click **Paste an address**.
3.  Check the lines and the preview, then click **Print**.

For French addresses, the app removes the phone number, the word France and the region, and puts the city in capitals. Other countries are kept. This also works with an address copied from an e-mail.",
@"Print a parcel label (PDF)
1.  Click **Parcels and images**, then **Open PDF or image**. You can also drop the file onto the window.
2.  Check that the frame surrounds the label.
3.  Choose the size, usually **100 x 150 mm**.
4.  Check the label on the right, then click **Print**.

If the actual size is below 80%, the barcode may not scan. Tighten the frame or use a larger label.",
@"Print an image (PNG)
1.  Click **Parcels and images**, then **Open PDF or image**. You can also drop the image onto the window.
2.  The whole image is used. To keep only part of it, adjust the frame.
3.  Choose the size and look at the label on the right: this is what will be printed.
4.  Click **Print**.

The printer only prints black. **Shades (photo)** renders greys with small dots: tick it for a photo, untick it for a barcode, text or line drawing. The app makes a first choice by itself.

JPG images work too. A transparent background becomes white.",
@"Several parcels in a row
1.  In **Parcels and images**, open or drop several PDFs or images. They appear in a list.
2.  Click each one and check its label. A tick appears once it has been viewed.
3.  Adjust the frame, page and quantity if needed: each file keeps its own.
4.  When all are ticked, click **Print all ...**.

**Remove this file** takes it off the list. **Clear the preview**, at the top, removes them all. The files themselves are never deleted. Changing the size means viewing them all again.",
@"Adjust the parcel frame
**Move**: click inside the frame and drag it.
**Enlarge or shrink**: drag an edge or a corner.
**Start again**: click outside the frame and draw a new one.

**Auto crop** finds the label by itself.
**Full page** takes the whole page or image.
**Rotate** turns the label by a quarter turn.
**Page** selects the page, if the PDF has several.",
@"Sizes and text direction
**Add**: the width is the one inside the printer, the height is in the direction the label moves.
**Remove**: takes the displayed size off the list.
**Rotate text**: writes along the length. The choice is remembered for each size.

Mailing and Parcels each keep their own size.",
@"My address and ready-made
**My address**: on the first click, type your sender address. After that, one click puts it on the label. Click again to change it.

**Ready-made**: choose a label with a drawing, such as Fragile or Thank you. It fits the chosen size and its text can still be edited.

**Clear the preview**, at the top, removes the text and the drawing.",
@"Reuse or delete
1.  Click **Past labels**.
2.  Type part of the name or city to search.
3.  Select the line, then click **Reuse**. Check the preview before printing.

**Delete** removes the line from the Excel file, after confirmation. Hold **Ctrl** to select several. Parcels are deleted directly in Excel.

**Reprint the last one**, at the bottom left, prints a single label again without recording it twice.",
@"Excel and backups
Each print is recorded in the **Excel file**. Close it before printing. For a parcel or an image, only the file name is recorded.

Untick **Save to Excel** to leave a label unrecorded. The box is ticked again at the next start.

**Backup copies**: at each start, the file is copied to the **sauvegardes** folder if it has changed. The last ten copies are kept.

**Restore a copy**:
1.  Click **About**, then **Open the folder**. Then close the app.
2.  Rename **etiquettes.xlsx** to keep it aside.
3.  Copy the file you want from **sauvegardes** and name it **etiquettes.xlsx**.",
@"Change the roll
1.  Load the new roll and close the cover properly.
2.  If the label size has changed, teach it to the printer: see **Learn a new size**.
3.  Choose the same size in the app.
4.  Print a single label to check.

If the text is shifted or a blank label comes out, teach the size again too.",
@"Learn a new size
To be done each time the label size changes.

1.  Turn the printer on and wait about 5 seconds.
2.  Load the labels, at least 3, and set the guides to their width.
3.  Hold the top button for about **3 seconds**, until it beeps, then release.
4.  The label moves back and forth several times: wait until it stops.
5.  Choose the same size in the app.",
@"Printer lights
This is the light on the printer itself, not the status light in the app.

● **Green**: ready.
● **Blue**: connected wirelessly, ready to print.
● **Red, fast blinking** (every second): the cover is not closed properly.
● **Red, slow blinking** (every 2 seconds): **out of paper**.
●● **Red and green, blinking**: the print head is too hot. Wait, printing resumes by itself.

Light off with a beeping sound: the power supply is too weak. Use the 24 V adapter.",
@"Printer button
**One press**: feeds a blank label. While printing, pauses, then resumes.
**3 seconds, one beep**: learns the label size.
**5 seconds, two beeps**: prints a test page.
**15 seconds, three beeps**: restores the factory settings. Keep it for a fault nothing else fixes.

If labels keep coming out, press once to pause, then cancel the print job in Windows.",
@"Nothing prints
Look at the status light at the bottom left. Click it to check again.

**Green**: the printer responds. Check the paper, the cover and the light on the printer itself.
**Orange**: a label is waiting, or Windows marks the printer as offline. Click Print, the app offers to bring it back online.
**Red**: it is off, too far away, or a phone is connected to it. ""Port missing"": Bluetooth is probably turned off in Windows.

The port is shown below the light. If it says **USB cable** while you print without the cable, click **Find the printer**.

**Find the printer**, below the picture, looks for what is wrong in Windows.

The printer does not tell the computer when it runs out of paper. Look at its light: see **Printer lights**.",
@"Printer not found
1.  Turn the printer on and disconnect the phone.
2.  Click **Find the printer**, at the bottom left.
3.  Read what is suggested and choose **Yes** to repair. Windows may ask for permission.

The app can create it again, rename it, correct its port and bring it back online. It changes nothing without asking you.

If the Bluetooth connection has to be redone, first unplug the USB cable, turn the printer off, then on again: otherwise Windows cannot connect it. The app opens the Windows settings: add the **Y428BT** device, then try again. The VEVOR driver must be installed.

As a fallback, it can also be connected with the USB cable.",
@"Appearance and language
1.  Click **Appearance**.
2.  Click a skin: the app changes at once.

**Français**, in the menu on the left, switches the app to French.

Your choices are kept for next time. They never change the printed label.",
@"Update the app
1.  When a new version exists, an **Update** button appears in the menu on the left. Click it.
2.  Read what changes, then click **Install**.
3.  The app closes, installs, then opens again by itself.

Your addresses and settings are kept. Print the current label first: the text you have typed is not kept.

To check yourself, click **About**, then **Check for updates**. The box below turns off the check at startup.

The app only reads a small file on GitHub, once a day. It sends no address and no label.",
    };
}
