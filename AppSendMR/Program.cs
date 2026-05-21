using Newtonsoft.Json; // Cần cài Nuget package: Newtonsoft.Json
using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

class GitLabAutomator
{
    private static readonly HttpClient client = new HttpClient();

    // --- Cấu hình thông tin GitLab ---
    private const string GitLabUrl = "https://gitlab2.tgl-cloud.com";
    private static string assemblyPath = Assembly.GetExecutingAssembly().Location;

    // Lấy thư mục chứa file Assembly đó
    private static string assemblyDirectory = Path.GetDirectoryName(assemblyPath)?.ToString();
    private static string PersonalAccessToken = Path.Combine(assemblyDirectory, "Token.txt");
    private const string ProjectId = "444";
    private const string TargetBranch = "Develop";

    static void Main(string[] args)
    {
        // C# 7.3 hỗ trợ Async Main, nhưng để tương thích cao nhất với .NET Framework 
        // ta có thể gọi GetAwaiter().GetResult() từ hàm Main đồng bộ.
        RunAutomationAsync().GetAwaiter().GetResult();

    }

    private static async Task RunAutomationAsync()
    {
        string assemblyPath = Assembly.GetExecutingAssembly().Location;

        // Lấy thư mục chứa file Assembly đó
        string assemblyDirectory = Path.GetDirectoryName(assemblyPath);
        string localFilePath = Path.Combine(assemblyDirectory, "gitlab_issue_summary.csv");
        string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
        string newBranchName = "feature/auto-upload-" + timestamp;
        string filePathInRepo = "docs/report.csv";
        string displayTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        try
        {
            // Thiết lập Header định danh
            client.DefaultRequestHeaders.Add("PRIVATE-TOKEN", PersonalAccessToken);

            Console.WriteLine($"1. Đang tạo nhánh mới: {newBranchName} từ nhánh {TargetBranch}...");
            await CreateBranchAsync(newBranchName, TargetBranch);

            Console.WriteLine($"2. Đang đẩy file {Path.GetFileName(localFilePath)} lên nhánh mới...");
            await CommitFileAsync(newBranchName, filePathInRepo, localFilePath, "feat: Tự động cập nhật tài liệu");
            string mrTitle = $"[Report Check status GITLAB1] [{displayTimestamp}]";
            Console.WriteLine($"3. Đang tạo Merge Request vào nhánh {TargetBranch}...");
            await CreateMergeRequestAsync(newBranchName, TargetBranch, mrTitle, "Tạo bởi tool");

            Console.WriteLine("Chúc mừng! Quy trình hoàn thành xuất sắc.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Có lỗi xảy ra: {ex.Message}");
        }
    }

    // 1. Hàm tạo nhánh mới
    private static async Task CreateBranchAsync(string branchName, string refBranch)
    {
        string url = $"{GitLabUrl}/api/v4/projects/{ProjectId}/repository/branches?branch={Uri.EscapeDataString(branchName)}&ref={Uri.EscapeDataString(refBranch)}";

        using (var response = await client.PostAsync(url, null))
        {
            if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Không thể tạo nhánh: {error}");
            }
        }
    }

    // 2. Hàm commit file lên nhánh
    //private static async Task CommitFileAsync(string branchName, string filePathInRepo, string localFilePath, string commitMessage)
    //{
    //    string encodedFilePath = Uri.EscapeDataString(filePathInRepo);
    //    string url = $"{GitLabUrl}/api/v4/projects/{ProjectId}/repository/files/{encodedFilePath}";

    //    // Sử dụng đọc file đồng bộ vì C# 7.3/.NET chuẩn cũ chưa hỗ trợ ReadAllBytesAsync
    //    byte[] fileBytes = File.ReadAllBytes(localFilePath);
    //    string base64Content = Convert.ToBase64String(fileBytes);

    //    var payload = new
    //    {
    //        branch = branchName,
    //        author_email = "automation@yourdomain.com",
    //        author_name = "C# Automation Bot",
    //        content = base64Content,
    //        commit_message = commitMessage,
    //        encoding = "base64"
    //    };

    //    // Sử dụng JsonConvert của Newtonsoft.Json
    //    string jsonPayload = JsonConvert.SerializeObject(payload);

    //    using (var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json"))
    //    using (var response = await client.PostAsync(url, content))
    //    {
    //        if (!response.IsSuccessStatusCode)
    //        {
    //            string error = await response.Content.ReadAsStringAsync();
    //            throw new Exception($"Không thể commit file: {error}");
    //        }
    //    }
    //}

    private static async Task CommitFileAsync(string branchName, string filePathInRepo, string localFilePath, string commitMessage)
    {
        string encodedFilePath = Uri.EscapeDataString(filePathInRepo);
        string url = $"{GitLabUrl}/api/v4/projects/{ProjectId}/repository/files/{encodedFilePath}";

        byte[] fileBytes = File.ReadAllBytes(localFilePath);
        string base64Content = Convert.ToBase64String(fileBytes);

        var payload = new
        {
            branch = branchName,
            author_email = "automation@yourdomain.com",
            author_name = "C# Automation Bot",
            content = base64Content,
            commit_message = commitMessage,
            encoding = "base64"
        };

        string jsonPayload = JsonConvert.SerializeObject(payload);

        // 1. Thử CẬP NHẬT (PUT) trước vì file có khả năng đã tồn tại
        using (var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json"))
        using (var response = await client.PutAsync(url, content))
        {
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("=> Đã cập nhật (ghi đè) file thành công.");
                return; // Thành công thì thoát hàm
            }

            // 2. Nếu lỗi không phải là 404 (Không tìm thấy file), nghĩa là có lỗi nghiêm trọng khác
            if (response.StatusCode != System.Net.HttpStatusCode.NotFound)
            {
                string error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Lỗi khi ghi đè file (PUT): {error}");
            }
        }

        // 3. Nếu gặp lỗi 404 (File chưa từng tồn tại), tiến hành TẠO MỚI (POST)
        Console.WriteLine("-> File chưa tồn tại trên repo. Đang tiến hành tạo mới...");
        using (var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json"))
        using (var response = await client.PostAsync(url, content))
        {
            if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Lỗi khi tạo mới file (POST): {error}");
            }
            else
            {
                Console.WriteLine("=> Đã tạo mới file thành công.");
            }
        }
    }
    // 3. Hàm tạo Merge Request
    private static async Task CreateMergeRequestAsync(string sourceBranch, string targetBranch, string title, string description)
    {
        string url = $"{GitLabUrl}/api/v4/projects/{ProjectId}/merge_requests";

        var payload = new
        {
            source_branch = sourceBranch,
            target_branch = targetBranch,
            title = title,
            description = description,
            remove_source_branch = true
        };

        string jsonPayload = JsonConvert.SerializeObject(payload);

        using (var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json"))
        using (var response = await client.PostAsync(url, content))
        {
            if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Không thể tạo Merge Request: {error}");
            }

            string responseData = await response.Content.ReadAsStringAsync();

            // Ép kiểu động (dynamic) để đọc nhanh kết quả trả về từ Newtonsoft.Json
            dynamic result = JsonConvert.DeserializeObject(responseData);
            string mrUrl = result.web_url;

            Console.WriteLine($"=> Merge Request đã được tạo thành công tại: {mrUrl}");
        }
    }
}