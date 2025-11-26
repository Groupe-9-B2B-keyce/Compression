using System.IO;
using System.IO.Compression;

namespace Compressage
{
    public class ZipHandler
    {
        public void CompressToZip(string sourcePath, string zipPath)
        {
            // Si c’est un fichier seul → on zippe juste le fichier
            if (File.Exists(sourcePath))
            {
                // On crée un dossier temporaire pour zipper un seul fichier proprement
                string tempDir = Path.Combine(Path.GetTempPath(), "Compressage_Temp_" + Path.GetRandomFileName());
                Directory.CreateDirectory(tempDir);
                string fileName = Path.GetFileName(sourcePath);
                File.Copy(sourcePath, Path.Combine(tempDir, fileName));

                ZipFile.CreateFromDirectory(tempDir, zipPath, CompressionLevel.Optimal, false);

                Directory.Delete(tempDir, true);
            }
            // Si c’est un dossier → on zippe tout le contenu
            else if (Directory.Exists(sourcePath))
            {
                ZipFile.CreateFromDirectory(sourcePath, zipPath, CompressionLevel.Optimal, true);
            }
        }

        public void ExtractZip(string zipPath, string destinationFolder)
        {
            if (!Directory.Exists(destinationFolder))
                Directory.CreateDirectory(destinationFolder);

            // On récupère le nom du ZIP sans l'extension pour créer le dossier
            string zipRootFolder = Path.Combine(destinationFolder, Path.GetFileNameWithoutExtension(zipPath));
            if (!Directory.Exists(zipRootFolder))
                Directory.CreateDirectory(zipRootFolder);

            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    // Chemin complet relatif dans le ZIP (conserve les sous-dossiers)
                    string fullPath = Path.Combine(zipRootFolder, entry.FullName);

                    // Crée le dossier parent si nécessaire
                    string? parentDir = Path.GetDirectoryName(fullPath);
                    if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
                        Directory.CreateDirectory(parentDir);

                    // Extraire le fichier (ignore les dossiers)
                    if (!string.IsNullOrEmpty(entry.Name))
                        entry.ExtractToFile(fullPath, true); // true = overwrite si nécessaire
                }
            }
        }



    }
}