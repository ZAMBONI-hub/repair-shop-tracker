// Подключаем System — базовые классы .NET (Console, DateTime и т.д.)
using System;
// Подключаем System.Collections.Generic — обобщённые коллекции (List<T>)
using System.Collections.Generic;
// Подключаем System.IO — работа с файлами и путями
using System.IO;
// Подключаем System.Linq — запросы Where, FirstOrDefault, GroupBy
using System.Linq;
// Подключаем Newtonsoft.Json — сериализация в JSON
using Newtonsoft.Json;
// Подключаем Newtonsoft.Json.Converters — конвертеры (enum как строка)
using Newtonsoft.Json.Converters;

// Пространство имён нашего приложения
namespace RepairShopApp
{
    // ============================================================
    // ПЕРЕЧИСЛЕНИЕ СТАТУСОВ РЕМОНТА
    // ============================================================

    // Перечисление статусов — именованные константы вместо строк
    public enum RepairStatus
    {
        // Статус №1: техника только принята в сервис
        Принята = 1,
        // Статус №2: мастер приступил к ремонту
        ВРемонт = 2,
        // Статус №3: ремонт завершён
        Готова = 3,
        // Статус №4: клиент забрал технику
        Выдана = 4,
        // Статус №5: клиент отказался от ремонта
        Отказ = 5
    }

    // ============================================================
    // МОДЕЛЬ ДАННЫХ — ЗАЯВКА НА РЕМОНТ
    // ============================================================

    // Класс одной заявки; при сериализации сохраняется со всеми свойствами
    public class RepairItem
    {
        // Уникальный номер заявки
        public int Id { get; set; }

        // Тип техники (ноутбук, телефон...)
        public string DeviceType { get; set; }

        // Модель/производитель
        public string Model { get; set; }

        // Серийный номер устройства
        public string SerialNumber { get; set; }

        // Описание неисправности
        public string Problem { get; set; }

        // ФИО клиента
        public string ClientName { get; set; }

        // Телефон клиента
        public string ClientPhone { get; set; }

        // Мастер-исполнитель (кто выполняет ремонт)
        public string Master { get; set; }

        // Дата приёма техники
        public DateTime AcceptDate { get; set; }

        // Статус заявки; StringEnum сохранит его в JSON текстом, а не числом
        [JsonConverter(typeof(StringEnumConverter))]
        public RepairStatus Status { get; set; }

        // Предварительная стоимость ремонта
        public decimal Price { get; set; }

        // Комментарий мастера
        public string Comment { get; set; }
    }

    // ============================================================
    // РЕПОЗИТОРИЙ — ХРАНИЛИЩЕ ЗАЯВОК С СОХРАНЕНИЕМ В JSON
    // ============================================================

    // Класс-хранилище: список в памяти + синхронизация с JSON-файлом
    public class RepairRepository
    {
        // Полный путь к JSON-файлу: папка exe + имя файла
        private readonly string _filePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "repairs.json");

        // Настройки сериализации (создаём один раз)
        private readonly JsonSerializerSettings _jsonSettings = new JsonSerializerSettings
        {
            // Человекочитаемый формат JSON с отступами
            Formatting = Formatting.Indented,
            // Даты сохраняются в международном формате ISO 8601
            DateFormatString = "yyyy-MM-ddTHH:mm:ss"
        };

        // Приватный список всех заявок (аналог таблицы БД)
        private readonly List<RepairItem> _items = new List<RepairItem>();

        // Счётчик уникальных номеров заявок
        private int _nextId = 1;

        // Конструктор: вызывается при создании объекта класса
        public RepairRepository()
        {
            // Сразу загружаем ранее сохранённые заявки из файла
            Load();
        }

        // Загружает заявки из JSON-файла в память (при старте программы)
        private void Load()
        {
            // Если файла ещё нет (первый запуск) — выходим, список пуст
            if (!File.Exists(_filePath)) return;

            try
            {
                // Читаем весь текст JSON-файла в строку
                string json = File.ReadAllText(_filePath);
                // Десериализуем JSON во временный список объектов
                var loaded = JsonConvert.DeserializeObject<List<RepairItem>>(json)
                             ?? new List<RepairItem>();

                // Очищаем текущий список (без присвоения — так readonly разрешает)
                _items.Clear();
                // Добавляем все загруженные заявки в существующий список
                _items.AddRange(loaded);

                // Следующий номер = максимальный существующий Id + 1
                _nextId = _items.Count > 0 ? _items.Max(x => x.Id) + 1 : 1;
            }
            catch (Exception ex)
            {
                // Файл повреждён — очищаем список и начинаем с нуля
                Console.WriteLine("Ошибка загрузки файла данных: " + ex.Message);
                // Очищаем существующий список вместо присвоения нового
                _items.Clear();
                // Сбрасываем счётчик номеров на 1
                _nextId = 1;
            }
        }

        // Сохраняет все заявки из памяти в JSON-файл + резервную копию
        private void Save()
        {
            try
            {
                // Если файл уже существует — делаем его резервную копию
                if (File.Exists(_filePath))
                    // Копируем текущий файл в .bak (перезаписывая старый бэкап)
                    File.Copy(_filePath, _filePath + ".bak", true);

                // Сериализуем список заявок в строку JSON
                string json = JsonConvert.SerializeObject(_items, _jsonSettings);
                // Записываем строку в файл (перезаписывая старое)
                File.WriteAllText(_filePath, json);
            }
            catch (Exception ex)
            {
                // Ошибка записи — сообщаем
                Console.WriteLine("Ошибка сохранения файла данных: " + ex.Message);
            }
        }

        // Добавляет заявку и сразу сохраняет файл
        public void Add(RepairItem item)
        {
            // Присваиваем уникальный номер и увеличиваем счётчик
            item.Id = _nextId++;
            // Добавляем заявку в список в памяти
            _items.Add(item);
            // Записываем изменения на диск
            Save();
        }

        // Возвращает копию списка всех заявок
        public List<RepairItem> GetAll() => _items.ToList();

        // Ищет заявку по номеру; null, если не найдена
        public RepairItem GetById(int id) => _items.FirstOrDefault(x => x.Id == id);

        // Универсальный поиск по всем полям (тип, модель, серийник, клиент, мастер)
        public List<RepairItem> Search(string term)
        {
            // LINQ-фильтрация списка по искомому слову без учёта регистра
            return _items.Where(x =>
                x.ClientName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                x.Model.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                x.SerialNumber.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                x.DeviceType.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                // Проверяем мастера (null-защита для старых записей без поля)
                (x.Master ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
            ).ToList();
        }

        // Поиск по фамилии (или любому слову из ФИО) клиента
        public List<RepairItem> SearchByClientName(string surname)
        {
            // Фильтруем заявки по вхождению слова в ФИО (без учёта регистра)
            return _items.Where(x =>
                x.ClientName.IndexOf(surname, StringComparison.OrdinalIgnoreCase) >= 0
            ).ToList();
        }

        // Поиск по мастеру-исполнителю (частичное совпадение, без учёта регистра)
        public List<RepairItem> SearchByMaster(string master)
        {
            // Фильтруем заявки по вхождению строки в имя мастера
            return _items.Where(x =>
                (x.Master ?? "").IndexOf(master, StringComparison.OrdinalIgnoreCase) >= 0
            ).ToList();
        }

        // Поиск по серийному номеру (частичное совпадение, без учёта регистра)
        public List<RepairItem> SearchBySerial(string serial)
        {
            // Фильтруем заявки по вхождению строки в серийный номер
            return _items.Where(x =>
                x.SerialNumber.IndexOf(serial, StringComparison.OrdinalIgnoreCase) >= 0
            ).ToList();
        }

        // Поиск заявок по статусу ремонта
        public List<RepairItem> SearchByStatus(RepairStatus status)
        {
            // Оставляем только заявки с указанным статусом
            return _items.Where(x => x.Status == status).ToList();
        }

        // Сохраняет текущее состояние всех заявок на диск
        public void Flush() => Save();

        // Удаляет заявку по номеру; true при успехе
        public bool Delete(int id)
        {
            // Находим заявку по номеру
            var item = GetById(id);
            // Если не нашли — возвращаем false
            if (item == null) return false;
            // Удаляем из списка в памяти
            bool removed = _items.Remove(item);
            // Если удаление прошло — сохраняем изменения в JSON-файл
            if (removed) Save();
            // Возвращаем результат удаления
            return removed;
        }

        // Очищает все заявки и сохраняет пустой список в файл
        public void ClearAll()
        {
            // Очищаем список в памяти (без замены — readonly позволяет)
            _items.Clear();
            // Сбрасываем счётчик номеров на 1
            _nextId = 1;
            // Сохраняем пустой список в JSON-файл
            Save();
        }
    }

    // ============================================================
    // ГЛАВНЫЙ КЛАСС ПРОГРАММЫ — МЕНЮ И ИНТЕРФЕЙС
    // ============================================================

    class Program
    {
        // Единое хранилище заявок для всей программы
        private static readonly RepairRepository repo = new RepairRepository();

        // Точка входа консольного приложения
        static void Main(string[] args)
        {
            // Бесконечный цикл меню, пока пользователь не выберет выход
            while (true)
            {
                // Печатаем меню на экран
                PrintMenu();
                // Читаем выбор пользователя
                string choice = Console.ReadLine();

                // Выполняем действие по выбранному пункту
                switch (choice)
                {
                    // Пункт 1 — принять технику
                    case "1": AddItem(); break;
                    // Пункт 2 — все заявки
                    case "2": ShowAll(); break;
                    // Пункт 3 — сменить статус
                    case "3": ChangeStatus(); break;
                    // Пункт 4 — поиск
                    case "4": SearchItems(); break;
                    // Пункт 5 — удалить заявку (одну или все)
                    case "5": DeleteItem(); break;
                    // Пункт 6 — статистика (общая + по мастерам)
                    case "6": Statistics(); break;
                    // Пункт 7 — полное редактирование по Id
                    case "7": EditItem(); break;
                    // Пункт 8 — быстрое редактирование телефона/неисправности
                    case "8": EditQuickFields(); break;
                    // Пункт 0 — выход из программы
                    case "0": return;
                    // Неверный ввод
                    default:
                        Console.WriteLine("Неверный пункт меню!");
                        break;
                }
            }
        }

        // Метод печатает главное меню
        static void PrintMenu()
        {
            // Отступ перед меню
            Console.WriteLine();
            // Заголовок меню
            Console.WriteLine("===== СЕРВИСНЫЙ ЦЕНТР: учёт техники на ремонте =====");
            // Пункт 1
            Console.WriteLine("1. Принять технику в ремонт");
            // Пункт 2
            Console.WriteLine("2. Показать все заявки");
            // Пункт 3
            Console.WriteLine("3. Изменить статус заявки");
            // Пункт 4
            Console.WriteLine("4. Поиск по заявкам");
            // Пункт 5
            Console.WriteLine("5. Удалить заявку (одну или все)");
            // Пункт 6
            Console.WriteLine("6. Статистика (общая и по мастерам)");
            // Пункт 7 — полное редактирование
            Console.WriteLine("7. Редактировать заявку по номеру");
            // Пункт 8 — быстрое редактирование
            Console.WriteLine("8. Изменить телефон клиента / неисправность");
            // Пункт 0
            Console.WriteLine("0. Выход");
            // Приглашение к вводу
            Console.Write("Выберите пункт: ");
        }

        // Безопасный ввод непустой строки
        static string Input(string prompt)
        {
            // Цикл, пока не введена непустая строка
            while (true)
            {
                // Печатаем подсказку
                Console.Write(prompt);
                // Читаем строку и обрезаем пробелы (null-безопасно)
                string s = Console.ReadLine()?.Trim();
                // Непустая строка — возвращаем её
                if (!string.IsNullOrEmpty(s)) return s;
                // Иначе — ошибка и повтор
                Console.WriteLine("Поле не может быть пустым!");
            }
        }

        // Безопасный ввод неотрицательного числа decimal
        static decimal InputDecimal(string prompt)
        {
            // Цикл, пока не введено корректное число
            while (true)
            {
                // Печатаем подсказку
                Console.Write(prompt);
                // Пытаемся разобрать строку в decimal
                if (decimal.TryParse(Console.ReadLine(), out decimal d) && d >= 0)
                    // Успех — возвращаем число
                    return d;
                // Иначе — ошибка и повтор
                Console.WriteLine("Введите неотрицательное число!");
            }
        }

        // Ввод с значением по умолчанию: Enter — вернуть текущее значение
        static string InputWithDefault(string prompt, string current)
        {
            // Печатаем подсказку и текущее значение в [скобках]
            Console.Write($"{prompt} [{current}]: ");
            // Читаем строку и обрезаем пробелы (null-безопасно)
            string s = Console.ReadLine()?.Trim();
            // Пустой ввод — старое значение; иначе — новое
            return string.IsNullOrEmpty(s) ? current : s;
        }

        // ============================================================
        // ПУНКТ 1: ПРИЁМ НОВОЙ ТЕХНИКИ
        // ============================================================

        static void AddItem()
        {
            // Заголовок раздела
            Console.WriteLine("\n--- Приём техники ---");

            // Создаём и заполняем объект новой заявки
            var item = new RepairItem
            {
                // Ввод типа техники
                DeviceType = Input("Тип техники (ноутбук, телефон...): "),
                // Ввод модели
                Model = Input("Модель: "),
                // Ввод серийного номера
                SerialNumber = Input("Серийный номер: "),
                // Ввод описания неисправности
                Problem = Input("Описание неисправности: "),
                // Ввод ФИО клиента
                ClientName = Input("ФИО клиента: "),
                // Ввод телефона клиента
                ClientPhone = Input("Телефон клиента: "),
                // Ввод мастера-исполнителя
                Master = Input("Исполнитель (мастер): "),
                // Дата приёма — текущий момент
                AcceptDate = DateTime.Now,
                // Начальный статус — "Принята"
                Status = RepairStatus.Принята,
                // Ввод предварительной стоимости
                Price = InputDecimal("Предварительная стоимость: "),
                // Комментарий мастера изначально пуст
                Comment = ""
            };

            // Сохраняем заявку (репозиторий присвоит номер и запишет в файл)
            repo.Add(item);

            // Сообщаем об успешном создании заявки
            Console.WriteLine($"\n✔ Заявка №{item.Id} создана и сохранена в файл!");
        }

        // ============================================================
        // ПУНКТ 2: ТАБЛИЦА ВСЕХ ЗАЯВОК
        // ============================================================

        static void ShowAll()
        {
            // Получаем все заявки из хранилища
            var items = repo.GetAll();

            // Пусто — сообщаем и выходим
            if (items.Count == 0)
            {
                // Сообщение об отсутствии заявок
                Console.WriteLine("\nЗаявок пока нет.");
                // Выход из метода
                return;
            }

            // Заголовок таблицы с шириной колонок (+ колонка "Исполнитель")
            Console.WriteLine("\n{0,-4} {1,-14} {2,-20} {3,-20} {4,-12} {5,-10} {6,-10} {7}",
                              "№", "Тип", "Модель", "Клиент", "Исполнитель", "Статус", "Цена", "Дата");
            // Разделительная линия из дефисов
            Console.WriteLine(new string('-', 105));

            // Печатаем каждую заявку строкой таблицы
            foreach (var i in items)
                Console.WriteLine("{0,-4} {1,-14} {2,-20} {3,-20} {4,-12} {5,-10} {6,-10} {7:dd.MM.yyyy}",
                                  i.Id, i.DeviceType, i.Model, i.ClientName,
                                  i.Master, i.Status, i.Price, i.AcceptDate);
        }

        // ============================================================
        // ПУНКТ 3: СМЕНА СТАТУСА ЗАЯВКИ ПО Id
        // ============================================================

        static void ChangeStatus()
        {
            // Приглашение к вводу номера заявки
            Console.Write("\nВведите номер заявки: ");
            // Пытаемся преобразовать ввод в целое число
            if (!int.TryParse(Console.ReadLine(), out int id))
            {
                // Некорректный ввод — сообщение об ошибке
                Console.WriteLine("Некорректный номер!");
                // Выход из метода
                return;
            }

            // Ищем заявку по номеру в хранилище
            var item = repo.GetById(id);
            // Если заявка не найдена — сообщаем и выходим
            if (item == null)
            {
                // Сообщение об отсутствии заявки
                Console.WriteLine("Заявка не найдена!");
                // Выход из метода
                return;
            }

            // Показываем краткую информацию о заявке (с исполнителем)
            Console.WriteLine($"\nЗаявка №{item.Id}: {item.DeviceType} {item.Model} — {item.ClientName}");
            // Показываем исполнителя
            Console.WriteLine($"Исполнитель: {item.Master ?? "(не назначен)"}");
            // Показываем текущий статус заявки
            Console.WriteLine($"Текущий статус: {item.Status}");
            // Заголовок списка доступных статусов
            Console.WriteLine("Выберите новый статус:");

            // Перебираем все значения перечисления RepairStatus
            foreach (RepairStatus s in Enum.GetValues(typeof(RepairStatus)))
                // Печатаем каждый статус в формате "  номер - имя"
                Console.WriteLine($"  {(int)s} - {s}");

            // Отдельная опция: сменить только комментарий
            Console.WriteLine("  0 - не менять статус, только комментарий");

            // Приглашение к вводу номера статуса
            Console.Write("Ваш выбор: ");
            // Пытаемся преобразовать ввод в целое число
            if (!int.TryParse(Console.ReadLine(), out int statusNum))
            {
                // Введено не число — сообщаем об ошибке
                Console.WriteLine("Некорректный ввод!");
                // Выход из метода
                return;
            }

            // Если выбран 0 — меняем только комментарий
            if (statusNum == 0)
            {
                // Приглашение к вводу комментария мастера
                Console.Write("Комментарий мастера: ");
                // Читаем строку комментария
                string cmt = Console.ReadLine();
                // Непустой комментарий — сохраняем его в заявку
                if (!string.IsNullOrEmpty(cmt)) item.Comment = cmt;
            }
            else
            {
                // Иначе — проверяем, существует ли статус с таким номером
                if (!Enum.IsDefined(typeof(RepairStatus), statusNum))
                {
                    // Статуса с таким номером нет — сообщение об ошибке
                    Console.WriteLine("Нет статуса с таким номером!");
                    // Выход из метода
                    return;
                }

                // Преобразуем номер в значение перечисления
                item.Status = (RepairStatus)statusNum;

                // Предлагаем обновить комментарий (Enter — пропустить)
                Console.Write("Комментарий мастера (Enter — оставить прежний): ");
                // Читаем строку комментария
                string cmt = Console.ReadLine();
                // Непустой комментарий — перезаписываем поле заявки
                if (!string.IsNullOrEmpty(cmt)) item.Comment = cmt;
            }

            // Записываем изменения в JSON-файл
            repo.Flush();

            // Сообщаем пользователю о результате
            Console.WriteLine($"✔ Заявка №{id} обновлена. Статус: {item.Status}, комментарий: \"{item.Comment}\".");
        }

        // ============================================================
        // ПУНКТ 4: ПОИСК (все поля / фамилия / серийник / статус / мастер)
        // ============================================================

        static void SearchItems()
        {
            // Заголовок раздела поиска
            Console.WriteLine("\n--- Поиск заявок ---");
            // Опция поиска по всем полям
            Console.WriteLine("1. По всем полям (тип, модель, серийник, клиент, мастер)");
            // Опция поиска по фамилии клиента
            Console.WriteLine("2. По фамилии клиента");
            // Опция поиска по серийному номеру
            Console.WriteLine("3. По серийному номеру");
            // Опция поиска по статусу ремонта
            Console.WriteLine("4. По статусу (все «В ремонте», «Готова» и т.д.)");
            // Опция поиска по мастеру-исполнителю
            Console.WriteLine("5. По мастеру-исполнителю");
            // Опция выхода из поиска
            Console.WriteLine("0. Назад");
            // Приглашение к вводу варианта поиска
            Console.Write("Ваш выбор: ");
            // Читаем выбранный вариант поиска
            string mode = Console.ReadLine();

            // Переменная для результатов поиска
            List<RepairItem> found = null;

            // Выполняем поиск по выбранному варианту
            switch (mode)
            {
                // Вариант 1: поиск по всем полям
                case "1":
                    // Запрашиваем слово для универсального поиска
                    string anyTerm = Input("Введите слово для поиска: ");
                    // Выполняем поиск по всем полям
                    found = repo.Search(anyTerm);
                    // Выходим из switch
                    break;

                // Вариант 2: поиск по фамилии клиента
                case "2":
                    // Запрашиваем фамилию (или любое слово из ФИО)
                    string surname = Input("Введите фамилию клиента: ");
                    // Выполняем поиск только по ФИО клиента
                    found = repo.SearchByClientName(surname);
                    // Выходим из switch
                    break;

                // Вариант 3: поиск по серийному номеру
                case "3":
                    // Запрашиваем серийный номер (можно частично)
                    string serial = Input("Введите серийный номер (можно часть): ");
                    // Выполняем поиск только по серийному номеру
                    found = repo.SearchBySerial(serial);
                    // Выходим из switch
                    break;

                // Вариант 4: поиск по статусу
                case "4":
                    // Показываем список доступных статусов
                    Console.WriteLine("Выберите статус:");
                    // Перебираем все значения перечисления RepairStatus
                    foreach (RepairStatus s in Enum.GetValues(typeof(RepairStatus)))
                        // Печатаем каждый статус в формате "  номер - имя"
                        Console.WriteLine($"  {(int)s} - {s}");
                    // Приглашение к вводу номера статуса
                    Console.Write("Ваш выбор: ");
                    // Читаем строку ввода и обрезаем пробелы
                    string stInput = Console.ReadLine()?.Trim();
                    // Пытаемся преобразовать ввод в число и проверить статус
                    if (!int.TryParse(stInput, out int stNum) ||
                        !Enum.IsDefined(typeof(RepairStatus), stNum))
                    {
                        // Некорректный ввод — сообщение об ошибке
                        Console.WriteLine("Некорректный номер статуса!");
                        // Выходим из метода поиска
                        return;
                    }
                    // Преобразуем номер в значение перечисления
                    RepairStatus status = (RepairStatus)stNum;
                    // Выполняем поиск заявок с выбранным статусом
                    found = repo.SearchByStatus(status);
                    // Сообщаем, по какому статусу выполнен поиск
                    Console.WriteLine($"Заявки со статусом \"{status}\":");
                    // Выходим из switch
                    break;

                // Вариант 5: поиск по мастеру
                case "5":
                    // Запрашиваем имя мастера (можно частично)
                    string masterName = Input("Введите имя мастера (можно часть): ");
                    // Выполняем поиск только по исполнителю
                    found = repo.SearchByMaster(masterName);
                    // Выходим из switch
                    break;

                // Вариант 0: возврат в главное меню
                case "0":
                    // Выходим из метода поиска
                    return;

                // Любой другой ввод
                default:
                    // Сообщаем о неверном варианте
                    Console.WriteLine("Неверный вариант!");
                    // Выходим из метода
                    return;
            }

            // Защита: если поиск не выполнен
            if (found == null) return;

            // Если ничего не найдено — сообщаем и выходим
            if (found.Count == 0)
            {
                // Сообщение «ничего не найдено»
                Console.WriteLine("Ничего не найдено.");
                // Выход из метода
                return;
            }

            // Печатаем количество найденных заявок
            Console.WriteLine($"\nНайдено заявок: {found.Count}");

            // Заголовок таблицы результатов
            Console.WriteLine("{0,-4} {1,-14} {2,-20} {3,-22} {4,-12} {5,-10} {6,-20} {7}",
                              "№", "Тип", "Модель", "Клиент", "Телефон", "Статус", "Серийник", "Неисправность");
            // Разделительная линия из дефисов
            Console.WriteLine(new string('-', 120));

            // Перебираем все найденные заявки
            foreach (var i in found)
                // Печатаем каждую заявку строкой таблицы
                Console.WriteLine("{0,-4} {1,-14} {2,-20} {3,-22} {4,-12} {5,-10} {6,-20} {7}",
                                  i.Id, i.DeviceType, i.Model, i.ClientName,
                                  i.ClientPhone, i.Status, i.SerialNumber, i.Problem);
        }

        // ============================================================
        // ПУНКТ 5: УДАЛЕНИЕ ЗАЯВОК (одной по Id или всех сразу)
        // ============================================================

        static void DeleteItem()
        {
            // Заголовок раздела
            Console.WriteLine("\n--- Удаление заявки ---");

            // Получаем все заявки, чтобы показать их перед удалением
            var all = repo.GetAll();

            // Если заявок вообще нет — сообщаем и выходим
            if (all.Count == 0)
            {
                // Сообщение об отсутствии заявок
                Console.WriteLine("Заявок пока нет — удалять нечего.");
                // Выход из метода
                return;
            }

            // === ЭТАП 1: показываем список всех заявок с их номерами ===

            // Заголовок списка
            Console.WriteLine("\nСписок всех заявок:");
            // Заголовок таблицы с шириной колонок
            Console.WriteLine("{0,-4} {1,-14} {2,-20} {3,-20} {4,-12} {5,-10} {6:-10} {7}",
                              "№", "Тип", "Модель", "Клиент", "Исполнитель", "Статус", "Цена", "Дата");
            // Разделительная линия из дефисов
            Console.WriteLine(new string('-', 105));

            // Перебираем все заявки и печатаем каждую строкой таблицы
            foreach (var i in all)
                Console.WriteLine("{0,-4} {1,-14} {2,-20} {3,-20} {4,-12} {5,-10} {6,-10} {7:dd.MM.yyyy}",
                                  i.Id, i.DeviceType, i.Model, i.ClientName,
                                  i.Master, i.Status, i.Price, i.AcceptDate);

            // === ЭТАП 2: подменю — что удаляем ===

            // Отступ перед подменю
            Console.WriteLine();
            // Опция удаления одной заявки по номеру
            Console.WriteLine("1. Удалить одну заявку по номеру");
            // Опция удаления ВСЕХ заявок сразу
            Console.WriteLine("2. Удалить ВСЕ заявки");
            // Опция отмены и возврата в главное меню
            Console.WriteLine("0. Отмена");
            // Приглашение к выбору
            Console.Write("Ваш выбор: ");
            // Читаем выбранный вариант и обрезаем пробелы
            string mode = Console.ReadLine()?.Trim();

            // Выполняем действие по выбору
            switch (mode)
            {
                // Вариант 1: удаление одной заявки по номеру
                case "1":
                    // Переходим к удалению одной заявки
                    DeleteOne();
                    // Выходим из switch
                    break;

                // Вариант 2: удаление всех заявок
                case "2":
                    // Переходим к удалению всех заявок
                    DeleteAll();
                    // Выходим из switch
                    break;

                // Любой другой ввод, включая "0" — отмена
                default:
                    // Сообщаем об отмене
                    Console.WriteLine("Отмена. Ничего не удалено.");
                    // Выход из метода
                    return;
            }
        }

        // УДАЛЕНИЕ ОДНОЙ ЗАЯВКИ ПО Id (с карточкой и подтверждением)
        static void DeleteOne()
        {
            // Приглашение к вводу номера удаляемой заявки
            Console.Write("\nВведите номер заявки для удаления: ");
            // Пытаемся преобразовать ввод в целое число
            if (!int.TryParse(Console.ReadLine(), out int id))
            {
                // Некорректный ввод — сообщение об ошибке
                Console.WriteLine("Некорректный номер!");
                // Выход из метода
                return;
            }

            // Ищем заявку по номеру в хранилище
            var item = repo.GetById(id);
            // Если заявка не найдена — сообщаем и выходим
            if (item == null)
            {
                // Сообщение об отсутствии заявки
                Console.WriteLine($"Заявка №{id} не найдена!");
                // Выход из метода
                return;
            }

            // Показываем полную карточку заявки перед удалением
            Console.WriteLine("\nВы собираетесь УДАЛИТЬ следующую заявку:");
            // Разделительная линия
            Console.WriteLine(new string('-', 60));
            // Печатаем тип техники
            Console.WriteLine($"  Тип:            {item.DeviceType}");
            // Печатаем модель
            Console.WriteLine($"  Модель:         {item.Model}");
            // Печатаем серийный номер
            Console.WriteLine($"  Серийный номер: {item.SerialNumber}");
            // Печатаем описание неисправности
            Console.WriteLine($"  Неисправность:  {item.Problem}");
            // Печатаем ФИО и телефон клиента
            Console.WriteLine($"  Клиент:         {item.ClientName} ({item.ClientPhone})");
            // Печатаем исполнителя
            Console.WriteLine($"  Исполнитель:    {item.Master ?? "(не назначен)"}");
            // Печатаем дату приёма
            Console.WriteLine($"  Принята:        {item.AcceptDate:dd.MM.yyyy}");
            // Печатаем текущий статус
            Console.WriteLine($"  Статус:         {item.Status}");
            // Печатаем стоимость ремонта
            Console.WriteLine($"  Стоимость:      {item.Price}");
            // Разделительная линия
            Console.WriteLine(new string('-', 60));

            // Предупреждение об необратимости
            Console.WriteLine("ВНИМАНИЕ: удаление необратимо! Данные будут стёрты из файла.");
            // Просим подтверждение
            Console.Write($"Точно удалить заявку №{id}? (y/n): ");
            // Читаем ответ, обрезаем пробелы и переводим в нижний регистр
            string answer = Console.ReadLine()?.Trim().ToLower();

            // Проверяем, входит ли ответ в список подтверждений
            bool confirmed = answer == "y" || answer == "yes" || answer == "д" || answer == "да";

            // Если не подтверждено — отмена удаления
            if (!confirmed)
            {
                // Сообщаем об отмене
                Console.WriteLine("✖ Отмена. Заявка НЕ удалена.");
                // Выход из метода
                return;
            }

            // Если заявка ещё в работе — предупреждаем дополнительно
            if (item.Status != RepairStatus.Выдана && item.Status != RepairStatus.Отказ)
            {
                // Предупреждение, что техника ещё в сервисе
                Console.WriteLine($"\n⚠ Статус заявки: \"{item.Status}\" — техника ещё у вас в сервисе!");
                // Просим повторное подтверждение
                Console.Write("Вы уверены, что хотите удалить активную заявку? (y/n): ");
                // Читаем и нормализуем ответ
                string answer2 = Console.ReadLine()?.Trim().ToLower();
                // Если снова не подтверждено — отмена
                if (answer2 != "y" && answer2 != "yes" && answer2 != "д" && answer2 != "да")
                {
                    // Сообщаем об отмене
                    Console.WriteLine("✖ Отмена. Заявка НЕ удалена.");
                    // Выход из метода
                    return;
                }
            }

            // Удаляем заявку из памяти и JSON-файла
            bool deleted = repo.Delete(id);

            // Проверяем результат удаления
            if (deleted)
            {
                // Успех — сообщаем, что именно удалено
                Console.WriteLine($"\n✔ Заявка №{id} ({item.DeviceType} {item.Model}, клиент {item.ClientName}) удалена.");
                // Печатаем, сколько заявок осталось
                Console.WriteLine($"  Осталось заявок: {repo.GetAll().Count}");
                // Подсказка, что файл обновлён
                Console.WriteLine("  JSON-файл обновлён.");
            }
            else
            {
                // Маловероятная ошибка
                Console.WriteLine("\nНе удалось удалить заявку (она уже не найдена).");
            }
        }

        // УДАЛЕНИЕ ВСЕХ ЗАЯВОК (с усиленным подтверждением)
        static void DeleteAll()
        {
            // Получаем все заявки, чтобы показать их количество
            var all = repo.GetAll();

            // Предупреждение с количеством удаляемых заявок
            Console.WriteLine($"\n⚠ ВНИМАНИЕ: будет удалено ВСЕХ заявок — {all.Count} шт.!");
            // Считаем количество активных заявок (техника ещё в сервисе)
            var active = all.Count(x => x.Status != RepairStatus.Выдана && x.Status != RepairStatus.Отказ);
            // Если есть активные заявки — отдельно предупреждаем о них
            if (active > 0)
                // Сообщаем, сколько активных заявок будет удалено
                Console.WriteLine($"⚠ Среди них АКТИВНЫХ заявок (техника ещё в сервисе): {active} шт.!");

            // Первое подтверждение
            Console.Write("\nВы точно хотите удалить ВСЕ заявки? (y/n): ");
            // Читаем и нормализуем ответ
            string answer = Console.ReadLine()?.Trim().ToLower();

            // Если не подтверждено — отмена
            if (answer != "y" && answer != "yes" && answer != "д" && answer != "да")
            {
                // Сообщаем об отмене
                Console.WriteLine("✖ Отмена. Ничего не удалено.");
                // Выход из метода
                return;
            }

            // Второе (финальное) подтверждение — защита от случайного нажатия
            Console.Write("Это действие необратимо! Введите слово ДА для подтверждения: ");
            // Читаем и нормализуем ответ
            string answer2 = Console.ReadLine()?.Trim().ToLower();

            // Требуем именно слово "да"
            if (answer2 != "да")
            {
                // Сообщаем об отмене
                Console.WriteLine("✖ Отмена. Ничего не удалено.");
                // Выход из метода
                return;
            }

            // Очищаем все заявки одним вызовом и сохраняем файл
            repo.ClearAll();

            // Сообщаем об успешном удалении всех заявок
            Console.WriteLine($"\n✔ Удалено заявок: {all.Count}. База пуста.");
            // Подсказка, что файл обновлён
            Console.WriteLine("  JSON-файл обновлён (теперь пустой список).");
        }

        // ============================================================
        // ПУНКТ 6: СТАТИСТИКА (общая + по мастерам)
        // ============================================================

        static void Statistics()
        {
            // Все заявки
            var items = repo.GetAll();

            // Нет данных — сообщение и выход
            if (items.Count == 0)
            {
                Console.WriteLine("\nНет данных для статистики.");
                return;
            }

            // Заголовок раздела
            Console.WriteLine("\n--- СТАТИСТИКА ---");
            // Общее количество заявок
            Console.WriteLine($"Всего заявок:          {items.Count}");

            // Группировка по статусу (аналог SQL GROUP BY)
            var byStatus = items.GroupBy(i => i.Status)
                                .Select(g => new { Status = g.Key, Count = g.Count() });
            // Печатаем каждую группу
            foreach (var g in byStatus)
                Console.WriteLine($"  {g.Status}: {g.Count}");

            // Суммарная стоимость
            Console.WriteLine($"Суммарная стоимость:   {items.Sum(i => i.Price)}");
            // Средняя стоимость с 2 знаками
            Console.WriteLine($"Средняя стоимость:    {items.Average(i => i.Price):F2}");

            // === СТАТИСТИКА ПО МАСТЕРАМ ===

            // Заголовок раздела статистики по мастерам
            Console.WriteLine("\n--- СТАТИСТИКА ПО МАСТЕРАМ ---");

            // Группируем заявки по исполнителю (пустое поле = "без исполнителя")
            var byMaster = items.GroupBy(i => string.IsNullOrEmpty(i.Master) ? "(без исполнителя)" : i.Master)
                                .OrderByDescending(g => g.Count());

            // Перебираем каждого мастера
            foreach (var m in byMaster)
            {
                // Имя мастера
                Console.WriteLine($"\n  Мастер: {m.Key}");
                // Печатаем количество заявок мастера
                Console.WriteLine($"    Заявок всего:     {m.Count()}");
                // Печатаем суммарную стоимость работ мастера
                Console.WriteLine($"    Сумма работ:     {m.Sum(x => x.Price)}");
                // Печатаем средний чек мастера
                Console.WriteLine($"    Средний чек:     {m.Average(x => x.Price):F2}");

                // Разбивка по статусам внутри мастера (сколько в ремонте, готово и т.д.)
                var stIn = m.GroupBy(x => x.Status).Select(g => new { S = g.Key, C = g.Count() });
                // Собираем строку вида "ВРемонт: 2, Готова: 1"
                Console.WriteLine("    По статусам:     " + string.Join(", ", stIn.Select(s => $"{s.S}: {s.C}")));

                // Сколько активных заявок (техника ещё в сервисе)
                var activeCount = m.Count(x => x.Status != RepairStatus.Выдана && x.Status != RepairStatus.Отказ);
                // Печатаем количество активных заявок мастера
                Console.WriteLine($"    Активных заявок:  {activeCount}");
            }
        }

        // ============================================================
        // ПУНКТ 7: ПОЛНОЕ РЕДАКТИРОВАНИЕ ЗАЯВКИ ПО Id
        // ============================================================

        static void EditItem()
        {
            // Заголовок раздела
            Console.WriteLine("\n--- Редактирование заявки ---");

            // Приглашение к вводу номера заявки
            Console.Write("Введите номер заявки: ");
            // Пытаемся преобразовать ввод в целое число
            if (!int.TryParse(Console.ReadLine(), out int id))
            {
                // Некорректный ввод
                Console.WriteLine("Некорректный номер!");
                // Выход из метода
                return;
            }

            // Ищем заявку по номеру
            var item = repo.GetById(id);
            // Если заявка не найдена — сообщаем и выходим
            if (item == null)
            {
                Console.WriteLine("Заявка не найдена!");
                return;
            }

            // Показываем текущие данные заявки
            Console.WriteLine("\nТекущие данные (Enter — оставить без изменений):");
            // Печатаем тип техники
            Console.WriteLine($"  Тип: {item.DeviceType}");
            // Печатаем модель
            Console.WriteLine($"  Модель: {item.Model}");
            // Печатаем серийный номер
            Console.WriteLine($"  Серийный номер: {item.SerialNumber}");
            // Печатаем неисправность
            Console.WriteLine($"  Неисправность: {item.Problem}");
            // Печатаем клиента
            Console.WriteLine($"  Клиент: {item.ClientName}");
            // Печатаем телефон
            Console.WriteLine($"  Телефон: {item.ClientPhone}");
            // Печатаем исполнителя
            Console.WriteLine($"  Исполнитель: {item.Master}");
            // Печатаем статус
            Console.WriteLine($"  Статус: {item.Status}");
            // Печатаем стоимость
            Console.WriteLine($"  Стоимость: {item.Price}");
            // Печатаем комментарий
            Console.WriteLine($"  Комментарий: {item.Comment}");

            // Отступ перед вводом
            Console.WriteLine();

            // Запрашиваем новый тип техники (Enter — прежний)
            item.DeviceType = InputWithDefault("Тип техники", item.DeviceType);
            // Запрашиваем новую модель
            item.Model = InputWithDefault("Модель", item.Model);
            // Запрашиваем новый серийный номер
            item.SerialNumber = InputWithDefault("Серийный номер", item.SerialNumber);
            // Запрашиваем новое описание неисправности
            item.Problem = InputWithDefault("Неисправность", item.Problem);
            // Запрашиваем новое ФИО клиента
            item.ClientName = InputWithDefault("ФИО клиента", item.ClientName);
            // Запрашиваем новый телефон
            item.ClientPhone = InputWithDefault("Телефон", item.ClientPhone);
            // Запрашиваем нового исполнителя
            item.Master = InputWithDefault("Исполнитель", item.Master);

            // Запрашиваем новый статус (Enter — прежний)
            Console.Write($"Статус [{item.Status}] (1-5 или Enter): ");
            // Читаем строку ввода статуса
            string statusInput = Console.ReadLine()?.Trim();
            // Если пользователь что-то ввёл — обрабатываем
            if (!string.IsNullOrEmpty(statusInput))
            {
                // Пытаемся преобразовать в номер статуса
                if (int.TryParse(statusInput, out int st) && Enum.IsDefined(typeof(RepairStatus), st))
                    // Номер корректный — присваиваем статус
                    item.Status = (RepairStatus)st;
                else
                    // Некорректный номер — статус не меняется
                    Console.WriteLine("  (некорректный номер — статус оставлен прежним)");
            }

            // Запрашиваем новую стоимость (Enter — прежняя)
            Console.Write($"Стоимость [{item.Price}] (число или Enter): ");
            // Читаем строку ввода цены
            string priceInput = Console.ReadLine()?.Trim();
            // Если пользователь что-то ввёл — обрабатываем
            if (!string.IsNullOrEmpty(priceInput))
            {
                // Пытаемся преобразовать в неотрицательное число
                if (decimal.TryParse(priceInput, out decimal p) && p >= 0)
                    // Число корректное — обновляем стоимость
                    item.Price = p;
                else
                    // Некорректный ввод — цена не меняется
                    Console.WriteLine("  (некорректное число — стоимость оставлена прежней)");
            }

            // Запрашиваем новый комментарий
            item.Comment = InputWithDefault("Комментарий", item.Comment);

            // Сохраняем изменения в JSON-файл
            repo.Flush();

            // Сообщаем об успехе
            Console.WriteLine($"\n✔ Заявка №{id} отредактирована и сохранена в файл!");
        }

        // ============================================================
        // ПУНКТ 8: БЫСТРОЕ РЕДАКТИРОВАНИЕ ТЕЛЕФОНА И НЕИСПРАВНОСТИ
        // ============================================================

        static void EditQuickFields()
        {
            // Заголовок раздела
            Console.WriteLine("\n--- Быстрое редактирование (телефон / неисправность) ---");

            // Приглашение к вводу номера заявки
            Console.Write("Введите номер заявки: ");
            // Пытаемся преобразовать ввод в целое число
            if (!int.TryParse(Console.ReadLine(), out int id))
            {
                // Некорректный ввод
                Console.WriteLine("Некорректный номер!");
                // Выход из метода
                return;
            }

            // Ищем заявку по номеру
            var item = repo.GetById(id);
            // Если заявка не найдена — сообщаем и выходим
            if (item == null)
            {
                Console.WriteLine($"Заявка №{id} не найдена!");
                return;
            }

            // Показываем краткую карточку заявки
            Console.WriteLine($"\nЗаявка №{item.Id}: {item.DeviceType} {item.Model} — {item.ClientName}");
            // Печатаем текущий телефон
            Console.WriteLine($"  Телефон:        {item.ClientPhone}");
            // Печатаем текущую неисправность
            Console.WriteLine($"  Неисправность: {item.Problem}");
            // Подсказка про Enter
            Console.WriteLine("\n(Enter — оставить прежнее значение)\n");

            // Подменю: что именно меняем
            Console.WriteLine("1. Только телефон клиента");
            // Опция изменения только неисправности
            Console.WriteLine("2. Только неисправность");
            // Опция изменения обоих полей
            Console.WriteLine("3. Оба поля");
            // Возврат в главное меню
            Console.WriteLine("0. Отмена");
            // Приглашение к выбору
            Console.Write("Ваш выбор: ");
            // Читаем выбранный вариант
            string mode = Console.ReadLine()?.Trim();

            // Флаг: менять ли телефон
            bool changePhone;
            // Флаг: менять ли неисправность
            bool changeProblem;

            // Определяем по выбору, какие поля меняем
            switch (mode)
            {
                // Вариант 1 — только телефон
                case "1":
                    changePhone = true;
                    changeProblem = false;
                    break;
                // Вариант 2 — только неисправность
                case "2":
                    changePhone = false;
                    changeProblem = true;
                    break;
                // Вариант 3 — оба поля
                case "3":
                    changePhone = true;
                    changeProblem = true;
                    break;
                // Любой другой ввод, включая "0" — отмена
                default:
                    Console.WriteLine("Отмена. Изменения не внесены.");
                    return;
            }

            // Если выбрано изменение телефона — запрашиваем новое значение
            if (changePhone)
                item.ClientPhone = InputWithDefault("Новый телефон клиента", item.ClientPhone);

            // Если выбрано изменение неисправности — запрашиваем новое значение
            if (changeProblem)
                item.Problem = InputWithDefault("Новое описание неисправности", item.Problem);

            // Сохраняем изменения в JSON-файл
            repo.Flush();

            // Сообщаем об успехе и показываем итог
            Console.WriteLine($"\n✔ Заявка №{id} обновлена и сохранена в файл!");
            // Итоговый телефон
            Console.WriteLine($"  Телефон:        {item.ClientPhone}");
            // Итоговая неисправность
            Console.WriteLine($"  Неисправность: {item.Problem}");
        }
    }
}