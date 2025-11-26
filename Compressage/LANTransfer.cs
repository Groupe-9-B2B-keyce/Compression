using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace Compressage
{
    public class LANTransfer
    {
        const int PORT = 5050;
        public string LastReceivedFile = null;

        // ---------------------------------------------
        // SERVER (réception)
        // ---------------------------------------------
        public void StartServer()
        {
            Task.Run(() =>
            {
                TcpListener server = new TcpListener(IPAddress.Any, PORT);
                server.Start();

                while (true)
                {
                    var client = server.AcceptTcpClient();
                    var stream = client.GetStream();

                    // reçois le nom du fichier
                    StreamReader reader = new StreamReader(stream);
                    string fileName = reader.ReadLine();

                    string savePath = Path.Combine(Path.GetTempPath(), fileName);

                    using (var fs = new FileStream(savePath, FileMode.Create))
                    {
                        stream.CopyTo(fs);
                    }

                    LastReceivedFile = savePath;
                    client.Close();
                }
            });
        }

        // ---------------------------------------------
        // CLIENT (envoi)
        // ---------------------------------------------
        public void SendFileToPeer(string filePath)
        {
            Task.Run(() =>
            {
                try
                {
                    TcpClient client = new TcpClient();
                    client.Connect("192.168.1.5", PORT); // ← mettre IP de l'autre PC

                    var stream = client.GetStream();
                    StreamWriter writer = new StreamWriter(stream);

                    writer.WriteLine(Path.GetFileName(filePath));
                    writer.Flush();

                    using (var fs = new FileStream(filePath, FileMode.Open))
                    {
                        fs.CopyTo(stream);
                    }

                    client.Close();
                }
                catch { }
            });
        }
    }
}
