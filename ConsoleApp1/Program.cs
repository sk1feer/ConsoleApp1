using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    static async Task Main()
    {
        CancellationTokenSource cts = null;
        Task<string> moveTask = null;

        while (true)
        {
            Console.WriteLine("Enter source directory (or 'exit' to quit):");
            string sourceDir = Console.ReadLine();
            if (sourceDir.ToLower() == "exit") break;

            Console.WriteLine("Enter target directory:");
            string targetDir = Console.ReadLine();

            if (!Directory.Exists(sourceDir) || !Directory.Exists(targetDir))
            {
                Console.WriteLine("Invalid directories. Try again.\n");
                continue;
            }

            Console.WriteLine("Select report type:");
            Console.WriteLine("1 - Full report");
            Console.WriteLine("2 - Only moved files");
            Console.WriteLine("3 - Only duplicates");
            string choice = Console.ReadLine();

            cts = new CancellationTokenSource();
            moveTask = Task.Run(() => MoveFiles(sourceDir, targetDir, choice, cts.Token), cts.Token);

            Console.WriteLine("Press 's' to stop moving files...");

            while (!moveTask.IsCompleted)
            {
                if (Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.S)
                {
                    cts.Cancel();
                    Console.WriteLine("Stopping process...");
                }
                await Task.Delay(100);
            }

            if (!moveTask.IsCanceled)
                Console.WriteLine("\nReport:\n" + moveTask.Result);
            else
                Console.WriteLine("\nProcess stopped by user.");

            Console.WriteLine("\nProcess finished. You can start again.\n");
        }
    }

    static string MoveFiles(string sourceDir, string targetDir, string reportType, CancellationToken token)
    {
        var files = Directory.GetFiles(sourceDir);
        var fileHashes = new HashSet<string>();
        var movedFiles = new List<string>();
        var duplicateFiles = new List<string>();

        foreach (var file in files)
        {
            token.ThrowIfCancellationRequested();

            string hash = GetFileHash(file);
            if (fileHashes.Contains(hash))
            {
                duplicateFiles.Add(Path.GetFileName(file));
                continue;
            }

            fileHashes.Add(hash);

            string targetPath = Path.Combine(targetDir, Path.GetFileName(file));
            File.Move(file, targetPath);
            movedFiles.Add(Path.GetFileName(file));
        }

        return reportType switch
        {
            "1" => $"Total files found: {files.Length}\n" +
                   $"Files moved: {movedFiles.Count}\n" +
                   $"Duplicate files skipped: {duplicateFiles.Count}\n" +
                   (duplicateFiles.Count > 0 ? "Duplicates: " + string.Join(", ", duplicateFiles) : ""),
            "2" => $"Files moved: {movedFiles.Count}\n" +
                   (movedFiles.Count > 0 ? string.Join(", ", movedFiles) : "None"),
            "3" => $"Duplicate files skipped: {duplicateFiles.Count}\n" +
                   (duplicateFiles.Count > 0 ? string.Join(", ", duplicateFiles) : "None"),
            _ => "Invalid choice."
        };
    }

    static string GetFileHash(string filePath)
    {
        using (var md5 = MD5.Create())
        using (var stream = File.OpenRead(filePath))
        {
            var hash = md5.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }
    }
}

