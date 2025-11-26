using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Compressage
{
    public class HuffmanCompressor
    {
        private class Node : IComparable<Node>
        {
            public byte? Symbol;
            public int Frequency;
            public Node Left;
            public Node Right;

            public bool IsLeaf => Left == null && Right == null;

            public int CompareTo(Node other) => Frequency - other.Frequency;
        }

        // -------------------------------------------------------------
        //  COMPRESS DOSSIER OU FICHIER
        // -------------------------------------------------------------
        public void Compress(string inputPath, string outputPath)
        {
            // Préparer un flux mémoire pour tous les fichiers
            using (MemoryStream ms = new MemoryStream())
            {
                if (File.Exists(inputPath))
                {
                    WriteFileToStream(ms, inputPath, Path.GetFileName(inputPath));
                }
                else if (Directory.Exists(inputPath))
                {
                    string baseDir = Path.GetFullPath(inputPath);
                    foreach (string file in Directory.GetFiles(baseDir, "*", SearchOption.AllDirectories))
                    {
                        string relativePath = Path.GetRelativePath(baseDir, file);
                        WriteFileToStream(ms, file, relativePath);
                    }
                }
                else
                {
                    throw new FileNotFoundException("Le chemin spécifié n'existe pas.");
                }

                byte[] data = ms.ToArray();

                // Construire l’arbre Huffman
                int[] freq = new int[256];
                foreach (byte b in data) freq[b]++;
                Node root = BuildTree(freq);
                Dictionary<byte, List<bool>> table = BuildCodeTable(root);

                List<bool> encodedBits = new List<bool>();
                foreach (byte b in data) encodedBits.AddRange(table[b]);

                using (BinaryWriter writer = new BinaryWriter(File.OpenWrite(outputPath)))
                {
                    // Fréquences
                    for (int i = 0; i < 256; i++) writer.Write(freq[i]);

                    // Longueur bits
                    writer.Write(encodedBits.Count);

                    // Bits encodés
                    byte currentByte = 0;
                    int bitIndex = 0;
                    foreach (bool bit in encodedBits)
                    {
                        if (bit) currentByte |= (byte)(1 << bitIndex);
                        bitIndex++;
                        if (bitIndex == 8)
                        {
                            writer.Write(currentByte);
                            currentByte = 0;
                            bitIndex = 0;
                        }
                    }
                    if (bitIndex > 0) writer.Write(currentByte);
                }
            }
        }

        private void WriteFileToStream(Stream ms, string filePath, string relativePath)
        {
            byte[] pathBytes = Encoding.UTF8.GetBytes(relativePath);
            byte[] content = File.ReadAllBytes(filePath);

            // Longueur chemin + chemin
            ms.Write(BitConverter.GetBytes(pathBytes.Length), 0, 4);
            ms.Write(pathBytes, 0, pathBytes.Length);

            // Longueur contenu + contenu
            ms.Write(BitConverter.GetBytes(content.Length), 0, 4);
            ms.Write(content, 0, content.Length);
        }

        // -------------------------------------------------------------
        //  DECOMPRESS DOSSIER OU FICHIER
        // -------------------------------------------------------------
        public void Decompress(string inputPath, string outputFolder)
        {
            using (BinaryReader reader = new BinaryReader(File.OpenRead(inputPath)))
            {
                int[] freq = new int[256];
                for (int i = 0; i < 256; i++) freq[i] = reader.ReadInt32();
                Node root = BuildTree(freq);

                int bitCount = reader.ReadInt32();

                List<bool> bits = new List<bool>();
                while (reader.BaseStream.Position < reader.BaseStream.Length)
                {
                    byte b = reader.ReadByte();
                    for (int i = 0; i < 8; i++)
                        bits.Add((b & (1 << i)) != 0);
                }
                bits = bits.Take(bitCount).ToList();

                List<byte> data = new List<byte>();
                Node current = root;
                foreach (bool bit in bits)
                {
                    current = bit ? current.Right : current.Left;
                    if (current.IsLeaf)
                    {
                        data.Add(current.Symbol.Value);
                        current = root;
                    }
                }

                // Reconstruire les fichiers
                using (MemoryStream ms = new MemoryStream(data.ToArray()))
                {
                    while (ms.Position < ms.Length)
                    {
                        byte[] intBuffer = new byte[4];

                        // longueur chemin
                        ms.Read(intBuffer, 0, 4);
                        int pathLen = BitConverter.ToInt32(intBuffer, 0);

                        // chemin relatif
                        byte[] pathBytes = new byte[pathLen];
                        ms.Read(pathBytes, 0, pathLen);
                        string relativePath = Encoding.UTF8.GetString(pathBytes);

                        // longueur contenu
                        ms.Read(intBuffer, 0, 4);
                        int contentLen = BitConverter.ToInt32(intBuffer, 0);

                        // contenu
                        byte[] content = new byte[contentLen];
                        ms.Read(content, 0, contentLen);

                        string fullPath = Path.Combine(outputFolder, relativePath);
                        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                        File.WriteAllBytes(fullPath, content);
                    }
                }
            }
        }

        // -------------------------------------------------------------
        //  ARBRE HUFFMAN
        // -------------------------------------------------------------
        private Node BuildTree(int[] freq)
        {
            PriorityQueue<Node, int> pq = new PriorityQueue<Node, int>();
            for (int i = 0; i < 256; i++)
            {
                if (freq[i] > 0)
                {
                    pq.Enqueue(new Node { Symbol = (byte)i, Frequency = freq[i] }, freq[i]);
                }
            }
            if (pq.Count == 0) pq.Enqueue(new Node { Symbol = 0, Frequency = 1 }, 1);
            if (pq.Count == 1)
            {
                Node only = pq.Dequeue();
                Node dummy = new Node { Symbol = (byte)((only.Symbol + 1) % 256), Frequency = 1 };
                pq.Enqueue(only, only.Frequency);
                pq.Enqueue(dummy, 1);
            }

            while (pq.Count > 1)
            {
                pq.TryDequeue(out Node left, out int f1);
                pq.TryDequeue(out Node right, out int f2);
                pq.Enqueue(new Node { Left = left, Right = right, Frequency = f1 + f2 }, f1 + f2);
            }

            pq.TryDequeue(out Node rootNode, out _);
            return rootNode;
        }

        private Dictionary<byte, List<bool>> BuildCodeTable(Node root)
        {
            Dictionary<byte, List<bool>> table = new Dictionary<byte, List<bool>>();
            BuildCodeRec(root, new List<bool>(), table);
            return table;
        }

        private void BuildCodeRec(Node node, List<bool> path, Dictionary<byte, List<bool>> table)
        {
            if (node.IsLeaf)
            {
                table[node.Symbol.Value] = new List<bool>(path);
                return;
            }
            path.Add(false);
            BuildCodeRec(node.Left, path, table);
            path.RemoveAt(path.Count - 1);

            path.Add(true);
            BuildCodeRec(node.Right, path, table);
            path.RemoveAt(path.Count - 1);
        }
    }
}
