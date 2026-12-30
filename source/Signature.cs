// Etiq_Colis, © 2026 Nicolas2i
// Logiciel libre sous licence GNU GPL version 3, sans aucune garantie : voir LICENCE.txt
// Signature numérique d'un programme, contrôlée par Windows (WinVerifyTrust)
using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

static class Signature
{
    [StructLayout(LayoutKind.Sequential)]
    struct InfoFichier { public int Taille; public IntPtr Chemin, Fichier, Sujet; }

    [StructLayout(LayoutKind.Sequential)]
    struct Demande
    {
        public int Taille; public IntPtr Politique, Sip; public int Fenetres, Revocation, Choix; public IntPtr Info;
        public int Action; public IntPtr Etat, Adresse; public int Options, Contexte; public IntPtr Reglages;
    }

    [DllImport("wintrust.dll")]
    static extern int WinVerifyTrust(IntPtr fenetre, [MarshalAs(UnmanagedType.LPStruct)] Guid action, ref Demande demande);

    // Signature présente, fichier intact et certificat reconnu par Windows
    public static bool Valide(string fichier)
    {
        InfoFichier i = new InfoFichier { Taille = Marshal.SizeOf(typeof(InfoFichier)), Chemin = Marshal.StringToCoTaskMemUni(fichier) };
        IntPtr p = Marshal.AllocCoTaskMem(i.Taille);
        try
        {
            Marshal.StructureToPtr(i, p, false);
            Demande d = new Demande { Taille = Marshal.SizeOf(typeof(Demande)), Fenetres = 2, Choix = 1, Info = p, Action = 1 }; // sans fenêtre, sur un fichier
            Guid action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            int r = WinVerifyTrust(new IntPtr(-1), action, ref d);
            d.Action = 2; // libère ce que Windows a gardé
            WinVerifyTrust(new IntPtr(-1), action, ref d);
            return r == 0;
        }
        finally { Marshal.FreeCoTaskMem(p); Marshal.FreeCoTaskMem(i.Chemin); }
    }

    public static string Nom(string fichier)
    {
        try { return new X509Certificate2(X509Certificate.CreateFromSignedFile(fichier)).GetNameInfo(X509NameType.SimpleName, false); }
        catch (CryptographicException) { return ""; }
    }
}
