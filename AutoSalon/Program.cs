using System;
using System.Text;
using System.IO;            // File, Path — робота з файлами
using System.Globalization; // CultureInfo — щоб дробові писалися з крапкою

namespace AutoSalon
{
    internal class Program

    {
        // ===== Сховище записів «Автомобіль»: паралельні масиви =====
        const int Capacity = 100;                          // місткість сховища (не змінюється)
        static int[] ids = new int[Capacity];              // номер запису — призначає програма
        static string[] vins = new string[Capacity];       // VIN-код (17 символів)
        static string[] brands = new string[Capacity];     // марка
        static int[] modelCodes = new int[Capacity];       // код моделі з довідника (довідник — у ЛР12)
        static int[] years = new int[Capacity];            // рік випуску
        static int[] mileages = new int[Capacity];         // пробіг, км
        static string[] colors = new string[Capacity];     // колір
        static double[] prices = new double[Capacity];     // ціна, грн
        static bool[] sold = new bool[Capacity];           // чи проданий
        static int count = 0;                              // скільки записів зайнято
        static int nextId = 1;                             // номер для наступного запису

        // ===== Довідник моделей: друга сутність, теж паралельні масиви =====
        const int ModelCapacity = 20;                          // місткість довідника
        static int[] modelIds = new int[ModelCapacity];        // код моделі
        static string[] modelNames = new string[ModelCapacity];// назва моделі (унікальна)
        static bool[] modelActive = new bool[ModelCapacity];   // чи активна (вимкнену не пропонуємо)
        static int modelCount = 0;                             // скільки позицій у довіднику
        static int nextModelId = 1;                            // код для наступної позиції
                                                               // Назви стовпців зведеної таблиці — групи років випуску
        static string[] yearGroups = { "до 2016", "2017-18", "2019-20", "2021-22", "2023+" };
        // ===== Користувачі: третя сутність, паралельні масиви =====
        const int UserCapacity = 20;                            // місткість
        static int[] userIds = new int[UserCapacity];           // код користувача
        static string[] logins = new string[UserCapacity];      // логін (унікальний, без урахування регістру)
        static int[] hashes = new int[UserCapacity];            // відбиток пароля — САМ пароль не зберігаємо
        static string[] fullNames = new string[UserCapacity];   // прізвище та ім'я
        static string[] roles = new string[UserCapacity];       // "користувач" або "адміністратор"
        static bool[] userActive = new bool[UserCapacity];      // чи активний
        static int userCount = 0;                               // скільки користувачів
        static int nextUserId = 1;                              // код для наступного
        static int currentUser = -1;                            // індекс того, хто увійшов; -1 — ніхто не увійшов
        static bool hasChanges = false;   // «є незбережені зміни»: ставлять методи, що змінюють дані; скидає збереження
        const char Separator = ',';       // роздільник полів у CSV — в одному місці

        // Номер стовпця (0..4) для року випуску
        static int YearGroupIndex(int year)
        {
            if (year <= 2016) return 0;
            if (year <= 2018) return 1;
            if (year <= 2020) return 2;
            if (year <= 2022) return 3;
            return 4;
        }
        // Будує сітку «модель × група років»: у комірці кількість авто
        static double[,] BuildGrid(bool sumPrices)// «сітка» — двовимірний масив double
        {
            double[,] grid = new double[modelCount, yearGroups.Length];   // новий масив уже заповнений нулями

            for (int k = 0; k < count; k++)
            {
                int row = FindModelByCode(modelCodes[k]);//Рядок
                int col = YearGroupIndex(years[k]);//Стовпець
                if (row >= 0)
                {
                    grid[row, col] += sumPrices ? prices[k] : 1;   // один метод, два режими
                }
            }                                                      // ← кінець for
            return grid;
        }
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;     // щоб правильно читалися українські літери (і, ї, є)
            Console.WriteLine($"Папка з файлами даних: {AppContext.BaseDirectory}");
            LoadAll();
            CreateFirstAdmin();          // тільки якщо в users.txt нікого немає

            while (true)
            {
                currentUser = StartScreen();           // поки не увійшов — меню немає
                if (currentUser == -1) break;          // обрали «вийти з програми»
                Console.Clear();
                Console.WriteLine($"Вітаємо, {fullNames[currentUser]} ({roles[currentUser]})!");
                RunMenu();
            }
            if (hasChanges && ReadYesNo("Є незбережені зміни. Зберегти перед виходом? (так/ні): "))
            {
                SaveAll();
            }
            Console.WriteLine("До побачення.");
        }

        // Головне меню — працює тільки після входу
        static void RunMenu()
        {
            bool running = true;
            while (running)
            {
                ShowMenu();
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": ShowAllCars(); Pause(); break;
                    case "2": AddCar(); Pause(); break;
                    case "3": SearchCars(); Pause(); break;
                    case "4": EditCar(); Pause(); break;
                    case "5": DeleteCar(); Pause(); break;
                    case "6": ShowTableModel(); Pause(); break;
                    case "7": if (CheckAdmin()) SaveAll(); Pause(); break;
                    case "8":
                        if (CheckAdmin() && (!hasChanges || ReadYesNo("Є незбережені зміни, вони пропадуть. Продовжити? (так/ні): ")))
                        {
                            LoadAll();
                            Console.WriteLine("Дані перезавантажено з файлів. Увійдіть знову.");
                            currentUser = -1;
                            running = false;            // після перезавантаження — на екран входу
                        }
                        Pause();
                        break;
                    case "9": CsvMenu(); Pause(); break;
                    case "10": AddTestCars(); Pause(); break;
                    case "11": ShowAbout(); Pause(); break;
                    case "12": RunTableValue(); Pause(); break;
                    case "13": ShowTableSales(); Pause(); break;
                    case "14": ShowTotals(); Pause(); break;
                    case "15": ManageModels(); Pause(); break;
                    case "16": ShowCodesChar(); Pause(); break;
                    case "17": ChangePassword(); Pause(); break;
                    case "18": ShowHash(); Pause(); break;
                    case "0":
                        Console.WriteLine("Ви вийшли з облікового запису.");
                        currentUser = -1;
                        running = false;
                        Pause();
                        break;
                    default: Console.WriteLine("Немає такого пункту. Спробуйте ще раз."); Pause(); break;
                }
            }
        }
        
        // Пауза перед поверненням у меню та очищення екрана
        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
        }
        // Виведення головного меню
        // Виведення головного меню: набір пунктів залежить від ролі
        static void ShowMenu()
        {
            bool admin = IsAdmin();
            Console.WriteLine($"=== Автосалон === ({logins[currentUser]}, {roles[currentUser]})");
            Console.WriteLine("1 — показати всі записи");
            if (admin) Console.WriteLine("2 — додати запис");
            Console.WriteLine("3 — знайти за умовою");
            if (admin) Console.WriteLine("4 — змінити запис");
            if (admin) Console.WriteLine("5 — видалити запис");
            Console.WriteLine("6 — зведена таблиця");
            if (admin)
            {
                Console.WriteLine("7 — зберегти у файл");
                Console.WriteLine("8 — завантажити з файлу");
                Console.WriteLine("9 — експорт / імпорт CSV");
                Console.WriteLine("10 — заповнити тестовими записами");
            }
            Console.WriteLine("11 — довідка");
            Console.WriteLine("12 — таблиця залишкової вартості авто");
            Console.WriteLine("13 — таблиця продажів за марками");
            Console.WriteLine("14 — підсумки");
            if (admin) Console.WriteLine("15 — довідник моделей");
            Console.WriteLine("16 — дослід із кодами символів");
            Console.WriteLine("17 — змінити пароль");
            Console.WriteLine("18 — дослід: відбиток пароля");
            Console.WriteLine("0 — вийти з облікового запису");
            Console.Write("Ваш вибір: ");
        }
        // Довідка: тема, сутність і поля застосунку
        static void ShowAbout()
        {
            Console.WriteLine("Тема: Автосалон");
            Console.WriteLine("Головна сутність: Автомобіль");
            Console.WriteLine("Поля:");
            Console.WriteLine($"  {"VIN",-14}— string");
            Console.WriteLine($"  {"Марка",-14}— string");
            Console.WriteLine($"  {"Код моделі",-14}— int (з довідника)");
            Console.WriteLine($"  {"Рік випуску",-14}— int");
            Console.WriteLine($"  {"Пробіг",-14}— int");
            Console.WriteLine($"  {"Колір",-14}— string");
            Console.WriteLine($"  {"Ціна",-14}— double");
            Console.WriteLine($"  {"Чи проданий",-14}— bool");
            Console.WriteLine("Підсумок: середня ціна за марками, кількість проданих авто за місяць");
        }
        // Табулювання: залишкова вартість авто залежно від віку
        static void ShowValueTable(double from, double to, double step)// «таблиця залишкової вартості»
        {
            double price = 1000000;   // ціна нового авто, грн
            Console.WriteLine($"Залишкова вартість авто ціною {price} грн");
            Console.WriteLine($"{"Вік (років)",12}{"Вартість (грн)",17}");

            for (double age = from; age <= to + 1e-9; age += step)
            {
                double value = CalculateValue(price, age);    // виклик методу, результат — у змінну
                Console.WriteLine($"{age,12:F2}{value,17:F2}");
            }
        }
        // Обчислює залишкову вартість авто: щороку −12 % від ціни
        static double CalculateValue(double price, double age) // калькулятор вартості
        {
            return price * Math.Pow(0.88, age);
        }
        // Таблиця з двома входами: продажі авто за марками та місяцями
        static void ShowTableSales() // показати таблицю продажів
        {
            string[] brands = { "BMW", "Audi", "Toyota", "Skoda", "Renault" };
            string[] months = { "Січ", "Лют", "Бер", "Кві", "Тра", "Чер" };
            // розміри таблиці питаємо в користувача
            int rows = ReadInt($"Скільки марок показати (1–{brands.Length})? ", 1, brands.Length);//рядки
            int cols = ReadInt($"Скільки місяців показати (1–{months.Length})? ", 1, months.Length);//стовпці
            Random random = new Random(16);               // фіксоване число — однакові дані при кожному запуску
            int[] colSums = new int[cols];                // суми по стовпцях
            int total = 0;                                // загальний підсумок
            Console.WriteLine();
            Console.WriteLine("Кількість проданих авто за місяцями");
            // шапка
            Console.Write($"{"Марка",-10}");
            for (int col = 0; col < cols; col++)
            {                                             // стовпці: стільки місяців, скільки обрав користувач
                Console.Write($"{months[col],6}");
            }
            Console.WriteLine($"{"Разом",8}");
            // рядки таблиці
            for (int row = 0; row < rows; row++)
            {                                             // рядки: стільки марок, скільки обрав користувач
                int rowSum = 0;
                Console.Write($"{brands[row],-10}");

                for (int col = 0; col < cols; col++)
                {
                    int sold = random.Next(0, 10);
                    Console.Write($"{sold,6}");
                    rowSum += sold;
                    colSums[col] += sold;                 //  у копилку стовпця
                    total += sold;                        //  у загальну копилку.
                }
                Console.WriteLine($"{rowSum,8}");
            }
            //  рядок підсумків
            Console.Write($"{"Разом",-10}");
            for (int col = 0; col < cols; col++)
            {
                Console.Write($"{colSums[col],6}");
            }
            Console.WriteLine($"{total,8}");              // правий нижній кут
        }
        // Читає ціле число від min до max, перепитує при помилці
        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();

                if (!int.TryParse(input, out int value))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                    continue;
                }
                return value;
            }
        }
        // Читає дробове число від min до max, перепитує при помилці
        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();

                if (!double.TryParse(input, out double value))
                {
                    Console.WriteLine("Помилка: введіть число (дробову частину — через кому).");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                    continue;
                }
                return value;
            }
        }
        // Читає непорожній текст, перепитує при порожньому введенні
        // Читає непорожній текст, одразу нормалізує його
        static string ReadText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Normalize(Console.ReadLine());
                if (input.Length > 0)
                {
                    return input;
                }
                Console.WriteLine("Помилка: значення не може бути порожнім.");
            }
        }
        // Приводить текст до ладу: прибирає пробіли по краях і стискає подвійні пробіли всередині
        static string Normalize(string input)//нормалізує текст
        {
            if (input == null) return "";              // ReadLine може повернути null
            string result = input.Trim();               // результат ОБОВ'ЯЗКОВО присвоюємо — рядок не змінюється сам
            while (result.Contains("  "))               // поки є два пробіли підряд
            {
                result = result.Replace("  ", " ");     // замінюємо два пробіли на один
            }
            return result;
        }
        // Підганяє текст під ширину стовпця: довгий обрізає з «…», короткий доповнює пробілами
        static string FitText(string value, int width)//«підігнати, влізти». Метод підганяє текст рівно під ширину стовпця.
        {
            if (value.Length <= width) return value.PadRight(width);   // короткий — доповнюємо пробілами справа
            return value.Substring(0, width - 1) + "…";                // довгий — беремо width-1 символів і ставимо «…»
        }
        // Питає межі та крок і будує таблицю залишкової вартості
        static void RunTableValue() //запускає таблицю вартості 
        {
            double from = ReadDouble("Вік від (років): ", 0, 30);
            double to = ReadDouble("Вік до (років): ", from, 30);      // кінець не менший за початок
            double step = ReadDouble("Крок (років, напр. 0,5): ", 0.1, 10);
            Console.WriteLine();
            ShowValueTable(from, to, step);
        }
        // Дослід: для кожного символа рядка — код у Unicode і скільки байтів він займає в UTF-8
        static void ShowCodesChar() //показати коди символів
        {
            Console.Write("Введіть рядок: ");
            string text = Console.ReadLine();
            if (string.IsNullOrEmpty(text))
            {
                Console.WriteLine("Рядок порожній.");
                return;
            }

            Console.WriteLine();
            Console.WriteLine($"{"Символ",-10}{"Код",10}{"Байтів UTF-8",15}");
            Console.WriteLine(new string('-', 35));

            for (int i = 0; i < text.Length; i++)
            {
                string symbol;//що показати 
                int code;
                // емодзі займає ДВА char (пару), тому беремо обидва разом
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length)
                {
                    symbol = text.Substring(i, 2);
                    code = char.ConvertToUtf32(text[i], text[i + 1]);
                    i++;                                         // другий char пари вже взяли
                }
                else
                {
                    symbol = text[i].ToString();
                    code = (int)text[i];                         // символ — це число: (int) показує його код
                }
                int bytes = Encoding.UTF8.GetByteCount(symbol);  // скільки байтів у UTF-8
                string shown = symbol == " " ? "(пробіл)" : symbol;
                Console.WriteLine($"{shown,-10}{code,10}{bytes,15}");
            }

            Console.WriteLine(new string('-', 35));
            Console.WriteLine($"Символів (Length):          {text.Length}");
            Console.WriteLine($"Байтів (GetByteCount):      {Encoding.UTF8.GetByteCount(text)}");
        }
        // Відбиток пароля: число, пораховане з кодів символів. Пароль у масивах не зберігається
        static int PasswordHash(string password)//«відбиток пароля»
        {
            int hash = 7;
            for (int i = 0; i < password.Length; i++)
            {
                hash = hash * 31 + (int)password[i];   // множення на 31 — щоб «1234» і «4321» дали різні числа
            }
            return hash;
        }

        // Записує користувача в усі масиви. Єдине місце, де заповнюються масиви користувачів
        static void SaveUser(string login, int hash, string fullName, string role)
        {
            userIds[userCount] = nextUserId;
            logins[userCount] = login;
            hashes[userCount] = hash;
            fullNames[userCount] = fullName;
            roles[userCount] = role;
            userActive[userCount] = true;
            userCount++;
            nextUserId++;
            hasChanges = true;
        }

        // Якщо користувачів немає — програма сама створює адміністратора, інакше увійти буде неможливо
        static void CreateFirstAdmin()
        {
            if (userCount > 0) return;
            SaveUser("admin", PasswordHash("admin"), "Адміністратор системи", "адміністратор");
            Console.WriteLine("Створено першого адміністратора: логін admin, пароль admin.");
            Console.WriteLine();
        }
        // Читає пароль, не показуючи його: замість літер друкує зірочки
        static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string password = "";
            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);      // true — клавішу НЕ показувати на екрані
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return password;
                }
                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);   // прибираємо останній символ
                        Console.Write("\b \b");                                  // стираємо зірочку з екрана
                    }
                    continue;
                }
                if (char.IsControl(key.KeyChar) || key.KeyChar == '\0') continue;   // стрілки, Tab тощо — не символи пароля
                password += key.KeyChar;
                Console.Write("*");
            }
        }

        // Реєстрація: логін унікальний без урахування регістру, пароль від 4 символів, роль завжди «користувач»
        static bool Register()
        {
            if (userCount == UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }
            string login = ReadText("Логін (3–20 символів): ");
            if (login.Length < 3 || login.Length > 20)
            {
                Console.WriteLine("Логін має бути від 3 до 20 символів.");
                return false;
            }
            if (login.Contains(";"))                         // Contains - містить «;» — роздільник полів у файлі
            {
                Console.WriteLine("Логін не може містити символ «;».");
                return false;
            }
            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].ToLower() == login.ToLower())     // koval і Koval — той самий логін
                {
                    Console.WriteLine("Такий логін уже зайнятий.");
                    return false;
                }
            }
            string password = ReadPassword("Пароль (від 4 символів): ");
            if (password.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return false;
            }
            string fullName = ReadName("Прізвище та ім'я: ");
            SaveUser(login, PasswordHash(password), fullName, "користувач");   // роль НЕ питаємо
            Console.WriteLine($"Користувача {login} створено. Тепер можна увійти.");
            return true;
        }

        // Вхід: повертає індекс користувача або -1. Одне повідомлення на обидві помилки
        static int Login()
        {
            string login = ReadText("Логін: ");
            string password = ReadPassword("Пароль: ");
            int hash = PasswordHash(password);                   // рахуємо відбиток введеного пароля
            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].ToLower() == login.ToLower() && hashes[i] == hash && userActive[i])
                {
                    return i;
                }
            }
            Console.WriteLine("Неправильний логін або пароль.");
            return -1;
        }

        // Стартовий екран: до входу жодна дія меню недоступна
        static int StartScreen()
        {
            while (true)
            {
                Console.WriteLine("=== Вхід в Автосалон ===");
                Console.WriteLine("1 — увійти");
                Console.WriteLine("2 — зареєструватися");
                Console.WriteLine("0 — вийти з програми");
                Console.Write("Ваш вибір: ");
                string choice = Console.ReadLine();
                Console.WriteLine();

                if (choice == "1")
                {
                    int index = Login();
                    if (index != -1) return index;              // вхід вдалий — повертаємо, хто увійшов
                }
                else if (choice == "2") Register();
                else if (choice == "0") return -1;
                else Console.WriteLine("Немає такого пункту.");
                Pause();
            }
        }
        // Чи той, хто увійшов, — адміністратор
        static bool IsAdmin()
        {
            return currentUser != -1 && roles[currentUser] == "адміністратор";
        }

        // Перевірка прав усередині методу: не адмін — відмова. Сховати пункт меню — ще не заборона
        static bool CheckAdmin()
        {
            if (IsAdmin()) return true;
            Console.WriteLine("Ця дія доступна лише адміністратору.");
            return false;
        }
        // Зміна пароля: перевіряємо поточний за відбитком, новий питаємо двічі
        static void ChangePassword()//змінити пароль
        {
            string current = ReadPassword("Поточний пароль: ");
            if (PasswordHash(current) != hashes[currentUser])      // порівнюємо відбитки, а не паролі
            {
                Console.WriteLine("Поточний пароль неправильний.");
                return;
            }
            string newPassword = ReadPassword("Новий пароль (від 4 символів): ");
            if (newPassword.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return;
            }
            string again = ReadPassword("Повторіть новий пароль: ");
            if (newPassword != again)
            {
                Console.WriteLine("Паролі не збіглися, пароль не змінено.");
                return;
            }
            hashes[currentUser] = PasswordHash(newPassword);
            hasChanges = true;
            Console.WriteLine("Пароль змінено.");
        }

        // Дослід: показує, яке число-відбиток виходить із введеного тексту
        static void ShowHash()
        {
            string text = ReadText("Текст для відбитка: ");
            Console.WriteLine($"Відбиток «{text}»: {PasswordHash(text)}");
        }
        // Марка або колір: літери, пробіл, дефіс, апостроф; щонайменше 2 літери
        static bool LooksLikeName(string value)// схоже на назву марки
        {
            int letters = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];                                   // value[i] — це char, тому лапки одинарні
                if (char.IsLetter(c)) letters++;
                else if (c != ' ' && c != '-' && c != '\'' && c != ',') return false;   // кома — для «сірий, металік»            
            }
            return letters >= 2;
        }
        // Повний шлях до файлу даних: файли лежать у папці програми (bin\Debug\...), а не поруч із кодом
        static string PathTo(string name)//повний шлях до файлу даних
        {
            return Path.Combine(AppContext.BaseDirectory, name);   // Path.Combine сам ставить «\» між частинами
        }
        // Зберігає всі авто у cars.txt: один рядок на авто, поля через «;»
        // Записує рядки у файл. Повертає false, якщо не вдалося (файл відкритий, немає прав)
        static bool WriteLinesToFile(string name, string[] lines)//записує рядки у файл
        {
            try
            {
                File.WriteAllLines(PathTo(name), lines, Encoding.UTF8);   // затирає старий вміст новим
                return true;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти {name}: {e.Message}");
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine($"Не вдалося зберегти {name}: {e.Message}");
            }
            return false;
        }

        // Зберігає всі авто у cars.txt: один рядок на авто, поля через «;»
        static bool SaveCars()
        {
            string[] lines = new string[count];        // розміром count, а не Capacity — без порожніх рядків
            for (int i = 0; i < count; i++)
            {
                lines[i] = ids[i] + ";"
                    + vins[i] + ";"
                    + brands[i] + ";"
                    + modelCodes[i] + ";"
                    + years[i] + ";"
                    + mileages[i] + ";"
                    + colors[i] + ";"
                    + prices[i].ToString(CultureInfo.InvariantCulture) + ";"   // з крапкою, а не комою
                    + sold[i];
            }
            if (!WriteLinesToFile("cars.txt", lines)) return false;
            Console.WriteLine($"Збережено авто: {count}.");
            return true;
        }

        // Завантажує авто з cars.txt. Битий рядок пропускаємо, а не падаємо
        static void LoadCars()
        {
            string path = PathTo("cars.txt");
            if (!File.Exists(path))                         // перший запуск — файлу ще немає, це не помилка
            {
                Console.WriteLine("Файл cars.txt не знайдено, починаємо з порожнього сховища.");
                return;
            }
            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати cars.txt: {e.Message}");
                return;
            }

            count = 0;                                      // обнуляємо сховище, інакше записи подвояться
            int bad = 0;                                    // скільки битих рядків пропустили
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;  // порожній рядок (часто останній) — пропускаємо
                if (count == Capacity)
                {
                    Console.WriteLine("У файлі більше авто, ніж уміщає сховище. Решту пропущено.");
                    break;
                }
                string[] parts = lines[i].Split(';');
                if (parts.Length != 9)                      // неповний рядок — пропускаємо
                {
                    bad++;
                    continue;
                }
                // TryParse замість Parse: один зіпсований рядок не зламає все завантаження
                if (!int.TryParse(parts[0], out int id)
                    || !int.TryParse(parts[3], out int modelCode)
                    || !int.TryParse(parts[4], out int year)
                    || !int.TryParse(parts[5], out int mileage)
                    || !double.TryParse(parts[7], NumberStyles.Float, CultureInfo.InvariantCulture, out double price)
                    || !bool.TryParse(parts[8], out bool isSold))
                {
                    bad++;
                    continue;
                }
                ids[count] = id;
                vins[count] = parts[1];
                brands[count] = parts[2];
                modelCodes[count] = modelCode;
                years[count] = year;
                mileages[count] = mileage;
                colors[count] = parts[6];
                prices[count] = price;
                sold[count] = isSold;
                count++;
            }

            nextId = 1;                                     // наступний номер — більший за всі завантажені
            for (int i = 0; i < count; i++)
            {
                if (ids[i] >= nextId) nextId = ids[i] + 1;
            }

            Console.Write($"Завантажено авто: {count}.");
            if (bad > 0) Console.Write($" Пропущено битих рядків: {bad}.");
            Console.WriteLine();
        }
        // Довідник моделей у models.txt: код;назва;активна
        static bool SaveModels()
        {
            string[] lines = new string[modelCount];
            for (int i = 0; i < modelCount; i++)
            {
                lines[i] = modelIds[i] + ";" + modelNames[i] + ";" + modelActive[i];
            }
            if (!WriteLinesToFile("models.txt", lines)) return false;
            Console.WriteLine($"Збережено моделей: {modelCount}.");
            return true;
        }

        static void LoadModels()
        {
            string path = PathTo("models.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл models.txt не знайдено, довідник порожній.");
                return;
            }
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            modelCount = 0;
            int bad = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                if (modelCount == ModelCapacity) break;
                string[] parts = lines[i].Split(';');
                if (parts.Length != 3
                    || !int.TryParse(parts[0], out int id)
                    || !bool.TryParse(parts[2], out bool active))
                {
                    bad++;
                    continue;
                }
                modelIds[modelCount] = id;
                modelNames[modelCount] = parts[1];
                modelActive[modelCount] = active;
                modelCount++;
            }
            nextModelId = 1;
            for (int i = 0; i < modelCount; i++)
            {
                if (modelIds[i] >= nextModelId) nextModelId = modelIds[i] + 1;
            }
            Console.Write($"Завантажено моделей: {modelCount}.");
            if (bad > 0) Console.Write($" Пропущено битих рядків: {bad}.");
            Console.WriteLine();
        }

        // Користувачі в users.txt: код;логін;відбиток;ім'я;роль;активний. Пароля у файлі немає — лише відбиток
        static bool SaveUsers()
        {
            string[] lines = new string[userCount];
            for (int i = 0; i < userCount; i++)
            {
                lines[i] = userIds[i] + ";" + logins[i] + ";" + hashes[i] + ";"
                    + fullNames[i] + ";" + roles[i] + ";" + userActive[i];
            }
            if (!WriteLinesToFile("users.txt", lines)) return false;
            Console.WriteLine($"Збережено користувачів: {userCount}.");
            return true;
        }

        static void LoadUsers()
        {
            string path = PathTo("users.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл users.txt не знайдено.");
                return;
            }
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            userCount = 0;
            int bad = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                if (userCount == UserCapacity) break;
                string[] parts = lines[i].Split(';');
                if (parts.Length != 6
                    || !int.TryParse(parts[0], out int id)
                    || !int.TryParse(parts[2], out int hash)
                    || !bool.TryParse(parts[5], out bool active))
                {
                    bad++;
                    continue;
                }
                userIds[userCount] = id;
                logins[userCount] = parts[1];
                hashes[userCount] = hash;
                fullNames[userCount] = parts[3];
                roles[userCount] = parts[4];
                userActive[userCount] = active;
                userCount++;
            }
            nextUserId = 1;
            for (int i = 0; i < userCount; i++)
            {
                if (userIds[i] >= nextUserId) nextUserId = userIds[i] + 1;
            }
            Console.Write($"Завантажено користувачів: {userCount}.");
            if (bad > 0) Console.Write($" Пропущено битих рядків: {bad}.");
            Console.WriteLine();
        }

        // Зберегти все одним викликом
        static void SaveAll()
        {
            bool ok = SaveModels() & SaveCars() & SaveUsers();   // одинарне & — виконуються всі три, навіть якщо один не вдався
            if (ok) hasChanges = false;                         // зміни збережені
        }

        // Завантажити все. Порядок важливий: спершу довідник, потім авто, яке на нього посилається
        static void LoadAll()
        {
            LoadModels();
            LoadCars();
            LoadUsers();
            hasChanges = false;
        }
        // Назва моделі: літери, цифри, пробіл, дефіс; хоча б 1 літера (X5, A6)
        // Готує значення для CSV: якщо в ньому є роздільник, лапки чи перенос — бере в лапки
        static string Escape(string value)//Escape: підготувати значення для CSV
        {
            if (value == null) return "";
            bool needQuotes = value.Contains(Separator)
                || value.Contains("\"")
                || value.Contains("\n");
            if (!needQuotes) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";   // СПЕРШУ подвоюємо лапки, ПОТІМ огортаємо
        }

        // Експорт усіх авто в cars.csv: заголовок + один рядок на авто
        static void ExportCsv()//експорт усіх авто в cars.csv
        {
            string path = PathTo("cars.csv");
            string[] lines = new string[count + 1];               // +1 — рядок під заголовок
            lines[0] = string.Join(Separator,
                "Номер", "VIN", "Марка", "Модель", "Рік", "Пробіг", "Колір", "Ціна", "Продано");
            for (int i = 0; i < count; i++)
            {
                lines[i + 1] = string.Join(Separator,
                    ids[i].ToString(),
                    Escape(vins[i]),
                    Escape(brands[i]),
                    Escape(ModelName(modelCodes[i])),             // назва моделі, а не код — щоб людині було зрозуміло
                    years[i].ToString(),
                    mileages[i].ToString(),
                    Escape(colors[i]),
                    prices[i].ToString("F2", CultureInfo.InvariantCulture),   // з крапкою
                    sold[i] ? "так" : "ні");
            }
            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Вивантажено авто: {count}");
                Console.WriteLine($"Файл: {path}");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на запис у цю папку або файл лише для читання.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося записати: {e.Message}");
                Console.WriteLine("Можливо, файл відкритий в Excel — закрийте його і спробуйте ще раз.");
            }
        }
        // Ділить рядок CSV на поля з урахуванням лапок: кома всередині "..." — не роздільник
        static string[] SplitCsvLine(string line)//розділяє рядок CSV на поля
        {
            // перший прохід — рахуємо, скільки полів, щоб створити масив потрібного розміру
            int fields = 1;
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == '"') inQuotes = !inQuotes;
                else if (line[i] == Separator && !inQuotes) fields++;
            }

            // другий прохід — збираємо поля
            string[] parts = new string[fields];
            int k = 0;
            string current = "";
            inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current += '"';                    // "" всередині лапок — це одна лапка
                        i++;
                    }
                    else inQuotes = !inQuotes;             // відкрили або закрили лапки
                }
                else if (c == Separator && !inQuotes)
                {
                    parts[k] = current;                    // поле закінчилось
                    k++;
                    current = "";
                }
                else current += c;
            }
            parts[k] = current;                            // останнє поле
            return parts;
        }

        // Читає файл. Кожен виняток — окремою гілкою зі своїм повідомленням. Повертає null, якщо не вдалося
        static string[] ReadCsvLines(string path)//читає файл CSV
        {
            try
            {
                return File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)                  // конкретні винятки — ПЕРЕД IOException
            {
                Console.WriteLine($"Файл не знайдено: {path}");
                Console.WriteLine("Спершу зробіть експорт або покладіть файл cars.csv у папку програми.");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Папку з файлом не знайдено.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на читання цього файлу.");
            }
            catch (IOException e)                          // загальніший — останнім
            {
                Console.WriteLine($"Файл зайнятий іншою програмою: {e.Message}");
                Console.WriteLine("Можливо, він відкритий в Excel — закрийте його.");
            }
            return null;
        }
        // Імпорт із cars.csv: користувач обирає «додати» чи «замінити»; битий рядок пропускаємо і пояснюємо чому
        static void ImportCsv()//імпорт із cars.csv
        {
            Console.WriteLine("1 — додати прочитане до наявних авто");
            Console.WriteLine("2 — замінити ним усе сховище");
            bool replace = ReadInt("Режим імпорту: ", 1, 2) == 2;

            string[] lines = ReadCsvLines(PathTo("cars.csv"));
            if (lines == null) return;                     // файл не прочитано — сховище НЕ чіпаємо

            if (replace)
            {
                count = 0;                                 // чистимо тільки ПІСЛЯ того, як файл успішно прочитано
                nextId = 1;
            }

            string[] rejected = new string[lines.Length];  // причини відкинутих рядків
            int rejectedCount = 0;
            int read = 0, accepted = 0, overflow = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                int number = i + 1;                        // номер рядка у файлі — для звіту
                if (lines[i].Trim().Length == 0) continue; // порожні рядки пропускаємо
                string[] parts = SplitCsvLine(lines[i]);
                if (i == 0 && !int.TryParse(parts[0], out _)) continue;   // перше поле не число — це заголовок

                read++;
                if (parts.Length != 9)
                {
                    rejected[rejectedCount++] = $"рядок {number}: полів {parts.Length} замість 9";
                    continue;
                }

                string vin = parts[1].Trim().ToUpper();
                string brand = Normalize(parts[2]);
                string model = Normalize(parts[3]);
                string color = Normalize(parts[6]);
                string soldText = parts[8].Trim().ToLower();
                bool okYear = int.TryParse(parts[4], out int year);
                bool okMileage = int.TryParse(parts[5], out int mileage);
                bool okPrice = double.TryParse(parts[7], NumberStyles.Float, CultureInfo.InvariantCulture, out double price);
                int modelIndex = FindModelByName(model);

                string reason = "";                        // порожньо — рядок добрий
                if (!LooksLikeVin(vin)) reason = $"VIN «{vin}» некоректний";
                else if (!LooksLikeName(brand)) reason = $"марка «{brand}» некоректна";
                else if (modelIndex == -1) reason = $"моделі «{model}» немає в довіднику";
                else if (!okYear) reason = $"«{parts[4]}» не є числом (рік)";
                else if (year < 1950 || year > 2026) reason = $"рік {year} поза межами 1950–2026";
                else if (!okMileage || mileage < 0) reason = $"пробіг «{parts[5]}» некоректний";
                else if (!LooksLikeName(color)) reason = $"колір «{color}» некоректний";
                else if (!okPrice || price <= 0) reason = $"ціна «{parts[7]}» некоректна";
                else if (soldText != "так" && soldText != "ні") reason = $"«{parts[8]}» — має бути так/ні";

                if (reason != "")
                {
                    rejected[rejectedCount++] = $"рядок {number}: {reason}";
                    continue;
                }
                if (count == Capacity)                     // сховище повне — рахуємо, скільки не влізло
                {
                    overflow++;
                    continue;
                }
                SaveCar(vin, brand, modelIds[modelIndex], year, mileage, color, price, soldText == "так");
                accepted++;
            }

            // звіт про імпорт
            Console.WriteLine();
            Console.WriteLine($"Прочитано рядків: {read}");
            Console.WriteLine($"Прийнято:         {accepted}");
            Console.WriteLine($"Відкинуто:        {rejectedCount}");
            for (int i = 0; i < rejectedCount; i++)
            {
                Console.WriteLine($"  {rejected[i]}");
            }
            if (overflow > 0)
                Console.WriteLine($"Не вмістилося (сховище заповнене, місткість {Capacity}): {overflow}");
            Console.WriteLine($"Усього авто в сховищі: {count}");
        }

        // Пункт 9: підменю CSV
        static void CsvMenu()
        {
            if (!CheckAdmin()) return;
            Console.WriteLine("1 — експорт у CSV");
            Console.WriteLine("2 — імпорт із CSV");
            int action = ReadInt("Дія: ", 1, 2);
            Console.WriteLine();
            if (action == 1) ExportCsv();
            else ImportCsv();
        }
        static bool LooksLikeModel(string value)// схоже на назву моделі
        {
            int letters = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetter(c)) letters++;
                else if (!char.IsDigit(c) && c != ' ' && c != '-') return false;
            }
            return letters >= 1;
        }

        // VIN: рівно 17 символів, тільки латинські літери A–Z і цифри
        static bool LooksLikeVin(string value)// схоже на VIN
        {
            if (value.Length != 17) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = char.ToUpper(value[i]);
                if (!(c >= 'A' && c <= 'Z') && !char.IsDigit(c)) return false;
            }
            return true;
        }

        // Читає марку або колір, перепитує, поки не буде правильно
        static string ReadName(string prompt)
        {
            while (true)
            {
                string value = ReadText(prompt);                     // ReadText вже робить Normalize
                if (value.Length > 30)
                    Console.WriteLine("Помилка: не більше 30 символів.");
                else if (!LooksLikeName(value))
                    Console.WriteLine("Помилка: тільки літери, пробіл, дефіс, апостроф; щонайменше 2 літери.");
                else
                    return value;
            }
        }
        // Додає новий автомобіль: збирає поля з перевіркою, номер призначає програма
        static void AddCar()
        {
            if (!CheckAdmin()) return;
            if (count == Capacity)                         // перевірка ДО запису

            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }
            if (ActiveModelCount() == 0)
            {
                Console.WriteLine("У довіднику немає активних моделей. Спочатку додайте модель (пункт 15).");
                return;
            }
            string vin = ReadText("VIN (17 символів): ");
            while (!LooksLikeVin(vin))
            {
                Console.WriteLine("Помилка: VIN — рівно 17 латинських літер і цифр.");
                vin = ReadText("VIN (17 символів): ");
            }
            string brand = ReadName("Марка: ");
            int modelCode = PickModel();
            int year = ReadInt("Рік випуску (1950–2026): ", 1950, 2026);
            int mileage = ReadInt("Пробіг, км (0–1000000): ", 0, 1000000);
            string color = ReadName("Колір: ");
            double price = ReadDouble("Ціна, грн: ", 1, 100000000);
            bool isSold = ReadYesNo("Чи проданий (так/ні): ");
            // 2) записуємо в масиви
            SaveCar(vin, brand, modelCode, year, mileage, color, price, isSold);

            Console.WriteLine($"Додано авто №{ids[count - 1]}.");   // count уже збільшили, тому -1
        }

        // Записує одне авто в усі масиви під індексом count. Єдине місце, де заповнюються масиви
        static void SaveCar(string vin, string brand, int modelCode, int year, int mileage, string color, double price, bool isSold)
        {

            ids[count] = nextId;
            vins[count] = vin.ToUpper();
            brands[count] = brand;
            modelCodes[count] = modelCode;
            years[count] = year;
            mileages[count] = mileage;
            colors[count] = color;
            prices[count] = price;
            sold[count] = isSold;

            count++;                 // тільки ПІСЛЯ присвоєнь
            nextId++;
            hasChanges = true;
        }
        // Виводить усі авто таблицею з вирівняними стовпцями
        static void ShowAllCars()
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }
            ShowTableTop();
            for (int i = 0; i < count; i++)                 // до count, а не до Capacity
            {
                PrintCar(i);
            }
            Console.WriteLine(new string('-', 95));
            Console.WriteLine($"Записів: {count}.");
            ShowResultByBrand();
        }
        // Заповнює сховище 6 готовими записами без запитань
        static void AddTestCars()
        {
            if (!CheckAdmin()) return;
            if (count + 6 > Capacity)
            {
                Console.WriteLine("Недостатньо місця для тестових записів.");
                return;
            }
            SaveCar("WBA3A5C51CF256985", "BMW", GetModelCode("X5"), 2019, 85000, "чорний", 950000, true);
            SaveCar("WAUZZZ4G7EN123456", "Audi", GetModelCode("A6"), 2017, 120000, "сірий", 780000, false);
            SaveCar("JTDBR32E720045678", "Toyota", GetModelCode("Camry"), 2021, 40000, "білий", 1150000, false);
            SaveCar("TMBJJ7NE8L0123456", "Skoda", GetModelCode("Octavia"), 2020, 65000, "синій", 690000, true);
            SaveCar("VF1RFB00X67123456", "Renault", GetModelCode("Megane"), 2016, 150000, "червоний", 420000, false);
            SaveCar("WBAJA7C50KB654321", "BMW", GetModelCode("M5"), 2022, 25000, "білий", 1650000, true);

            Console.WriteLine($"Додано 6 тестових записів. Усього записів: {count}.");
        }
        // Середня ціна авто заданої марки. Якщо таких авто немає — 0 (без ділення на нуль)
        static double AveragePriceByBrand(string[] brands, double[] prices, int count, string brand)//середня ціна авто за марки
        {
            double sum = 0;
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                if (brands[i].ToLower() == brand.ToLower())   // порівнюємо без урахування регістру
                {
                    sum += prices[i];
                    n++;
                }
            }
            return n > 0 ? sum / n : 0;
        }
        // Кількість проданих авто
        static int CountSellCars(bool[] sold, int count)//пораховує кількість проданих авто
        {
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                if (sold[i]) n++;
            }
            return n;
        }
        // Виводить підсумки під таблицею: середня ціна за марками та кількість проданих
        static void ShowResultByBrand()
        {
            Console.WriteLine("Середня ціна за марками:");
            for (int i = 0; i < count; i++)
            {
                bool seenBefore = false;                       // чи зустрічалась ця марка раніше
                for (int j = 0; j < i; j++)
                {
                    if (brands[j].ToLower() == brands[i].ToLower())
                    {
                        seenBefore = true;
                        break;                                 // break у циклі for — вихід із циклу
                    }
                }
                if (!seenBefore)
                {
                    double avg = AveragePriceByBrand(brands, prices, count, brands[i]);
                    Console.WriteLine($"  {FitText(brands[i], 11)} {avg,15:F2} грн");
                }
            }
            Console.WriteLine($"Продано авто: {CountSellCars(sold, count)} з {count}.");
        }
        // Читає відповідь «так/ні», повертає true або false
        static bool ReadYesNo(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();
                if (input != null)
                {
                    input = input.Trim().ToLower();
                    if (input.StartsWith("т") || input.StartsWith("д") || input.StartsWith("y")) return true;    // так / да / yes
                    if (input.StartsWith("н") || input.StartsWith("n")) return false;                            // ні / нет / no
                }
                Console.WriteLine("Помилка: введіть «так» або «ні».");
            }
        }
        // Шапка таблиці авто
        static void ShowTableTop()//шапка таблиці авто
        {
            Console.WriteLine($"{"№",4} {"VIN",-18}{"Марка",-12}{"Модель",-10}{"Рік",6}{"Пробіг",9}  {"Колір",-10}{"Ціна, грн",13}{"Продано",9}");
            Console.WriteLine(new string('-', 95));
        }

        // Один рядок таблиці — авто з індексом i
        static void PrintCar(int i)
        {
            string mark = sold[i] ? "так" : "ні";
            Console.WriteLine($"{ids[i],4} {FitText(vins[i], 17)} {FitText(brands[i], 11)} {FitText(ModelName(modelCodes[i]), 9)} {years[i],6}{mileages[i],9}  {FitText(colors[i], 9)} {prices[i],13:F2}{mark,9}");
        }
        // Пошук за частиною марки: виводить усі збіги таблицею й кількість знайденого
        // Пошук за частиною марки: без урахування регістру й зайвих пробілів
        static void SearchByBrand()//шукати авто за маркою
        {
            Console.Write("Частина назви марки: ");
            string query = Normalize(Console.ReadLine());   // запит нормалізуємо ТАК САМО, як збережені значення

            if (query.Length == 0)
            {
                Console.WriteLine("Нічого шукати.");
                return;
            }

            int found = 0;                                  // лічильник збігів — до циклу
            for (int i = 0; i < count; i++)
            {
                // IndexOf повертає позицію знайденого тексту або -1; OrdinalIgnoreCase — не зважати на великі/малі літери
                if (brands[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (found == 0) ShowTableTop();         // шапку друкуємо тільки при першому збігу
                    PrintCar(i);
                    found++;
                }
            }

            if (found == 0)
                Console.WriteLine($"За запитом «{query}» нічого не знайдено.");
            else
                Console.WriteLine($"Знайдено: {found}.");
        }
        // Чи підходить значення під запит: будь-де (IndexOf) або тільки з початку (StartsWith)
        static bool HasText(string value, string query, bool fromStart)//перевіряє чи підходить значення під запит
        {
            if (fromStart) return value.StartsWith(query, StringComparison.OrdinalIgnoreCase);
            return value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Пошук одразу по всіх текстових полях; показує, в якому полі знайшлося
        static void SearchAllFields()// шукати по всіх полях
        {
            Console.Write("Що шукати (VIN, марка, модель, колір): ");
            string query = Normalize(Console.ReadLine());
            if (query.Length == 0)
            {
                Console.WriteLine("Нічого шукати.");
                return;
            }

            Console.WriteLine("1 — будь-де в значенні");
            Console.WriteLine("2 — тільки з початку значення");
            bool fromStart = ReadInt("Режим: ", 1, 2) == 2;
            Console.WriteLine();

            int found = 0;
            for (int i = 0; i < count; i++)
            {
                string where = "";                                   // сюди збираємо назви полів, де є збіг
                if (HasText(vins[i], query, fromStart)) where += "VIN, ";
                if (HasText(brands[i], query, fromStart)) where += "марка, ";
                if (HasText(ModelName(modelCodes[i]), query, fromStart)) where += "модель, ";
                if (HasText(colors[i], query, fromStart)) where += "колір, ";

                if (where.Length > 0)                                // знайшлося хоч в одному полі
                {
                    if (found == 0) ShowTableTop();
                    PrintCar(i);
                    Console.WriteLine($"       збіг у полі: {where.TrimEnd(',', ' ')}");   // прибираємо кому в кінці
                    found++;
                }
            }

            if (found == 0)
                Console.WriteLine($"За запитом «{query}» нічого не знайдено.");
            else
                Console.WriteLine($"Знайдено: {found}.");
        }
        // Пошук за діапазоном ціни; верхня межа не може бути меншою за нижню
        static void SearchByPrice()//шукати авто за ціною
        {
            double from = ReadDouble("Ціна від, грн: ", 0, 100000000);
            double to = ReadDouble("Ціна до, грн: ", 0, 100000000);
            while (to < from)
            {
                Console.WriteLine($"Помилка: верхня межа ({to}) менша за нижню ({from}).");
                to = ReadDouble("Ціна до, грн: ", 0, 100000000);
            }

            int found = 0;
            for (int i = 0; i < count; i++)
            {
                if (prices[i] >= from && prices[i] <= to)
                {
                    if (found == 0) ShowTableTop();
                    PrintCar(i);
                    found++;
                }
            }

            if (found == 0)
                Console.WriteLine($"Авто в діапазоні {from}–{to} грн не знайдено.");
            else
                Console.WriteLine($"Знайдено: {found}.");
        }
        // Пункт 3: вибір виду пошуку
        // Пункт 3: вибір виду пошуку
        // Пункт 3: вибір виду пошуку
        static void SearchCars()//шукати авто
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє, шукати нічого.");
                return;
            }
            Console.WriteLine("1 — за частиною марки");
            Console.WriteLine("2 — за діапазоном ціни");
            Console.WriteLine("3 — за всіма текстовими полями");
            int kind = ReadInt("Вид пошуку: ", 1, 3);
            Console.WriteLine();
            if (kind == 1) SearchByBrand();
            else if (kind == 2) SearchByPrice();
            else SearchAllFields();
        }
        // Повертає індекс запису з заданим номером або -1, якщо такого немає
        static int FindCarByNumber(int id)//знаходить авто за номером
        {
            for (int i = 0; i < count; i++)
            {
                if (ids[i] == id) return i;     // знайшли — виходимо одразу
            }
            return -1;                          // дійшли до кінця — немає
        }
        // Зміна текстового поля: порожній Enter лишає поточне значення
        // Зміна текстового поля: порожній Enter лишає поточне значення
        static string EditText(string prompt, string current)//зміна текстового поля
        {
            Console.Write($"{prompt} [{current}]: ");//PROMPT НАЗВА ПОЛЯ(МАРКА) CURRENT ПОТОЧНЕ ЗНАЧЕННЯ(BMW, AUDI, TOYOTA)
            string input = Normalize(Console.ReadLine());
            if (input.Length == 0) return current;
            return input;
        }

        // Зміна цілого поля: порожній Enter або помилка лишають поточне значення
        static int EditInt(string prompt, int current, int min, int max)
        {
            Console.Write($"{prompt} [{current}]: ");
            string input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) return current;
            if (int.TryParse(input, out int value) && value >= min && value <= max) return value;
            Console.WriteLine($"  Некоректне значення (потрібно {min}–{max}), лишаю {current}.");
            return current;
        }

        // Зміна дробового поля
        static double EditDouble(string prompt, double current, double min, double max)//зміна дробового поля
        {
            Console.Write($"{prompt} [{current}]: ");
            string input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) return current;
            if (double.TryParse(input, out double value) && value >= min && value <= max) return value;
            Console.WriteLine($"  Некоректне значення (потрібно {min}–{max}), лишаю {current}.");
            return current;
        }

        // Зміна поля так/ні
        static bool EditYesNo(string prompt, bool current)//зміна поля так/ні
        {
            Console.Write($"{prompt} [{(current ? "так" : "ні")}]: ");
            string input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) return current;
            input = input.Trim().ToLower();
            if (input.StartsWith("т") || input.StartsWith("y")) return true;
            if (input.StartsWith("н") || input.StartsWith("n")) return false;
            Console.WriteLine("  Некоректна відповідь, лишаю як було.");
            return current;
        }
        // Пункт 4: зміна запису за номером. Номер не редагується
        // Пункт 4: зміна запису за номером. Номер не редагується
        static void EditCar()//зміна авто
        {
            if (!CheckAdmin()) return;
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер авто: ", 1, int.MaxValue);
            int index = FindCarByNumber(id);
            if (index == -1)
            {
                Console.WriteLine($"Авто №{id} немає.");
                return;
            }

            Console.WriteLine($"Зміна авто №{id}. Порожній Enter — лишити як є.");

            string vin = EditText("VIN", vins[index]);
            if (LooksLikeVin(vin)) vins[index] = vin.ToUpper();
            else Console.WriteLine("  VIN — рівно 17 латинських літер і цифр, лишаю старий.");

            string brand = EditText("Марка", brands[index]);
            if (LooksLikeName(brand) && brand.Length <= 30) brands[index] = brand;
            else Console.WriteLine("  Марка — тільки літери, пробіл, дефіс, апостроф, лишаю стару.");

            if (ReadYesNo($"Змінити модель [{ModelName(modelCodes[index])}]? (так/ні): "))
            {
                modelCodes[index] = PickModel();
            }
            years[index] = EditInt("Рік випуску", years[index], 1950, 2026);
            mileages[index] = EditInt("Пробіг, км", mileages[index], 0, 1000000);

            string color = EditText("Колір", colors[index]);
            if (LooksLikeName(color) && color.Length <= 30) colors[index] = color;
            else Console.WriteLine("  Колір — тільки літери, пробіл, дефіс, апостроф, лишаю старий.");

            prices[index] = EditDouble("Ціна, грн", prices[index], 1, 100000000);
            sold[index] = EditYesNo("Чи проданий", sold[index]);

            Console.WriteLine($"Авто №{id} оновлено.");
            hasChanges = true;
        }
        // Пункт 5: видалення авто за номером зі зсувом усіх масивів і підтвердженням
        static void DeleteCar()
        {
            if (!CheckAdmin()) return;
            if (count == 0)                                    // перевірка 1: порожнє сховище

            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер авто для видалення: ", 1, int.MaxValue);
            int index = FindCarByNumber(id);
            if (index == -1)                                   // перевірка 2: немає такого номера
            {
                Console.WriteLine($"Авто №{id} немає.");
                return;
            }

            if (!ReadYesNo($"Видалити авто №{id} ({brands[index]}, {vins[index]})? (так/ні): "))
            {                                                  // перевірка 3: користувач передумав
                Console.WriteLine("Скасовано.");
                return;
            }

            // зсув: усе, що після index, переїжджає на одну позицію вліво — у ВСІХ масивах
            for (int i = index; i < count - 1; i++)            // до count - 1, бо беремо i + 1
            {
                ids[i] = ids[i + 1];
                vins[i] = vins[i + 1];
                brands[i] = brands[i + 1];
                modelCodes[i] = modelCodes[i + 1];
                years[i] = years[i + 1];
                mileages[i] = mileages[i + 1];
                colors[i] = colors[i + 1];
                prices[i] = prices[i + 1];
                sold[i] = sold[i + 1];
            }
            count--;                                           // останній запис тепер поза count
            hasChanges = true;

            Console.WriteLine($"Авто №{id} видалено. Лишилося записів: {count}.");
        }
        // Рахує всі підсумки за ОДИН прохід масиву. Нічого не виводить — результати через out
        static void CalculateTotals(out int total, out int soldCount, out double maxPrice, out int maxId,out double minPrice, out int minId,  out double avgPrice)
        {
            total = count;
            soldCount = 0;
            if (count == 0)                         // порожнє сховище: out-параметрам все одно треба значення
            {
                maxPrice = 0; maxId = -1;
                minPrice = 0; minId = -1;
                avgPrice = 0;
                return;
            }

            maxPrice = prices[0]; maxId = ids[0];   // max і min починаємо з ПЕРШОГО елемента, а не з нуля
            minPrice = prices[0]; minId = ids[0];
            double sum = 0;

            for (int i = 0; i < count; i++)         // один-єдиний цикл
            {
                sum += prices[i];
                if (sold[i]) soldCount++;
                if (prices[i] > maxPrice) { maxPrice = prices[i]; maxId = ids[i]; }
                if (prices[i] < minPrice) { minPrice = prices[i]; minId = ids[i]; }
            }

            avgPrice = sum / count;                 // count тут точно > 0
        }
        // Пункт 14: виводить підсумки, отримані з CalcTotals
        static void ShowTotals()//показує підсумки
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє — підсумків немає.");
                return;
            }

            CalculateTotals(out int total, out int soldCount,
                       out double maxPrice, out int maxId,
                       out double minPrice, out int minId,
                       out double avgPrice);

            Console.WriteLine($"Кількість записів:  {total}");
            Console.WriteLine($"Продано авто:       {soldCount} з {total}");
            Console.WriteLine($"Найдорожче авто:    №{maxId}, {maxPrice:F2} грн");
            Console.WriteLine($"Найдешевше авто:    №{minId}, {minPrice:F2} грн");
            Console.WriteLine($"Середня ціна:       {avgPrice:F2} грн");
        }
        // Індекс моделі з кодом id у довіднику або -1
        static int FindModelByCode(int id)
        {
            for (int i = 0; i < modelCount; i++)
            {
                if (modelIds[i] == id) return i;
            }
            return -1;
        }

        // Назва моделі за кодом; якщо коду немає — «(невідома)», а не падіння
        static string ModelName(int id)//назва моделі
        {
            int i = FindModelByCode(id);
            return i >= 0 ? modelNames[i] : "(невідома)";
        }

        // Індекс моделі за назвою без урахування регістру або -1
        static int FindModelByName(string name)// знайти модель за назвою
        {
            for (int i = 0; i < modelCount; i++)
            {
                if (modelNames[i].ToLower() == name.ToLower()) return i;
            }
            return -1;
        }

        // Записує нову модель у довідник. Єдине місце, де заповнюються масиви довідника
        static void SaveModel(string name)//зберігає модель
        {
            modelIds[modelCount] = nextModelId;
            modelNames[modelCount] = name;
            modelActive[modelCount] = true;
            modelCount++;
            nextModelId++;
            hasChanges = true;
        }

        // Додавання моделі з перевіркою на унікальність назви
        static void AddModel()
        {
            if (modelCount == ModelCapacity)
            {
                Console.WriteLine("Довідник заповнений.");
                return;
            }
            string name = ReadText("Назва моделі: ");
            if (!LooksLikeModel(name))//! (не)
            {
                Console.WriteLine("Помилка: назва моделі — літери, цифри, пробіл, дефіс; хоча б одна літера.");
                return;
            }
            if (FindModelByName(name) != -1)
            {
                Console.WriteLine($"Модель «{name}» вже є в довіднику.");
                return;
            }
            SaveModel(name);
            Console.WriteLine($"Додано модель №{modelIds[modelCount - 1]} «{name}».");
        }

        // Перегляд усіх позицій довідника з позначкою активності
        static void ShowModels()
        {
            if (modelCount == 0)
            {
                Console.WriteLine("Довідник моделей порожній.");
                return;
            }
            Console.WriteLine($"{"Код",4}  {"Модель",-15}{"Стан",-10}");
            Console.WriteLine(new string('-', 31));
            for (int i = 0; i < modelCount; i++)
            {
                string state = modelActive[i] ? "активна" : "вимкнена";
                Console.WriteLine($"{modelIds[i],4}  {modelNames[i],-15}{state,-10}");
            }
        }

        // Вимкнення/увімкнення моделі. Позицію НЕ видаляємо, щоб старі авто не втратили назву
        static void TurnOnOrOffModel()//вимкнути/увімкнути модель
        {
            if (modelCount == 0)
            {
                Console.WriteLine("Довідник моделей порожній.");
                return;
            }
            ShowModels();
            int id = ReadInt("Код моделі: ", 1, int.MaxValue);
            int i = FindModelByCode(id);
            if (i == -1)
            {
                Console.WriteLine($"Моделі з кодом {id} немає.");
                return;
            }
            modelActive[i] = !modelActive[i];           // ! — перемикає true ↔ false
            hasChanges = true;
            Console.WriteLine($"Модель «{modelNames[i]}» тепер {(modelActive[i] ? "активна" : "вимкнена")}.");
        }

        // Пункт 15: підменю довідника
        static void ManageModels()// керування моделей
        {
            if (!CheckAdmin()) return;
            Console.WriteLine("1 — показати довідник");
            Console.WriteLine("2 — додати модель");
            Console.WriteLine("3 — вимкнути / увімкнути модель");
            int action = ReadInt("Дія: ", 1, 3);
            Console.WriteLine();
            if (action == 1) ShowModels();
            else if (action == 2) AddModel();
            else TurnOnOrOffModel();
        }
        // Скільки активних моделей у довіднику
        static int ActiveModelCount()
        {
            int n = 0;
            for (int i = 0; i < modelCount; i++)
            {
                if (modelActive[i]) n++;
            }
            return n;
        }

        // Показує активні моделі й повертає код обраної. Вимкнені не пропонуються
        static int PickModel()// вибрати модель
        {
            Console.WriteLine("Доступні моделі:");
            for (int i = 0; i < modelCount; i++)
            {
                if (modelActive[i]) Console.WriteLine($"  {modelIds[i],3} — {modelNames[i]}");
            }
            while (true)
            {
                int id = ReadInt("Код моделі зі списку: ", 1, int.MaxValue);
                int i = FindModelByCode(id);
                if (i == -1) Console.WriteLine("Помилка: такої моделі немає в довіднику.");
                else if (!modelActive[i]) Console.WriteLine($"Помилка: модель «{modelNames[i]}» вимкнена.");
                else return id;
            }
        }

        // Код моделі за назвою; якщо такої немає — додає в довідник (для тестових записів)
        static int GetModelCode(string name)// отримати код моделей
        {
            int i = FindModelByName(name);
            if (i == -1)
            {
                SaveModel(name);

                i = modelCount - 1;
            }
            
            return modelIds[i];
        }
        // Пункт 6: виводить зведену таблицю
        // Пункт 6: зведена таблиця з підсумками по краях і вибором режиму
        static void ShowTableModel()// показує таблицю моделей
        {
            if (modelCount == 0) { Console.WriteLine("Довідник моделей порожній."); return; }
            if (count == 0) { Console.WriteLine("Записів поки немає."); return; }

            Console.WriteLine("1 — кількість авто");
            Console.WriteLine("2 — сума цін, грн");
            bool sumPrices = ReadInt("Режим таблиці: ", 1, 2) == 2;

            Console.WriteLine();

            double[,] grid = BuildGrid(sumPrices);//сітка
            int rows = grid.GetLength(0);//рядки
            int cols = grid.GetLength(1);//стовпці
            int w = sumPrices ? 13 : 9;                       // ширина стовпця: для сум потрібно більше
            string fmt = sumPrices ? "F2" : "F0";             // для кількості — без копійок

            Console.WriteLine(sumPrices ? "Сума цін, грн: модель × рік випуску" : "Кількість авто: модель × рік випуску");
            Console.Write($"{"Модель",-12}");
            for (int j = 0; j < cols; j++) Console.Write(yearGroups[j].PadLeft(w));
            Console.WriteLine("Разом".PadLeft(w + 2));
            Console.WriteLine(new string('-', 12 + w * cols + w + 2));

            double[] colTotals = new double[cols];            // підсумки стовпців — зовні, накопичуються через усю таблицю
            double sumOfRowTotals = 0;                        // сума підсумків рядків — для перевірки

            for (int i = 0; i < rows; i++)
            {
                double rowTotal = 0;                          // підсумок рядка — ВСЕРЕДИНІ зовнішнього циклуу
                Console.Write($"{FitText(modelNames[i], 11)} ");   // FitText — як у таблиці авто
                for (int j = 0; j < cols; j++)
                {
                    Console.Write(grid[i, j].ToString(fmt).PadLeft(w));
                    rowTotal += grid[i, j];
                    colTotals[j] += grid[i, j];
                }
                Console.WriteLine(rowTotal.ToString(fmt).PadLeft(w + 2));
                sumOfRowTotals += rowTotal;
            }

            Console.WriteLine(new string('-', 12 + w * cols + w + 2));
            Console.Write($"{"Разом",-12}");
            double sumOfColTotals = 0;
            for (int j = 0; j < cols; j++)
            {
                Console.Write(colTotals[j].ToString(fmt).PadLeft(w));
                sumOfColTotals += colTotals[j];
            }
            Console.WriteLine(sumOfColTotals.ToString(fmt).PadLeft(w + 2));   // загальний підсумок у куті

            // перевірка правильності обходу
            Console.WriteLine();
            Console.WriteLine($"Сума підсумків рядків:   {sumOfRowTotals.ToString(fmt)}");
            Console.WriteLine($"Сума підсумків стовпців: {sumOfColTotals.ToString(fmt)}");
            Console.WriteLine(Math.Abs(sumOfRowTotals - sumOfColTotals) < 1e-6 ? "Перевірка: суми збіглися ✓" : "Перевірка: суми НЕ збіглися — помилка в обході!");
        }
    }
}
