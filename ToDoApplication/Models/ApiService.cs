using System.Text;
using System.Text.Json;
using ToDoApplication.Models;

namespace ToDoApplication.Services;

public class ApiService
{
    private readonly HttpClient _client;
    private const string BaseUrl = "https://todo-list.dcism.org";

    public ApiService()
    {
        _client = new HttpClient();
    }

    private static JsonElement ParseJsonRoot(string rawContent)
    {
        var jsonStart = rawContent.IndexOf('{');
        if (jsonStart > 0)
            rawContent = rawContent[jsonStart..];

        using var doc = JsonDocument.Parse(rawContent);
        return doc.RootElement.Clone();
    }

    private static (int status, string message) ReadApiResult(JsonElement root)
    {
        var status = root.TryGetProperty("status", out var statusNode) ? statusNode.GetInt32() : 0;
        var message = root.TryGetProperty("message", out var msgNode) ? msgNode.GetString() ?? "Unknown response" : "Unknown response";
        return (status, message);
    }

    public async Task<(bool success, string message)> SignUpAsync(
        string firstName, string lastName, string email, string password, string confirmPassword)
    {
        try
        {
            var payload = new Dictionary<string, string>
            {
                ["fname"] = firstName,
                ["lname"] = lastName,
                ["email"] = email,
                ["password"] = password,
                ["confirm_password"] = confirmPassword
            };

            var response = await _client.PostAsync(
                $"{BaseUrl}/signup_action.php", new FormUrlEncodedContent(payload));

            var json = await response.Content.ReadAsStringAsync();
            var root = ParseJsonRoot(json);
            var (status, message) = ReadApiResult(root);
            return (status == 200, message);
        }
        catch (Exception ex)
        {
            return (false, $"Network error: {ex.Message}");
        }
    }

    public async Task<(bool success, UserModel? user, string message)> SignInAsync(
        string email, string password)
    {
        try
        {
            var url = $"{BaseUrl}/signin_action.php?email={Uri.EscapeDataString(email)}&password={Uri.EscapeDataString(password)}";
            var response = await _client.GetAsync(url);
            var json = await response.Content.ReadAsStringAsync();
            var root = ParseJsonRoot(json);

            int status = root.GetProperty("status").GetInt32();
            string message = root.GetProperty("message").GetString() ?? "";

            if (status == 200)
            {
                var data = root.GetProperty("data");
                var user = new UserModel
                {
                    id = data.GetProperty("id").GetInt32(),
                    FullName = $"{data.GetProperty("fname").GetString()} {data.GetProperty("lname").GetString()}",
                    email = data.GetProperty("email").GetString() ?? ""
                };
                return (true, user, message);
            }

            return (false, null, message);
        }
        catch (Exception ex)
        {
            return (false, null, $"Network error: {ex.Message}");
        }
    }

    public async Task<(bool success, List<ToDoClass> tasks, string message)> GetTasksAsync(
        int userId, string status = "active")
    {
        try
        {
            var url = $"{BaseUrl}/getItems_action.php?status={status}&user_id={userId}";
            var response = await _client.GetAsync(url);
            var json = await response.Content.ReadAsStringAsync();
            var root = ParseJsonRoot(json);

            int statusCode = root.GetProperty("status").GetInt32();

            if (statusCode == 200)
            {
                var tasks = new List<ToDoClass>();
                var data = root.GetProperty("data");

                if (data.ValueKind == JsonValueKind.Array)
                {
                    foreach (var val in data.EnumerateArray())
                    {
                        tasks.Add(new ToDoClass
                        {
                            item_id = val.GetProperty("item_id").GetInt32(),
                            item_name = val.GetProperty("item_name").GetString() ?? "",
                            item_description = val.GetProperty("item_description").GetString() ?? "",
                            status = val.GetProperty("status").GetString() ?? "",
                            user_id = val.GetProperty("user_id").GetInt32()
                        });
                    }
                }
                else
                {
                    foreach (var item in data.EnumerateObject())
                    {
                        var val = item.Value;
                        tasks.Add(new ToDoClass
                        {
                            item_id = val.GetProperty("item_id").GetInt32(),
                            item_name = val.GetProperty("item_name").GetString() ?? "",
                            item_description = val.GetProperty("item_description").GetString() ?? "",
                            status = val.GetProperty("status").GetString() ?? "",
                            user_id = val.GetProperty("user_id").GetInt32()
                        });
                    }
                }

                return (true, tasks, root.TryGetProperty("message", out var msgNode) ? msgNode.GetString() ?? "Success" : "Success");
            }

            return (false, new List<ToDoClass>(), root.TryGetProperty("message", out var errNode) ? errNode.GetString() ?? "Failed to load tasks" : "Failed to load tasks");
        }
        catch (Exception ex)
        {
            return (false, new List<ToDoClass>(), $"Network error: {ex.Message}");
        }
    }

    public async Task<(bool success, string message)> AddTaskAsync(
        string itemName, string itemDescription, int userId)
    {
        try
        {
            var payload = new Dictionary<string, string>
            {
                ["item_name"] = itemName,
                ["item_description"] = itemDescription,
                ["user_id"] = userId.ToString()
            };

            var response = await _client.PostAsync(
                $"{BaseUrl}/addItem_action.php", new FormUrlEncodedContent(payload));

            var json = await response.Content.ReadAsStringAsync();
            var root = ParseJsonRoot(json);
            var (status, message) = ReadApiResult(root);
            if (status == 200)
                return (true, message);

            var multipart = new MultipartFormDataContent
            {
                { new StringContent(itemName), "item_name" },
                { new StringContent(itemDescription), "item_description" },
                { new StringContent(userId.ToString()), "user_id" }
            };
            var fallbackResponse = await _client.PostAsync($"{BaseUrl}/addItem_action.php", multipart);
            var fallbackJson = await fallbackResponse.Content.ReadAsStringAsync();
            var fallbackRoot = ParseJsonRoot(fallbackJson);
            var (fallbackStatus, fallbackMessage) = ReadApiResult(fallbackRoot);
            if (fallbackStatus == 200)
                return (true, fallbackMessage);

            var jsonPayload = JsonSerializer.Serialize(new
            {
                item_name = itemName,
                item_description = itemDescription,
                user_id = userId
            });
            var jsonResponse = await _client.PostAsync(
                $"{BaseUrl}/addItem_action.php",
                new StringContent(jsonPayload, Encoding.UTF8, "application/json"));
            var jsonResult = await jsonResponse.Content.ReadAsStringAsync();
            var jsonRoot = ParseJsonRoot(jsonResult);
            var (jsonStatus, jsonMessage) = ReadApiResult(jsonRoot);
            return (jsonStatus == 200, jsonMessage);
        }
        catch (Exception ex)
        {
            return (false, $"Network error: {ex.Message}");
        }
    }

    public async Task<(bool success, string message)> UpdateTaskAsync(
        int itemId, string itemName, string itemDescription)
    {
        try
        {
            var payload = new Dictionary<string, string>
            {
                ["item_id"] = itemId.ToString(),
                ["item_name"] = itemName,
                ["item_description"] = itemDescription
            };

            var request = new HttpRequestMessage(HttpMethod.Put, $"{BaseUrl}/editItem_action.php")
            {
                Content = new FormUrlEncodedContent(payload)
            };
            var putResponse = await _client.SendAsync(request);
            var putJson = await putResponse.Content.ReadAsStringAsync();
            var putRoot = ParseJsonRoot(putJson);
            var (putStatus, putMessage) = ReadApiResult(putRoot);
            if (putStatus == 200)
                return (true, putMessage);

            var putQueryUrl =
                $"{BaseUrl}/editItem_action.php?item_id={itemId}&item_name={Uri.EscapeDataString(itemName)}&item_description={Uri.EscapeDataString(itemDescription)}";
            var putQueryResponse = await _client.SendAsync(new HttpRequestMessage(HttpMethod.Put, putQueryUrl));
            var putQueryJson = await putQueryResponse.Content.ReadAsStringAsync();
            var putQueryRoot = ParseJsonRoot(putQueryJson);
            var (putQueryStatus, putQueryMessage) = ReadApiResult(putQueryRoot);
            return (putQueryStatus == 200, putQueryMessage);
        }
        catch (Exception ex)
        {
            return (false, $"Network error: {ex.Message}");
        }
    }

    public async Task<(bool success, string message)> ChangeStatusAsync(
        int itemId, string status)
    {
        try
        {
            if (itemId <= 0)
                return (false, "Invalid task id.");

            var payload = new Dictionary<string, string>
            {
                ["item_id"] = itemId.ToString(),
                ["id"] = itemId.ToString(),
                ["status"] = status
            };

            var postResponse = await _client.PostAsync(
                $"{BaseUrl}/statusItem_action.php",
                new FormUrlEncodedContent(payload));
            var postJson = await postResponse.Content.ReadAsStringAsync();
            var postRoot = ParseJsonRoot(postJson);
            var (postStatus, postMessage) = ReadApiResult(postRoot);
            if (postStatus == 200)
                return (true, postMessage);

            var request = new HttpRequestMessage(HttpMethod.Put, $"{BaseUrl}/statusItem_action.php")
            {
                Content = new FormUrlEncodedContent(payload)
            };
            var response = await _client.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();
            var root = ParseJsonRoot(json);
            var (statusCode, message) = ReadApiResult(root);
            if (statusCode == 200)
                return (true, message);

            var putQueryUrl = $"{BaseUrl}/statusItem_action.php?item_id={itemId}&status={Uri.EscapeDataString(status)}";
            var putQueryResponse = await _client.SendAsync(new HttpRequestMessage(HttpMethod.Put, putQueryUrl));
            var putQueryJson = await putQueryResponse.Content.ReadAsStringAsync();
            var putQueryRoot = ParseJsonRoot(putQueryJson);
            var (putQueryStatus, putQueryMessage) = ReadApiResult(putQueryRoot);
            if (putQueryStatus == 200)
                return (true, putQueryMessage);

            var postFallback = new MultipartFormDataContent
            {
                { new StringContent(itemId.ToString()), "item_id" },
                { new StringContent(itemId.ToString()), "id" },
                { new StringContent(status), "status" }
            };
            var multipartResponse = await _client.PostAsync($"{BaseUrl}/statusItem_action.php", postFallback);
            var multipartJson = await multipartResponse.Content.ReadAsStringAsync();
            var multipartRoot = ParseJsonRoot(multipartJson);
            var (multipartStatus, multipartMessage) = ReadApiResult(multipartRoot);
            return (multipartStatus == 200, multipartMessage);
        }
        catch (Exception ex)
        {
            return (false, $"Network error: {ex.Message}");
        }
    }

    public async Task<(bool success, string message)> DeleteTaskAsync(int itemId)
    {
        try
        {
            var requestUrl = $"{BaseUrl}/deleteItem_action.php?item_id={itemId}";
            var response = await _client.DeleteAsync(requestUrl);

            var json = await response.Content.ReadAsStringAsync();
            var root = ParseJsonRoot(json);

            int status = root.GetProperty("status").GetInt32();
            string message = root.GetProperty("message").GetString() ?? "";

            return (status == 200, message);
        }
        catch (Exception ex)
        {
            return (false, $"Network error: {ex.Message}");
        }
    }
}
