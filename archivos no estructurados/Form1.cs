using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Forms;

namespace archivos_no_estructurados
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void btnSelectFiles_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                lstFiles.Items.Clear();
                foreach (var f in openFileDialog1.FileNames)
                    lstFiles.Items.Add(f);
            }
        }

        private void btnProcess_Click(object sender, EventArgs e)
        {
            txtOutput.Clear();
            foreach (var item in lstFiles.Items)
            {
                var path = item.ToString();
                txtOutput.AppendText($"--- Procesando: {path}{Environment.NewLine}");
                try
                {
                    string res = Path.GetExtension(path).ToLowerInvariant() switch
                    {
                        ".crt" => ProcessCrt(path),
                        ".log" => ProcessLog(path),
                        _ => $"Extensión no soportada: {Path.GetExtension(path)}"
                    };
                    txtOutput.AppendText(res + Environment.NewLine);
                }
                catch (Exception ex)
                {
                    txtOutput.AppendText($"Error: {ex.Message}{Environment.NewLine}{Environment.NewLine}");
                }
            }
        }

        private string ProcessCrt(string path)
        {
            try
            {
                var bytes = File.ReadAllBytes(path);
                X509Certificate2 cert = null;
                try
                {
                    cert = new X509Certificate2(bytes);
                }
                catch
                {
                    // Try PEM format
                    var text = File.ReadAllText(path);
                    var pem = Regex.Match(text, "-----BEGIN CERTIFICATE-----(.*?)-----END CERTIFICATE-----", RegexOptions.Singleline);
                    if (pem.Success)
                    {
                        var base64 = pem.Groups[1].Value;
                        var clean = Regex.Replace(base64, "\\s+", "");
                        bytes = Convert.FromBase64String(clean);
                        cert = new X509Certificate2(bytes);
                    }
                    else
                    {
                        throw;
                    }
                }

                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"Subject: {cert.Subject}");
                sb.AppendLine($"Issuer: {cert.Issuer}");
                sb.AppendLine($"NotBefore: {cert.NotBefore}");
                sb.AppendLine($"NotAfter: {cert.NotAfter}");
                sb.AppendLine($"Thumbprint: {cert.Thumbprint}");
                return sb.ToString();
            }
            catch (Exception ex)
            {
                // Fallback: show some example content lines
                var lines = File.Exists(path) ? File.ReadAllLines(path).Take(20) : Enumerable.Empty<string>();
                var match = lines.FirstOrDefault(l => l.Contains("CN=") || l.Contains("Subject", StringComparison.OrdinalIgnoreCase) || l.Contains("Issuer", StringComparison.OrdinalIgnoreCase));
                var summary = $"No se pudo cargar como certificado: {ex.Message}{Environment.NewLine}Ejemplo de contenido:{Environment.NewLine}{string.Join(Environment.NewLine, lines)}";
                if (!string.IsNullOrEmpty(match)) summary = $"Coincidencia encontrada: {match}{Environment.NewLine}{summary}";
                return summary;
            }
        }

        private string ProcessLog(string path)
        {
            var lines = File.Exists(path) ? File.ReadAllLines(path) : Array.Empty<string>();
            var total = lines.Length;
            var last = lines.Skip(Math.Max(0, total - 20)).ToArray();
            var levels = new[] { "ERROR", "WARN", "WARNING", "INFO", "DEBUG", "TRACE", "FATAL" };
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var level in levels) counts[level] = 0;
            foreach (var l in lines)
            {
                foreach (var lvl in levels)
                {
                    if (l.IndexOf(lvl, StringComparison.OrdinalIgnoreCase) >= 0) { counts[lvl]++; break; }
                }
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Total de líneas: {total}");
            sb.AppendLine("Conteo por nivel:");
            foreach (var kv in counts.OrderByDescending(k => k.Value)) sb.AppendLine($"{kv.Key}: {kv.Value}");
            sb.AppendLine();
            sb.AppendLine("Últimas líneas:");
            foreach (var l in last) sb.AppendLine(l);
            return sb.ToString();
        }
    }
}
