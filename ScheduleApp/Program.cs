using Microsoft.Win32.TaskScheduler;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Task = System.Threading.Tasks.Task;

namespace ScheduleApp
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Scheduler đang chạy, sẽ thực thi file .exe mỗi ngày lúc ...");

            while (true)
            {
                DateTime now = DateTime.Now;
                string assemblyPath = Assembly.GetExecutingAssembly().Location;

                // Lấy thư mục chứa file Assembly đó
                string assemblyDirectory = Path.GetDirectoryName(assemblyPath);
                string hour = Path.Combine(assemblyDirectory, "Hours.txt");
                string Min = Path.Combine(assemblyDirectory, "Mins.txt");

                double.TryParse(File.ReadAllText(hour, Encoding.UTF8), out var hours);
                double.TryParse(File.ReadAllText(Min, Encoding.UTF8), out var mins);

                DateTime nextRun = DateTime.Today.AddHours(hours).AddMinutes(mins); // 20:00 (8 PM)

                if (now > nextRun)
                {
                    nextRun = nextRun.AddDays(1); // Nếu đã qua 20:00 thì chờ đến ngày hôm sau
                }

                TimeSpan waitTime = nextRun - now;
                Console.WriteLine($"Chờ tới: {nextRun} (còn {waitTime})");

                await Task.Delay(waitTime);

                RunFixedExeAsync();
            }
        }

        static async Task RunFixedExeAsync()
        {
            string assemblyPath = Assembly.GetExecutingAssembly().Location;

            // Lấy thư mục chứa file Assembly đó
            string assemblyDirectory = Path.GetDirectoryName(assemblyPath);
            //string exePath = Path.Combine(assemblyDirectory, "AppExportIsssue.exe");
            //string exeMR = Path.Combine(assemblyDirectory, "AppSendMR.exe");

            string SlistEXE = File.ReadAllText(Path.Combine(assemblyDirectory, "AppRun.txt"), Encoding.UTF8);

            var listEXE = Regex.Split(SlistEXE, ";");
            foreach (var item in listEXE)
            {
                try
                {
                    string exePath = Path.Combine(assemblyDirectory, item);
                    Console.WriteLine($"Đang chạy: {exePath}");
                    var process1 = Process.Start(new ProcessStartInfo
                    {
                        FileName = exePath,
                        UseShellExecute = true // Quan trọng để mở file .exe (GUI hoặc Console)
                    });
                    process1.WaitForExit();
                    Console.WriteLine("Chạy thành công!");
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Lỗi khi chạy file: " + ex.Message);
                }
            }
    

        }


    }
}
