using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AppChangeName
{
    internal class Program
    {
        static void Main(string[] args)
        {

            Console.InputEncoding = System.Text.Encoding.Unicode;
            Console.OutputEncoding = System.Text.Encoding.Unicode;

            Console.Write("Nhập đường dẫn thư mục: ");
            string originalFilePath = Console.ReadLine();
            var subDirectories = new DirectoryInfo(originalFilePath).GetDirectories().ToList();
            foreach (var item in subDirectories)
            {
                try
                {
                    // 3. Extract path and name information.

                    // Get the full path of the parent directory.
                    string directoryPath = item.FullName;

                    // This should ideally not happen if File.Exists passed, but it's good practice to check.
                    if (string.IsNullOrEmpty(directoryPath))
                    {
                        Console.WriteLine("Error: Could not determine the parent directory.");
                        return;
                    }

                    // Get the name of the parent directory from its path.
                    string parentFolderName = new DirectoryInfo(directoryPath).Name;

                    // Get the original file's extension (e.g., ".txt", ".jpg").
                    string fileExtension = Path.GetExtension(item.FullName);

                    // 4. Construct the new file path.
                    // The new name is the parent folder's name plus the original extension.
                    // Path.Combine correctly handles joining the directory path and the new file name.
                    string newFilePath = Path.Combine(directoryPath, parentFolderName + fileExtension);

                    // 5. Check for conflicts: does a file with the new name already exist?
                    if (originalFilePath.Equals(newFilePath, StringComparison.OrdinalIgnoreCase))
                    {
                        Console.WriteLine("The file already has the correct name. No action taken.");
                        return;
                    }

                    if (File.Exists(newFilePath))
                    {
                        // If a file with the new name already exists, print a warning and exit to avoid overwriting.
                        Console.WriteLine($"Error: A file named '{Path.GetFileName(newFilePath)}' already exists in the directory. Cannot rename.");
                        return;
                    }

                    // 6. Perform the rename operation.
                    File.Move(originalFilePath, newFilePath);

                    // 7. Print a success message to the console.
                    Console.WriteLine("File renamed successfully!");
                    Console.WriteLine($"Old name: {Path.GetFileName(originalFilePath)}");
                    Console.WriteLine($"New name: {Path.GetFileName(newFilePath)}");
                }
                catch (Exception ex)
                {
                    // Catch any potential errors during the process (e.g., permission issues).
                    Console.WriteLine($"An unexpected error occurred: {ex.Message}");
                }
            }
        
        }
    }


}
