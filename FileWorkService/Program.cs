using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace FileWorkService
{
    public class Program
    {
        private const int StudentsAmount = 100;
        private const int LowerAgeBound = 17;
        private const int UpperAgeBound = 30;
        private const int AgeThreshold = 20;
        private const string InputPattern = @"^[А-ЯЁ][а-яё]* [А-ЯЁ][а-яё]* \d+$";
        private static readonly HttpClient HttpClient = new HttpClient();
        private static readonly Random rnd = new Random();

        private static void BuildPath(string folderName, string fileName, out string path)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
            string folder = Path.Combine(projectRoot, folderName);
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            path = Path.Combine(folder, fileName);
        }

        private static async Task<JsonElement> CreateDataAsync()
        {
            Console.WriteLine("-->Получение имён студентов с API по адресу https://fakerapi.it/api/v2/users...");
            string response = await HttpClient.GetStringAsync($"https://fakerapi.it/api/v2/users?_quantity={StudentsAmount}&_locale=ru_RU");

            if (string.IsNullOrEmpty(response))
            {
                throw new JsonException("-->Нет ответа на запрос к сервису");
            }

            using var jsonData = JsonDocument.Parse(response);
            var root = jsonData.RootElement;

            if (root.GetProperty("code").GetInt32() != 200)
            {
                throw new JsonException("-->Запрос к сервису прошёл неудачно");
            }

            return root.GetProperty("data").Clone();
        }

        private static async Task CreateFileAsync(JsonElement students, string path)
        {
            Console.WriteLine("-->Создание файла и запись в него данных...");
            using var writer = new StreamWriter(path, false, Encoding.UTF8);

            foreach (var student in students.EnumerateArray())
            {
                string name = student.GetProperty("lastname").GetString() + " " + student.GetProperty("firstname").GetString() + " ";
                int age = rnd.Next(LowerAgeBound, UpperAgeBound);

                await writer.WriteLineAsync(name + age);
            }
        }

        private static async Task<string> ReadFileAsync(string path)
        {
            Console.WriteLine("-->Чтение из файла всех строк...");
            using var reader = new StreamReader(path, Encoding.UTF8);
            var students = await reader.ReadToEndAsync();
            return students.Trim();
        }

        private static void CountStudentsOlderThan(string students, int ageThreshold)
        {
            var studentLines = students.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            int studentsOlderThanThresholdAmount = studentLines.Select(line => line.Trim().Split()).Where(parts => parts.Length == 3 && int.TryParse(parts[2], out int age) && age > ageThreshold).Count();
            Console.WriteLine($"-->Количество студентов, которым больше {ageThreshold} лет: {studentsOlderThanThresholdAmount}");
        }

        private static string ReadStudentFromConsole()
        {
            while (true)
            {
                Console.WriteLine($"-->Введите данные студента в формате:\nФамилия(Кириллица с заглавной буквы) Имя(Кириллица с заглавной буквы) Возраст(в диапазоне {LowerAgeBound} - {UpperAgeBound})");
                string? inputData = Console.ReadLine();

                if (string.IsNullOrEmpty(inputData))
                {
                    Console.WriteLine("-->Строка не должна быть пустой");
                    continue;
                }
                if (!Regex.IsMatch(inputData, InputPattern))
                {
                    Console.WriteLine("-->Строка не соответствует формату");
                    continue;
                }
                try
                {
                    int inputAge = Convert.ToInt32(inputData.Trim().Split()[2]);
                    if ((inputAge < LowerAgeBound) || (inputAge > UpperAgeBound))
                    {
                        Console.WriteLine("-->Введенный возраст находится вне допустимого диапазона");
                        continue;
                    }
                }
                catch
                {
                    Console.WriteLine("-->Некорректный формат ввода возраста");
                    continue;
                }

                return inputData;
            }
        }

        private static async Task AddStudentAsync(string inputData, string path)
        {
            using var writer = new StreamWriter(path, true, Encoding.UTF8);
            await writer.WriteLineAsync(inputData);
            Console.WriteLine("-->Студент успешно добавлен в файл");
        }

        static async Task Main(string[] args)
        {
            BuildPath("Data", "students.txt", out string path);

            var studentsJson = new JsonElement();
            try
            {
                studentsJson = await CreateDataAsync();
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"-->Ошибка при запросе к API: {ex.Message}");
                return;
            }
            catch (JsonException ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
            
            try 
            { 
                await CreateFileAsync(studentsJson, path);
            }
            catch (IOException ex)
            {
                Console.WriteLine($"-->Ошибка при создании/записи в файл: {ex.Message}");
                return;
            }

            string students = "";
            try
            {
                students = await ReadFileAsync(path);
            }
            catch (IOException ex)
            {
                Console.WriteLine($"-->Ошибка при чтении из файла: {ex.Message}");
                return;
            }

            if (string.IsNullOrEmpty(students))
            {
                Console.WriteLine("-->Файл пустой");
                return;
            }

            Console.WriteLine("-->Все строки из файла:");
            Console.WriteLine(students);

            CountStudentsOlderThan(students, AgeThreshold);

            string inputData = ReadStudentFromConsole();

            try
            {
                await AddStudentAsync(inputData!, path);
            }
            catch (IOException ex)
            {
                Console.WriteLine($"-->Ошибка при записи в файл: {ex.Message}");
                return;
            }

            HttpClient.Dispose();
        }
    }
}