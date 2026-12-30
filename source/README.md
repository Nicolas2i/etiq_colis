# Etiq_Colis

Application Windows pour imprimer des adresses et des étiquettes de colis, compatible VEVOR Y428BT (Bluetooth ou USB).
Elle s'appelait « Étiquettes Vevor » jusqu'à la 1.6.0.

## Utilisation

1. Lancer `Etiq_Colis.exe` (ou le raccourci du Bureau).
2. Choisir la taille : largeur dans l'imprimante x hauteur dans le sens d'avance.
3. Taper les lignes (3 au départ, 8 au maximum). L'aperçu suit la saisie et le texte remplit l'étiquette.
4. Cliquer sur **Imprimer**.

- **Coller une adresse** : copier l'adresse (eBay, mail) puis cliquer, ou Ctrl+V dans une ligne. Retire le téléphone,
  "France" et la région, et met la ville en majuscules. Les autres pays sont gardés.
- **Effacer l'aperçu** : vide l'onglet affiché (texte et dessin, ou tous les fichiers ouverts) ; aucun fichier n'est supprimé.
- **Tourner le texte** : écrit dans le sens de la longueur ; le choix est retenu pour chaque taille.
- **Mon adresse** : adresse d'expéditeur demandée au premier clic, puis mise sur l'étiquette. Recliquer pour la modifier.
- **Toutes prêtes** : huit étiquettes avec dessin (Fragile, Haut, Merci, Craint l'humidité, Ne pas plier, Cadeau, Retour, Livres).
- **Enregistrer dans Excel** : décocher pour ne pas noter l'étiquette. La case se recoche à chaque lancement.
- **Réimprimer la dernière** : une seule étiquette, avec confirmation, sans nouvelle ligne dans Excel. Un colis ne peut être réimprimé
  que tant que l'application n'a pas été fermée ; ensuite, rouvrir son PDF.
- **Anciennes étiquettes** : chercher une étiquette déjà imprimée, la reprendre ou la supprimer du fichier Excel (Ctrl pour en choisir
  plusieurs, toujours avec confirmation). Les colis n'y sont pas : les supprimer directement dans Excel.
- **Apparence** : douze skins ; le choix est gardé et ne change jamais l'étiquette imprimée.
- **Aide** (ou F1) et **À propos** : mode d'emploi, version, licence et bouton Nouveautés (liste des versions).
- **Notice illustrée** (dans l'Aide) : mode d'emploi de l'application en images, 16 pages, dans la langue choisie ; imprimable en A4.
- **Manuel de l'imprimante** (dans l'Aide) : partie française ou anglaise du manuel Vevor, une page à la fois ; flèches, molette ou chapitres.
- **Mise à jour** : une fois par jour, au lancement, l'application lit `version.txt` sur [github.com/Nicolas2i/etiq_colis](https://github.com/Nicolas2i/etiq_colis). S'il y a du nouveau, un bouton apparaît dans
  le menu ; l'installeur est téléchargé, contrôlé (SHA-256), puis l'application se ferme, s'installe et se rouvre. Rien n'est envoyé. À couper dans À propos.
- **English / Français** (menu de gauche) : change la langue de l'application, de l'aide et du manuel ; au premier lancement, elle suit Windows.
- **Voyant** sous le dessin de l'imprimante : vert = elle répond, orange = étiquette en attente ou hors connexion,
  rouge = éteinte, trop loin ou introuvable. Vérifié au lancement puis chaque minute ; un clic revérifie.
  Le manque de papier et le capot ouvert ne sont pas détectables : l'imprimante ne répond pas à ces demandes en Bluetooth.
- **Retrouver l'imprimante** : cherche ce qui manque (imprimante retirée ou renommée, mauvais port, hors connexion, Bluetooth oublié, pilote
  absent) et propose une réparation. Rien n'est changé sans un Oui ; Windows peut demander une autorisation.
- Après un changement de rouleau, l'imprimante peut devoir réapprendre la taille des étiquettes.

## Colis et images

1. Onglet **Colis et images**, puis **Ouvrir PDF ou image** (ou glisser les fichiers dans la fenêtre).
2. Vérifier le cadre de couleur ; le déplacer, l'étirer par ses bords, ou en tracer un autre à côté.
3. Choisir la taille (100 x 150 mm au départ), contrôler l'étiquette à droite, puis **Imprimer**.

Avec plusieurs PDF, une liste apparaît : chacun garde son cadre, sa page et sa quantité, et l'impression n'est possible que lorsque tous
ont été regardés (coche). Changer la taille demande de tout regarder de nouveau. Après une impression coupée, seuls les PDF restants repartent.

**Images PNG et JPG** : prises en entier, le cadre permet d'en garder une partie. L'imprimante ne fait que du noir : **Nuances (photo)** rend les
gris par des points, à décocher pour un code-barres ou un dessin au trait. Le fond transparent devient blanc.

L'étiquette n'est jamais déformée. Sous 80 % de la taille réelle, l'application prévient : le code-barres risque
de ne pas être lu. Dans Excel, seul le nom du fichier est noté.

## Fichiers
- `etiquettes.xlsx` : une ligne par impression, créé à la première. Ne pas renommer les titres de colonnes (français ou anglais, les deux sont lus).
  Fermer le fichier dans Excel avant d'imprimer, sinon l'application demande de réessayer.
- `sauvegardes` : copie du fichier Excel à chaque lancement s'il a changé, les dix dernières. Une étiquette supprimée y reste quelque temps.
- `expediteur.txt` : l'adresse de « Mon adresse ».
- `formats.txt` : tailles enregistrées, créé au premier changement.
- `manuel_vevor.pdf` : manuel complet de Vevor (252 pages, 22 Mo). Absent de l'installeur public : l'Aide propose de le télécharger chez VEVOR ou de choisir le fichier.
- `notice_fr.pdf` et `notice_en.pdf` : notice de l'application. `notice_source` contient de quoi les refaire (`faire_notice.ps1`, avec Edge).
- `apparence.txt` : nom du skin choisi, créé au premier changement.
- `maj.txt` : recherche quotidienne (`oui` ou `non`), date et contenu de la dernière lecture de `version.txt`.
- `langue.txt` : `fr` ou `en`, créé au premier changement.
- `LICENCE.txt` : mentions et texte officiel de la GPL v3.
- `Installer_Etiq_Colis.exe` : installeur, voir plus bas.
- `SUIVI.md` : décisions, reste à faire, dépannage de l'imprimante et notes techniques.
- `outils_tests` : scripts de contrôle.
- `exemples` : étiquettes de colis fictives. Seules `colis_test_A4.pdf` et `colis_test_100x150.pdf` vont dans l'installeur.
- `pilote_vevor.exe` : pilote Windows de VEVOR 1.0.4, tel que fourni par VEVOR, compris seulement dans l'installeur complet.
- `anciennes_versions` : copies complètes des versions précédentes ; pour revenir en arrière, reprendre son programme (`Etiquettes.exe` jusqu'à la 1.6.0).
- `Etiquettes.cs`, `Colis.cs`, `Style.cs` (apparence et skins), `Aide.cs` (aide, à propos, voyant), `Langue.cs` (textes anglais), `Modeles.cs` (toutes prêtes, mon adresse), `Retrouver.cs` (retrouver l'imprimante), `MiseAJour.cs` (mise à jour, manuel), `Reseau.cs` (téléchargements), `Signature.cs` (signature du pilote), `compiler.cmd`, `app.manifest`, `etiquette.ico`, `logo.png`, `imprimante.png` : source ; `compiler.cmd` recrée l'application.

## Installeur

`fabriquer_installeur.cmd` recompile l'application et crée `Installer_Etiq_Colis.exe` (source : `Installeur.cs`). Si le pilote et le manuel de VEVOR sont dans le dossier, il crée aussi `Installer_Etiq_Colis_complet.exe`, qui les contient : à ne pas diffuser.

- **Pilote** : téléchargé chez VEVOR, ou choisi sur une clé USB ou le PC. Il n'est lancé que si sa signature est valide ; un autre fabricant que celui du pilote connu demande une confirmation. Une version plus récente est donc acceptée.
- `/miseajour=NUMERO` : utilisé par l'application pour se remplacer.

- Installe pour l'utilisateur, sans droits d'administrateur, dans `%LOCALAPPDATA%\Programs\Etiquettes_Vevor`, avec les raccourcis du Bureau et du menu Démarrer.
- Le relancer met à jour l'application et garde les données. Il ne contient aucune adresse. Il remplace une version « Étiquettes Vevor » et son raccourci.
- Il contient aussi la licence et le code source (sous-dossier `source`), comme le demande la GPL.
- S'il trouve une autre copie par le raccourci du Bureau, il propose d'en reprendre les adresses et réglages ; l'autre copie n'est pas modifiée.
- Désinstallation : Paramètres de Windows, Applications. Les adresses sont gardées, sauf demande.
- Windows 10 ou 11 en 64 bits. Non signé : Windows peut afficher « éditeur inconnu ».
- Première installation guidée : pilote VEVOR (imprimante en USB), application et choix de la connexion (Bluetooth ou câble USB), câble débranché, imprimante redémarrée et ajoutée en Bluetooth, réglage automatique du port, puis test avec une étiquette d'exemple.
  Si le pilote est déjà là, sa partie est sautée ; une mise à jour garde la petite fenêtre. `/silencieux` n'installe pas le pilote.
- `/essai=DOSSIER`, `/sanspilote` et `/silencieux` servent aux tests.

## Licence

© 2026 Nicolas2i, licence GNU GPL version 3, sans garantie : voir `LICENCE.txt`.
VEVOR est une marque déposée appartenant à son propriétaire. Application indépendante, ni liée à VEVOR ni approuvée par VEVOR.
Le manuel `manuel_vevor.pdf` et le pilote `pilote_vevor.exe` appartiennent à VEVOR et ne sont pas couverts par cette licence.

## Versions

- **1.11.1** (31/12/2026) : version d'essai de la mise à jour, sans autre changement.
- **1.11.0** (31/12/2026) : mise à jour depuis l'application ; installeur public sans pilote ni manuel (téléchargés chez VEVOR ou choisis sur le PC, signature du pilote contrôlée).
- **1.10.3** (28/12/2026) : l'installeur attend la fin du pilote, propose le Bluetooth ou le câble USB, repère l'imprimante et la règle tout seul (pour le Bluetooth, câble débranché et imprimante redémarrée : branchée en USB, elle n'annonce pas son port) ; « Retrouver l'imprimante » reconnaît mieux une imprimante qui vient d'être ajoutée et garde un petit journal (`retrouver.log`, sans adresse).
- **1.10.2** (28/12/2026) : le port de l'imprimante (Bluetooth ou câble USB) est affiché sous son voyant.
- **1.10.1** (28/12/2026) : étape Bluetooth dans l'installation et la notice ; « Retrouver l'imprimante » guide aussi du câble USB vers le Bluetooth.
- **1.10.0** (28/12/2026) : installation guidée avec le pilote VEVOR, deux étiquettes d'exemple et un test d'impression ; notice adaptée.
- **1.9.0** (28/12/2026) : notice illustrée en français et en anglais dans l'Aide et l'installeur ; À propos allégé, avec une fenêtre Nouveautés.
- **1.8.2** (28/12/2026) : textes coupés corrigés dans À propos et, avec le skin Grand contraste, sur le bouton Réimprimer la dernière.
- **1.8.1** (28/12/2026) : bouton Effacer l'aperçu, commun aux deux onglets ; l'onglet Adresse devient Publipostage.
- **1.8.0** (28/12/2026) : impression d'images PNG et JPG, avec ou sans nuances ; l'onglet Colis (PDF) devient Colis et images.
- **1.7.0** (28/12/2026) : nouveau nom Etiq_Colis, plusieurs PDF à la suite, étiquettes toutes prêtes, Mon adresse, Réimprimer la dernière,
  case Enregistrer dans Excel, suppression d'anciennes étiquettes, sauvegardes automatiques, Retrouver l'imprimante, licence GPL v3.
- **1.6.0** (28/12/2026) : application, aide et manuel en français ou en anglais ; installeur.
- **1.5.0** (28/12/2026) : manuel de l'imprimante dans l'application ; aide complétée (taille des étiquettes, voyants, bouton).
- **1.4.0** (28/12/2026) : douze skins, menu Aide, À propos, version affichée, voyant d'état de l'imprimante.
- **1.3.0** (28/12/2026) : nouvelle présentation (barre noire, boutons arrondis, dessin de l'imprimante et sa présence
  dans Windows), nouveau logo et nouvelle icône ; au-delà de 4 lignes, la saisie passe sur deux colonnes.
- **1.2.0** (28/12/2026) : onglet Colis (PDF), cadrage automatique ou à la souris, rotation, choix de la page.
- **1.1.0** (28/12/2026) : bouton Coller une adresse, avec nettoyage des adresses eBay.
- **1.0.0** (28/12/2026) : saisie de 1 à 8 lignes, aperçu, choix et ajout de tailles, texte tourné, quantité,
  impression sur la Vevor, historique Excel et reprise des anciennes étiquettes.
