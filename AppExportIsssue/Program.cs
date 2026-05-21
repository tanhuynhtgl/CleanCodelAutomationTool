
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace FolderToExcelApp
{
    class Program
    {
        static async Task Main(string[] args)
        {
            string assemblyPath = Assembly.GetExecutingAssembly().Location;

            // Lấy thư mục chứa file Assembly đó
            string assemblyDirectory = Path.GetDirectoryName(assemblyPath);
            string hour = Path.Combine(assemblyDirectory, "Token.txt");

            string token = File.ReadAllText(hour, Encoding.UTF8);
            string baseUrl = "https://gitlab.tgl-cloud.com/api/v4/projects/PrimaSolutions%2Fnewcadgrp%2Fnewcad/issues?per_page=100";
            var excludedLabels = new HashSet<string> { "_Done: Đã xong", "_RootCause" };
            var labelMap = new Dictionary<string, string>
            {
                { "_Todo", "Chờ làm" },
                { "_In-Progress", "Đang làm" },
                { "_Pending", "Tạm ngưng" }
            };

            Console.OutputEncoding = Encoding.UTF8;

            var client = new HttpClient();
            client.DefaultRequestHeaders.Add("PRIVATE-TOKEN", token);

            var allIssues = new List<GitLabIssue>();
            int page = 1;

            Console.WriteLine("🔄 Đang tải dữ liệu từ GitLab...");

            while (true)
            {
                var response = await client.GetAsync($"{baseUrl}&page={page}");

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"❌ Lỗi khi gọi API: {response.StatusCode}");
                    break;
                }

                var content = await response.Content.ReadAsStringAsync();

                var issues = JsonConvert.DeserializeObject<List<GitLabIssue>>(content);
                if (issues == null || issues.Count == 0)
                    break;

                allIssues.AddRange(issues);

                if (!response.Headers.TryGetValues("X-Next-Page", out var nextPageHeader) || string.IsNullOrEmpty(nextPageHeader.First()))
                    break;

                page = int.Parse(nextPageHeader.First());
            }


            var filteredIssuesKH = allIssues
                .Where(issue => issue.Labels != null && !issue.Labels.Any(label => excludedLabels.Contains(label)) && issue.Title.StartsWith("incident"))
                .ToList();

            Console.WriteLine($"✅ Tổng số issue: {filteredIssuesKH.Count}");
            // Gom nhóm theo assignee
            var statisticsKH = filteredIssuesKH.Select(g => new
            {
                Assignee = g.Assignee?.Name,
                Title = g.Title,
                //Plan = string.Join(";", g.Labels?.Select(i => i.Contains("Plan")).ToArray()),
                Plan = string.Join(";", g.Labels?.Where(i => i != null && i.Contains("Plan")).ToArray() ?? new string[0]),
                ids = g.iid.ToString(),
                Status = string.Join(";", g.Labels?.Where(i => i != null && i.StartsWith("_")).ToArray() ?? new string[0]),
            })
                .OrderByDescending(g => g.ids)
                .ToList();




            // Export ra CSV
            string filePath = "gitlab_issue_summary.csv";
            var lines = new List<string>();
            lines.Add(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            lines.Add("======================Incident End user trial =================#ID#Title#Plan#Status");
            lines.AddRange(statisticsKH.Select(s =>
               $"{s.Assignee}#{s.ids}#{s.Title}#{s.Plan}#{s.Status}"
            ));

            File.WriteAllLines(filePath, lines, new UTF8Encoding(true));
            //Process.Start(new ProcessStartInfo
            //{
            //    FileName = "gitlab_issue_summary.csv",
            //    UseShellExecute = true // Quan trọng để Windows tự mở bằng app mặc định
            //});
        }
    }
}

public class GitLabIssue
{
    public int iid { get; set; }
    public string Title { get; set; }
    public GitLabUser Assignee { get; set; }
    public string State { get; set; }
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("labels")]
    public List<string> Labels { get; set; }
}

public class GitLabUser
{
    public string Name { get; set; }
    public string Username { get; set; }
}