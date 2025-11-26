using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Compressage
{
    public partial class MainWindow : Window
    {
        private readonly ZipHandler _zip = new ZipHandler();
        private readonly HuffmanCompressor _huffman = new HuffmanCompressor();

        public MainWindow()
        {
            InitializeComponent();
            LoadRootDrives();
        }

        private string? SelectFolder()
        {
            var dlg = new OpenFileDialog
            {
                Title = "Choisissez un dossier",
                CheckFileExists = false,
                ValidateNames = false,
                FileName = "Sélectionner ce dossier"
            };

            return dlg.ShowDialog() == true ? Path.GetDirectoryName(dlg.FileName) : null;
        }

        private void LoadRootDrives()
        {
            treeFiles.Items.Clear();

            foreach (var drive in Directory.GetLogicalDrives())
            {
                var item = new TreeViewItem
                {
                    Header = drive,
                    Tag = drive
                };
                item.Expanded += Folder_Expanded;
                item.Items.Add(null);
                treeFiles.Items.Add(item);
            }
        }

        private void Folder_Expanded(object sender, RoutedEventArgs e)
        {
            if (sender is not TreeViewItem item) return;
            if (item.Items.Count == 1 && item.Items[0] == null)
            {
                item.Items.Clear();
                string? path = item.Tag as string;
                if (string.IsNullOrEmpty(path)) return;

                try
                {
                    foreach (var dir in Directory.GetDirectories(path))
                    {
                        var sub = new TreeViewItem
                        {
                            Header = Path.GetFileName(dir),
                            Tag = dir
                        };
                        sub.Expanded += Folder_Expanded;
                        sub.Items.Add(null);
                        item.Items.Add(sub);
                    }
                }
                catch { }

                try
                {
                    foreach (var file in Directory.GetFiles(path))
                    {
                        var sub = new TreeViewItem
                        {
                            Header = Path.GetFileName(file),
                            Tag = file
                        };
                        item.Items.Add(sub);
                    }
                }
                catch { }
            }
        }

        private void FolderTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (treeFiles.SelectedItem is TreeViewItem item)
            {
                string? path = item.Tag as string;
                if (!string.IsNullOrEmpty(path))
                {
                    txtPath.Text = path;
                    lblStatus.Content = "Sélection : " + path;
                }
            }
        }

        // ----------------------------- ZIP -----------------------------
        private void Compress_Click(object sender, RoutedEventArgs e)
        {
            string path = txtPath.Text;
            if (string.IsNullOrEmpty(path) || (!File.Exists(path) && !Directory.Exists(path)))
            {
                lblStatus.Content = "Aucun fichier ou dossier valide.";
                return;
            }

            var sfd = new SaveFileDialog
            {
                Filter = "Fichier ZIP (*.zip)|*.zip",
                FileName = Path.GetFileName(path) + ".zip"
            };

            if (sfd.ShowDialog() == true)
            {
                try
                {
                    _zip.CompressToZip(path, sfd.FileName);
                    lblStatus.Content = "Compression ZIP réussie.";
                    LoadRootDrives(); // ← actualisation arborescence
                }
                catch (Exception ex)
                {
                    lblStatus.Content = "Erreur : " + ex.Message;
                }
            }
        }

        private void Extract_Click(object sender, RoutedEventArgs e)
        {
            string zipPath = txtPath.Text;
            if (!File.Exists(zipPath) || Path.GetExtension(zipPath).ToLower() != ".zip")
            {
                lblStatus.Content = "Sélectionnez un fichier .zip.";
                return;
            }

            string? folder = SelectFolder();
            if (folder == null) return;

            try
            {
                _zip.ExtractZip(zipPath, folder);
                lblStatus.Content = "Extraction ZIP terminée.";
                LoadRootDrives(); // ← actualisation arborescence
            }
            catch (Exception ex)
            {
                lblStatus.Content = "Erreur : " + ex.Message;
            }
        }

        // ----------------------------- Huffman -----------------------------
        private void HuffmanCompress_Click(object sender, RoutedEventArgs e)
        {
            if (!File.Exists(txtPath.Text))
            {
                lblStatus.Content = "Sélectionnez un fichier valide.";
                return;
            }

            var sfd = new SaveFileDialog
            {
                Filter = "Fichier KEYCE (*.keyce)|*.keyce",
                FileName = Path.GetFileNameWithoutExtension(txtPath.Text) + ".keyce"
            };

            if (sfd.ShowDialog() == true)
            {
                try
                {
                    _huffman.Compress(txtPath.Text, sfd.FileName);
                    lblStatus.Content = "Fichier compressé (.keyce).";
                    LoadRootDrives(); // ← actualisation arborescence
                }
                catch (Exception ex)
                {
                    lblStatus.Content = "Erreur : " + ex.Message;
                }
            }
        }

        private void HuffmanDecompress_Click(object sender, RoutedEventArgs e)
        {
            if (!File.Exists(txtPath.Text) || Path.GetExtension(txtPath.Text).ToLower() != ".keyce")
            {
                lblStatus.Content = "Sélectionnez un fichier .keyce.";
                return;
            }

            var sfd = new SaveFileDialog
            {
                Filter = "Tous fichiers|*.*",
                FileName = Path.GetFileNameWithoutExtension(txtPath.Text) + "_decompressé"
            };

            if (sfd.ShowDialog() == true)
            {
                try
                {
                    _huffman.Decompress(txtPath.Text, sfd.FileName);
                    lblStatus.Content = "Décompression .keyce réussie.";
                    LoadRootDrives(); // ← actualisation arborescence
                }
                catch (Exception ex)
                {
                    lblStatus.Content = "Erreur : " + ex.Message;
                }
            }
        }
    }
}
