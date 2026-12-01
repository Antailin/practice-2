using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;
var baseUrl = Environment.GetEnvironmentVariable("TODO_API_URL") ?? "https://jsonplaceholder.typicode.com/";
using var client = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(15) };

while (true)
{
    Console.WriteLine("""

        1. Показать задачи пользователя
        2. Найти задачу по ID
        3. Создать задачу
        4. Изменить статус задачи
        5. Удалить задачу
        0. Выход
        """);
    Console.Write("Выберите действие: ");
    var action = Console.ReadLine()?.Trim();
    if (action is null or "0") break;

    try
    {
        switch (action)
        {
            case "1":
                if (ReadId("ID пользователя") is not int userId) break;
                using (var response = await client.GetAsync($"todos?userId={userId}"))
                {
                    var tasks = await ReadJsonAsync<List<Todo>>(response);
                    if (tasks is { Count: 0 }) Console.WriteLine("У пользователя нет задач.");
                    if (tasks is not null) tasks.ForEach(Print);
                }
                break;
            case "2":
                if (ReadId("ID задачи") is not int taskId) break;
                using (var response = await client.GetAsync($"todos/{taskId}"))
                    PrintIfPresent(await ReadJsonAsync<Todo>(response));
                break;
            case "3":
                if (ReadId("ID пользователя") is not int ownerId) break;
                Console.Write("Название задачи: ");
                var title = Console.ReadLine()?.Trim();
                if (string.IsNullOrEmpty(title))
                {
                    Console.WriteLine("Название не может быть пустым.");
                    break;
                }
                using (var response = await client.PostAsJsonAsync("todos", new { userId = ownerId, title, completed = false }))
                    PrintIfPresent(await ReadJsonAsync<Todo>(response));
                break;
            case "4":
                if (ReadId("ID задачи") is not int editId) break;
                Console.Write("Новый статус (1 — выполнена, 0 — не выполнена): ");
                var status = Console.ReadLine()?.Trim();
                if (status is not ("1" or "0"))
                {
                    Console.WriteLine("Введите 1 или 0.");
                    break;
                }
                using (var response = await client.PatchAsJsonAsync($"todos/{editId}", new { completed = status == "1" }))
                    PrintIfPresent(await ReadJsonAsync<Todo>(response));
                break;
            case "5":
                if (ReadId("ID задачи") is not int deleteId) break;
                using (var response = await client.DeleteAsync($"todos/{deleteId}"))
                    if (Check(response)) Console.WriteLine($"Сервер подтвердил удаление задачи №{deleteId}.");
                break;
            default:
                Console.WriteLine("Выберите пункт от 0 до 5.");
                break;
        }
    }
    catch (HttpRequestException error) { Console.WriteLine($"Ошибка сети: {error.Message}"); }
    catch (TaskCanceledException) { Console.WriteLine("Сервер не ответил вовремя."); }
    catch (JsonException) { Console.WriteLine("Сервер вернул некорректный JSON."); }
}

static int? ReadId(string prompt)
{
    Console.Write($"{prompt}: ");
    if (int.TryParse(Console.ReadLine(), out int id) && id > 0) return id;
    Console.WriteLine("ID должен быть положительным целым числом.");
    return null;
}

static bool Check(HttpResponseMessage response)
{
    if (response.IsSuccessStatusCode) return true;
    Console.WriteLine($"Ошибка HTTP {(int)response.StatusCode}: {response.ReasonPhrase}");
    return false;
}

static async Task<T?> ReadJsonAsync<T>(HttpResponseMessage response) where T : class
{
    if (!Check(response)) return null;
    var result = await response.Content.ReadFromJsonAsync<T>();
    if (result is null) Console.WriteLine("Сервер вернул пустой результат.");
    return result;
}

static void PrintIfPresent(Todo? task)
{
    if (task is not null) Print(task);
}

static void Print(Todo task) =>
    Console.WriteLine($"№{task.Id} | {task.Title} | {(task.Completed ? "выполнена" : "не выполнена")}");

record Todo(int Id, int UserId, string Title, bool Completed);
