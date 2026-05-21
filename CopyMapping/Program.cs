using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System;
using System.IO;
using OfficeOpenXml;
namespace CopyMapping
{
    internal class Program
    {
 // The EPPlus library namespace
        public static void Main(string[] args)
        {
            // --- CONFIGURATION ---
            // Replace with the absolute path to your Excel file

            Console.InputEncoding = System.Text.Encoding.Unicode;
            Console.OutputEncoding = System.Text.Encoding.Unicode;

            Console.Write("Nhập đường dẫn excel: ");
            string excelFilePath = Console.ReadLine().Replace(@"""",string.Empty);

            if (string.IsNullOrEmpty(excelFilePath) || !File.Exists(excelFilePath))
            {
                Console.WriteLine("Đường dẫn không tồn tại!");
                return;
            }
            Console.Write("Nhập đường dẫn thư mục nguồn: ");
            string folderSource = Console.ReadLine().Replace(@"""", string.Empty);

            if (string.IsNullOrEmpty(folderSource) || !Directory.Exists(folderSource))
            {
                Console.WriteLine("Đường dẫn không tồn tại!");
                return;
            }
            Console.Write("Nhập đường dẫn thư mục đích: ");
            string folderDestination = Console.ReadLine().Replace(@"""", string.Empty);

            if (string.IsNullOrEmpty(folderDestination) || !Directory.Exists(folderDestination))
            {
                Console.WriteLine("Đường dẫn không tồn tại!");
                return;
            }

            // The index of the worksheet containing the paths (1-based)
            int worksheetIndex = 1;

            // --- END CONFIGURATION ---

            // Set the LicenseContext for EPPlus. NonCommercial is used for non-commercial projects.
            // For commercial applications, you may need to purchase a license.
            //ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            var excelFile = new FileInfo(excelFilePath);
            if (!excelFile.Exists)
            {
                Console.WriteLine($"Error: Excel file not found at '{excelFilePath}'");
                return;
            }

            try
            {
                // Use a 'using' statement to ensure the package is disposed of correctly
                using (var package = new ExcelPackage(excelFile))
                {
                    // Get the worksheet by its index
                    ExcelWorksheet worksheet = package.Workbook.Worksheets.FirstOrDefault(); // EPPlus is 0-indexed

                    // Get the total number of rows in the worksheet
                    int rowCount = worksheet.Dimension.Rows;

                    Console.WriteLine($"Found {rowCount} rows in the Excel file. Starting process...");

                    // Loop through the rows, starting from row 2 (assuming row 1 is the header)
                    for (int i = 1; i <= rowCount; i++)
                    {
                        // Read paths from column A (destination) and column B (source)
                        // .Value returns an object, so we convert it to a string.
                        // .Trim() removes any leading/trailing whitespace.
                        string destinationFolder = worksheet.Cells[i, 1].Value?.ToString()?.Trim();
                        string sourceFolder = worksheet.Cells[i, 2].Value?.ToString()?.Trim();

                        if (string.IsNullOrWhiteSpace(sourceFolder) || string.IsNullOrWhiteSpace(destinationFolder))
                        {
                            Console.WriteLine($"Skipping row {i}: source or destination path is missing.");
                            continue;
                        }

                        Console.WriteLine($"\nProcessing row {i}:");
                        Console.WriteLine($" SOURCE:      {sourceFolder}");
                        Console.WriteLine($" DESTINATION: {destinationFolder}");

                        CopyFilesFromSourceToDestination(folderSource+"\\"+sourceFolder, folderDestination + "\\" + destinationFolder);
                    }
                }

                Console.WriteLine("\nCopy process completed successfully!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred: {ex.Message}");
            }
        }

        /// <summary>
        /// Copies all files from a source directory to a destination directory.
        /// </summary>
        /// <param name="sourceFolder">The directory containing files to copy.</param>
        /// <param name="destinationFolder">The directory where files will be copied to.</param>
        public static void CopyFilesFromSourceToDestination(string sourceFolder, string destinationFolder)
        {
            if (!Directory.Exists(sourceFolder))
            {
                Console.WriteLine($"  -> Error: Source directory does not exist: '{sourceFolder}'");
                return;
            }

            try
            {
                // Create the destination directory if it doesn't already exist
                if (!Directory.Exists(destinationFolder))
                {
                    Console.WriteLine($"  -> Creating destination directory: '{destinationFolder}'");
                    Directory.CreateDirectory(destinationFolder);
                }

                string[] files = Directory.GetFiles(sourceFolder);
                if (files.Length == 0)
                {
                    Console.WriteLine("  -> No files found in the source directory.");
                    return;
                }

                foreach (string file in files)
                {
                    string fileName = Path.GetFileName(file);
                    string destFile = Path.Combine(destinationFolder, fileName);

                    Console.WriteLine($"    -> Copying '{fileName}'...");
                    File.Copy(file, destFile, true); // `true` to overwrite the file if it already exists
                }
                Console.WriteLine($"  -> Successfully copied {files.Length} files.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  -> Error while copying files: {ex.Message}");
            }
        }
    }

}
